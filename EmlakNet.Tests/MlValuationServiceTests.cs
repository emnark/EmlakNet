using EmlakNet.Web.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.ML;

namespace EmlakNet.Tests;

/// <summary>Yapay zeka değerleme servisi (MlValuationService) kural testleri.</summary>
public class MlValuationServiceTests
{
    private static MlValuationService YeniServis()
    {
        // Model dosyası, EmlakNet.Web projesinden test çıktısına kopyalanıyor
        var modelPath = Path.Combine(AppContext.BaseDirectory, "MLModels", "housing_price_model.zip");

        var services = new ServiceCollection();
        services.AddLogging();
        services.AddPredictionEnginePool<HousingModelInput, HousingModelOutput>()
            .FromFile(modelName: "HousingPriceModel", filePath: modelPath);

        var pool = services.BuildServiceProvider()
            .GetRequiredService<PredictionEnginePool<HousingModelInput, HousingModelOutput>>();
        return new MlValuationService(pool);
    }

    // Aynı ev, sadece metrekaresi farklı
    private static ValuationResultDto Tahmin(MlValuationService servis, int netM2) =>
        servis.Predict("Ankara", "Çankaya", grossSqm: netM2 + 15, netSqm: netM2, roomCount: "3+1",
            buildingAge: 10, floorNumber: 3, totalFloors: 8, heatingType: "Kombi (Doğalgaz)",
            bathroomCount: 1, hasBalcony: true, hasElevator: true, hasParking: false, inComplex: false);

    [Fact]
    public void Predict_AltTahminTahminUstTahmin_SiralamasiDogru()
    {
        var sonuc = Tahmin(YeniServis(), 110);

        Assert.True(sonuc.MinEstimate < sonuc.PredictedFairPrice,
            $"Alt tahmin ({sonuc.MinEstimate}) tahminden ({sonuc.PredictedFairPrice}) küçük olmalı");
        Assert.True(sonuc.PredictedFairPrice < sonuc.MaxEstimate,
            $"Tahmin ({sonuc.PredictedFairPrice}) üst tahminden ({sonuc.MaxEstimate}) küçük olmalı");
    }

    [Fact]
    public void Predict_MetrekareArttikcaFiyatArtar()
    {
        var servis = YeniServis();

        var kucuk = Tahmin(servis, 70).PredictedFairPrice;
        var orta = Tahmin(servis, 110).PredictedFairPrice;
        var buyuk = Tahmin(servis, 160).PredictedFairPrice;

        Assert.True(kucuk < orta, $"70 m²: {kucuk} TL, 110 m²: {orta} TL");
        Assert.True(orta < buyuk, $"110 m²: {orta} TL, 160 m²: {buyuk} TL");
    }
}
