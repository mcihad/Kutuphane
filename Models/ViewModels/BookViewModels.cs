using static Kutuphane.Models.Book;

namespace Kutuphane.Models.ViewModels;

/// <summary>
/// Kitap listesi için view model
/// </summary>
public class BookListViewModel
{
    public int Id { get; set; }
    public Guid Uuid { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Subtitle { get; set; }
    public string? CoverImageUrl { get; set; }
    public string PrimaryAuthor { get; set; } = string.Empty;
    public string AllAuthors { get; set; } = string.Empty;
    public string? PrimaryCategory { get; set; }
    public string? OriginalLanguage { get; set; }
    public int? FirstPublishedYear { get; set; }
    public string? SeriesName { get; set; }
    public int EditionCount { get; set; }
    public int TotalCopies { get; set; }
    public int AvailableCopies { get; set; }
    public bool IsActive { get; set; }
    public DateTime CreatedAt { get; set; }
}

/// <summary>
/// Kitap detay view model
/// </summary>
public class BookDetailViewModel
{
    public int Id { get; set; }
    public Guid Uuid { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? OriginalTitle { get; set; }
    public string? Subtitle { get; set; }
    public string? Description { get; set; }
    public string? ShortDescription { get; set; }
    public string? CoverImageUrl { get; set; }
    public string? OriginalLanguage { get; set; }
    public int? FirstPublishedYear { get; set; }
    public string? SeriesName { get; set; }
    public int? SeriesOrder { get; set; }
    public int VolumeCount { get; set; }
    public string? Keywords { get; set; }
    public string? Notes { get; set; }
    public bool IsActive { get; set; }
    public DateTime CreatedAt { get; set; }

    public List<BookAuthorViewModel> Authors { get; set; } = new();
    public List<BookCategoryViewModel> Categories { get; set; } = new();
    public List<BookEditionViewModel> Editions { get; set; } = new();
}

/// <summary>
/// Kitap yazar view model
/// </summary>
public class BookAuthorViewModel
{
    public int AuthorId { get; set; }
    public string AuthorName { get; set; } = string.Empty;
    public string? PhotoUrl { get; set; }
    public string Role { get; set; } = "Yazar";
    public int Order { get; set; }
}

/// <summary>
/// Kitap kategori view model
/// </summary>
public class BookCategoryViewModel
{
    public int CategoryId { get; set; }
    public string CategoryName { get; set; } = string.Empty;
    public string? CategoryPath { get; set; }
    public bool IsPrimary { get; set; }
}

/// <summary>
/// Baskı view model
/// </summary>
public class BookEditionViewModel
{
    public int Id { get; set; }
    public Guid Uuid { get; set; }
    public string? Isbn13 { get; set; }
    public string? Isbn10 { get; set; }
    public string? Barcode { get; set; }
    public string? EditionTitle { get; set; }
    public int EditionNumber { get; set; }
    public string? EditionDescription { get; set; }
    public string? PublisherName { get; set; }
    public int? PublisherId { get; set; }
    public int? PublishedYear { get; set; }
    public string? LanguageName { get; set; }
    public int? LanguageId { get; set; }
    public int? PageCount { get; set; }
    public string? BindingType { get; set; }
    public string? Dimensions { get; set; }
    public decimal? Price { get; set; }
    public string? Currency { get; set; }
    public string? CoverImageUrl { get; set; }
    public List<string> TranslatorNames { get; set; } = new();
    public int CopyCount { get; set; }
    public int AvailableCopyCount { get; set; }
}

/// <summary>
/// Kitap kopya view model
/// </summary>
public class BookCopyViewModel
{
    public int Id { get; set; }
    public Guid Uuid { get; set; }
    public string? InventoryNumber { get; set; }
    public string? Barcode { get; set; }
    public string ShelfLocation { get; set; } = string.Empty;
    public string? ShelfFloor { get; set; }
    public string? ShelfSection { get; set; }
    public string? ShelfNumber { get; set; }
    public string? ShelfRow { get; set; }
    public BookCopyStatus Status { get; set; }
    public string StatusDisplay { get; set; } = string.Empty;
    public BookCondition Condition { get; set; }
    public string ConditionDisplay { get; set; } = string.Empty;
    public string? ConditionNotes { get; set; }
    public AcquisitionType AcquisitionType { get; set; }
    public DateTime? AcquisitionDate { get; set; }
    public decimal? AcquisitionPrice { get; set; }
    public string? DonorName { get; set; }
    public bool IsLoanable { get; set; }
    public bool IsReference { get; set; }
    public string? LibraryName { get; set; }
    public int LibraryId { get; set; }
}

/// <summary>
/// Kitap form view model (Create/Edit)
/// </summary>
public class BookFormViewModel
{
    public int Id { get; set; }
    
