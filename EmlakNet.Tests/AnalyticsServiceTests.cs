using EmlakNet.Web.Data;
using EmlakNet.Web.Models;
using EmlakNet.Web.Services;
using Microsoft.EntityFrameworkCore;

namespace EmlakNet.Tests;

/// <summary>AnalyticsService birim testleri (EF Core InMemory).</summary>
public class AnalyticsServiceTests
{
    private static ApplicationDbContext YeniVeritabani()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        return new ApplicationDbContext(options);
    }

    private static PropertyListing Ilan(string sehir, string ilce, decimal fiyat, int netM2,
        decimal adilDeger = 0m, string tip = "Satılık", bool aktif = true) => new()
        {
            Title = $"{ilce} ilanı",
            Description = "Test",
            ListingType = tip,
            City = sehir,
            District = ilce,
            Price = fiyat,
            NetSqm = netM2,
            GrossSqm = netM2 + 10,
            EstimatedFairPrice = adilDeger,
            IsActive = aktif
        };

    private static async Task<ApplicationDbContext> OrnekIlanlarlaVeritabani()
    {
        var db = YeniVeritabani();
        db.PropertyListings.AddRange(
            Ilan("Ankara", "Çankaya", 2_000_000m, 100, adilDeger: 2_200_000m),   // fırsat
            Ilan("Ankara", "Çankaya", 3_000_000m, 120, adilDeger: 2_800_000m),   // pahalı
            Ilan("Ankara", "Etimesgut", 1_500_000m, 100),                        // değerlemesiz
            Ilan("İzmir", "Bornova", 2_500_000m, 100, adilDeger: 3_000_000m),    // fırsat
            Ilan("Ankara", "Çankaya", 30_000m, 100, tip: "Kiralık"),             // kiralık
            Ilan("Ankara", "Çankaya", 9_000_000m, 100, aktif: false));           // pasif
        await db.SaveChangesAsync();
        return db;
    }

    [Fact]
    public async Task GetRegionalStats_IlceBazindaOrtalamalarDogruHesaplanir()
    {
        await using var db = await OrnekIlanlarlaVeritabani();
        var service = new AnalyticsService(db);

        var sonuc = await service.GetRegionalStatsAsync();
        var cankaya = sonuc.Single(r => r.District == "Çankaya");

        // (2.000.000 + 3.000.000) / 2 ; m²: (20.000 + 25.000) / 2
        Assert.Equal(2, cankaya.ListingCount);
        Assert.Equal(2_500_000m, cankaya.AveragePrice);
        Assert.Equal(22_500m, cankaya.AveragePricePerSqm);
    }

    [Fact]
    public async Task GetRegionalStats_FirsatOraniDogruHesaplanir()
    {
        await using var db = await OrnekIlanlarlaVeritabani();
        var service = new AnalyticsService(db);

        var sonuc = await service.GetRegionalStatsAsync();

        var cankaya = sonuc.Single(r => r.District == "Çankaya");
        Assert.Equal(1, cankaya.OpportunityCount);
        Assert.Equal(50.0, cankaya.OpportunityRatePercent);

        // Değerlemesi olmayan ilçede oran 0 olmalı (0'a bölme hatası yok)
        var etimesgut = sonuc.Single(r => r.District == "Etimesgut");
        Assert.Equal(0.0, etimesgut.OpportunityRatePercent);
    }

    [Fact]
    public async Task GetRegionalStats_KiralikVePasifIlanlarSatilikHesabinaKatilmaz()
    {
        await using var db = await OrnekIlanlarlaVeritabani();
        var service = new AnalyticsService(db);

        var satilik = await service.GetRegionalStatsAsync("Satılık");
        var kiralik = await service.GetRegionalStatsAsync("Kiralık");

        Assert.Equal(4, satilik.Sum(r => r.ListingCount));
        Assert.Single(kiralik);
        Assert.Equal(30_000m, kiralik[0].AveragePrice);
    }

    [Fact]
    public async Task GetRegionalStats_SehirFiltresiUygulanir()
    {
        await using var db = await OrnekIlanlarlaVeritabani();
        var service = new AnalyticsService(db);

        var sonuc = await service.GetRegionalStatsAsync(city: "İzmir");

        var bornova = Assert.Single(sonuc);
        Assert.Equal("Bornova", bornova.District);
    }

    [Fact]
    public async Task GetValuationSummary_ToplamOrtalamaVeSonKayitlarDogruDoner()
    {
        await using var db = YeniVeritabani();
        var simdi = DateTime.UtcNow;
        db.ValuationRecords.AddRange(
            new ValuationRecord { City = "Ankara", District = "Çankaya", PredictedSalePrice = 1_000_000m, CreatedAt = simdi.AddDays(-2) },
            new ValuationRecord { City = "Ankara", District = "Keçiören", PredictedSalePrice = 2_000_000m, CreatedAt = simdi.AddDays(-1) },
            new ValuationRecord { City = "İzmir", District = "Bornova", PredictedSalePrice = 3_000_000m, CreatedAt = simdi });
        await db.SaveChangesAsync();
        var service = new AnalyticsService(db);

        var ozet = await service.GetValuationSummaryAsync(recentCount: 2);

        Assert.Equal(3, ozet.TotalCount);
        Assert.Equal(2_000_000m, ozet.AveragePredictedSalePrice);
        Assert.Equal(2, ozet.Recent.Count);
        Assert.Equal("Bornova", ozet.Recent[0].District);   // en yeni önce
        Assert.Equal("Keçiören", ozet.Recent[1].District);
    }

    [Fact]
    public async Task GetRegionalStats_YuzdeBestenAzUcuzIlanFirsatSayilmaz()
    {
        await using var db = YeniVeritabani();
        db.PropertyListings.AddRange(
            Ilan("Ankara", "Keçiören", 970_000m, 100, adilDeger: 1_000_000m),   // %3 ucuz → fırsat değil
            Ilan("Ankara", "Keçiören", 950_000m, 100, adilDeger: 1_000_000m));  // tam %5 ucuz → fırsat
        await db.SaveChangesAsync();
        var service = new AnalyticsService(db);

        var kecioren = Assert.Single(await service.GetRegionalStatsAsync());

        Assert.Equal(1, kecioren.OpportunityCount);
        Assert.Equal(50.0, kecioren.OpportunityRatePercent);
    }
}
