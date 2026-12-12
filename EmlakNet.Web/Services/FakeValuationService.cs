using System.Globalization;
using EmlakNet.Web.Models;

namespace EmlakNet.Web.Services;

/// <summary>
/// GEÇİCİ sahte değerleme servisi (Nihan'ın ML.NET ValuationService'i hazır olana kadar).
/// Gerçek servise geçiş: Program.cs'te tek satır
///   AddScoped<IValuationService, FakeValuationService>()  →  AddScoped<IValuationService, ValuationService>()
/// </summary>
public class FakeValuationService : IValuationService
{
    private static readonly Dictionary<string, decimal> CityUnitPrice =
        new(StringComparer.Create(new CultureInfo("tr-TR"), true))
        {
            ["İstanbul"] = 75000m,
            ["İzmir"] = 58000m,
            ["Antalya"] = 60000m,
            ["Ankara"] = 48000m,
            ["Bursa"] = 42000m
        };

    public ValuationResultDto Predict(
        string city,
        string district,
        int grossSqm,
        int netSqm,
        string roomCount,
        int buildingAge,
        int floorNumber,
        int totalFloors,
        string heatingType,
        int bathroomCount,
        bool hasBalcony,
        bool hasElevator,
        bool hasParking,
        bool inComplex)
    {
        var unit = CityUnitPrice.TryGetValue(city ?? string.Empty, out var u) ? u : 35000m;

        var ageFactor = 1m - Math.Min(Math.Max(buildingAge, 0), 40) * 0.008m;
        var amenityFactor = 1m
            + (hasBalcony ? 0.02m : 0m)
            + (hasElevator ? 0.03m : 0m)
            + (hasParking ? 0.03m : 0m)
            + (inComplex ? 0.05m : 0m);

        var predicted = Math.Round(Math.Max(netSqm, 0) * unit * ageFactor * amenityFactor / 1000m) * 1000m;

        return new ValuationResultDto(
            PredictedFairPrice: predicted,
            MinEstimate: Math.Round(predicted * 0.925m),
            MaxEstimate: Math.Round(predicted * 1.075m),
            EstimatedMonthlyRent: Math.Round(predicted * 0.004m / 100m) * 100m);
    }

    public void PopulateListingEstimates(PropertyListing listing)
    {
        var r = Predict(listing.City, listing.District, listing.GrossSqm, listing.NetSqm, listing.RoomCount,
            listing.BuildingAge, listing.FloorNumber, listing.TotalFloors, listing.HeatingType,
            listing.BathroomCount, listing.HasBalcony, listing.HasElevator, listing.HasParking, listing.InComplex);

        listing.EstimatedFairPrice = r.PredictedFairPrice;
        listing.EstimatedMinPrice = r.MinEstimate;
        listing.EstimatedMaxPrice = r.MaxEstimate;
    }

    public void PopulateValuationRecord(ValuationRecord record)
    {
        var r = Predict(record.City, record.District, record.GrossSqm, record.NetSqm, record.RoomCount,
            record.BuildingAge, record.FloorNumber, record.TotalFloors, record.HeatingType,
            record.BathroomCount, record.HasBalcony, record.HasElevator, record.HasParking, record.InComplex);

        record.PredictedSalePrice = r.PredictedFairPrice;
        record.MinEstimate = r.MinEstimate;
        record.MaxEstimate = r.MaxEstimate;
        record.EstimatedMonthlyRent = r.EstimatedMonthlyRent;
    }
}