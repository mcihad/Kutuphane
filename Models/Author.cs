using System.ComponentModel.DataAnnotations;

namespace Kutuphane.Models;

/// <summary>
/// Yazar modeli
/// </summary>
public class Author
{
    public int Id { get; set; }

    /// <summary>
    /// Yazarın adı
    /// </summary>
    [Required(ErrorMessage = "Yazar adı zorunludur")]
    [StringLength(100)]
    [Display(Name = "Ad")]
    public string FirstName { get; set; } = string.Empty;

    /// <summary>
    /// Yazarın soyadı
    /// </summary>
    [StringLength(100)]
    [Display(Name = "Soyad")]
    public string? LastName { get; set; }

    /// <summary>
    /// Tam ad
    /// </summary>
    public string FullName => string.IsNullOrEmpty(LastName) ? FirstName : $"{FirstName} {LastName}";

    /// <summary>
    /// Doğum tarihi
    /// </summary>
    [Display(Name = "Doğum Tarihi")]
    [DataType(DataType.Date)]
    public DateTime? BirthDate { get; set; }

    /// <summary>
    /// Ölüm tarihi
    /// </summary>
    [Display(Name = "Ölüm Tarihi")]
    [DataType(DataType.Date)]
    public DateTime? DeathDate { get; set; }

    /// <summary>
    /// Doğum yeri
    /// </summary>
    [StringLength(200)]
    [Display(Name = "Doğum Yeri")]
    public string? BirthPlace { get; set; }

    /// <summary>
    /// Uyruk
    /// </summary>
    [StringLength(100)]
    [Display(Name = "Uyruk")]
    public string? Nationality { get; set; }

    /// <summary>
    /// Biyografi
    /// </summary>
    [Display(Name = "Biyografi")]
    public string? Biography { get; set; }

    /// <summary>
    /// Fotoğraf URL
    /// </summary>
    [StringLength(500)]
    [Display(Name = "Fotoğraf")]
    public string? PhotoUrl { get; set; }

    /// <summary>
    /// Website
    /// </summary>
    [StringLength(500)]
    [Url(ErrorMessage = "Geçerli bir URL giriniz")]
    [Display(Name = "Website")]
    public string? Website { get; set; }

    /// <summary>
    /// Aktif mi?
    /// </summary>
    public bool IsActive { get; set; } = true;

    /// <summary>
    /// Oluşturulma tarihi
    /// </summary>
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    /// <summary>
    /// Yazarın kitapları
    /// </summary>
    public virtual ICollection<BookAuthor> BookAuthors { get; set; } = new List<BookAuthor>();
}

/// <summary>
/// Kitap-Yazar ilişki tablosu (çoklu yazar desteği)
/// </summary>
public class BookAuthor
{
    public int Id { get; set; }

    public int BookId { get; set; }
    public virtual Book? Book { get; set; }

    public int AuthorId { get; set; }
    public virtual Author? Author { get; set; }

    /// <summary>
    /// Yazarın rolü (Yazar, Editör, Çevirmen vb.)
    /// </summary>
    [StringLength(50)]
    public string Role { get; set; } = "Yazar";

    /// <summary>
    /// Sıralama
    /// </summary>
    public int Order { get; set; } = 0;
}
