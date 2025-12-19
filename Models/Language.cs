using System.ComponentModel.DataAnnotations;

namespace Kutuphane.Models;

/// <summary>
/// Dil modeli
/// </summary>
public class Language
{
    public int Id { get; set; }

    /// <summary>
    /// Dil adı (örn: Türkçe, İngilizce)
    /// </summary>
    [Required(ErrorMessage = "Dil adı zorunludur")]
    [StringLength(100)]
    [Display(Name = "Dil Adı")]
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// ISO 639-1 kodu (örn: tr, en, de)
    /// </summary>
    [Required(ErrorMessage = "Dil kodu zorunludur")]
    [StringLength(10)]
    [Display(Name = "Dil Kodu")]
    public string Code { get; set; } = string.Empty;

    /// <summary>
    /// Yerel dil adı (örn: Türkçe, English)
    /// </summary>
    [StringLength(100)]
    [Display(Name = "Yerel Ad")]
    public string? NativeName { get; set; }

    /// <summary>
    /// Aktif mi?
    /// </summary>
    public bool IsActive { get; set; } = true;

    /// <summary>
    /// Oluşturulma tarihi
    /// </summary>
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    /// <summary>
    /// Bu dilde yazılmış kitaplar
    /// </summary>
    public virtual ICollection<Book> OriginalBooks { get; set; } = new List<Book>();

    /// <summary>
    /// Bu dile çevrilmiş kitap nüshaları
    /// </summary>
    public virtual ICollection<BookEdition> TranslatedEditions { get; set; } = new List<BookEdition>();
}
