using EmlakNet.Web.Models;

namespace EmlakNet.Web.ViewModels;

public class HomeViewModel
{
    public int TotalListings { get; set; }
    public List<PropertyListing> Latest { get; set; } = new();
    public List<PropertyListing> TopDeals { get; set; } = new();
    public List<string> Cities { get; set; } = new();
}