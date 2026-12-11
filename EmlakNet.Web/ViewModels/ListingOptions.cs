namespace EmlakNet.Web.ViewModels;

public static class ListingOptions
{
    public static readonly string[] ListingTypes = { "Satılık", "Kiralık" };

    public static readonly string[] RoomCounts =
    {
        "1+0", "1+1", "2+1", "3+1", "4+1", "5+1", "6+1"
    };

    public static readonly string[] HeatingTypes =
    {
        "Kombi (Doğalgaz)",
        "Merkezi Sistem",
        "Kat Kaloriferi",
        "Klima",
        "Soba",
        "Yerden Isıtma"
    };

    /// <summary>Sıralama anahtarı → ekranda görünen ad.</summary>
    public static readonly (string Key, string Label)[] SortOptions =
    {
        ("newest",     "En yeni"),
        ("price_asc",  "Fiyat (artan)"),
        ("price_desc", "Fiyat (azalan)"),
        ("sqm_desc",   "Metrekare (büyükten küçüğe)"),
        ("deal",       "ML Fırsat Oranı")
    };
}