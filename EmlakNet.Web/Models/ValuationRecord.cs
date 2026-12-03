using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace EmlakNet.Web.Models;

public class ValuationRecord
{
    public int Id { get; set; }

    [Required, MaxLength(60)]
    public string City { get; set; } = "Ankara";

    [Required, MaxLength(60)]
    public string District { get; set; } = string.Empty;

    public int GrossSqm { get; set; }
    public int NetSqm { get; set; }

    [MaxLength(15)]
    public string RoomCount { get; set; } = "3+1";

    public int BuildingAge { get; set; }
    public int FloorNumber { get; set; }
    public int TotalFloors { get; set; }

    [MaxLength(40)]
    public string HeatingType { get; set; } = "Kombi (Doğalgaz)";

    public int BathroomCount { get; set; }
    public bool HasBalcony { get; set; }
    public bool HasElevator { get; set; }
    public bool HasParking { get; set; }
    public bool InComplex { get; set; }

    [Column(TypeName = "decimal(18,2)")]
    public decimal PredictedSalePrice { get; set; }

    [Column(TypeName = "decimal(18,2)")]
    public decimal MinEstimate { get; set; }

    [Column(TypeName = "decimal(18,2)")]
    public decimal MaxEstimate { get; set; }

    [Column(TypeName = "decimal(18,2)")]
    public decimal EstimatedMonthlyRent { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public string? UserId { get; set; }
    public ApplicationUser? User { get; set; }
}