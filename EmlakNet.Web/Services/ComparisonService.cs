using EmlakNet.Web.Models;

namespace EmlakNet.Web.Services;

/// <summary>
/// Yan yana ilan karşılaştırma algoritması (Aşama 4 - Ömer COŞAR).
/// Veritabanına erişmez; ilanları alır, hesaplar ve sonucu döndürür.
/// Bu sayede xUnit ile kolayca test edilebilir.
/// </summary>
public class ComparisonService : IComparisonService
{
    public ComparisonResult Compare(IReadOnlyCollection<PropertyListing> listings)
    {
        ArgumentNullException.ThrowIfNull(listings);
        Validate(listings);

        var list = listings.ToList();
        var unitPrices = list.Select(GetPricePerSqm).ToList();

        // Karşılaştırılan ilanlar içindeki en düşük m² fiyatı (m² avantajı puanı buna göre oranlanır)
        var minUnitPrice = unitPrices
            .Where(p => p.HasValue)
            .Select(p => p!.Value)
            .DefaultIfEmpty(0m)
            .Min();

        var items = list
            .Select((listing, i) => BuildItem(listing, unitPrices[i], minUnitPrice))
            .ToList();

        // En yüksek F/P kazanır. Eşitlikte m² fiyatı düşük olan, o da eşitse Id'si küçük olan.
        var best = items
            .OrderByDescending(x => x.PriceToPerformanceScore)
            .ThenBy(x => x.PricePerSqm ?? decimal.MaxValue)
            .ThenBy(x => x.Listing.Id)
            .First();
        best.IsBestPriceToPerformance = true;

        var lowest = items
            .Where(x => x.PricePerSqm.HasValue)
            .OrderBy(x => x.PricePerSqm)
            .ThenBy(x => x.Listing.Id)
            .FirstOrDefault();
        if (lowest is not null)
            lowest.HasLowestPricePerSqm = true;

        return new ComparisonResult
        {
            ListingType = list[0].ListingType,
            Items = items,
            Best = best,
            LowestPricePerSqm = lowest
        };
    }

    /// <summary>Net m² birim fiyatı; net m² veya fiyat geçersizse null.</summary>
    public static decimal? GetPricePerSqm(PropertyListing listing) =>
        listing.NetSqm > 0 && listing.Price > 0
            ? Math.Round(listing.Price / listing.NetSqm, 2, MidpointRounding.AwayFromZero)
            : null;

    private static void Validate(IReadOnlyCollection<PropertyListing> listings)
    {
        if (listings.Count < ComparisonWeights.MinListings || listings.Count > ComparisonWeights.MaxListings)
            throw new ComparisonValidationException(
                $"Karşılaştırma için {ComparisonWeights.MinListings}–{ComparisonWeights.MaxListings} ilan seçilmelidir (seçilen: {listings.Count}).");

        if (listings.Any(l => l is null))
            throw new ComparisonValidationException("Karşılaştırma listesinde geçersiz ilan var.");

        if (listings.Select(l => l.Id).Distinct().Count() != listings.Count)
            throw new ComparisonValidationException("Aynı ilan birden fazla kez karşılaştırılamaz.");

        var typeCount = listings
            .Select(l => (l.ListingType ?? string.Empty).Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Count();
        if (typeCount > 1)
            throw new ComparisonValidationException("Satılık ve kiralık ilanlar birlikte karşılaştırılamaz.");
    }

    private static ComparisonItem BuildItem(PropertyListing listing, decimal? pricePerSqm, decimal minUnitPrice)
    {
        // 1) Fırsat puanı: ML adil değerine göre ucuzluk. Adil değer yoksa nötr (50).
        double? deviationPercent = null;
        double opportunity = 50;
        if (listing.EstimatedFairPrice > 0 && listing.Price > 0)
        {
            var discount = (double)((listing.EstimatedFairPrice - listing.Price) / listing.EstimatedFairPrice);
            deviationPercent = Math.Round(-discount * 100, 2, MidpointRounding.AwayFromZero);
            opportunity = Clamp(50 + discount * ComparisonWeights.OpportunitySlope);
        }

        // 2) m² avantajı: en düşük m² fiyatı / bu ilanın m² fiyatı
        double unitPriceScore = pricePerSqm.HasValue && pricePerSqm.Value > 0 && minUnitPrice > 0
            ? Clamp(100 * (double)(minUnitPrice / pricePerSqm.Value))
            : 0;

        // 3) Yaş puanı
        double ageScore = Clamp(100 - ComparisonWeights.AgePenaltyPerYear * Math.Max(0, listing.BuildingAge));

        // 4) Donatı puanı
        int amenityCount =
            (listing.HasBalcony ? 1 : 0) +
            (listing.HasElevator ? 1 : 0) +
            (listing.HasParking ? 1 : 0) +
            (listing.InComplex ? 1 : 0);
        double amenityScore = amenityCount * ComparisonWeights.PointsPerAmenity;

        double total =
            ComparisonWeights.Opportunity * opportunity +
            ComparisonWeights.UnitPrice * unitPriceScore +
            ComparisonWeights.Age * ageScore +
            ComparisonWeights.Amenity * amenityScore;

        return new ComparisonItem
        {
            Listing = listing,
            PricePerSqm = pricePerSqm,
            FairValueDeviationPercent = deviationPercent,
            AmenityCount = amenityCount,
            OpportunityScore = Math.Round(opportunity, 1, MidpointRounding.AwayFromZero),
            UnitPriceScore = Math.Round(unitPriceScore, 1, MidpointRounding.AwayFromZero),
            AgeScore = Math.Round(ageScore, 1, MidpointRounding.AwayFromZero),
            AmenityScore = amenityScore,
            PriceToPerformanceScore = Math.Round(total, 1, MidpointRounding.AwayFromZero)
        };
    }

    private static double Clamp(double value) => Math.Clamp(value, 0, 100);
}
