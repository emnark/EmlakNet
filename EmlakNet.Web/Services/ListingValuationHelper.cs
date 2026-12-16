using EmlakNet.Web.Models;

namespace EmlakNet.Web.Services;

public static class ListingValuationHelper
{
    public static void ApplyEstimates(this IValuationService valuation, PropertyListing l)
    {
        if (l.ListingType == "Kiralık")
        {
            var r = valuation.Predict(l.City, l.District, l.GrossSqm, l.NetSqm, l.RoomCount,
                l.BuildingAge, l.FloorNumber, l.TotalFloors, l.HeatingType, l.BathroomCount,
                l.HasBalcony, l.HasElevator, l.HasParking, l.InComplex);

            l.EstimatedFairPrice = r.EstimatedMonthlyRent;
            l.EstimatedMinPrice = Math.Round(r.EstimatedMonthlyRent * 0.925m);
            l.EstimatedMaxPrice = Math.Round(r.EstimatedMonthlyRent * 1.075m);
        }
        else
        {
            valuation.PopulateListingEstimates(l);
        }
    }
}