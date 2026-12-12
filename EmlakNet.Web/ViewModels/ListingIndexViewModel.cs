using EmlakNet.Web.Models;

namespace EmlakNet.Web.ViewModels;

/// <summary>İlan listeleme sayfasının (Listings/Index) modeli.</summary>
public class ListingIndexViewModel
{
    public ListingFilterViewModel Filter { get; set; } = new();

    public List<PropertyListing> Listings { get; set; } = new();

    public int TotalCount { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 12;

    public int TotalPages => PageSize <= 0 ? 1 : (int)Math.Ceiling(TotalCount / (double)PageSize);
    public bool HasPrevious => Page > 1;
    public bool HasNext => Page < TotalPages;

    /// <summary>Şehir dropdown'ı için 81 il adı.</summary>
    public List<string> Cities { get; set; } = new();

    /// <summary>Seçili şehre ait ilçeler (şehir seçilmediyse boş).</summary>
    public List<string> Districts { get; set; } = new();
}