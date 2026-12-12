using EmlakNet.Web.Data;
using Microsoft.EntityFrameworkCore;

namespace EmlakNet.Web.Services;

/// <summary>
/// LINQ GroupBy sorgularıyla bölgesel istatistikler (Aşama 4 - Ömer COŞAR).
/// Gruplama ve ortalamalar veritabanında (SQL) hesaplanır.
/// </summary>
public class AnalyticsService : IAnalyticsService
{
    // Fırsat: fiyatı, yapay zeka değerinin en az %5 altında (ilan kartlarındaki "Fırsat" rozetiyle aynı kural)
    private static readonly decimal OpportunityFactor = 1m - ListingDealHelper.Threshold / 100m;

    private readonly ApplicationDbContext _db;

    public AnalyticsService(ApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<IReadOnlyList<RegionStat>> GetRegionalStatsAsync(string listingType = "Satılık", string? city = null)
    {
        var query = _db.PropertyListings
            .AsNoTracking()
            .Where(l => l.IsActive && l.ListingType == listingType && l.NetSqm > 0);

        if (!string.IsNullOrWhiteSpace(city))
            query = query.Where(l => l.City == city);

        var rows = await query
            .GroupBy(l => new { l.City, l.District })
            .Select(g => new
            {
                g.Key.City,
                g.Key.District,
                Count = g.Count(),
                AveragePrice = g.Average(l => l.Price),
                AveragePricePerSqm = g.Average(l => l.Price / l.NetSqm),
                ValuedCount = g.Sum(l => l.EstimatedFairPrice > 0 ? 1 : 0),
                OpportunityCount = g.Sum(l => l.EstimatedFairPrice > 0 && l.Price <= l.EstimatedFairPrice * OpportunityFactor ? 1 : 0)
            })
            .ToListAsync();

        return rows
            .Select(r => new RegionStat(
                r.City,
                r.District,
                r.Count,
                Math.Round(r.AveragePrice, 0, MidpointRounding.AwayFromZero),
                Math.Round(r.AveragePricePerSqm, 0, MidpointRounding.AwayFromZero),
                r.OpportunityCount,
                r.ValuedCount == 0 ? 0 : Math.Round(100.0 * r.OpportunityCount / r.ValuedCount, 1, MidpointRounding.AwayFromZero)))
            .OrderByDescending(r => r.ListingCount)
            .ThenBy(r => r.City)
            .ThenBy(r => r.District)
            .ToList();
    }

    public async Task<ValuationSummary> GetValuationSummaryAsync(int recentCount = 10)
    {
        var records = _db.ValuationRecords.AsNoTracking();

        var total = await records.CountAsync();
        var average = total == 0 ? 0m : await records.AverageAsync(r => r.PredictedSalePrice);

        var recent = await records
            .OrderByDescending(r => r.CreatedAt)
            .Take(recentCount)
            .Select(r => new RecentValuation(r.City, r.District, r.NetSqm, r.RoomCount, r.PredictedSalePrice, r.CreatedAt))
            .ToListAsync();

        return new ValuationSummary(total, Math.Round(average, 0, MidpointRounding.AwayFromZero), recent);
    }
}
