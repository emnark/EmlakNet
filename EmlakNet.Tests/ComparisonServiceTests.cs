using EmlakNet.Web.Models;
using EmlakNet.Web.Services;

namespace EmlakNet.Tests;

/// <summary>ComparisonService birim testleri (Aşama 4 - Ömer COŞAR).</summary>
public class ComparisonServiceTests
{
    private readonly ComparisonService _service = new();

    private static PropertyListing Ilan(
        int id, decimal fiyat, decimal adilDeger, int netM2, int yas,
        int donatiSayisi = 0, string tip = "Satılık") => new()
        {
            Id = id,
            Title = $"İlan {id}",
            ListingType = tip,
            Price = fiyat,
            EstimatedFairPrice = adilDeger,
            NetSqm = netM2,
            GrossSqm = netM2 + 10,
            BuildingAge = yas,
            HasBalcony = donatiSayisi >= 1,
            HasElevator = donatiSayisi >= 2,
            HasParking = donatiSayisi >= 3,
            InComplex = donatiSayisi >= 4
        };

    // Sunumdaki örnek: A değerinin %6 altında, B en yeni ve tam donanımlı, C eski.
    private static List<PropertyListing> OrnekUcEv() =>
    [
        Ilan(1, 4_500_000m, 4_800_000m, 120, yas: 10, donatiSayisi: 3), // A
        Ilan(2, 3_800_000m, 3_700_000m, 90, yas: 2, donatiSayisi: 4),   // B
        Ilan(3, 5_200_000m, 5_000_000m, 140, yas: 25, donatiSayisi: 2)  // C
    ];

    [Fact]
    public void Compare_OrnekSenaryo_FPSkorlariDogruHesaplanir()
    {
        var sonuc = _service.Compare(OrnekUcEv());

        Assert.Equal(73.4, sonuc.Items.Single(x => x.Listing.Id == 1).PriceToPerformanceScore);
        Assert.Equal(73.7, sonuc.Items.Single(x => x.Listing.Id == 2).PriceToPerformanceScore);
        Assert.Equal(46.0, sonuc.Items.Single(x => x.Listing.Id == 3).PriceToPerformanceScore);
    }

    [Fact]
    public void Compare_EnYuksekFPSkorluIlan_EnIyiOlarakIsaretlenir()
    {
        var sonuc = _service.Compare(OrnekUcEv());

        Assert.Equal(2, sonuc.Best.Listing.Id);
        Assert.True(sonuc.Best.IsBestPriceToPerformance);
        Assert.Single(sonuc.Items, x => x.IsBestPriceToPerformance);
    }

    [Fact]
    public void Compare_EnDusukM2BirimFiyatliIlan_DogruTespitEdilir()
    {
        var sonuc = _service.Compare(OrnekUcEv());

        // C: 5.200.000 / 140 = 37.142,86 TL/m² (A: 37.500, B: 42.222,22)
        Assert.NotNull(sonuc.LowestPricePerSqm);
        Assert.Equal(3, sonuc.LowestPricePerSqm!.Listing.Id);
        Assert.Equal(37_142.86m, sonuc.LowestPricePerSqm.PricePerSqm);
        Assert.Single(sonuc.Items, x => x.HasLowestPricePerSqm);
    }

    [Fact]
    public void Compare_AdilDegerSapmasi_DogruIsaretleHesaplanir()
    {
        var sonuc = _service.Compare(OrnekUcEv());

        Assert.Equal(-6.25, sonuc.Items.Single(x => x.Listing.Id == 1).FairValueDeviationPercent); // ucuz
        Assert.Equal(4.0, sonuc.Items.Single(x => x.Listing.Id == 3).FairValueDeviationPercent);   // pahalı
    }

    [Fact]
    public void Compare_SatilikVeKiralikKarisik_HataVerir()
    {
        var ilanlar = new List<PropertyListing>
        {
            Ilan(1, 4_500_000m, 4_800_000m, 120, 10),
            Ilan(2, 25_000m, 24_000m, 100, 5, tip: "Kiralık")
        };

        var hata = Assert.Throws<ComparisonValidationException>(() => _service.Compare(ilanlar));
        Assert.Contains("Satılık ve kiralık", hata.Message);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(5)]
    public void Compare_IlanSayisi2ile4Disinda_HataVerir(int adet)
    {
        var ilanlar = Enumerable.Range(1, adet)
            .Select(i => Ilan(i, 1_000_000m, 1_000_000m, 100, 5))
            .ToList();

        Assert.Throws<ComparisonValidationException>(() => _service.Compare(ilanlar));
    }