    // Temel Bilgiler
    public string Title { get; set; } = string.Empty;
    public string? OriginalTitle { get; set; }
    public string? Subtitle { get; set; }
    public string? Description { get; set; }
    public string? ShortDescription { get; set; }
    public int? OriginalLanguageId { get; set; }
    public int? FirstPublishedYear { get; set; }
    public string? SeriesName { get; set; }
    public int? SeriesOrder { get; set; }
    public int VolumeCount { get; set; } = 1;
    public string? Keywords { get; set; }
    public string? Notes { get; set; }
    public string? CoverImageUrl { get; set; }
    public bool IsActive { get; set; } = true;

    // Yazarlar (JSON array olarak gönderilir)
    public List<BookAuthorFormItem> Authors { get; set; } = new();

    // Kategoriler
    public List<int> CategoryIds { get; set; } = new();
    public int? PrimaryCategoryId { get; set; }

    // İlk Baskı Bilgileri (yeni kitap eklerken)
    public BookEditionFormViewModel? FirstEdition { get; set; }
}

/// <summary>
/// Yazar form item
/// </summary>
public class BookAuthorFormItem
{
    public int AuthorId { get; set; }
    public string? AuthorName { get; set; } // Display purpose only
    public string Role { get; set; } = "Yazar";
    public int Order { get; set; }
}

/// <summary>
/// Baskı form view model
/// </summary>
public class BookEditionFormViewModel
{
    public int Id { get; set; }
    public int BookId { get; set; }
    
    public string? Isbn10 { get; set; }
    public string? Isbn13 { get; set; }
    public string? Barcode { get; set; }
    public string? EditionTitle { get; set; }
    public int EditionNumber { get; set; } = 1;
    public string? EditionDescription { get; set; }
    public int? PublisherId { get; set; }
    public int? PublishedYear { get; set; }
    public int? PublishedMonth { get; set; }
    public int? LanguageId { get; set; }
    public int? PageCount { get; set; }
    public string? BindingType { get; set; }
    public string? Dimensions { get; set; }
    public int? WeightGrams { get; set; }
    public decimal? Price { get; set; }
    public string? Currency { get; set; } = "TRY";
    public string? CoverImageUrl { get; set; }
    public string? Notes { get; set; }
    public bool IsActive { get; set; } = true;

    // Çevirmenler
    public List<int> TranslatorIds { get; set; } = new();
}

/// <summary>
/// Kopya form view model
/// </summary>
public class BookCopyFormViewModel
{
    public int Id { get; set; }
    public int EditionId { get; set; }
    public int LibraryId { get; set; }
    
    public string? InventoryNumber { get; set; }
    public string? Barcode { get; set; }
    
    // Raf Konumu
    public string? ShelfFloor { get; set; }
    public string? ShelfSection { get; set; }
    public string? ShelfNumber { get; set; }
    public string? ShelfRow { get; set; }
    
    public BookCopyStatus Status { get; set; } = BookCopyStatus.Available;
    public BookCondition Condition { get; set; } = BookCondition.Good;
    public string? ConditionNotes { get; set; }
    
    public AcquisitionType AcquisitionType { get; set; } = AcquisitionType.Purchase;
    public DateTime? AcquisitionDate { get; set; }
    public decimal? AcquisitionPrice { get; set; }
    public string? DonorName { get; set; }
    
    public bool IsLoanable { get; set; } = true;
    public bool IsReference { get; set; } = false;
    public string? Notes { get; set; }
    public bool IsActive { get; set; } = true;
}

/// <summary>
/// Kitap arama/filtreleme parametreleri
/// </summary>
public class BookSearchParams : PaginationParams
{
    public int? CategoryId { get; set; }
    public int? AuthorId { get; set; }
    public int? PublisherId { get; set; }
    public int? LanguageId { get; set; }
    public int? LibraryId { get; set; }
    public int? YearFrom { get; set; }
    public int? YearTo { get; set; }
    public BookCopyStatus? Status { get; set; }
    public bool? OnlyAvailable { get; set; }
    public bool? OnlyWithCopies { get; set; }
}

/// <summary>
/// Ödünç form view model
/// </summary>
public class LoanFormViewModel
{
    public int BookCopyId { get; set; }
    public int MemberId { get; set; }
    public int LibraryId { get; set; }
    public string? Notes { get; set; }
}
