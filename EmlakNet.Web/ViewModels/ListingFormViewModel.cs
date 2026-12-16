using System.ComponentModel.DataAnnotations;

namespace EmlakNet.Web.ViewModels;

/// <summary>
/// İlan Ekle / Düzenle formunun modeli.
/// PropertyListing doğrudan bind edilmez: kullanıcı EstimatedFairPrice, UserId, IsActive
/// gibi alanları form üzerinden değiştirememeli (overposting koruması).
/// </summary>
public class ListingFormViewModel : IValidatableObject
{
    public int Id { get; set; }

    [Required(ErrorMessage = "İlan başlığı zorunludur.")]
    [MaxLength(140, ErrorMessage = "Başlık en fazla 140 karakter olabilir.")]
    [Display(Name = "Başlık")]
    public string Title { get; set; } = string.Empty;

    [Required(ErrorMessage = "Açıklama zorunludur.")]
    [MaxLength(2000, ErrorMessage = "Açıklama en fazla 2000 karakter olabilir.")]
    [Display(Name = "Açıklama")]
    public string Description { get; set; } = string.Empty;

    [Required(ErrorMessage = "İlan tipi seçiniz.")]
    [Display(Name = "İlan Tipi")]
    public string ListingType { get; set; } = "Satılık";

    [Required(ErrorMessage = "Şehir seçiniz.")]
    [Display(Name = "Şehir")]
    public string City { get; set; } = "Ankara";

    [Required(ErrorMessage = "İlçe seçiniz.")]
    [Display(Name = "İlçe")]
    public string District { get; set; } = string.Empty;

    [MaxLength(80)]
    [Display(Name = "Mahalle")]
    public string? Neighborhood { get; set; }

    [Range(1, 10_000_000_000, ErrorMessage = "Geçerli bir fiyat giriniz.")]
    [Display(Name = "Fiyat (TL)")]
    public decimal Price { get; set; }

    [Range(10, 2000, ErrorMessage = "Brüt m² 10 ile 2000 arasında olmalı.")]
    [Display(Name = "Brüt m²")]
    public int GrossSqm { get; set; }

    [Range(5, 2000, ErrorMessage = "Net m² 5 ile 2000 arasında olmalı.")]
    [Display(Name = "Net m²")]
    public int NetSqm { get; set; }

    [Required(ErrorMessage = "Oda sayısı seçiniz.")]
    [Display(Name = "Oda Sayısı")]
    public string RoomCount { get; set; } = "3+1";

    [Range(0, 150, ErrorMessage = "Bina yaşı 0 ile 150 arasında olmalı.")]
    [Display(Name = "Bina Yaşı")]
    public int BuildingAge { get; set; }

    [Range(0, 100, ErrorMessage = "Bulunduğu kat 0 ile 100 arasında olmalı.")]
    [Display(Name = "Bulunduğu Kat")]
    public int FloorNumber { get; set; }

    [Range(1, 100, ErrorMessage = "Toplam kat 1 ile 100 arasında olmalı.")]
    [Display(Name = "Toplam Kat")]
    public int TotalFloors { get; set; } = 5;

    [Required(ErrorMessage = "Isıtma tipi seçiniz.")]
    [Display(Name = "Isıtma Tipi")]
    public string HeatingType { get; set; } = "Kombi (Doğalgaz)";

    [Range(1, 10, ErrorMessage = "Banyo sayısı 1 ile 10 arasında olmalı.")]
    [Display(Name = "Banyo Sayısı")]
    public int BathroomCount { get; set; } = 1;

    [Display(Name = "Balkon")]
    public bool HasBalcony { get; set; }

    [Display(Name = "Asansör")]
    public bool HasElevator { get; set; }

    [Display(Name = "Otopark")]
    public bool HasParking { get; set; }

    [Display(Name = "Site İçerisinde")]
    public bool InComplex { get; set; }

    // Türkiye sınırları içinde kalan koordinatlar
    [Range(35.5, 42.5, ErrorMessage = "Enlem Türkiye sınırları içinde olmalı. Haritadan konum seçiniz.")]
    [Display(Name = "Enlem")]
    public double Latitude { get; set; } = 39.9334;

    [Range(25.5, 45.0, ErrorMessage = "Boylam Türkiye sınırları içinde olmalı. Haritadan konum seçiniz.")]
    [Display(Name = "Boylam")]
    public double Longitude { get; set; } = 32.8597;

    [MaxLength(500)]
    [Url(ErrorMessage = "Geçerli bir görsel adresi giriniz.")]
    [Display(Name = "Görsel URL")]
    public string? ImageUrl { get; set; }

    /// <summary>İş kuralları: NetSqm &lt;= GrossSqm ve FloorNumber &lt;= TotalFloors.</summary>
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (NetSqm > GrossSqm)
        {
            yield return new ValidationResult(
                "Net m², brüt m²'den büyük olamaz.",
                new[] { nameof(NetSqm) });
        }

        if (FloorNumber > TotalFloors)
        {
            yield return new ValidationResult(
                "Bulunduğu kat, toplam kat sayısından büyük olamaz.",
                new[] { nameof(FloorNumber) });
        }
    }
}