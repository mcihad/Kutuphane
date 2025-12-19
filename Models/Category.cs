using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Kutuphane.Models;

/// <summary>
/// Kategori modeli (Hiyerarşik/Tree yapısı)
/// </summary>
public class Category
{
    public int Id { get; set; }

    /// <summary>
    /// Kategori adı
    /// </summary>
    [Required(ErrorMessage = "Kategori adı zorunludur")]
    [StringLength(200)]
    [Display(Name = "Kategori Adı")]
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// Kategori kodu (DDC, UDC vb.)
    /// </summary>
    [StringLength(50)]
    [Display(Name = "Kategori Kodu")]
    public string? Code { get; set; }

    /// <summary>
    /// Açıklama
    /// </summary>
    [StringLength(1000)]
    [Display(Name = "Açıklama")]
    public string? Description { get; set; }

    /// <summary>
    /// İkon (FontAwesome class)
    /// </summary>
    [StringLength(50)]
    [Display(Name = "İkon")]
    public string? Icon { get; set; }

    /// <summary>
    /// Renk (hex kodu)
    /// </summary>
    [StringLength(20)]
    [Display(Name = "Renk")]
    public string? Color { get; set; }

    /// <summary>
    /// Üst kategori ID (null ise kök kategori)
    /// </summary>
    [Display(Name = "Üst Kategori")]
    public int? ParentId { get; set; }

    /// <summary>
    /// Üst kategori
    /// </summary>
    [ForeignKey(nameof(ParentId))]
    public virtual Category? Parent { get; set; }

    /// <summary>
    /// Alt kategoriler
    /// </summary>
    public virtual ICollection<Category> Children { get; set; } = new List<Category>();

    /// <summary>
    /// Hiyerarşi derinliği (0 = kök)
    /// </summary>
    public int Level { get; set; } = 0;

    /// <summary>
    /// Sıralama
    /// </summary>
    [Display(Name = "Sıralama")]
    public int Order { get; set; } = 0;

    /// <summary>
    /// Aktif mi?
    /// </summary>
    public bool IsActive { get; set; } = true;

    /// <summary>
    /// Oluşturulma tarihi
    /// </summary>
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    /// <summary>
    /// Bu kategorideki kitaplar
    /// </summary>
    public virtual ICollection<BookCategory> BookCategories { get; set; } = new List<BookCategory>();

    /// <summary>
    /// Tam yol (örn: Edebiyat > Roman > Klasik)
    /// </summary>
    [NotMapped]
    public string FullPath
    {
        get
        {
            var path = new List<string> { Name };
            var current = Parent;
            while (current != null)
            {
                path.Insert(0, current.Name);
                current = current.Parent;
            }
            return string.Join(" > ", path);
        }
    }
}

/// <summary>
/// Kitap-Kategori ilişki tablosu (çoklu kategori desteği)
/// </summary>
public class BookCategory
{
    public int Id { get; set; }

    public int BookId { get; set; }
    public virtual Book? Book { get; set; }

    public int CategoryId { get; set; }
    public virtual Category? Category { get; set; }

    /// <summary>
    /// Birincil kategori mi?
    /// </summary>
    public bool IsPrimary { get; set; } = false;
}
