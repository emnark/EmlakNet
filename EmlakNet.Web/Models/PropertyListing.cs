using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace EmlakNet.Web.Models;

public class PropertyListing
{
    public int Id { get; set; }

    [Required(ErrorMessage = "İlan başlığı zorunludur.")]
    [MaxLength(140)]
    public string Title { get; set; } = string.Empty;

    [Required(ErrorMessage = "Açıklama zorunludur.")]
    [MaxLength(2000)]
    public string Description { get; set; } = string.Empty;

    [Required, MaxLength(20)]
    public string ListingType { get; set; } = "Satılık"; // Satılık | Kiralık

    [Required, MaxLength(60)]
    public string City { get; set; } = "İstanbul";

    [Required, MaxLength(60)]
    public string District { get; set; } = string.Empty;

    [MaxLength(80)]
    public string Neighborhood { get; set; } = string.Empty;

    [Column(TypeName = "decimal(18,2)")]
    public decimal Price { get; set; }

    // ML.NET Tahmin Sonuçları (Aşama 2 - Nihan'ın servisi dolduracak)
    [Column(TypeName = "decimal(18,2)")]
    public decimal EstimatedFairPrice { get; set; }

    [Column(TypeName = "decimal(18,2)")]
    public decimal EstimatedMinPrice { get; set; }

    [Column(TypeName = "decimal(18,2)")]
    public decimal EstimatedMaxPrice { get; set; }

    // Fiziksel Özellikler
    public int GrossSqm { get; set; }
    public int NetSqm { get; set; }

    [Required, MaxLength(15)]
    public string RoomCount { get; set; } = "3+1";

    public int BuildingAge { get; set; }
    public int FloorNumber { get; set; }
    public int TotalFloors { get; set; }

    [Required, MaxLength(40)]
    public string HeatingType { get; set; } = "Kombi (Doğalgaz)";

    public int BathroomCount { get; set; } = 1;
    public bool HasBalcony { get; set; }
    public bool HasElevator { get; set; }
    public bool HasParking { get; set; }
    public bool InComplex { get; set; }

    // Harita Konumu (Aşama 3 - Efe'nin Leaflet.js haritası kullanacak)
    public double Latitude { get; set; } = 39.9334;
    public double Longitude { get; set; } = 32.8597;

    [MaxLength(500)]
    public string? ImageUrl { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }
    public bool IsActive { get; set; } = true;

    // İlan Sahibi İlişkisi
    public string? UserId { get; set; }
    public ApplicationUser? User { get; set; }
}