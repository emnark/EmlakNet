using EmlakNet.Web.Services;
using Microsoft.AspNetCore.Mvc;

namespace EmlakNet.Web.Controllers.Api;

/// <summary>
/// GET /api/cities        → 81 il (plaka sırasıyla): plate, name, lat, lng, districts
/// GET /api/cities/{name} → tek il (konum seçici haritası şehre odaklanmak için kullanır)
/// </summary>
[Route("api/cities")]
public class CitiesApiController : ControllerBase
{
    private readonly CityDataService _cities;

    public CitiesApiController(CityDataService cities)
    {
        _cities = cities;
    }

    [HttpGet]
    public IActionResult GetAll()
    {
        var result = _cities.GetAll().Select(c => new
        {
            c.Plate,
            c.Name,
            c.Lat,
            c.Lng,
            Districts = _cities.GetDistricts(c.Name)
        });

        return Ok(result);
    }

    [HttpGet("{name}")]
    public IActionResult GetByName(string name)
    {
        var city = _cities.GetCity(name);
        if (city == null) return NotFound(new { message = $"'{name}' adlı il bulunamadı." });

        return Ok(new
        {
            city.Plate,
            city.Name,
            city.Lat,
            city.Lng,
            Districts = _cities.GetDistricts(city.Name)
        });
    }
}