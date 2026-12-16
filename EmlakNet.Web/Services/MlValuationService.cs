// ML.NET LightGBM tabanlı konut fiyat tahmini servisi (Aşama 2 - Nihan Baş)
using EmlakNet.Web.Models;
using Microsoft.Extensions.ML;
using Microsoft.ML.Data;

namespace EmlakNet.Web.Services;

public class HousingModelInput
{
    public string City { get; set; } = string.Empty;
    public string District { get; set; } = string.Empty;
    public float GrossSqm { get; set; }
    public float NetSqm { get; set; }
    public string RoomCount { get; set; } = string.Empty;
    public float BuildingAge { get; set; }
    public float FloorNumber { get; set; }
    public float TotalFloors { get; set; }
    public string HeatingType { get; set; } = string.Empty;
    public float BathroomCount { get; set; }
    public float HasBalcony { get; set; }
    public float HasElevator { get; set; }
    public float HasParking { get; set; }
    public float InComplex { get; set; }
}

public class HousingModelOutput
{
    [ColumnName("Score")]
    public float PredictedPrice { get; set; }
}

public class MlValuationService : IValuationService
{
    private readonly PredictionEnginePool<HousingModelInput, HousingModelOutput> _predictionPool;

    public MlValuationService(PredictionEnginePool<HousingModelInput, HousingModelOutput> predictionPool)
    {
        _predictionPool = predictionPool;
    }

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
        var input = new HousingModelInput
        {
            City = string.IsNullOrWhiteSpace(city) ? "Ankara" : city.Trim(),
            District = string.IsNullOrWhiteSpace(district) ? "Çankaya" : district.Trim(),
            GrossSqm = grossSqm,
            NetSqm = netSqm > 0 ? netSqm : grossSqm * 0.85f,
            RoomCount = string.IsNullOrWhiteSpace(roomCount) ? "3+1" : roomCount.Trim(),
            BuildingAge = Math.Max(0, buildingAge),
            FloorNumber = floorNumber,
            TotalFloors = Math.Max(floorNumber, totalFloors),
            HeatingType = string.IsNullOrWhiteSpace(heatingType) ? "Kombi (Doğalgaz)" : heatingType.Trim(),
            BathroomCount = Math.Max(1, bathroomCount),
            HasBalcony = hasBalcony ? 1f : 0f,
            HasElevator = hasElevator ? 1f : 0f,
            HasParking = hasParking ? 1f : 0f,
            InComplex = inComplex ? 1f : 0f
        };

        var prediction = _predictionPool.Predict(modelName: "HousingPriceModel", example: input);

        decimal fairPrice = Math.Max(500_000m, Math.Round((decimal)prediction.PredictedPrice / 1000m) * 1000m);
        // Model MAE (~261.000 ₺ / ~%6-7 bant) baz alınarak alt ve üst güven aralığı hesaplanır
        decimal minEstimate = Math.Round((fairPrice * 0.93m) / 1000m) * 1000m;
        decimal maxEstimate = Math.Round((fairPrice * 1.07m) / 1000m) * 1000m;
        // Türkiye konut piyasası ortalama amortisman oranı (~210-220 ay) üzerinden tahmini aylık kira
        decimal estimatedRent = Math.Round((fairPrice / 215m) / 100m) * 100m;

        return new ValuationResultDto(fairPrice, minEstimate, maxEstimate, estimatedRent);
    }

    public void PopulateListingEstimates(PropertyListing listing)
    {
        var result = Predict(
            listing.City, listing.District, listing.GrossSqm, listing.NetSqm,
            listing.RoomCount, listing.BuildingAge, listing.FloorNumber, listing.TotalFloors,
            listing.HeatingType, listing.BathroomCount, listing.HasBalcony,
            listing.HasElevator, listing.HasParking, listing.InComplex);

        listing.EstimatedFairPrice = result.PredictedFairPrice;
        listing.EstimatedMinPrice = result.MinEstimate;
        listing.EstimatedMaxPrice = result.MaxEstimate;
    }

    public void PopulateValuationRecord(ValuationRecord record)
    {
        var result = Predict(
            record.City, record.District, record.GrossSqm, record.NetSqm,
            record.RoomCount, record.BuildingAge, record.FloorNumber, record.TotalFloors,
            record.HeatingType, record.BathroomCount, record.HasBalcony,
            record.HasElevator, record.HasParking, record.InComplex);

        record.PredictedSalePrice = result.PredictedFairPrice;
        record.MinEstimate = result.MinEstimate;
        record.MaxEstimate = result.MaxEstimate;
        record.EstimatedMonthlyRent = result.EstimatedMonthlyRent;
    }
}