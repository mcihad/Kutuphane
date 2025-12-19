using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Kutuphane.Models;

/// <summary>
/// Kitap ana modeli - Eser bilgilerini içerir
/// Farklı baskılar ve çeviriler için BookEdition kullanılır
/// </summary>
public class Book
{
    public int Id { get; set; }

    /// <summary>
    /// Benzersiz kimlik (QR kod için)
    /// </summary>
    public Guid Uuid { get; set; } = Guid.NewGuid();

    /// <summary>
    /// Kitap başlığı (orijinal)
    /// </summary>
    [Required(ErrorMessage = "Kitap başlığı zorunludur")]
    [StringLength(500)]
    [Display(Name = "Başlık")]
    public string Title { get; set; } = string.Empty;

    /// <summary>
    /// Orijinal başlık (çeviri kitaplar için)
    /// </summary>
    [StringLength(500)]
    [Display(Name = "Orijinal Başlık")]
    public string? OriginalTitle { get; set; }

    /// <summary>
    /// Alt başlık
    /// </summary>
    [StringLength(500)]
    [Display(Name = "Alt Başlık")]
    public string? Subtitle { get; set; }

    /// <summary>
    /// Özet/Tanıtım
    /// </summary>
    [Display(Name = "Özet")]
    public string? Description { get; set; }

    /// <summary>
    /// Kısa özet (arama için)
    /// </summary>
    [StringLength(1000)]
    [Display(Name = "Kısa Özet")]
    public string? ShortDescription { get; set; }

    /// <summary>
    /// Orijinal dil
    /// </summary>
    [Display(Name = "Orijinal Dil")]
    public int? OriginalLanguageId { get; set; }

    [ForeignKey(nameof(OriginalLanguageId))]
    public virtual Language? OriginalLanguage { get; set; }

    /// <summary>
    /// İlk yayın yılı
    /// </summary>
    [Display(Name = "İlk Yayın Yılı")]
    [Range(1, 2100, ErrorMessage = "Geçerli bir yıl giriniz")]
    public int? FirstPublishedYear { get; set; }

    /// <summary>
    /// Seri adı (varsa)
    /// </summary>
    [StringLength(200)]
    [Display(Name = "Seri Adı")]
    public string? SeriesName { get; set; }

    /// <summary>
    /// Seri içindeki sıra numarası
    /// </summary>
    [Display(Name = "Seri Sırası")]
    public int? SeriesOrder { get; set; }

    /// <summary>
    /// Cilt sayısı
    /// </summary>
    [Display(Name = "Cilt Sayısı")]
    public int VolumeCount { get; set; } = 1;

    /// <summary>
    /// Anahtar kelimeler (virgülle ayrılmış)
    /// </summary>
    [StringLength(1000)]
    [Display(Name = "Anahtar Kelimeler")]
    public string? Keywords { get; set; }

    /// <summary>
    /// Notlar
    /// </summary>
    [Display(Name = "Notlar")]
    public string? Notes { get; set; }

    /// <summary>
    /// Kapak resmi URL
    /// </summary>
    [StringLength(500)]
    [Display(Name = "Kapak Resmi")]
    public string? CoverImageUrl { get; set; }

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
    /// Oluşturan kullanıcı
    /// </summary>
    public string? CreatedByUserId { get; set; }

    [ForeignKey(nameof(CreatedByUserId))]
    public virtual ApplicationUser? CreatedByUser { get; set; }

    // Navigation Properties
    public virtual ICollection<BookAuthor> BookAuthors { get; set; } = new List<BookAuthor>();
    public virtual ICollection<BookCategory> BookCategories { get; set; } = new List<BookCategory>();
    public virtual ICollection<BookEdition> Editions { get; set; } = new List<BookEdition>();

    /// <summary>
    /// Birincil yazar adı
    /// </summary>
    [NotMapped]
    public string PrimaryAuthorName => BookAuthors
        .Where(ba => ba.Role == "Yazar")
        .OrderBy(ba => ba.Order)
        .FirstOrDefault()?.Author?.FullName ?? "Bilinmiyor";

