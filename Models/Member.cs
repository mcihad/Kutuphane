using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Kutuphane.Models;

/// <summary>
/// Kütüphane Üyesi
/// </summary>
public class Member
{
    [Key]
    public int Id { get; set; }

    [Required]
    public Guid Uuid { get; set; } = Guid.NewGuid();

    [Required]
    [StringLength(50)]
    [Display(Name = "Ad")]
    public string FirstName { get; set; } = string.Empty;

    [Required]
    [StringLength(50)]
    [Display(Name = "Soyad")]
    public string LastName { get; set; } = string.Empty;

    [NotMapped]
    [Display(Name = "Ad Soyad")]
    public string FullName => $"{FirstName} {LastName}";

    [Required]
    [StringLength(11)]
    [Display(Name = "TC Kimlik No")]
    public string IdentityNumber { get; set; } = string.Empty;

    [StringLength(50)]
    [Display(Name = "Kart Numarası (NFC/Barkod)")]
    public string? CardNumber { get; set; }

    [Required]
    [ForeignKey(nameof(MemberType))]
    [Display(Name = "Üyelik Türü")]
    public int MemberTypeId { get; set; }
    public virtual MemberType? MemberType { get; set; }

    [Required]
    [ForeignKey(nameof(Library))]
    [Display(Name = "Kayıtlı Kütüphane")]
    public int LibraryId { get; set; }
    public virtual Library? Library { get; set; }

    [EmailAddress]
    [StringLength(100)]
    [Display(Name = "E-posta")]
    public string? Email { get; set; }

    [Phone]
    [StringLength(20)]
    [Display(Name = "Telefon")]
    public string? Phone { get; set; }

    [StringLength(250)]
    [Display(Name = "Adres")]
    public string? Address { get; set; }

    [Required]
    [Display(Name = "Kayıt Tarihi")]
    public DateTime RegistrationDate { get; set; } = DateTime.UtcNow;

    [Display(Name = "Üyelik Bitiş Tarihi")]
    public DateTime? ExpiryDate { get; set; }

    [Display(Name = "Aktif mi?")]
    public bool IsActive { get; set; } = true;

    [Display(Name = "Oluşturulma Tarihi")]
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    [StringLength(500)]
    [Display(Name = "Notlar")]
    public string? Notes { get; set; }

    // İleride Ödünç işlemleri buraya eklenecek
    // public virtual ICollection<Loan> Loans { get; set; }
}
