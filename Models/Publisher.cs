using System.ComponentModel.DataAnnotations;

namespace Kutuphane.Models;

/// <summary>
/// Yayınevi modeli
/// </summary>
public class Publisher
{
    public int Id { get; set; }

    /// <summary>
    /// Yayınevi adı
    /// </summary>
    [Required(ErrorMessage = "Yayınevi adı zorunludur")]
    [StringLength(200)]
    [Display(Name = "Yayınevi Adı")]
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// Kısa ad / Kod
    /// </summary>
    [StringLength(50)]
    [Display(Name = "Kısa Ad")]
    public string? ShortName { get; set; }

    /// <summary>
    /// Açıklama
    /// </summary>
    [StringLength(1000)]
    [Display(Name = "Açıklama")]
    public string? Description { get; set; }

    /// <summary>
    /// Kuruluş yılı
    /// </summary>
    [Display(Name = "Kuruluş Yılı")]
    [Range(1400, 2100, ErrorMessage = "Geçerli bir yıl giriniz")]
    public int? FoundedYear { get; set; }

    /// <summary>
    /// Ülke
    /// </summary>
    [StringLength(100)]
    [Display(Name = "Ülke")]
    public string? Country { get; set; }

    /// <summary>
    /// Şehir
    /// </summary>
    [StringLength(100)]
    [Display(Name = "Şehir")]
    public string? City { get; set; }

    /// <summary>
    /// Adres
    /// </summary>
    [StringLength(500)]
    [Display(Name = "Adres")]
    public string? Address { get; set; }

    /// <summary>
    /// Telefon
    /// </summary>
    [StringLength(50)]
    [Display(Name = "Telefon")]
    public string? Phone { get; set; }

    /// <summary>
    /// E-posta
    /// </summary>
    [StringLength(100)]
    [EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi giriniz")]
    [Display(Name = "E-posta")]
    public string? Email { get; set; }

    /// <summary>
    /// Website
    /// </summary>
    [StringLength(500)]
    [Url(ErrorMessage = "Geçerli bir URL giriniz")]
    [Display(Name = "Website")]
    public string? Website { get; set; }

    /// <summary>
    /// Logo URL
    /// </summary>
    [StringLength(500)]
    [Display(Name = "Logo")]
    public string? LogoUrl { get; set; }

    /// <summary>
    /// Aktif mi?
    /// </summary>
    public bool IsActive { get; set; } = true;

    /// <summary>
    /// Oluşturulma tarihi
    /// </summary>
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    /// <summary>
    /// Yayınevinin kitap baskıları
    /// </summary>
    public virtual ICollection<BookEdition> BookEditions { get; set; } = new List<BookEdition>();
}
