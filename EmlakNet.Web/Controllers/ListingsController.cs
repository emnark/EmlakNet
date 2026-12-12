using System.Text.Json;
using EmlakNet.Web.Data;
using EmlakNet.Web.Models;
using EmlakNet.Web.Services;
using EmlakNet.Web.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EmlakNet.Web.Controllers;

public class ListingsController : Controller
{
    private readonly ApplicationDbContext _db;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IValuationService _valuation;
    private readonly CityDataService _cities;

    public ListingsController(
        ApplicationDbContext db,
        UserManager<ApplicationUser> userManager,
        IValuationService valuation,
        CityDataService cities)
    {
        _db = db;
        _userManager = userManager;
        _valuation = valuation;
        _cities = cities;
    }

    // ---------- Index (herkese açık, filtreli liste) ----------

    [HttpGet]
    public async Task<IActionResult> Index([FromQuery] ListingFilterViewModel filter)
    {
        filter.PageSize = 12;

        var query = _db.PropertyListings
            .AsNoTracking()
            .Where(l => l.IsActive)
            .ApplyFilter(filter);

        var totalCount = await query.CountAsync();
        var totalPages = Math.Max(1, (int)Math.Ceiling(totalCount / (double)filter.PageSize));
        filter.Page = Math.Clamp(filter.Page, 1, totalPages);

        var listings = await query
            .ApplySort(filter.SortBy)
            .Skip((filter.Page - 1) * filter.PageSize)
            .Take(filter.PageSize)
            .ToListAsync();

        PopulateLookups(); // ViewBag.CityDistrictsJson (listing-filters.js için)

        var model = new ListingIndexViewModel
        {
            Filter = filter,
            Listings = listings,
            TotalCount = totalCount,
            Page = filter.Page,
            PageSize = filter.PageSize,
            Cities = _cities.GetCityNames(),
            Districts = _cities.GetDistricts(filter.City)
        };

        return View(model);
    }

    // ---------- Details (herkese açık) ----------

    public async Task<IActionResult> Details(int id)
    {
        var listing = await _db.PropertyListings
            .AsNoTracking()
            .Include(l => l.User)
            .FirstOrDefaultAsync(l => l.Id == id);

        if (listing == null) return NotFound();

        var canManage = IsOwnerOrAdmin(listing);
        if (!listing.IsActive && !canManage) return NotFound();

        ViewBag.CanManage = canManage;
        return View(listing);
    }

    // ---------- Create ----------

    [Authorize]
    [HttpGet]
    public IActionResult Create()
    {
        PopulateLookups();
        return View(new ListingFormViewModel());
    }

    [Authorize]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(ListingFormViewModel model)
    {
        ValidateLocation(model);
        if (!ModelState.IsValid)
        {
            PopulateLookups();
            return View(model);
        }

        var listing = new PropertyListing
        {
            UserId = _userManager.GetUserId(User),
            CreatedAt = DateTime.UtcNow,
            IsActive = true
        };

        MapToEntity(model, listing);
        ApplyValuation(listing);

        _db.PropertyListings.Add(listing);
        await _db.SaveChangesAsync();

        TempData["Success"] = "İlanınız yayınlandı.";
        return RedirectToAction(nameof(Details), new { id = listing.Id });
    }

    // ---------- Edit ----------

    [Authorize]
    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var listing = await _db.PropertyListings.AsNoTracking().FirstOrDefaultAsync(l => l.Id == id);
        if (listing == null) return NotFound();
        if (!IsOwnerOrAdmin(listing)) return Forbid();

