using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Kutuphane.Models;

/// <summary>
/// İşlem türleri
/// </summary>
public enum ActivityType
{
    [Display(Name = "Oluşturma")]
    Create,
    
    [Display(Name = "Güncelleme")]
    Update,
    
    [Display(Name = "Silme")]
    Delete,
    
    [Display(Name = "Görüntüleme")]
    View,
    
    [Display(Name = "Diğer")]
    Other
}

/// <summary>
/// İşlem geçmişi kaydı
/// </summary>
public class ActivityLog
{
    public int Id { get; set; }

    /// <summary>
    /// İşlemi yapan kullanıcı
    /// </summary>
    public string? UserId { get; set; }

    /// <summary>
    /// Kullanıcı (navigation property - opsiyonel)
    /// </summary>
    [NotMapped]
    public virtual ApplicationUser? User { get; set; }

    /// <summary>
    /// Varlık türü (Book, User, Member vb.)
    /// </summary>
    [Required]
    [StringLength(100)]
    public string EntityType { get; set; } = string.Empty;

    /// <summary>
    /// Varlık ID numarası
    /// </summary>
    public int? EntityId { get; set; }

    /// <summary>
    /// Varlık görüntüleme adı
    /// </summary>
    [StringLength(500)]
    public string? EntityName { get; set; }

    /// <summary>
    /// İşlem türü
    /// </summary>
    public ActivityType Action { get; set; }

    /// <summary>
    /// İşlem açıklaması
    /// </summary>
    [StringLength(1000)]
    public string? Description { get; set; }

    /// <summary>
    /// Eski değerler (JSON)
    /// </summary>
    public string? OldValues { get; set; }

    /// <summary>
    /// Yeni değerler (JSON)
    /// </summary>
    public string? NewValues { get; set; }

    /// <summary>
    /// İşlem tarihi
    /// </summary>
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    /// <summary>
    /// IP adresi
    /// </summary>
    [StringLength(50)]
    public string? IpAddress { get; set; }

    /// <summary>
    /// Kullanıcı tarayıcı bilgisi
    /// </summary>
    [StringLength(500)]
    public string? UserAgent { get; set; }

    /// <summary>
    /// Türkçe işlem adı
    /// </summary>
    [NotMapped]
    public string ActionDisplay => Action switch
    {
        ActivityType.Create => "Oluşturdu",
        ActivityType.Update => "Güncelledi",
        ActivityType.Delete => "Sildi",
        ActivityType.View => "Görüntüledi",
        _ => "İşlem yaptı"
    };

    /// <summary>
    /// Türkçe varlık adı
    /// </summary>
    [NotMapped]
    public string EntityTypeDisplay => EntityType switch
    {
        "Book" => "Kitap",
        "BookEdition" => "Baskı",
        "BookCopy" => "Kopya",
        "User" => "Kullanıcı",
        "Member" => "Üye",
        "Author" => "Yazar",
        "Publisher" => "Yayınevi",
        "Category" => "Kategori",
        "Language" => "Dil",
        "Library" => "Kütüphane",
        "Loan" => "Ödünç",
        _ => EntityType
    };
}
