using EmlakNet.Web.Data;
using EmlakNet.Web.Models;
using EmlakNet.Web.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace EmlakNet.Web.Controllers;

public class ValuationController : Controller
{
    private static readonly List<string> AnkaraDistricts = new()
{
    "Akyurt", "Altındağ", "Ayaş", "Bala", "Beypazarı", "Çamlıdere",
    "Çankaya", "Çubuk", "Elmadağ", "Etimesgut", "Evren", "Gölbaşı",
    "Güdül", "Haymana", "Kahramankazan", "Kalecik", "Keçiören",
    "Kızılcahamam", "Mamak", "Nallıhan", "Polatlı", "Pursaklar",
    "Sincan", "Şereflikoçhisar", "Yenimahalle"
};
    private readonly IValuationService _valuationService;
    private readonly ApplicationDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;

    public ValuationController(
        IValuationService valuationService,
        ApplicationDbContext context,
        UserManager<ApplicationUser> userManager)
    {
        _valuationService = valuationService;
        _context = context;
        _userManager = userManager;
    }

    // GET: /Valuation (Serbest Konut Değerleme Formu + Geçmiş Değerlemeler)
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var userId = _userManager.GetUserId(User);
        var recentRecords = string.IsNullOrEmpty(userId)
            ? new List<ValuationRecord>()
            : await _context.ValuationRecords
                .Where(v => v.UserId == userId)
                .OrderByDescending(v => v.CreatedAt)
                .Take(10)
                .ToListAsync();

        ViewBag.RecentRecords = recentRecords;
        ViewBag.Districts = new SelectList(AnkaraDistricts);
        return View(new ValuationRecord());
    }

    // POST: /Valuation/Calculate (Form üzerinden değerleme hesapla ve veritabanına kaydet)
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Calculate(ValuationRecord model)
    {
        if (!ModelState.IsValid)
        {
            ViewBag.Districts = new SelectList(AnkaraDistricts);
            return View("Index", model);
        }

        _valuationService.PopulateValuationRecord(model);
        model.CreatedAt = DateTime.UtcNow;

        if (User.Identity?.IsAuthenticated == true)
        {
            model.UserId = _userManager.GetUserId(User);
        }

        _context.ValuationRecords.Add(model);
        await _context.SaveChangesAsync();

        return RedirectToAction(nameof(Result), new { id = model.Id });
    }

    // GET: /Valuation/Result/5
    [HttpGet]
    public async Task<IActionResult> Result(int id)
    {
        var record = await _context.ValuationRecords.FindAsync(id);
        if (record == null) return NotFound();
        return View(record);
    }

    // POST: /api/valuation/predict (Frontend AJAX / İlan Sihirbazı Anlık Tahmin API Uç Noktası)
    [HttpPost("/api/valuation/predict")]
    public IActionResult PredictApi([FromBody] ValuationRecord request)
    {
        if (request == null || request.GrossSqm <= 0)
            return BadRequest(new { message = "Geçerli bir metrekare ve konum bilgisi giriniz." });

        var result = _valuationService.Predict(
            request.City,
            request.District,
            request.GrossSqm,
            request.NetSqm,
            request.RoomCount,
            request.BuildingAge,
            request.FloorNumber,
            request.TotalFloors,
            request.HeatingType,
            request.BathroomCount,
            request.HasBalcony,
            request.HasElevator,
            request.HasParking,
            request.InComplex);

        return Ok(new
        {
            estimatedFairPrice = result.PredictedFairPrice,
            minEstimate = result.MinEstimate,
            maxEstimate = result.MaxEstimate,
            estimatedMonthlyRent = result.EstimatedMonthlyRent
        });
    }
}