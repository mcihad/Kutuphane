using Microsoft.EntityFrameworkCore;
using Kutuphane.Data;
using Kutuphane.Models;
using Kutuphane.Models.ViewModels;
using System.Security.Claims;

namespace Kutuphane.Services;

/// <summary>
/// Kitap işlemleri servisi implementasyonu
/// </summary>
public class BookService : IBookService
{
    private readonly ApplicationDbContext _context;
    private readonly IActivityLogService _activityLog;
    private readonly IHttpContextAccessor _httpContextAccessor;

    public BookService(
        ApplicationDbContext context,
        IActivityLogService activityLog,
        IHttpContextAccessor httpContextAccessor)
    {
        _context = context;
        _activityLog = activityLog;
        _httpContextAccessor = httpContextAccessor;
    }

    private string? GetCurrentUserId() =>
        _httpContextAccessor.HttpContext?.User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

    public async Task<ServiceResult<Book>> CreateBookAsync(BookFormViewModel model)
    {
        var book = new Book
        {
            Title = model.Title,
            OriginalTitle = model.OriginalTitle,
            Subtitle = model.Subtitle,
            Description = model.Description,
            ShortDescription = model.ShortDescription,
            OriginalLanguageId = model.OriginalLanguageId,
            FirstPublishedYear = model.FirstPublishedYear,
            SeriesName = model.SeriesName,
            SeriesOrder = model.SeriesOrder,
            VolumeCount = model.VolumeCount,
            Keywords = model.Keywords,
            Notes = model.Notes,
            CoverImageUrl = model.CoverImageUrl,
            IsActive = model.IsActive,
            CreatedByUserId = GetCurrentUserId(),
            CreatedAt = DateTime.UtcNow
        };

        _context.Books.Add(book);
        await _context.SaveChangesAsync();

        // Yazarları ekle
        if (model.Authors.Any())
        {
            foreach (var author in model.Authors)
            {
                _context.BookAuthors.Add(new BookAuthor
                {
                    BookId = book.Id,
                    AuthorId = author.AuthorId,
                    Role = author.Role,
                    Order = author.Order
                });
            }
        }

        // Kategorileri ekle
        if (model.CategoryIds.Any())
        {
            foreach (var categoryId in model.CategoryIds)
            {
                _context.BookCategories.Add(new BookCategory
                {
                    BookId = book.Id,
                    CategoryId = categoryId,
                    IsPrimary = categoryId == model.PrimaryCategoryId
                });
            }
        }

        // İlk baskıyı ekle
        if (model.FirstEdition != null)
        {
            var edition = new BookEdition
            {
                BookId = book.Id,
                Isbn10 = model.FirstEdition.Isbn10,
                Isbn13 = model.FirstEdition.Isbn13,
                Barcode = model.FirstEdition.Barcode,
                EditionTitle = model.FirstEdition.EditionTitle,
                EditionNumber = model.FirstEdition.EditionNumber,
                EditionDescription = model.FirstEdition.EditionDescription,
                PublisherId = model.FirstEdition.PublisherId,
                PublishedYear = model.FirstEdition.PublishedYear,
                PublishedMonth = model.FirstEdition.PublishedMonth,
                LanguageId = model.FirstEdition.LanguageId,
                PageCount = model.FirstEdition.PageCount,
                BindingType = model.FirstEdition.BindingType,
                Dimensions = model.FirstEdition.Dimensions,
                WeightGrams = model.FirstEdition.WeightGrams,
                Price = model.FirstEdition.Price,
                Currency = model.FirstEdition.Currency,
                CoverImageUrl = model.FirstEdition.CoverImageUrl,
                Notes = model.FirstEdition.Notes,
                IsActive = model.FirstEdition.IsActive,
                CreatedAt = DateTime.UtcNow
            };

            _context.BookEditions.Add(edition);
            await _context.SaveChangesAsync();

            // Çevirmenleri ekle
            if (model.FirstEdition.TranslatorIds.Any())
            {
                int order = 0;
                foreach (var translatorId in model.FirstEdition.TranslatorIds)
                {
                    _context.EditionTranslators.Add(new EditionTranslator
                    {
                        EditionId = edition.Id,
                        AuthorId = translatorId,
                        Order = order++
                    });
                }
            }
        }

        await _context.SaveChangesAsync();

        await _activityLog.LogAsync("Book", book.Id, book.Title, ActivityType.Create, "Yeni kitap eklendi");

        return ServiceResult<Book>.Ok(book, $"'{book.Title}' kitabı eklendi.");
    }

