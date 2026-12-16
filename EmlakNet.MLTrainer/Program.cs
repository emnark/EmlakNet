using Microsoft.ML;
using Microsoft.ML.Data;
using Microsoft.ML.Trainers.FastTree;
using Microsoft.ML.Trainers.LightGbm;
using System.Globalization;

namespace EmlakNet.MLTrainer;
//EmlakNet ML.NET Model Eğitici
// 1. Veri Şeması (PropertyListing ve ValuationRecord ile birebir uyumlu)
public class HousingData
{
    public string City { get; set; } = string.Empty;
    public string District { get; set; } = string.Empty;
    public float GrossSqm { get; set; }
    public float NetSqm { get; set; }
    public string RoomCount { get; set; } = string.Empty;
    public float BuildingAge { get; set; }
    public float FloorNumber { get; set; }
    public float TotalFloors { get; set; }
    public string HeatingType { get; set; } = string.Empty;
    public float BathroomCount { get; set; }
    public float HasBalcony { get; set; }
    public float HasElevator { get; set; }
    public float HasParking { get; set; }
    public float InComplex { get; set; }

    [ColumnName("Label")]
    public float Price { get; set; }
}

public class HousingPrediction
{
    [ColumnName("Score")]
    public float PredictedPrice { get; set; }
}

