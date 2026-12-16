using EmlakNet.Web.Services;
using Microsoft.AspNetCore.Mvc;

namespace EmlakNet.Web.Controllers.Api;

/// <summary>
/// GET /api/analytics/regional?listingType=Satılık&amp;city=Ankara
/// → ilçe bazlı istatistikler + değerleme geçmişi özeti (JSON)
/// </summary>
[Route("api/analytics")]
public class AnalyticsApiController : ControllerBase
{
    private readonly IAnalyticsService _analytics;

    public AnalyticsApiController(IAnalyticsService analytics)
    {
        _analytics = analytics;
    }

    [HttpGet("regional")]
    public async Task<IActionResult> Regional([FromQuery] string listingType = "Satılık", [FromQuery] string? city = null)
    {
        var regions = await _analytics.GetRegionalStatsAsync(listingType, city);
        var valuations = await _analytics.GetValuationSummaryAsync();
        return Ok(new { listingType, city, regions, valuations });
    }
}
