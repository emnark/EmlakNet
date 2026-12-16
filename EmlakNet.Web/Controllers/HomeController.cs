using System.Diagnostics;
using EmlakNet.Web.Data;
using EmlakNet.Web.Models;
using EmlakNet.Web.Services;
using EmlakNet.Web.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EmlakNet.Web.Controllers;

public class HomeController : Controller
{
    private readonly ILogger<HomeController> _logger;
    private readonly ApplicationDbContext _db;
    private readonly CityDataService _cities;

    public HomeController(ILogger<HomeController> logger, ApplicationDbContext db, CityDataService cities)
    {
        _logger = logger;
        _db = db;
        _cities = cities;
    }

    public async Task<IActionResult> Index()
    {
        var active = _db.PropertyListings.AsNoTracking().Where(l => l.IsActive);

        var model = new HomeViewModel
        {
            TotalListings = await active.CountAsync(),

            Latest = await active
                .OrderByDescending(l => l.CreatedAt).ThenByDescending(l => l.Id)
                .Take(6)
                .ToListAsync(),

            // Adil değerin en az %5 altındaki ilanlar, fırsat oranına göre
            TopDeals = await active
                .Where(l => l.EstimatedFairPrice > 0 && l.Price < l.EstimatedFairPrice * 0.95m)
                .ApplySort("deal")
                .Take(3)
                .ToListAsync(),

            Cities = _cities.GetCityNames()
        };

        return View(model);
    }

    public IActionResult Privacy()
    {
        return View();
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}