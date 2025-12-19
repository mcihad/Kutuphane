using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Kutuphane.Models;

/// <summary>
/// Ödünç işlemi modeli
/// </summary>
public class Loan
{
    public int Id { get; set; }
    public Guid Uuid { get; set; } = Guid.NewGuid();

    /// <summary>
    /// Ödünç verilen kopya
    /// </summary>
    [Required]
    public int BookCopyId { get; set; }

    [ForeignKey(nameof(BookCopyId))]
    public virtual BookCopy? BookCopy { get; set; }

    /// <summary>
    /// Ödünç alan üye
    /// </summary>
    [Required]
    public int MemberId { get; set; }

    [ForeignKey(nameof(MemberId))]
    public virtual Member? Member { get; set; }

    /// <summary>
    /// Ödünç veren kütüphane
    /// </summary>
    [Required]
    public int LibraryId { get; set; }

    [ForeignKey(nameof(LibraryId))]
    public virtual Library? Library { get; set; }

    /// <summary>
    /// Ödünç alma tarihi
    /// </summary>
    [Required]
    [Display(Name = "Ödünç Tarihi")]
    public DateTime LoanDate { get; set; } = DateTime.UtcNow;

    /// <summary>
    /// Son iade tarihi
    /// </summary>
    [Required]
    [Display(Name = "Son İade Tarihi")]
    public DateTime DueDate { get; set; }

    /// <summary>
    /// Gerçek iade tarihi
    /// </summary>
    [Display(Name = "İade Tarihi")]
    public DateTime? ReturnDate { get; set; }

    /// <summary>
    /// Uzatma sayısı
    /// </summary>
    public int RenewalCount { get; set; } = 0;

    /// <summary>
    /// Maksimum uzatma hakkı
    /// </summary>
    public int MaxRenewals { get; set; } = 2;

    /// <summary>
    /// Durum
    /// </summary>
    public LoanStatus Status { get; set; } = LoanStatus.Active;

    /// <summary>
    /// Gecikme cezası
    /// </summary>
    [Column(TypeName = "decimal(18,2)")]
    public decimal? LateFee { get; set; }

    /// <summary>
    /// Ceza ödendi mi?
    /// </summary>
    public bool LateFeeIsPaid { get; set; } = false;

    /// <summary>
    /// Notlar
    /// </summary>
    public string? Notes { get; set; }

    /// <summary>
    /// İşlemi yapan kullanıcı
    /// </summary>
    public string? CreatedByUserId { get; set; }

    [ForeignKey(nameof(CreatedByUserId))]
    public virtual ApplicationUser? CreatedByUser { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }

    /// <summary>
    /// Gecikmiş mi?
    /// </summary>
    [NotMapped]
    public bool IsOverdue => Status == LoanStatus.Active && DateTime.UtcNow > DueDate;

    /// <summary>
    /// Gecikme gün sayısı
    /// </summary>
    [NotMapped]
    public int OverdueDays => IsOverdue ? (int)(DateTime.UtcNow - DueDate).TotalDays : 0;
}

public enum LoanStatus
{
    [Display(Name = "Aktif")]
    Active = 0,

    [Display(Name = "İade Edildi")]
    Returned = 1,

    [Display(Name = "Gecikmiş")]
    Overdue = 2,

    [Display(Name = "Kayıp")]
    Lost = 3,

    [Display(Name = "İptal")]
    Cancelled = 4
}
