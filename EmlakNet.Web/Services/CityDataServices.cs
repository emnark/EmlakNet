using System.Globalization;
using System.Text.Json;

namespace EmlakNet.Web.Services;

public class CityInfo
{
    public int Plate { get; set; }
    public string Name { get; set; } = string.Empty;
    public double Lat { get; set; }
    public double Lng { get; set; }
    public List<string> Districts { get; set; } = new();
}

/// <summary>
/// 81 ilin merkez koordinatlarını ve ilçelerini wwwroot/data/cities.json dosyasından okur.
/// Singleton olarak kaydedilir: dosya uygulama boyunca yalnızca bir kez okunur.
/// </summary>
public class CityDataService
{
    private static readonly CultureInfo Tr = new("tr-TR");

    private readonly List<CityInfo> _cities;
    private readonly Dictionary<string, CityInfo> _byName;

    public CityDataService(IWebHostEnvironment env, ILogger<CityDataService> logger)
    {
        var path = Path.Combine(env.WebRootPath, "data", "cities.json");

        if (!File.Exists(path))
        {
            logger.LogError("cities.json bulunamadı: {Path}", path);
            _cities = new List<CityInfo>();
        }
        else
        {
            var json = File.ReadAllText(path);
            var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
            _cities = JsonSerializer.Deserialize<List<CityInfo>>(json, options) ?? new List<CityInfo>();
        }

        // "İstanbul" / "istanbul" gibi Türkçe büyük-küçük harf farklarına dayanıklı sözlük
        _byName = new Dictionary<string, CityInfo>(StringComparer.Create(Tr, ignoreCase: true));
        foreach (var city in _cities)
            _byName[city.Name] = city;
    }

    /// <summary>Plaka sırasına göre 81 il (koordinat + ilçe).</summary>
    public IReadOnlyList<CityInfo> GetAll() => _cities;

    /// <summary>Dropdown için alfabetik (Türkçe sıralama) il adları.</summary>
    public List<string> GetCityNames() =>
        _cities.Select(c => c.Name).OrderBy(n => n, StringComparer.Create(Tr, false)).ToList();

    public CityInfo? GetCity(string? name) =>
        !string.IsNullOrWhiteSpace(name) && _byName.TryGetValue(name, out var c) ? c : null;

    /// <summary>İlin ilçeleri (alfabetik). İl yoksa boş liste.</summary>
    public List<string> GetDistricts(string? cityName) =>
        GetCity(cityName)?.Districts.OrderBy(d => d, StringComparer.Create(Tr, false)).ToList()
        ?? new List<string>();

    public bool IsValidCityDistrict(string? city, string? district) =>
        GetCity(city)?.Districts.Contains(district ?? string.Empty, StringComparer.Create(Tr, true)) ?? false;
}