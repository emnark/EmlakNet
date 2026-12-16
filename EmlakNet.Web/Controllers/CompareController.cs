using EmlakNet.Web.Data;
using EmlakNet.Web.Services;
using EmlakNet.Web.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EmlakNet.Web.Controllers;

/// <summary>
/// Yan yana ilan karşılaştırma ve bölgesel analiz sayfaları (Aşama 4 - Ömer COŞAR).
/// GET /Compare?ids=4,9,12  → karşılaştırma tablosu + ortak harita
/// GET /Compare/Regional    → ilçe istatistikleri + değerleme geçmişi
/// </summary>
public class CompareController : Controller
{
    private readonly ApplicationDbContext _db;
    private readonly IComparisonService _comparison;
    private readonly IAnalyticsService _analytics;

    public CompareController(ApplicationDbContext db, IComparisonService comparison, IAnalyticsService analytics)
    {
        _db = db;
        _comparison = comparison;
        _analytics = analytics;
    }

    public async Task<IActionResult> Index(string? ids)
    {
        var idList = (ids ?? string.Empty)
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(s => int.TryParse(s, out var id) ? id : 0)
            .Where(id => id > 0)
            .Distinct()
            .ToList();

        var model = new CompareIndexViewModel();

        if (idList.Count < ComparisonWeights.MinListings)
        {
            model.Message = "Karşılaştırmak için ilan kartlarındaki \"Karşılaştır\" butonuyla en az 2 ilan seçin.";
            return View(model);
        }

        var found = await _db.PropertyListings
            .AsNoTracking()
            .Where(l => idList.Contains(l.Id) && l.IsActive)
            .ToListAsync();

        // Sütunlar kullanıcının seçtiği sırayla gelsin
        var listings = found.OrderBy(l => idList.IndexOf(l.Id)).ToList();
        var missingNote = listings.Count < idList.Count
            ? "Seçtiğiniz ilanlardan bazıları artık yayında değil. "
            : null;

        try
        {
            model.Result = _comparison.Compare(listings);
            if (missingNote != null)
                model.Message = missingNote + "Kalan ilanlar karşılaştırıldı.";
        }
        catch (ComparisonValidationException ex)
        {
            model.Message = missingNote + ex.Message;
        }

        return View(model);
    }

    public async Task<IActionResult> Regional(string listingType = "Satılık", string? city = null)
    {
        listingType = listingType == "Kiralık" ? "Kiralık" : "Satılık";
        city = string.IsNullOrWhiteSpace(city) ? null : city;

        var model = new RegionalAnalyticsViewModel
        {
            ListingType = listingType,
            City = city,
            Cities = await _db.PropertyListings
                .AsNoTracking()
                .Where(l => l.IsActive)
                .Select(l => l.City)
                .Distinct()
                .OrderBy(c => c)
                .ToListAsync(),
            Regions = await _analytics.GetRegionalStatsAsync(listingType, city),
            Valuations = await _analytics.GetValuationSummaryAsync()
        };

        return View(model);
    }
}