    [Fact]
    public void Compare_AyniIlanIkiKez_HataVerir()
    {
        var ilan = Ilan(1, 1_000_000m, 1_000_000m, 100, 5);

        Assert.Throws<ComparisonValidationException>(() => _service.Compare([ilan, ilan]));
    }

    [Fact]
    public void Compare_AdilDegerYoksa_FirsatPuaniNotr50Olur()
    {
        var ilanlar = new List<PropertyListing>
        {
            Ilan(1, 1_000_000m, 0m, 100, 5),
            Ilan(2, 1_200_000m, 0m, 100, 5)
        };

        var sonuc = _service.Compare(ilanlar);

        Assert.All(sonuc.Items, x =>
        {
            Assert.Equal(50.0, x.OpportunityScore);
            Assert.Null(x.FairValueDeviationPercent);
        });
    }

    [Fact]
    public void Compare_FirsatPuani_0ile100ArasindaSinirlanir()
    {
        var ilanlar = new List<PropertyListing>
        {
            Ilan(1, 500_000m, 1_000_000m, 100, 5),   // %50 ucuz → 100'de sınırlanır
            Ilan(2, 1_500_000m, 1_000_000m, 100, 5)  // %50 pahalı → 0'da sınırlanır
        };

        var sonuc = _service.Compare(ilanlar);

        Assert.Equal(100.0, sonuc.Items.Single(x => x.Listing.Id == 1).OpportunityScore);
        Assert.Equal(0.0, sonuc.Items.Single(x => x.Listing.Id == 2).OpportunityScore);
    }

    [Fact]
    public void Compare_CokEskiBina_YasPuaniSifirinAltinaDusmez()
    {
        var ilanlar = new List<PropertyListing>
        {
            Ilan(1, 1_000_000m, 1_000_000m, 100, yas: 40),
            Ilan(2, 1_000_000m, 1_000_000m, 100, yas: 0)
        };

        var sonuc = _service.Compare(ilanlar);

        Assert.Equal(0.0, sonuc.Items.Single(x => x.Listing.Id == 1).AgeScore);
        Assert.Equal(100.0, sonuc.Items.Single(x => x.Listing.Id == 2).AgeScore);
    }

    [Fact]
    public void Compare_EsitFPSkorunda_M2FiyatiDusukOlanKazanir()
    {
        // X: 9.400 TL/m², 1 yaş → 20 + 15 + 29,1 = 64,1
        // Y: 10.000 TL/m², 0 yaş → 20 + 14,1 + 30 = 64,1
        var ilanlar = new List<PropertyListing>
        {
            Ilan(1, 1_000_000m, 1_000_000m, 100, yas: 0), // Y
            Ilan(2, 940_000m, 940_000m, 100, yas: 1)      // X
        };

        var sonuc = _service.Compare(ilanlar);

        Assert.Equal(64.1, sonuc.Items[0].PriceToPerformanceScore);
        Assert.Equal(64.1, sonuc.Items[1].PriceToPerformanceScore);
        Assert.Equal(2, sonuc.Best.Listing.Id);
    }

    [Fact]
    public void Compare_DonatiPuani_DonatiSayisinaGoreHesaplanir()
    {
        var ilanlar = new List<PropertyListing>
        {
            Ilan(1, 1_000_000m, 1_000_000m, 100, yas: 5, donatiSayisi: 0),
            Ilan(2, 1_000_000m, 1_000_000m, 100, yas: 5, donatiSayisi: 4)
        };

        var sonuc = _service.Compare(ilanlar);

        Assert.Equal(0.0, sonuc.Items.Single(x => x.Listing.Id == 1).AmenityScore);
        Assert.Equal(100.0, sonuc.Items.Single(x => x.Listing.Id == 2).AmenityScore);
        Assert.Equal(4, sonuc.Items.Single(x => x.Listing.Id == 2).AmenityCount);
    }

    [Fact]
    public void Compare_TamOrtadakiSkor_YukariYuvarlanir()
    {
        // İlan 1: fırsat 100 (%20 ucuz), en ucuz m² (100), 40 yaş (0), 3 donatı (75)
        // F/P = 40 + 15 + 0 + 11,25 = 66,25 → 66,3 (bankacı yuvarlaması 66,2 verirdi)
        var ilanlar = new List<PropertyListing>
        {
            Ilan(1, 800_000m, 1_000_000m, 100, yas: 40, donatiSayisi: 3),
            Ilan(2, 1_000_000m, 1_000_000m, 100, yas: 0)
        };

        var sonuc = _service.Compare(ilanlar);

        Assert.Equal(66.3, sonuc.Items.Single(x => x.Listing.Id == 1).PriceToPerformanceScore);
    }
}
