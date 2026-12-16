using EmlakNet.Web.Models;

namespace EmlakNet.Web.Services;

public record ValuationResultDto(
    decimal PredictedFairPrice,
    decimal MinEstimate,
    decimal MaxEstimate,
    decimal EstimatedMonthlyRent
);

public interface IValuationService
{
    ValuationResultDto Predict(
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
        bool inComplex);

    void PopulateListingEstimates(PropertyListing listing);
    void PopulateValuationRecord(ValuationRecord record);
}
