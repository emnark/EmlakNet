using EmlakNet.Web.Models;
using EmlakNet.Web.Services;
using Microsoft.Extensions.ML;

namespace EmlakNet.Tests;

public class ValuationServiceTests
{
    [Fact]
    public void MlValuationService_Should_Predict_Reasonable_Price_Range()
    {
        string solutionDir = Directory.GetParent(AppContext.BaseDirectory)!.Parent!.Parent!.Parent!.Parent!.FullName;
        string modelPath = Path.Combine(solutionDir, "EmlakNet.Web", "MLModels", "housing_price_model.zip");

        Assert.True(File.Exists(modelPath), $"ML model dosyası bulunamadı: {modelPath}");

        var pool = new PredictionEnginePoolBuilder<HousingModelInput, HousingModelOutput>(
            new Microsoft.Extensions.DependencyInjection.ServiceCollection())
            .FromFile(modelName: "HousingPriceModel", filePath: modelPath);

        // Doğrudan MLContext ile doğrulama
        var mlContext = new Microsoft.ML.MLContext();
        var model = mlContext.Model.Load(modelPath, out _);
        var engine = mlContext.Model.CreatePredictionEngine<HousingModelInput, HousingModelOutput>(model);

        var sample = new HousingModelInput
        {
            City = "Ankara",
            District = "Etimesgut",
            GrossSqm = 110,
            NetSqm = 95,
            RoomCount = "2+1",
            BuildingAge = 8,
            FloorNumber = 3,
            TotalFloors = 5,
            HeatingType = "Kombi (Doğalgaz)",
            BathroomCount = 1,
            HasBalcony = 1,
            HasElevator = 1,
            HasParking = 1,
            InComplex = 0
        };

        var prediction = engine.Predict(sample);
        Assert.InRange(prediction.PredictedPrice, 1_500_000f, 15_000_000f);
    }
}