namespace EmlakNet.Web.Services;

/// <summary>Fırsat oranı ve rozet etiketi (view'daki _DealBadge ile aynı %5 eşiği).</summary>
public static class ListingDealHelper
{
    public const decimal Threshold = 5m;

    public static decimal? GetRatio(decimal price, decimal fairPrice) =>
        fairPrice > 0 ? Math.Round((fairPrice - price) / fairPrice * 100m, 1) : null;

    public static string? GetLabel(decimal? ratio)
    {
        if (ratio is null) return null;
        if (ratio >= Threshold) return "Fırsat";
        if (ratio <= -Threshold) return "Piyasa üstü";
        return "Adil fiyat";
    }
}