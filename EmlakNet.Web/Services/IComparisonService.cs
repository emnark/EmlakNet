using EmlakNet.Web.Models;

namespace EmlakNet.Web.Services;

/// <summary>
/// Yan yana ilan karşılaştırma servisi (Aşama 4 - Ömer COŞAR).
/// 2–4 ilanın m² birim fiyatını, ML adil değer sapmasını ve
/// Fiyat/Performans (F/P) skorunu hesaplar.
/// </summary>
public interface IComparisonService
{
    /// <summary>Seçilen ilanları karşılaştırır ve en avantajlı ilanı işaretler.</summary>
    /// <exception cref="ComparisonValidationException">
    /// İlan sayısı 2–4 aralığında değilse, aynı ilan birden fazla seçildiyse
    /// veya satılık ve kiralık ilanlar karışık verildiyse.
    /// </exception>
    ComparisonResult Compare(IReadOnlyCollection<PropertyListing> listings);
}

/// <summary>
/// F/P skoru ağırlıkları ve sabitleri.
/// F/P = 0,40 × Fırsat + 0,15 × m² Avantajı + 0,30 × Yaş + 0,15 × Donatı
/// </summary>
public static class ComparisonWeights
{
    public const double Opportunity = 0.40;
    public const double UnitPrice = 0.15;
    public const double Age = 0.30;
    public const double Amenity = 0.15;

    /// <summary>Fırsat puanı = 50 + sapma × 250 → %20 ucuz = 100, değerinde = 50, %20 pahalı = 0.</summary>
    public const double OpportunitySlope = 250;

    /// <summary>Yaş puanı = 100 − 3 × bina yaşı → 0 yaş = 100, 33+ yaş = 0.</summary>
    public const double AgePenaltyPerYear = 3;

    /// <summary>Balkon, asansör, otopark, site içi: her biri 25 puan.</summary>
    public const double PointsPerAmenity = 25;

    public const int MinListings = 2;
    public const int MaxListings = 4;
}

/// <summary>Karşılaştırmadaki tek bir ilanın hesaplanmış değerleri.</summary>
public class ComparisonItem
{
    public required PropertyListing Listing { get; init; }

    /// <summary>Net m² birim fiyatı (Price / NetSqm). Net m² yoksa null.</summary>
    public decimal? PricePerSqm { get; init; }

    /// <summary>
    /// ML adil değer sapma yüzdesi: (Fiyat − AdilDeğer) / AdilDeğer × 100.
    /// Negatif değer ilanın değerinin altında (fırsat) olduğunu gösterir. Adil değer yoksa null.
    /// </summary>
    public double? FairValueDeviationPercent { get; init; }

    public int AmenityCount { get; init; }

    // Alt puanlar (0–100)
    public double OpportunityScore { get; init; }
    public double UnitPriceScore { get; init; }
    public double AgeScore { get; init; }
    public double AmenityScore { get; init; }

    /// <summary>Ağırlıklı toplam F/P skoru (0–100, 1 ondalık).</summary>
    public double PriceToPerformanceScore { get; init; }

    public bool IsBestPriceToPerformance { get; set; }
    public bool HasLowestPricePerSqm { get; set; }
}

/// <summary>Karşılaştırma sonucu.</summary>
public class ComparisonResult
{
    public required string ListingType { get; init; }
    public required IReadOnlyList<ComparisonItem> Items { get; init; }

    /// <summary>"En İyi Fiyat/Performans" olarak işaretlenen ilan.</summary>
    public required ComparisonItem Best { get; init; }

    /// <summary>m² birim fiyatı en düşük ilan (hiçbir ilanda net m² yoksa null).</summary>
    public ComparisonItem? LowestPricePerSqm { get; init; }
}

/// <summary>Karşılaştırma kuralları ihlal edildiğinde fırlatılır; mesajı kullanıcıya gösterilebilir.</summary>
public class ComparisonValidationException : Exception
{
    public ComparisonValidationException(string message) : base(message) { }
}
