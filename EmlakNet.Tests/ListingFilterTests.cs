using EmlakNet.Web.Data;
using EmlakNet.Web.Models;
using EmlakNet.Web.Services;
using EmlakNet.Web.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace EmlakNet.Tests;

/// <summary>İlan filtreleme (ListingQueryExtensions.ApplyFilter) testleri (EF Core InMemory).</summary>
public class ListingFilterTests
{
    private static PropertyListing Ilan(string sehir, string ilce, string oda, decimal fiyat) => new()
    {
        Title = $"{ilce} {oda}",
        Description = "Test",
        City = sehir,
        District = ilce,
        RoomCount = oda,
        Price = fiyat,
        NetSqm = 100,
        GrossSqm = 110
    };

    private static async Task<ApplicationDbContext> OrnekIlanlarlaVeritabani()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        var db = new ApplicationDbContext(options);
        db.PropertyListings.AddRange(
            Ilan("Ankara", "Çankaya", "3+1", 2_000_000m),
            Ilan("Ankara", "Keçiören", "2+1", 1_200_000m),
            Ilan("Ankara", "Çankaya", "3+1", 3_500_000m),
            Ilan("İstanbul", "Kadıköy", "3+1", 2_500_000m),
            Ilan("İzmir", "Bornova", "2+1", 1_500_000m),
            Ilan("İstanbul", "Üsküdar", "4+1", 3_000_000m));
        await db.SaveChangesAsync();
        return db;
    }

    [Fact]
    public async Task ApplyFilter_SehirFiltresi_SadeceOSehriGetirir()
    {
        await using var db = await OrnekIlanlarlaVeritabani();

        var sonuc = await db.PropertyListings
            .ApplyFilter(new ListingFilterViewModel { City = "Ankara" })
            .ToListAsync();

        Assert.Equal(3, sonuc.Count);
        Assert.All(sonuc, l => Assert.Equal("Ankara", l.City));
    }

    [Fact]
    public async Task ApplyFilter_OdaSayisiFiltresi_SadeceOOdaSayisiniGetirir()
    {
        await using var db = await OrnekIlanlarlaVeritabani();

        var sonuc = await db.PropertyListings
            .ApplyFilter(new ListingFilterViewModel { RoomCount = "3+1" })
            .ToListAsync();

        Assert.Equal(3, sonuc.Count);
        Assert.All(sonuc, l => Assert.Equal("3+1", l.RoomCount));
    }

    [Fact]
    public async Task ApplyFilter_FiyatAraligi_SinirlarDahilDogruCalisir()
    {
        await using var db = await OrnekIlanlarlaVeritabani();

        var sonuc = await db.PropertyListings
            .ApplyFilter(new ListingFilterViewModel { MinPrice = 1_500_000m, MaxPrice = 3_000_000m })
            .ToListAsync();

        // 1.500.000 ve 3.000.000 tam sınırda olduğu için dahil; 1.200.000 ve 3.500.000 dışarıda
        Assert.Equal(4, sonuc.Count);
        Assert.All(sonuc, l => Assert.InRange(l.Price, 1_500_000m, 3_000_000m));
    }

    [Fact]
    public async Task ApplyFilter_BirdenFazlaFiltre_BirlikteUygulanir()
    {
        await using var db = await OrnekIlanlarlaVeritabani();

        var sonuc = await db.PropertyListings
            .ApplyFilter(new ListingFilterViewModel { City = "İstanbul", RoomCount = "3+1", MaxPrice = 2_800_000m })
            .ToListAsync();

        var ilan = Assert.Single(sonuc);
        Assert.Equal("Kadıköy", ilan.District);
    }
}