class Program
{
    static void Main(string[] args)
    {
        Console.OutputEncoding = System.Text.Encoding.UTF8;
        Console.WriteLine("=== EmlakNet ML.NET Konut Değerleme Model Eğitimi Başlıyor ===\n");

        var mlContext = new MLContext(seed: 42);

        // 1. Ham Veri Üretimi ve Veri Ön İşleme (Temizleme & Aykırı Değer Filtresi)
        var rawData = GenerateRealisticTurkishHousingData(3500);
        var cleanedData = PreprocessAndCleanData(rawData);
        Console.WriteLine($"[1/4] Veri Ön İşleme Tamamlandı: {rawData.Count} ham kayıt -> {cleanedData.Count} temiz kayıt.\n");

        IDataView fullDataView = mlContext.Data.LoadFromEnumerable(cleanedData);
        var split = mlContext.Data.TrainTestSplit(fullDataView, testFraction: 0.2, seed: 42);

        // 2. Özellik Mühendisliği (Feature Engineering Pipeline)
        var dataProcessPipeline = mlContext.Transforms.Categorical.OneHotEncoding(new[]
            {
                new InputOutputColumnPair("CityEncoded", nameof(HousingData.City)),
                new InputOutputColumnPair("DistrictEncoded", nameof(HousingData.District)),
                new InputOutputColumnPair("RoomCountEncoded", nameof(HousingData.RoomCount)),
                new InputOutputColumnPair("HeatingTypeEncoded", nameof(HousingData.HeatingType))
            })
            .Append(mlContext.Transforms.NormalizeMinMax(new[]
            {
                new InputOutputColumnPair("GrossSqmNorm", nameof(HousingData.GrossSqm)),
                new InputOutputColumnPair("NetSqmNorm", nameof(HousingData.NetSqm)),
                new InputOutputColumnPair("BuildingAgeNorm", nameof(HousingData.BuildingAge)),
                new InputOutputColumnPair("FloorNumberNorm", nameof(HousingData.FloorNumber)),
                new InputOutputColumnPair("TotalFloorsNorm", nameof(HousingData.TotalFloors)),
                new InputOutputColumnPair("BathroomCountNorm", nameof(HousingData.BathroomCount))
            }))
            .Append(mlContext.Transforms.Concatenate("Features",
                "CityEncoded", "DistrictEncoded", "RoomCountEncoded", "HeatingTypeEncoded",
                "GrossSqmNorm", "NetSqmNorm", "BuildingAgeNorm", "FloorNumberNorm",
                "TotalFloorsNorm", "BathroomCountNorm",
                nameof(HousingData.HasBalcony), nameof(HousingData.HasElevator),
                nameof(HousingData.HasParking), nameof(HousingData.InComplex)))
            .AppendCacheCheckpoint(mlContext);

        // 3. Algoritma Karşılaştırması: FastTree vs LightGBM
        Console.WriteLine("[2/4] FastTree Regresyon Modeli Eğitiliyor...");
        var fastTreeTrainer = mlContext.Regression.Trainers.FastTree(new FastTreeRegressionTrainer.Options
        {
            NumberOfLeaves = 32,
            NumberOfTrees = 200,
            MinimumExampleCountPerLeaf = 10,
            LearningRate = 0.08
        });
        var fastTreeModel = dataProcessPipeline.Append(fastTreeTrainer).Fit(split.TrainSet);
        var fastTreeMetrics = mlContext.Regression.Evaluate(fastTreeModel.Transform(split.TestSet));

        Console.WriteLine("[3/4] LightGBM Regresyon Modeli Eğitiliyor...");
        var lightGbmTrainer = mlContext.Regression.Trainers.LightGbm(new LightGbmRegressionTrainer.Options
        {
            NumberOfLeaves = 31,
            NumberOfIterations = 250,
            MinimumExampleCountPerLeaf = 10,
            LearningRate = 0.08
        });
        var lightGbmModel = dataProcessPipeline.Append(lightGbmTrainer).Fit(split.TrainSet);
        var lightGbmMetrics = mlContext.Regression.Evaluate(lightGbmModel.Transform(split.TestSet));

        // Metrikleri Yazdır
        Console.WriteLine("\n--- MODEL PERFORMANS KARŞILAŞTIRMASI ---");
        PrintMetrics("FastTree", fastTreeMetrics);
        PrintMetrics("LightGBM", lightGbmMetrics);

        // R2 skoru daha yüksek olan şampiyon modeli seç
        bool isLightGbmBetter = lightGbmMetrics.RSquared >= fastTreeMetrics.RSquared;
        ITransformer bestModel = isLightGbmBetter ? lightGbmModel : fastTreeModel;
        string bestModelName = isLightGbmBetter ? "LightGBM" : "FastTree";

        // 4. En İyi Modeli EmlakNet.Web/MLModels/housing_price_model.zip Olarak Kaydet
        string solutionDir = Directory.GetParent(AppContext.BaseDirectory)!.Parent!.Parent!.Parent!.Parent!.FullName;
        string webModelDir = Path.Combine(solutionDir, "EmlakNet.Web", "MLModels");
        Directory.CreateDirectory(webModelDir);

        string modelPath = Path.Combine(webModelDir, "housing_price_model.zip");
        mlContext.Model.Save(bestModel, split.TrainSet.Schema, modelPath);

        Console.WriteLine($"\n[4/4] Şampiyon Model ({bestModelName}) başarıyla kaydedildi:");
        Console.WriteLine($"      Yol: {modelPath}");
    }

    static List<HousingData> PreprocessAndCleanData(List<HousingData> raw)
    {
        return raw
            .Where(x => !string.IsNullOrWhiteSpace(x.City) && !string.IsNullOrWhiteSpace(x.District))
            .Where(x => x.GrossSqm >= 35 && x.GrossSqm <= 500)
            .Where(x => x.NetSqm > 0 && x.NetSqm <= x.GrossSqm)
            .Where(x => x.BuildingAge >= 0 && x.BuildingAge <= 60)
            .Where(x => x.Price >= 800_000 && x.Price <= 85_000_000)
            .Select(x =>
            {
                x.City = x.City.Trim();
                x.District = x.District.Trim();
                x.RoomCount = string.IsNullOrWhiteSpace(x.RoomCount) ? "3+1" : x.RoomCount.Trim();
                x.HeatingType = string.IsNullOrWhiteSpace(x.HeatingType) ? "Kombi (Doğalgaz)" : x.HeatingType.Trim();
                if (x.FloorNumber > x.TotalFloors) x.TotalFloors = x.FloorNumber;
                return x;
            })
            .ToList();
    }