        PopulateLookups();
        return View(MapToForm(listing));
    }

    [Authorize]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, ListingFormViewModel model)
    {
        if (id != model.Id) return BadRequest();

        var listing = await _db.PropertyListings.FirstOrDefaultAsync(l => l.Id == id);
        if (listing == null) return NotFound();
        if (!IsOwnerOrAdmin(listing)) return Forbid();

        ValidateLocation(model);
        if (!ModelState.IsValid)
        {
            PopulateLookups();
            return View(model);
        }

        MapToEntity(model, listing);
        ApplyValuation(listing); // özellikler değişmiş olabilir, adil fiyatı yeniden hesapla
        listing.UpdatedAt = DateTime.UtcNow;

        await _db.SaveChangesAsync();

        TempData["Success"] = "İlan güncellendi.";
        return RedirectToAction(nameof(Details), new { id = listing.Id });
    }

    // ---------- Delete ----------

    [Authorize]
    [HttpGet]
    public async Task<IActionResult> Delete(int id)
    {
        var listing = await _db.PropertyListings.AsNoTracking().FirstOrDefaultAsync(l => l.Id == id);
        if (listing == null) return NotFound();
        if (!IsOwnerOrAdmin(listing)) return Forbid();

        return View(listing);
    }

    [Authorize]
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var listing = await _db.PropertyListings.FirstOrDefaultAsync(l => l.Id == id);
        if (listing == null) return NotFound();
        if (!IsOwnerOrAdmin(listing)) return Forbid();

        _db.PropertyListings.Remove(listing);
        await _db.SaveChangesAsync();

        TempData["Success"] = "İlan silindi.";
        return RedirectToAction(nameof(MyListings));
    }

    // ---------- MyListings ----------

    [Authorize]
    public async Task<IActionResult> MyListings()
    {
        var userId = _userManager.GetUserId(User);

        var listings = await _db.PropertyListings
            .AsNoTracking()
            .Where(l => l.UserId == userId)
            .OrderByDescending(l => l.CreatedAt)
            .ToListAsync();

        return View(listings);
    }

    // ---------- Yardımcılar ----------

    private bool IsOwnerOrAdmin(PropertyListing listing) =>
        User.IsInRole("Admin") ||
        (User.Identity?.IsAuthenticated == true && listing.UserId == _userManager.GetUserId(User));

    /// <summary>İlçe, seçilen şehre ait değilse form hatası ekler.</summary>
    private void ValidateLocation(ListingFormViewModel model)
    {
        if (!string.IsNullOrWhiteSpace(model.City) &&
            !string.IsNullOrWhiteSpace(model.District) &&
            !_cities.IsValidCityDistrict(model.City, model.District))
        {
            ModelState.AddModelError(nameof(model.District), "Seçilen ilçe bu şehre ait değil.");
        }
    }

    /// <summary>Form dropdown'ları: il listesi ve il → ilçeler JSON'u (listing-filters.js kullanır).</summary>
    private void PopulateLookups()
    {
        var cityNames = _cities.GetCityNames();
        ViewBag.Cities = cityNames;
        ViewBag.CityDistrictsJson = JsonSerializer.Serialize(
            cityNames.ToDictionary(c => c, c => _cities.GetDistricts(c)));
    }

    private static void MapToEntity(ListingFormViewModel m, PropertyListing e)
    {
        e.Title = m.Title.Trim();
        e.Description = m.Description.Trim();
        e.ListingType = m.ListingType;
        e.City = m.City;
        e.District = m.District;
        e.Neighborhood = m.Neighborhood?.Trim() ?? string.Empty;
        e.Price = m.Price;
        e.GrossSqm = m.GrossSqm;
        e.NetSqm = m.NetSqm;
        e.RoomCount = m.RoomCount;
        e.BuildingAge = m.BuildingAge;
        e.FloorNumber = m.FloorNumber;
        e.TotalFloors = m.TotalFloors;
        e.HeatingType = m.HeatingType;
        e.BathroomCount = m.BathroomCount;
        e.HasBalcony = m.HasBalcony;
        e.HasElevator = m.HasElevator;
        e.HasParking = m.HasParking;
        e.InComplex = m.InComplex;
        e.Latitude = m.Latitude;
        e.Longitude = m.Longitude;
        e.ImageUrl = string.IsNullOrWhiteSpace(m.ImageUrl) ? null : m.ImageUrl.Trim();
    }

    private static ListingFormViewModel MapToForm(PropertyListing e) => new()
    {
        Id = e.Id,
        Title = e.Title,
        Description = e.Description,
        ListingType = e.ListingType,
        City = e.City,
        District = e.District,
        Neighborhood = e.Neighborhood,
        Price = e.Price,
        GrossSqm = e.GrossSqm,
        NetSqm = e.NetSqm,
        RoomCount = e.RoomCount,
        BuildingAge = e.BuildingAge,
        FloorNumber = e.FloorNumber,
        TotalFloors = e.TotalFloors,
        HeatingType = e.HeatingType,
        BathroomCount = e.BathroomCount,
        HasBalcony = e.HasBalcony,
        HasElevator = e.HasElevator,
        HasParking = e.HasParking,
        InComplex = e.InComplex,
        Latitude = e.Latitude,
        Longitude = e.Longitude,
        ImageUrl = e.ImageUrl
    };

    /// <summary>EstimatedFairPrice / Min / Max alanlarını doldurur (kural: ListingValuationHelper).</summary>
    private void ApplyValuation(PropertyListing l) => _valuation.ApplyEstimates(l);
}