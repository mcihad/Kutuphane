using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Kutuphane.Models;

/// <summary>
/// Üyelik Türü (Öğrenci, Akademisyen, Personel, Sivil vb.)
/// </summary>
public class MemberType
{
    [Key]
    public int Id { get; set; }

    [Required]
    [StringLength(100)]
    [Display(Name = "Üyelik Türü")]
    public string Name { get; set; } = string.Empty;

    [StringLength(500)]
    [Display(Name = "Açıklama")]
    public string? Description { get; set; }

    [Required]
    [Display(Name = "Maksimum Kitap Sayısı")]
    public int MaxBookLimit { get; set; } = 3;

    [Required]
    [Display(Name = "Ödünç Süresi (Gün)")]
    public int LoanPeriodDays { get; set; } = 15;

    [Required]
    [Column(TypeName = "decimal(18,2)")]
    [Display(Name = "Günlük Gecikme Cezası (TL)")]
    public decimal DailyFineAmount { get; set; } = 1.00m;

    [Display(Name = "Aktif mi?")]
    public bool IsActive { get; set; } = true;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // Navigation Properties
    public virtual ICollection<Member> Members { get; set; } = new List<Member>();
}