    /// <summary>
    /// Tüm yazarlar (virgülle ayrılmış)
    /// </summary>
    [NotMapped]
    public string AllAuthorsDisplay => string.Join(", ", 
        BookAuthors.OrderBy(ba => ba.Order).Select(ba => ba.Author?.FullName ?? ""));
}

/// <summary>
/// Kitap baskısı/nüshası modeli
/// Aynı kitabın farklı yayınevleri, çevirileri, baskıları
/// </summary>
public class BookEdition
{
    public int Id { get; set; }

    /// <summary>
    /// Benzersiz kimlik (QR kod için)
    /// </summary>
    public Guid Uuid { get; set; } = Guid.NewGuid();

    /// <summary>
    /// Ana kitap
    /// </summary>
    [Required]
    public int BookId { get; set; }

    [ForeignKey(nameof(BookId))]
    public virtual Book? Book { get; set; }

    /// <summary>
    /// ISBN-10
    /// </summary>
    [StringLength(20)]
    [Display(Name = "ISBN-10")]
    public string? Isbn10 { get; set; }

    /// <summary>
    /// ISBN-13
    /// </summary>
    [StringLength(20)]
    [Display(Name = "ISBN-13")]
    public string? Isbn13 { get; set; }

    /// <summary>
    /// Barkod
    /// </summary>
    [StringLength(50)]
    [Display(Name = "Barkod")]
    public string? Barcode { get; set; }

    /// <summary>
    /// Bu baskının başlığı (farklıysa)
    /// </summary>
    [StringLength(500)]
    [Display(Name = "Baskı Başlığı")]
    public string? EditionTitle { get; set; }

    /// <summary>
    /// Baskı numarası
    /// </summary>
    [Display(Name = "Baskı No")]
    public int EditionNumber { get; set; } = 1;

    /// <summary>
    /// Baskı açıklaması (örn: "Genişletilmiş Baskı", "Cep Boy")
    /// </summary>
    [StringLength(100)]
    [Display(Name = "Baskı Açıklaması")]
    public string? EditionDescription { get; set; }

    /// <summary>
    /// Yayınevi
    /// </summary>
    [Display(Name = "Yayınevi")]
    public int? PublisherId { get; set; }

    [ForeignKey(nameof(PublisherId))]
    public virtual Publisher? Publisher { get; set; }

    /// <summary>
    /// Yayın yılı
    /// </summary>
    [Display(Name = "Yayın Yılı")]
    [Range(1, 2100, ErrorMessage = "Geçerli bir yıl giriniz")]
    public int? PublishedYear { get; set; }

    /// <summary>
    /// Yayın ayı
    /// </summary>
    [Display(Name = "Yayın Ayı")]
    [Range(1, 12, ErrorMessage = "Geçerli bir ay giriniz")]
    public int? PublishedMonth { get; set; }

    /// <summary>
    /// Bu baskının dili
    /// </summary>
    [Display(Name = "Dil")]
    public int? LanguageId { get; set; }

    [ForeignKey(nameof(LanguageId))]
    public virtual Language? Language { get; set; }

    /// <summary>
    /// Sayfa sayısı
    /// </summary>
    [Display(Name = "Sayfa Sayısı")]
    [Range(1, 100000, ErrorMessage = "Geçerli bir sayfa sayısı giriniz")]
    public int? PageCount { get; set; }

    /// <summary>
    /// Cilt türü (Ciltsiz, Karton kapak, Ciltli, Deri cilt vb.)
    /// </summary>
    [StringLength(50)]
    [Display(Name = "Cilt Türü")]
    public string? BindingType { get; set; }

    /// <summary>
    /// Boyutlar (örn: 13.5 x 21 cm)
    /// </summary>
    [StringLength(50)]
    [Display(Name = "Boyutlar")]
    public string? Dimensions { get; set; }

    /// <summary>
    /// Ağırlık (gram)
    /// </summary>
    [Display(Name = "Ağırlık (g)")]
    public int? WeightGrams { get; set; }

    /// <summary>
    /// Fiyat
    /// </summary>
    [Display(Name = "Fiyat")]
    [Column(TypeName = "decimal(18,2)")]
    public decimal? Price { get; set; }