    public async Task<ServiceResult<Book>> UpdateBookAsync(int id, BookFormViewModel model)
    {
        var book = await _context.Books
            .Include(b => b.BookAuthors)
            .Include(b => b.BookCategories)
            .FirstOrDefaultAsync(b => b.Id == id);

        if (book == null)
            return ServiceResult<Book>.Fail("Kitap bulunamadı.");

        book.Title = model.Title;
        book.OriginalTitle = model.OriginalTitle;
        book.Subtitle = model.Subtitle;
        book.Description = model.Description;
        book.ShortDescription = model.ShortDescription;
        book.OriginalLanguageId = model.OriginalLanguageId;
        book.FirstPublishedYear = model.FirstPublishedYear;
        book.SeriesName = model.SeriesName;
        book.SeriesOrder = model.SeriesOrder;
        book.VolumeCount = model.VolumeCount;
        book.Keywords = model.Keywords;
        book.Notes = model.Notes;
        book.CoverImageUrl = model.CoverImageUrl;
        book.IsActive = model.IsActive;
        book.UpdatedAt = DateTime.UtcNow;

        // Yazarları güncelle
        _context.BookAuthors.RemoveRange(book.BookAuthors);
        foreach (var author in model.Authors)
        {
            _context.BookAuthors.Add(new BookAuthor
            {
                BookId = book.Id,
                AuthorId = author.AuthorId,
                Role = author.Role,
                Order = author.Order
            });
        }

        // Kategorileri güncelle
        _context.BookCategories.RemoveRange(book.BookCategories);
        foreach (var categoryId in model.CategoryIds)
        {
            _context.BookCategories.Add(new BookCategory
            {
                BookId = book.Id,
                CategoryId = categoryId,
                IsPrimary = categoryId == model.PrimaryCategoryId
            });
        }

        await _context.SaveChangesAsync();

        await _activityLog.LogAsync("Book", book.Id, book.Title, ActivityType.Update, "Kitap güncellendi");

        return ServiceResult<Book>.Ok(book, $"'{book.Title}' kitabı güncellendi.");
    }

    public async Task<ServiceResult> DeleteBookAsync(int id)
    {
        var book = await _context.Books
            .Include(b => b.Editions).ThenInclude(e => e.Copies)
            .FirstOrDefaultAsync(b => b.Id == id);

        if (book == null)
            return ServiceResult.Fail("Kitap bulunamadı.");

        // Ödünç verilmiş kopya kontrolü
        var hasOnLoanCopies = book.Editions.Any(e => e.Copies.Any(c => c.Status == BookCopyStatus.OnLoan));
        if (hasOnLoanCopies)
            return ServiceResult.Fail("Ödünç verilmiş kopyaları olan kitap silinemez.");

        var bookTitle = book.Title;
        var bookId = book.Id;
        _context.Books.Remove(book);
        await _context.SaveChangesAsync();

        await _activityLog.LogAsync("Book", bookId, bookTitle, ActivityType.Delete, "Kitap silindi");

        return ServiceResult.Ok($"'{bookTitle}' kitabı silindi.");
    }

    public async Task<Book?> GetBookByIdAsync(int id)
    {
        return await _context.Books
            .Include(b => b.OriginalLanguage)
            .Include(b => b.BookAuthors).ThenInclude(ba => ba.Author)
            .Include(b => b.BookCategories).ThenInclude(bc => bc.Category)
            .Include(b => b.Editions).ThenInclude(e => e.Publisher)
            .Include(b => b.Editions).ThenInclude(e => e.Language)
            .Include(b => b.Editions).ThenInclude(e => e.Translators).ThenInclude(t => t.Author)
            .Include(b => b.Editions).ThenInclude(e => e.Copies).ThenInclude(c => c.Library)
            .FirstOrDefaultAsync(b => b.Id == id);
    }

