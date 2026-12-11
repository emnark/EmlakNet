using EmlakNet.Web.Data;
using EmlakNet.Web.Services;
using EmlakNet.Web.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EmlakNet.Web.Controllers.Api;

[Route("api/listings")]
public class ListingsApiController : ControllerBase
{
    private readonly ApplicationDbContext _db;
    private readonly IValuationService _valuation;

    public ListingsApiController(ApplicationDbContext db, IValuationService valuation)
    {
        _db = db;
        _valuation = valuation;
    }

    /// <summary>
    /// POST /api/listings/estimate
    /// IValuationService'i saran yedek uç nokta. İlan formundaki canlı tahmin önce
    /// /api/valuation/predict (Nihan) adresini dener, o yoksa buraya düşer.
    /// </summary>
    [HttpPost("estimate")]
    public IActionResult Estimate([FromBody] ListingEstimateRequest? r)
    {
        if (r == null) return BadRequest(new { message = "Geçersiz istek." });

        var result = _valuation.Predict(r.City, r.District, r.GrossSqm, r.NetSqm, r.RoomCount,
            r.BuildingAge, r.FloorNumber, r.TotalFloors, r.HeatingType, r.BathroomCount,
            r.HasBalcony, r.HasElevator, r.HasParking, r.InComplex);

        return Ok(new
        {
            predictedSalePrice = result.PredictedFairPrice,
            minEstimate = result.MinEstimate,
            maxEstimate = result.MaxEstimate,
            pricePerSqm = r.NetSqm > 0 ? Math.Round(result.PredictedFairPrice / r.NetSqm) : 0m,
            estimatedMonthlyRent = result.EstimatedMonthlyRent
        });
    }

    [HttpGet]
    public async Task<IActionResult> Get(
        [FromQuery] ListingFilterViewModel filter,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 100)
    {
        pageSize = Math.Clamp(pageSize, 1, 200);

        var query = _db.PropertyListings
            .AsNoTracking()
            .Where(l => l.IsActive)
            .ApplyFilter(filter);

        var totalCount = await query.CountAsync();
        var totalPages = Math.Max(1, (int)Math.Ceiling(totalCount / (double)pageSize));
        page = Math.Clamp(page, 1, totalPages);

        var items = await query
            .ApplySort(filter.SortBy)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(l => new ListingApiItem
            {
                Id = l.Id,
                Title = l.Title,
                ListingType = l.ListingType,
                City = l.City,
                District = l.District,
                Neighborhood = l.Neighborhood,
                Price = l.Price,
                EstimatedFairPrice = l.EstimatedFairPrice,
                EstimatedMinPrice = l.EstimatedMinPrice,
                EstimatedMaxPrice = l.EstimatedMaxPrice,
                RoomCount = l.RoomCount,
                GrossSqm = l.GrossSqm,
                NetSqm = l.NetSqm,
                BuildingAge = l.BuildingAge,
                Latitude = l.Latitude,
                Longitude = l.Longitude,
                ImageUrl = l.ImageUrl,
                CreatedAt = l.CreatedAt
            })
            .ToListAsync();

        foreach (var item in items)
        {
            item.DealRatio = ListingDealHelper.GetRatio(item.Price, item.EstimatedFairPrice);
            item.DealLabel = ListingDealHelper.GetLabel(item.DealRatio);
            item.DetailUrl = Url.Action("Details", "Listings", new { id = item.Id }) ?? string.Empty;
        }

        return Ok(new ListingApiResponse
        {
            TotalCount = totalCount,
            Page = page,
            PageSize = pageSize,
            TotalPages = totalPages,
            Items = items
        });
    }
}