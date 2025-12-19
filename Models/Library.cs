using System.ComponentModel.DataAnnotations;

namespace Kutuphane.Models;

/// <summary>
/// Kütüphane modeli
/// </summary>
public class Library
{
    /// <summary>
    /// Benzersiz kimlik
    /// </summary>
    public int Id { get; set; }

    /// <summary>
    /// Kütüphane adı
    /// </summary>
    [Required(ErrorMessage = "Kütüphane adı zorunludur")]
    [StringLength(200, ErrorMessage = "Kütüphane adı en fazla 200 karakter olabilir")]
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// Kütüphane kodu (örn: CU-MERKEZ)
    /// </summary>
    [Required(ErrorMessage = "Kütüphane kodu zorunludur")]
    [StringLength(50, ErrorMessage = "Kütüphane kodu en fazla 50 karakter olabilir")]
    public string Code { get; set; } = string.Empty;

    /// <summary>
    /// Kısa açıklama
    /// </summary>
    [StringLength(500)]
    public string? Description { get; set; }

    /// <summary>
    /// Adres
    /// </summary>
    [StringLength(500)]
    public string? Address { get; set; }

    /// <summary>
    /// Telefon numarası
    /// </summary>
    [StringLength(20)]
    public string? Phone { get; set; }

    /// <summary>
    /// E-posta adresi
    /// </summary>
    [StringLength(100)]
    [EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi giriniz")]
    public string? Email { get; set; }

    /// <summary>
    /// Aktif mi?
    /// </summary>
    public bool IsActive { get; set; } = true;

    /// <summary>
    /// Oluşturulma tarihi
    /// </summary>
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    /// <summary>
    /// Güncellenme tarihi
    /// </summary>
    public DateTime? UpdatedAt { get; set; }

    /// <summary>
    /// Kütüphanede yetkili kullanıcılar
    /// </summary>
    public virtual ICollection<UserLibrary> UserLibraries { get; set; } = new List<UserLibrary>();
}
