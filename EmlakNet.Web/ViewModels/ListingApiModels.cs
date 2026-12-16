namespace EmlakNet.Web.ViewModels;

/// <summary>GET /api/listings yanıtındaki tek ilan (harita pini ve liste için gereken alanlar).</summary>
public class ListingApiItem
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string ListingType { get; set; } = string.Empty;
    public string City { get; set; } = string.Empty;
    public string District { get; set; } = string.Empty;
    public string Neighborhood { get; set; } = string.Empty;

    public decimal Price { get; set; }
    public decimal EstimatedFairPrice { get; set; }
    public decimal EstimatedMinPrice { get; set; }
    public decimal EstimatedMaxPrice { get; set; }

    /// <summary>ML Fırsat Oranı (%): (AdilDeğer - Fiyat) / AdilDeğer x 100. Adil değer yoksa null.</summary>
    public decimal? DealRatio { get; set; }

    /// <summary>"Fırsat" (>= %5 ucuz), "Piyasa üstü" (>= %5 pahalı), "Adil fiyat" veya null.</summary>
    public string? DealLabel { get; set; }

    public string RoomCount { get; set; } = string.Empty;
    public int GrossSqm { get; set; }
    public int NetSqm { get; set; }
    public int BuildingAge { get; set; }

    public double Latitude { get; set; }
    public double Longitude { get; set; }

    public string? ImageUrl { get; set; }
    public string DetailUrl { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
}

public class ListingApiResponse
{
    public int TotalCount { get; set; }
    public int Page { get; set; }
    public int PageSize { get; set; }
    public int TotalPages { get; set; }
    public List<ListingApiItem> Items { get; set; } = new();
}