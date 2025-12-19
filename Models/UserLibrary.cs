using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Kutuphane.Models;

/// <summary>
/// Kullanıcı-Kütüphane ilişki tablosu
/// Bir kullanıcı birden fazla kütüphanede yetkili olabilir
/// </summary>
public class UserLibrary
{
    /// <summary>
    /// Benzersiz kimlik
    /// </summary>
    public int Id { get; set; }

    /// <summary>
    /// Kullanıcı kimliği
    /// </summary>
    [Required]
    public string UserId { get; set; } = string.Empty;

    /// <summary>
    /// Kütüphane kimliği
    /// </summary>
    [Required]
    public int LibraryId { get; set; }

    /// <summary>
    /// Ana kütüphane mi? (Bir kullanıcının bir ana kütüphanesi olabilir)
    /// </summary>
    public bool IsPrimary { get; set; } = false;

    /// <summary>
    /// Atanma tarihi
    /// </summary>
    public DateTime AssignedAt { get; set; } = DateTime.UtcNow;

    /// <summary>
    /// Atayan kullanıcı kimliği
    /// </summary>
    public string? AssignedByUserId { get; set; }

    /// <summary>
    /// Kullanıcı navigation property
    /// </summary>
    [ForeignKey(nameof(UserId))]
    public virtual ApplicationUser? User { get; set; }

    /// <summary>
    /// Kütüphane navigation property
    /// </summary>
    [ForeignKey(nameof(LibraryId))]
    public virtual Library? Library { get; set; }

    /// <summary>
    /// Atayan kullanıcı navigation property
    /// </summary>
    [ForeignKey(nameof(AssignedByUserId))]
    public virtual ApplicationUser? AssignedByUser { get; set; }
}
