namespace EmlakNet.Web.ViewModels;

/// <summary>POST /api/listings/estimate istek gövdesi (ilan formundaki canlı tahmin yedek endpoint'i).</summary>
public class ListingEstimateRequest
{
    public string City { get; set; } = string.Empty;
    public string District { get; set; } = string.Empty;
    public int GrossSqm { get; set; }
    public int NetSqm { get; set; }
    public string RoomCount { get; set; } = "3+1";
    public int BuildingAge { get; set; }
    public int FloorNumber { get; set; }
    public int TotalFloors { get; set; }
    public string HeatingType { get; set; } = "Kombi (Doğalgaz)";
    public int BathroomCount { get; set; } = 1;
    public bool HasBalcony { get; set; }
    public bool HasElevator { get; set; }
    public bool HasParking { get; set; }
    public bool InComplex { get; set; }
}