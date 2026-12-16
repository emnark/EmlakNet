namespace EmlakNet.Web.ViewModels;

/// <summary>
/// İlan listeleme sayfasındaki ve /api/listings uç noktasındaki filtre parametreleri.
/// Query string'den bind edilir: /Listings?City=Ankara&amp;MinPrice=1000000
/// </summary>
public class ListingFilterViewModel
{
    public string? Keyword { get; set; }
    public string? ListingType { get; set; }
    public string? City { get; set; }
    public string? District { get; set; }
    public string? RoomCount { get; set; }
    public string? HeatingType { get; set; }

    public decimal? MinPrice { get; set; }
    public decimal? MaxPrice { get; set; }
    public int? MinSqm { get; set; }
    public int? MaxSqm { get; set; }

    /// <summary>newest | price_asc | price_desc | sqm_desc | deal</summary>
    public string SortBy { get; set; } = "newest";

    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 12;
}