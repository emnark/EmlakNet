using EmlakNet.Web.Services;

namespace EmlakNet.Web.ViewModels;

/// <summary>Karşılaştırma sayfası (/Compare) için model.</summary>
public class CompareIndexViewModel
{
    public ComparisonResult? Result { get; set; }
    public string? Message { get; set; }
}

/// <summary>Bölgesel analiz sayfası (/Compare/Regional) için model.</summary>
public class RegionalAnalyticsViewModel
{
    public string ListingType { get; set; } = "Satılık";
    public string? City { get; set; }
    public IReadOnlyList<string> Cities { get; set; } = [];
    public IReadOnlyList<RegionStat> Regions { get; set; } = [];
    public ValuationSummary Valuations { get; set; } = new(0, 0m, []);
}
