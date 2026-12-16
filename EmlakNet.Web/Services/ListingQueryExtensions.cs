using EmlakNet.Web.Models;
using EmlakNet.Web.ViewModels;

namespace EmlakNet.Web.Services;

/// <summary>
/// Çok kriterli dinamik LINQ filtreleme ve sıralama.
/// ListingsController.Index ve (4. adımda) /api/listings aynı kodu kullanır.
/// Tüm metotlar IQueryable üzerinde çalışır: filtreler SQL'e çevrilir, bellekte filtreleme yapılmaz.
/// </summary>
public static class ListingQueryExtensions
{
    public static IQueryable<PropertyListing> ApplyFilter(
        this IQueryable<PropertyListing> query, ListingFilterViewModel f)
    {
        // Anahtar kelime: her kelime Title/City/District/Neighborhood alanlarından en az birinde geçmeli
        if (!string.IsNullOrWhiteSpace(f.Keyword))
        {
            var terms = f.Keyword.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            foreach (var term in terms)
            {
                var t = term;
                query = query.Where(l =>
                    l.Title.Contains(t) ||
                    l.City.Contains(t) ||
                    l.District.Contains(t) ||
                    l.Neighborhood.Contains(t));
            }
        }

        if (!string.IsNullOrWhiteSpace(f.ListingType))
            query = query.Where(l => l.ListingType == f.ListingType);

        if (!string.IsNullOrWhiteSpace(f.City))
            query = query.Where(l => l.City == f.City);

        if (!string.IsNullOrWhiteSpace(f.District))
            query = query.Where(l => l.District == f.District);

        if (!string.IsNullOrWhiteSpace(f.RoomCount))
            query = query.Where(l => l.RoomCount == f.RoomCount);

        if (!string.IsNullOrWhiteSpace(f.HeatingType))
            query = query.Where(l => l.HeatingType == f.HeatingType);

        // Min > Max girilirse yer değiştir
        var minPrice = f.MinPrice;
        var maxPrice = f.MaxPrice;
        if (minPrice.HasValue && maxPrice.HasValue && minPrice > maxPrice)
            (minPrice, maxPrice) = (maxPrice, minPrice);

        if (minPrice.HasValue) query = query.Where(l => l.Price >= minPrice.Value);
        if (maxPrice.HasValue) query = query.Where(l => l.Price <= maxPrice.Value);

        var minSqm = f.MinSqm;
        var maxSqm = f.MaxSqm;
        if (minSqm.HasValue && maxSqm.HasValue && minSqm > maxSqm)
            (minSqm, maxSqm) = (maxSqm, minSqm);

        if (minSqm.HasValue) query = query.Where(l => l.NetSqm >= minSqm.Value);
        if (maxSqm.HasValue) query = query.Where(l => l.NetSqm <= maxSqm.Value);

        return query;
    }

    /// <summary>
    /// newest | price_asc | price_desc | sqm_desc | deal.
    /// "deal" = ML Fırsat Oranı: (AdilDeğer - Fiyat) / AdilDeğer, adil değeri olmayanlar sona düşer.
    /// Id ile ikincil sıralama, sayfalamada kayıtların tutarlı kalmasını sağlar.
    /// </summary>
    public static IQueryable<PropertyListing> ApplySort(
        this IQueryable<PropertyListing> query, string? sortBy) =>
        sortBy switch
        {
            "price_asc" => query.OrderBy(l => l.Price).ThenByDescending(l => l.Id),
            "price_desc" => query.OrderByDescending(l => l.Price).ThenByDescending(l => l.Id),
            "sqm_desc" => query.OrderByDescending(l => l.NetSqm).ThenByDescending(l => l.Id),
            "deal" => query
                .OrderByDescending(l => l.EstimatedFairPrice > 0
                    ? (l.EstimatedFairPrice - l.Price) / l.EstimatedFairPrice
                    : -1m)
                .ThenByDescending(l => l.Id),
            _ => query.OrderByDescending(l => l.CreatedAt).ThenByDescending(l => l.Id)
        };
}