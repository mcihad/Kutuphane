using Microsoft.AspNetCore.Identity;

namespace Kutuphane.Models;

/// <summary>
/// Uygulama kullanıcı modeli - Identity tabanlı
/// </summary>
public class ApplicationUser : IdentityUser
{
    /// <summary>
    /// Kullanıcı adı (isim)
    /// </summary>
    public string FirstName { get; set; } = string.Empty;

    /// <summary>
    /// Kullanıcı soyadı
    /// </summary>
    public string LastName { get; set; } = string.Empty;

    /// <summary>
    /// Unvan (örn: Kütüphaneci, Uzman, vs.)
    /// </summary>
    public string? Title { get; set; }

    /// <summary>
    /// Kullanıcı aktif mi?
    /// </summary>
    public bool IsActive { get; set; } = true;

    /// <summary>
    /// Oluşturulma tarihi
    /// </summary>
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    /// <summary>
    /// Son giriş tarihi
    /// </summary>
    public DateTime? LastLoginAt { get; set; }

    /// <summary>
    /// Tam ad
    /// </summary>
    public string FullName => $"{FirstName} {LastName}".Trim();

    /// <summary>
    /// Kullanıcının yetkili olduğu kütüphaneler
    /// </summary>
    public virtual ICollection<UserLibrary> UserLibraries { get; set; } = new List<UserLibrary>();
}
