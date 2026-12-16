namespace EmlakNet.Web.Services;

/// <summary>
/// Bölgesel istatistik ve değerleme geçmişi servisi (Aşama 4 - Ömer COŞAR).
/// </summary>
public interface IAnalyticsService
{
    /// <summary>Şehir/ilçe bazlı ilan istatistikleri. Satılık ve kiralık ayrı hesaplanır.</summary>
    Task<IReadOnlyList<RegionStat>> GetRegionalStatsAsync(string listingType = "Satılık", string? city = null);

    /// <summary>Değerleme geçmişi: toplam sayı, ortalama tahmin ve son kayıtlar.</summary>
    Task<ValuationSummary> GetValuationSummaryAsync(int recentCount = 10);
}

/// <summary>Bir ilçenin istatistikleri. Fırsat: fiyatı, yapay zeka değerinin en az %5 altında olan ilan.</summary>
public record RegionStat(
    string City,
    string District,
    int ListingCount,
    decimal AveragePrice,
    decimal AveragePricePerSqm,
    int OpportunityCount,
    double OpportunityRatePercent);

/// <summary>Değerleme geçmişindeki tek bir kayıt.</summary>
public record RecentValuation(
    string City,
    string District,
    int NetSqm,
    string RoomCount,
    decimal PredictedSalePrice,
    DateTime CreatedAt);

/// <summary>Değerleme geçmişinin özeti.</summary>
public record ValuationSummary(
    int TotalCount,
    decimal AveragePredictedSalePrice,
    IReadOnlyList<RecentValuation> Recent);