    public async Task<ServiceResult<BookEdition>> CreateEditionAsync(BookEditionFormViewModel model)
    {
        var book = await _context.Books.FindAsync(model.BookId);
        if (book == null)
            return ServiceResult<BookEdition>.Fail("Kitap bulunamadı.");

        var edition = new BookEdition
        {
            BookId = model.BookId,
            Isbn10 = model.Isbn10,
            Isbn13 = model.Isbn13,
            Barcode = model.Barcode,
            EditionTitle = model.EditionTitle,
            EditionNumber = model.EditionNumber,
            EditionDescription = model.EditionDescription,
            PublisherId = model.PublisherId,
            PublishedYear = model.PublishedYear,
            PublishedMonth = model.PublishedMonth,
            LanguageId = model.LanguageId,
            PageCount = model.PageCount,
            BindingType = model.BindingType,
            Dimensions = model.Dimensions,
            WeightGrams = model.WeightGrams,
            Price = model.Price,
            Currency = model.Currency,
            CoverImageUrl = model.CoverImageUrl,
            Notes = model.Notes,
            IsActive = model.IsActive,
            CreatedAt = DateTime.UtcNow
        };

        _context.BookEditions.Add(edition);
        await _context.SaveChangesAsync();

        // Çevirmenleri ekle
        if (model.TranslatorIds?.Any() == true)
        {
            int order = 0;
            foreach (var translatorId in model.TranslatorIds)
            {
                _context.EditionTranslators.Add(new EditionTranslator
                {
                    EditionId = edition.Id,
                    AuthorId = translatorId,
                    Order = order++
                });
            }
            await _context.SaveChangesAsync();
        }

        await _activityLog.LogAsync("BookEdition", edition.Id, $"{book.Title} - Baskı #{edition.EditionNumber}", ActivityType.Create, "Yeni baskı eklendi");

        return ServiceResult<BookEdition>.Ok(edition, "Baskı başarıyla eklendi.");
    }

    public async Task<ServiceResult<BookEdition>> UpdateEditionAsync(int id, BookEditionFormViewModel model)
    {
        var edition = await _context.BookEditions
            .Include(e => e.Book)
            .Include(e => e.Translators)
            .FirstOrDefaultAsync(e => e.Id == id);

        if (edition == null)
            return ServiceResult<BookEdition>.Fail("Baskı bulunamadı.");

        edition.Isbn10 = model.Isbn10;
        edition.Isbn13 = model.Isbn13;
        edition.Barcode = model.Barcode;
        edition.EditionTitle = model.EditionTitle;
        edition.EditionNumber = model.EditionNumber;
        edition.EditionDescription = model.EditionDescription;
        edition.PublisherId = model.PublisherId;
        edition.PublishedYear = model.PublishedYear;
        edition.PublishedMonth = model.PublishedMonth;
        edition.LanguageId = model.LanguageId;
        edition.PageCount = model.PageCount;
        edition.BindingType = model.BindingType;
        edition.Dimensions = model.Dimensions;
        edition.WeightGrams = model.WeightGrams;
        edition.Price = model.Price;
        edition.Currency = model.Currency;
        edition.CoverImageUrl = model.CoverImageUrl;
        edition.Notes = model.Notes;
        edition.IsActive = model.IsActive;

        // Çevirmenleri güncelle
        _context.EditionTranslators.RemoveRange(edition.Translators);
        if (model.TranslatorIds?.Any() == true)
        {
            int order = 0;
            foreach (var translatorId in model.TranslatorIds)
            {
                _context.EditionTranslators.Add(new EditionTranslator
                {
                    EditionId = edition.Id,
                    AuthorId = translatorId,
                    Order = order++
                });
            }
        }

        await _context.SaveChangesAsync();

        await _activityLog.LogAsync("BookEdition", edition.Id, $"{edition.Book?.Title} - Baskı", ActivityType.Update, "Baskı güncellendi");

        return ServiceResult<BookEdition>.Ok(edition, "Baskı başarıyla güncellendi.");
    }

    public async Task<ServiceResult> DeleteEditionAsync(int id)
    {
        var edition = await _context.BookEditions
            .Include(e => e.Book)
            .Include(e => e.Copies)
            .FirstOrDefaultAsync(e => e.Id == id);

        if (edition == null)
            return ServiceResult.Fail("Baskı bulunamadı.");

        if (edition.Copies.Any(c => c.Status == BookCopyStatus.OnLoan))
            return ServiceResult.Fail("Ödünç verilmiş kopyaları olan baskı silinemez.");

        var editionTitle = $"{edition.Book?.Title} - Baskı #{edition.EditionNumber}";
        _context.BookEditions.Remove(edition);
        await _context.SaveChangesAsync();

        await _activityLog.LogAsync("BookEdition", id, editionTitle, ActivityType.Delete, "Baskı silindi");

        return ServiceResult.Ok("Baskı başarıyla silindi.");
    }

