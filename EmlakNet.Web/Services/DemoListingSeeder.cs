using EmlakNet.Web.Data;
using EmlakNet.Web.Models;
using EmlakNet.Web.ViewModels;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace EmlakNet.Web.Services;

public static class DemoListingSeeder
{
    private static readonly (string City, string District)[] Places =
    {
        ("İstanbul", "Kadıköy"), ("İstanbul", "Beşiktaş"), ("İstanbul", "Üsküdar"), ("İstanbul", "Başakşehir"),
        ("İstanbul", "Ataşehir"), ("İstanbul", "Beylikdüzü"),
        ("Ankara", "Çankaya"), ("Ankara", "Keçiören"), ("Ankara", "Yenimahalle"), ("Ankara", "Etimesgut"),
        ("Ankara", "Mamak"), ("Ankara", "Gölbaşı"),
        ("İzmir", "Karşıyaka"), ("İzmir", "Bornova"), ("İzmir", "Konak"), ("İzmir", "Buca"),
        ("Antalya", "Muratpaşa"), ("Antalya", "Konyaaltı"), ("Antalya", "Alanya"),
        ("Bursa", "Nilüfer"), ("Bursa", "Osmangazi"),
        ("Eskişehir", "Tepebaşı"), ("Konya", "Selçuklu"), ("Trabzon", "Ortahisar"),
        ("Samsun", "Atakum"), ("Gaziantep", "Şehitkamil"), ("Kayseri", "Melikgazi"), ("Mersin", "Mezitli")
    };

    // Oda sayısı, net m² aralığı, banyo sayısı
    private static readonly (string Room, int MinNet, int MaxNet, int Baths)[] Rooms =
    {
        ("1+1", 45, 65, 1), ("2+1", 70, 100, 1), ("2+1", 75, 105, 1),
        ("3+1", 105, 145, 2), ("3+1", 110, 150, 2), ("4+1", 150, 200, 2), ("5+1", 190, 260, 3)
    };

    // Fiyat / adil değer çarpanları: ilk ikisi fırsat, son ikisi piyasa üstü
    private static readonly double[] Factors = { 0.78, 0.88, 0.97, 1.00, 1.08, 1.12, 1.25 };

    private static readonly string[] Neighborhoods =
    {
        "Cumhuriyet Mah.", "Atatürk Mah.", "Yeni Mah.", "Fatih Mah.", "Mimar Sinan Mah.", "Gazi Mah.", "Barbaros Mah."
    };

    public static async Task SeedAsync(IServiceProvider services)
    {
        using var scope = services.CreateScope();
        var sp = scope.ServiceProvider;
        var logger = sp.GetRequiredService<ILoggerFactory>().CreateLogger("DemoListingSeeder");

        try
        {
            var db = sp.GetRequiredService<ApplicationDbContext>();
            if (await db.PropertyListings.CountAsync() >= 10) return;

            var cities = sp.GetRequiredService<CityDataService>();
            var valuation = sp.GetRequiredService<IValuationService>();
            var userManager = sp.GetRequiredService<UserManager<ApplicationUser>>();

            var owner = await userManager.FindByEmailAsync("danisman@emlaknet.com")
                        ?? await userManager.FindByEmailAsync("admin@emlaknet.com");

            var rnd = new Random(42); // sabit tohum: her seferinde aynı veri
            var listings = new List<PropertyListing>();
            var index = 0;

            foreach (var (city, district) in Places)
            {
                if (!cities.IsValidCityDistrict(city, district)) continue;
                var center = cities.GetCity(city)!;

                for (var k = 0; k < 2; k++, index++)
                {
                    var (room, minNet, maxNet, baths) = Rooms[rnd.Next(Rooms.Length)];
                    var net = rnd.Next(minNet, maxNet + 1);
                    var gross = (int)Math.Round(net * (1.12 + rnd.NextDouble() * 0.12));
                    var totalFloors = rnd.Next(3, 19);
                    var floor = rnd.Next(0, totalFloors + 1);
                    var age = rnd.Next(0, 36);
                    var heating = ListingOptions.HeatingTypes[rnd.Next(ListingOptions.HeatingTypes.Length)];
                    var isRent = index % 5 == 4; // her 5 ilandan biri kiralık
                    var type = isRent ? "Kiralık" : "Satılık";

                    var listing = new PropertyListing
                    {
                        ListingType = type,
                        City = city,
                        District = district,
                        Neighborhood = Neighborhoods[rnd.Next(Neighborhoods.Length)],
                        GrossSqm = gross,
                        NetSqm = net,
                        RoomCount = room,
                        BuildingAge = age,
                        FloorNumber = floor,
                        TotalFloors = totalFloors,
                        HeatingType = heating,
                        BathroomCount = baths,
                        HasBalcony = rnd.NextDouble() < 0.75,
                        HasElevator = totalFloors > 4 && rnd.NextDouble() < 0.85,
                        HasParking = rnd.NextDouble() < 0.5,
                        InComplex = rnd.NextDouble() < 0.35,
                        Latitude = Math.Round(center.Lat + (rnd.NextDouble() - 0.5) * 0.08, 6),
                        Longitude = Math.Round(center.Lng + (rnd.NextDouble() - 0.5) * 0.08, 6),
                        CreatedAt = DateTime.UtcNow.AddDays(-rnd.Next(0, 30)).AddMinutes(-rnd.Next(0, 1440)),
                        IsActive = true,
                        UserId = owner?.Id
                    };

                    listing.Title = $"{district}'de {room} {(isRent ? "kiralık" : "satılık")} daire";
                    listing.Description =
                        $"{city} {district} bölgesinde, {room} planlı, {net} m² net kullanım alanına sahip daire. " +
                        $"Bina {age} yaşında, {floor}. katta ({totalFloors} katlı). Isıtma: {heating}. " +
                        "Ulaşım ve sosyal olanaklara yakın konumda. Demo ilandır.";

                    // Adil değer (satılık: satış tahmini, kiralık: aylık kira)
                    valuation.ApplyEstimates(listing);

                    var step = isRent ? 100m : 1000m;
                    var factor = (decimal)Factors[rnd.Next(Factors.Length)];
                    listing.Price = Math.Max(step, Math.Round(listing.EstimatedFairPrice * factor / step) * step);

                    listings.Add(listing);
                }
            }

            db.PropertyListings.AddRange(listings);
            await db.SaveChangesAsync();
            logger.LogInformation("{Count} demo ilan eklendi.", listings.Count);
        }
        catch (Exception ex)
        {
            // Demo veri eklenemese bile uygulama açılmaya devam etsin
            logger.LogWarning(ex, "Demo ilanlar eklenemedi.");
        }
    }
}