    /// <summary>
    /// Para birimi
    /// </summary>
    [StringLength(10)]
    [Display(Name = "Para Birimi")]
    public string? Currency { get; set; } = "TRY";

    /// <summary>
    /// Kapak resmi (bu baskıya özel)
    /// </summary>
    [StringLength(500)]
    [Display(Name = "Kapak Resmi")]
    public string? CoverImageUrl { get; set; }

    /// <summary>
    /// Notlar
    /// </summary>
    [Display(Name = "Notlar")]
    public string? Notes { get; set; }

    /// <summary>
    /// Aktif mi?
    /// </summary>
    public bool IsActive { get; set; } = true;

    /// <summary>
    /// Oluşturulma tarihi
    /// </summary>
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    /// <summary>
    /// Çevirmenler (bu baskı için)
    /// </summary>
    public virtual ICollection<EditionTranslator> Translators { get; set; } = new List<EditionTranslator>();

    /// <summary>
    /// Kütüphane kopyaları
    /// </summary>
    public virtual ICollection<BookCopy> Copies { get; set; } = new List<BookCopy>();

    /// <summary>
    /// Görüntülenecek başlık
    /// </summary>
    [NotMapped]
    public string DisplayTitle => EditionTitle ?? Book?.Title ?? "";

    /// <summary>
    /// Görüntülenecek ISBN
    /// </summary>
    [NotMapped]
    public string? DisplayIsbn => Isbn13 ?? Isbn10;
}

/// <summary>
/// Baskı çevirmen ilişkisi
/// </summary>
public class EditionTranslator
{
    public int Id { get; set; }

    public int EditionId { get; set; }
    public virtual BookEdition? Edition { get; set; }

    public int AuthorId { get; set; }
    public virtual Author? Author { get; set; }

    /// <summary>
    /// Sıralama
    /// </summary>
    public int Order { get; set; } = 0;
}

/// <summary>
/// Kitap kopyası (fiziksel nüsha) - Kütüphane envanteri
/// </summary>
public class BookCopy
{
    public int Id { get; set; }

    /// <summary>
    /// Benzersiz kimlik (QR kod için)
    /// </summary>
    public Guid Uuid { get; set; } = Guid.NewGuid();

    /// <summary>
    /// Baskı
    /// </summary>
    [Required]
    public int EditionId { get; set; }

    [ForeignKey(nameof(EditionId))]
    public virtual BookEdition? Edition { get; set; }

    /// <summary>
    /// Kütüphane
    /// </summary>
    [Required]
    public int LibraryId { get; set; }

    [ForeignKey(nameof(LibraryId))]
    public virtual Library? Library { get; set; }

    /// <summary>
    /// Demirbaş numarası
    /// </summary>
    [StringLength(50)]
    [Display(Name = "Demirbaş No")]
    public string? InventoryNumber { get; set; }

    /// <summary>
    /// Barkod (bu kopya için özel)
    /// </summary>
    [StringLength(50)]
    [Display(Name = "Barkod")]
    public string? Barcode { get; set; }

    /// <summary>
    /// Raf konumu - Kat
    /// </summary>
    [StringLength(20)]
    [Display(Name = "Kat")]
    public string? ShelfFloor { get; set; }

    /// <summary>
    /// Raf konumu - Bölüm
    /// </summary>
    [StringLength(20)]
    [Display(Name = "Bölüm")]
    public string? ShelfSection { get; set; }

    /// <summary>
    /// Raf konumu - Raf numarası
    /// </summary>
    [StringLength(20)]
    [Display(Name = "Raf No")]
    public string? ShelfNumber { get; set; }

    /// <summary>
    /// Raf konumu - Sıra
    /// </summary>
    [StringLength(20)]
    [Display(Name = "Sıra")]
    public string? ShelfRow { get; set; }

