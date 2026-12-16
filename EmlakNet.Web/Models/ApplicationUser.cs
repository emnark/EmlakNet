using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace EmlakNet.Web.Models;

public class ApplicationUser : IdentityUser
{
    [Required]
    [MaxLength(100)]
    public string FullName { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<PropertyListing> Listings { get; set; } = new List<PropertyListing>();
    public ICollection<ValuationRecord> ValuationRecords { get; set; } = new List<ValuationRecord>();
}