    public async Task<ServiceResult<BookCopy>> CreateCopyAsync(BookCopyFormViewModel model)
    {
        var edition = await _context.BookEditions
            .Include(e => e.Book)
            .FirstOrDefaultAsync(e => e.Id == model.EditionId);

        if (edition == null)
            return ServiceResult<BookCopy>.Fail("Baskı bulunamadı.");

        var copy = new BookCopy
        {
            EditionId = model.EditionId,
            LibraryId = model.LibraryId,
            InventoryNumber = model.InventoryNumber,
            Barcode = model.Barcode,
            ShelfFloor = model.ShelfFloor,
            ShelfSection = model.ShelfSection,
            ShelfNumber = model.ShelfNumber,
            ShelfRow = model.ShelfRow,
            Condition = model.Condition,
            AcquisitionDate = model.AcquisitionDate,
            AcquisitionType = model.AcquisitionType,
            AcquisitionPrice = model.AcquisitionPrice,
            Notes = model.Notes,
            Status = model.Status,
            IsActive = model.IsActive,
            CreatedAt = DateTime.UtcNow
        };

        _context.BookCopies.Add(copy);
        await _context.SaveChangesAsync();

        await _activityLog.LogAsync("BookCopy", copy.Id, $"{edition.Book?.Title} - {copy.InventoryNumber ?? copy.Barcode}", ActivityType.Create, "Yeni kopya eklendi");

        return ServiceResult<BookCopy>.Ok(copy, "Kopya başarıyla eklendi.");
    }

    public async Task<ServiceResult<BookCopy>> UpdateCopyAsync(int id, BookCopyFormViewModel model)
    {
        var copy = await _context.BookCopies
            .Include(c => c.Edition)
                .ThenInclude(e => e.Book)
            .FirstOrDefaultAsync(c => c.Id == id);

        if (copy == null)
            return ServiceResult<BookCopy>.Fail("Kopya bulunamadı.");

        copy.LibraryId = model.LibraryId;
        copy.InventoryNumber = model.InventoryNumber;
        copy.Barcode = model.Barcode;
        copy.ShelfFloor = model.ShelfFloor;
        copy.ShelfSection = model.ShelfSection;
        copy.ShelfNumber = model.ShelfNumber;
        copy.ShelfRow = model.ShelfRow;
        copy.Condition = model.Condition;
        copy.AcquisitionDate = model.AcquisitionDate;
        copy.AcquisitionType = model.AcquisitionType;
        copy.AcquisitionPrice = model.AcquisitionPrice;
        copy.Notes = model.Notes;
        copy.Status = model.Status;
        copy.IsActive = model.IsActive;

        await _context.SaveChangesAsync();

        await _activityLog.LogAsync("BookCopy", copy.Id, $"{copy.Edition?.Book?.Title} - {copy.InventoryNumber ?? copy.Barcode}", ActivityType.Update, "Kopya güncellendi");

        return ServiceResult<BookCopy>.Ok(copy, "Kopya başarıyla güncellendi.");
    }

    public async Task<ServiceResult> DeleteCopyAsync(int id)
    {
        var copy = await _context.BookCopies
            .Include(c => c.Edition)
                .ThenInclude(e => e.Book)
            .FirstOrDefaultAsync(c => c.Id == id);

        if (copy == null)
            return ServiceResult.Fail("Kopya bulunamadı.");

        if (copy.Status == BookCopyStatus.OnLoan)
            return ServiceResult.Fail("Ödünç verilmiş kopya silinemez.");

        var copyName = $"{copy.Edition?.Book?.Title} - {copy.InventoryNumber ?? copy.Barcode}";
        _context.BookCopies.Remove(copy);
        await _context.SaveChangesAsync();

        await _activityLog.LogAsync("BookCopy", id, copyName, ActivityType.Delete, "Kopya silindi");

        return ServiceResult.Ok("Kopya başarıyla silindi.");
    }
}