    /// <summary>
    /// Tam raf konumu
    /// </summary>
    [NotMapped]
    public string ShelfLocation
    {
        get
        {
            var parts = new List<string>();
            if (!string.IsNullOrEmpty(ShelfFloor)) parts.Add($"Kat: {ShelfFloor}");
            if (!string.IsNullOrEmpty(ShelfSection)) parts.Add($"Bölüm: {ShelfSection}");
            if (!string.IsNullOrEmpty(ShelfNumber)) parts.Add($"Raf: {ShelfNumber}");
            if (!string.IsNullOrEmpty(ShelfRow)) parts.Add($"Sıra: {ShelfRow}");
            return parts.Count > 0 ? string.Join(", ", parts) : "Belirtilmemiş";
        }
    }

    /// <summary>
    /// Durum
    /// </summary>
    [Display(Name = "Durum")]
    public BookCopyStatus Status { get; set; } = BookCopyStatus.Available;

    /// <summary>
    /// Fiziksel durum
    /// </summary>
    [Display(Name = "Fiziksel Durum")]
    public BookCondition Condition { get; set; } = BookCondition.Good;

    /// <summary>
    /// Durum notları
    /// </summary>
    [StringLength(500)]
    [Display(Name = "Durum Notları")]
    public string? ConditionNotes { get; set; }

    /// <summary>
    /// Edinme türü
    /// </summary>
    [Display(Name = "Edinme Türü")]
    public AcquisitionType AcquisitionType { get; set; } = AcquisitionType.Purchase;

    /// <summary>
    /// Edinme tarihi
    /// </summary>
    [Display(Name = "Edinme Tarihi")]
    [DataType(DataType.Date)]
    public DateTime? AcquisitionDate { get; set; }

    /// <summary>
    /// Edinme fiyatı
    /// </summary>
    [Display(Name = "Edinme Fiyatı")]
    [Column(TypeName = "decimal(18,2)")]
    public decimal? AcquisitionPrice { get; set; }

    /// <summary>
    /// Bağışçı adı (bağış ise)
    /// </summary>
    [StringLength(200)]
    [Display(Name = "Bağışçı")]
    public string? DonorName { get; set; }

    /// <summary>
    /// Ödünç verilebilir mi?
    /// </summary>
    [Display(Name = "Ödünç Verilebilir")]
    public bool IsLoanable { get; set; } = true;

    /// <summary>
    /// Referans kitabı mı? (Kütüphanede kullanım)
    /// </summary>
    [Display(Name = "Referans Kitabı")]
    public bool IsReference { get; set; } = false;

    /// <summary>
    /// Notlar
    /// </summary>
    [Display(Name = "Notlar")]
    public string? Notes { get; set; }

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
}

/// <summary>
/// Kitap kopyası durumu
/// </summary>
public enum BookCopyStatus
{
    [Display(Name = "Mevcut")]
    Available = 0,

    [Display(Name = "Ödünç Verildi")]
    OnLoan = 1,

    [Display(Name = "Rezerve")]
    Reserved = 2,

    [Display(Name = "Bakımda")]
    UnderMaintenance = 3,

    [Display(Name = "Kayıp")]
    Lost = 4,

    [Display(Name = "Hasarlı")]
    Damaged = 5,

    [Display(Name = "Ayıklandı")]
    Discarded = 6,

    [Display(Name = "Transfer")]
    InTransfer = 7
}

/// <summary>
/// Kitap fiziksel durumu
/// </summary>
public enum BookCondition
{
    [Display(Name = "Mükemmel")]
    Excellent = 0,

    [Display(Name = "Çok İyi")]
    VeryGood = 1,

    [Display(Name = "İyi")]
    Good = 2,

    [Display(Name = "Orta")]
    Fair = 3,

    [Display(Name = "Kötü")]
    Poor = 4,

    [Display(Name = "Çok Kötü")]
    VeryPoor = 5
}

/// <summary>
/// Edinme türü
/// </summary>
public enum AcquisitionType
{
    [Display(Name = "Satın Alma")]
    Purchase = 0,

    [Display(Name = "Bağış")]
    Donation = 1,

    [Display(Name = "Değişim")]
    Exchange = 2,

    [Display(Name = "Devir")]
    Transfer = 3,

    [Display(Name = "Diğer")]
    Other = 4
}