    static void PrintMetrics(string name, RegressionMetrics m)
    {
        Console.WriteLine($"{name,-10} | R²: {m.RSquared:F4} | MAE: {m.MeanAbsoluteError:N0} ₺ | RMSE: {m.RootMeanSquaredError:N0} ₺");
    }

    static List<HousingData> GenerateRealisticTurkishHousingData(int count)
    {
        var rnd = new Random(42);
        var locations = new[]
        {
            ("Ankara", "Çankaya", 48000f),
            ("Ankara", "Etimesgut", 34000f),
            ("Ankara", "Yenimahalle", 37000f),
            ("Ankara", "Keçiören", 27000f),
            ("Ankara", "Gölbaşı", 41000f),
            ("İstanbul", "Kadıköy", 95000f),
            ("İstanbul", "Beşiktaş", 110000f),
            ("İstanbul", "Üsküdar", 72000f),
            ("İstanbul", "Ataşehir", 68000f),
            ("İstanbul", "Beylikdüzü", 39000f),
            ("İzmir", "Karşıyaka", 62000f),
            ("İzmir", "Konak", 46000f),
            ("İzmir", "Bornova", 49000f),
            ("İzmir", "Buca", 36000f)
        };

        var rooms = new[] { ("1+1", 60, 0.95f), ("2+1", 95, 1.00f), ("3+1", 135, 1.06f), ("4+1", 175, 1.12f) };
        var heatings = new[] { ("Kombi (Doğalgaz)", 1.02f), ("Merkezi (Pay Ölçer)", 1.05f), ("Yerden Isıtma", 1.10f), ("Soba", 0.82f) };

        var list = new List<HousingData>(count);
        for (int i = 0; i < count; i++)
        {
            var loc = locations[rnd.Next(locations.Length)];
            var room = rooms[rnd.Next(rooms.Length)];
            var heat = heatings[rnd.Next(heatings.Length)];

            int gross = room.Item2 + rnd.Next(-12, 25);
            int net = (int)(gross * (0.82 + rnd.NextDouble() * 0.08));
            int age = rnd.Next(0, 36);
            int totalFloors = rnd.Next(3, 16);
            int floor = rnd.Next(0, totalFloors + 1);
            int bath = gross >= 145 ? 2 : 1;
            bool balcony = rnd.NextDouble() > 0.2;
            bool elevator = totalFloors >= 5 || rnd.NextDouble() > 0.4;
            bool parking = rnd.NextDouble() > 0.45;
            bool complex = rnd.NextDouble() > 0.6;

            float ageFactor = Math.Max(0.65f, 1.0f - (age * 0.0085f));
            float floorFactor = (floor == 0) ? 0.88f : (floor == totalFloors ? 0.94f : 1.03f);
            float amenityFactor = 1.0f
                + (balcony ? 0.03f : 0f)
                + (elevator ? 0.04f : 0f)
                + (parking ? 0.05f : 0f)
                + (complex ? 0.09f : 0f)
                + (bath > 1 ? 0.04f : 0f);

            double noise = 0.94 + rnd.NextDouble() * 0.12; // ±%6 piyasa varyasyonu
            float price = (float)(net * loc.Item3 * room.Item3 * heat.Item2 * ageFactor * floorFactor * amenityFactor * noise);

            list.Add(new HousingData
            {
                City = loc.Item1,
                District = loc.Item2,
                GrossSqm = gross,
                NetSqm = net,
                RoomCount = room.Item1,
                BuildingAge = age,
                FloorNumber = floor,
                TotalFloors = totalFloors,
                HeatingType = heat.Item1,
                BathroomCount = bath,
                HasBalcony = balcony ? 1f : 0f,
                HasElevator = elevator ? 1f : 0f,
                HasParking = parking ? 1f : 0f,
                InComplex = complex ? 1f : 0f,
                Price = MathF.Round(price / 1000f) * 1000f
            });
        }

        // Test amaçlı birkaç aykırı kayıt ekleyelim ki PreprocessAndCleanData temizlesin
        list.Add(new HousingData { City = "Ankara", District = "Çankaya", GrossSqm = 10, NetSqm = 5, Price = 100000 });
        return list;
    }
}
