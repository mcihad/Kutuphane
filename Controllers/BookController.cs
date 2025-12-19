using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Kutuphane.Data;
using Kutuphane.Models;
using Kutuphane.Models.ViewModels;
using Kutuphane.Services;
using System.Security.Claims;

namespace Kutuphane.Controllers; 

/// <summary>
/// Kitap yönetimi controller'ı
/// </summary>
[Authorize]
public class BookController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly ILogger<BookController> _logger;
    private readonly IActivityLogService _activityLog;

    public BookController(ApplicationDbContext context, ILogger<BookController> logger, IActivityLogService activityLog)
    {
        _context = context;
        _logger = logger;
        _activityLog = activityLog;
    }

    /// <summary>
    /// Kitap listesi
    /// </summary>
    public async Task<IActionResult> Index(BookSearchParams search)
    {
        var query = _context.Books
            .Include(b => b.OriginalLanguage)
            .Include(b => b.BookAuthors).ThenInclude(ba => ba.Author)
            .Include(b => b.BookCategories).ThenInclude(bc => bc.Category)
            .Include(b => b.Editions).ThenInclude(e => e.Copies)
            .AsQueryable();

        // Rol bazlı filtreleme
        if (!User.IsInRole(Roles.SuperAdmin) && !User.IsInRole(Roles.Admin))
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var userLibraryIds = await _context.UserLibraries
                .Where(ul => ul.UserId == userId)
                .Select(ul => ul.LibraryId)
                .ToListAsync();

            // Sadece kullanıcının kütüphanelerindeki kopyaları olan kitapları göster
            query = query.Where(b => b.Editions.Any(e => e.Copies.Any(c => userLibraryIds.Contains(c.LibraryId))));
        }

        // Kütüphane filtresi
        if (search.LibraryId.HasValue)
        {
            query = query.Where(b => b.Editions.Any(e => e.Copies.Any(c => c.LibraryId == search.LibraryId.Value)));
        }

        // Metin araması
        if (!string.IsNullOrWhiteSpace(search.SearchTerm))
        {
            var term = search.SearchTerm.ToLower();
            query = query.Where(b =>
                b.Title.ToLower().Contains(term) ||
                (b.OriginalTitle != null && b.OriginalTitle.ToLower().Contains(term)) ||
                (b.Subtitle != null && b.Subtitle.ToLower().Contains(term)) ||
                (b.Keywords != null && b.Keywords.ToLower().Contains(term)) ||
                b.BookAuthors.Any(ba => ba.Author != null && 
                    (ba.Author.FirstName.ToLower().Contains(term) || 
                     (ba.Author.LastName != null && ba.Author.LastName.ToLower().Contains(term)))) ||
                b.Editions.Any(e => 
                    (e.Isbn13 != null && e.Isbn13.Contains(term)) ||
                    (e.Isbn10 != null && e.Isbn10.Contains(term)) ||
                    (e.Barcode != null && e.Barcode.Contains(term)))
            );
        }

        // Kategori filtresi
        if (search.CategoryId.HasValue)
        {
            var categoryIds = await GetCategoryWithDescendantIds(search.CategoryId.Value);
            query = query.Where(b => b.BookCategories.Any(bc => categoryIds.Contains(bc.CategoryId)));
        }

        // Yazar filtresi
        if (search.AuthorId.HasValue)
        {
            query = query.Where(b => b.BookAuthors.Any(ba => ba.AuthorId == search.AuthorId.Value));
        }

        // Yayınevi filtresi
        if (search.PublisherId.HasValue)
        {
            query = query.Where(b => b.Editions.Any(e => e.PublisherId == search.PublisherId.Value));
        }

        // Dil filtresi
        if (search.LanguageId.HasValue)
        {
            query = query.Where(b => b.OriginalLanguageId == search.LanguageId.Value ||
                                     b.Editions.Any(e => e.LanguageId == search.LanguageId.Value));
        }

        // Yıl filtresi
        if (search.YearFrom.HasValue)
        {
            query = query.Where(b => b.FirstPublishedYear >= search.YearFrom.Value);
        }
        if (search.YearTo.HasValue)
        {
            query = query.Where(b => b.FirstPublishedYear <= search.YearTo.Value);
        }

        // Sadece kopyası olanlar
        if (search.OnlyWithCopies == true)
        {
            query = query.Where(b => b.Editions.Any(e => e.Copies.Any()));
        }

        // Sadece müsait olanlar
        if (search.OnlyAvailable == true)
        {
            query = query.Where(b => b.Editions.Any(e => e.Copies.Any(c => c.Status == BookCopyStatus.Available)));
        }

        // Sıralama
        query = search.SortBy?.ToLower() switch
        {
            "author" => search.SortDescending
                ? query.OrderByDescending(b => b.BookAuthors.OrderBy(ba => ba.Order).FirstOrDefault()!.Author!.FirstName)
                : query.OrderBy(b => b.BookAuthors.OrderBy(ba => ba.Order).FirstOrDefault()!.Author!.FirstName),
            "year" => search.SortDescending
                ? query.OrderByDescending(b => b.FirstPublishedYear)
                : query.OrderBy(b => b.FirstPublishedYear),
            "createdat" => search.SortDescending
                ? query.OrderByDescending(b => b.CreatedAt)
                : query.OrderBy(b => b.CreatedAt),
            _ => search.SortDescending
                ? query.OrderByDescending(b => b.Title)
                : query.OrderBy(b => b.Title)
        };

        var totalCount = await query.CountAsync();

        var books = await query
            .Skip((search.Page - 1) * search.PageSize)
            .Take(search.PageSize)
            .ToListAsync();

        var items = books.Select(b => new BookListViewModel
        {
            Id = b.Id,
            Uuid = b.Uuid,
            Title = b.Title,
            Subtitle = b.Subtitle,
            CoverImageUrl = b.CoverImageUrl ?? b.Editions.FirstOrDefault()?.CoverImageUrl,
            PrimaryAuthor = b.PrimaryAuthorName,
            AllAuthors = b.AllAuthorsDisplay,
            PrimaryCategory = b.BookCategories.FirstOrDefault(bc => bc.IsPrimary)?.Category?.Name 
                             ?? b.BookCategories.FirstOrDefault()?.Category?.Name,
            OriginalLanguage = b.OriginalLanguage?.Name,
            FirstPublishedYear = b.FirstPublishedYear,
            SeriesName = b.SeriesName,
            EditionCount = b.Editions.Count,
            TotalCopies = b.Editions.Sum(e => e.Copies.Count),
            AvailableCopies = b.Editions.Sum(e => e.Copies.Count(c => c.Status == BookCopyStatus.Available)),
            IsActive = b.IsActive,
            CreatedAt = b.CreatedAt
        }).ToList();

        var result = new PagedResult<BookListViewModel>
        {
            Items = items,
            TotalCount = totalCount,
            Page = search.Page,
            PageSize = search.PageSize,
            SearchTerm = search.SearchTerm,
            SortBy = search.SortBy,
            SortDescending = search.SortDescending
        };

        // Filtre dropdown'ları için veriler
        await PopulateFilterDropdowns(search);

        return View(result);
    }

    /// <summary>
    /// Yeni kitap formu
    /// </summary>
    public async Task<IActionResult> Create()
    {
        var model = new BookFormViewModel
        {
            FirstEdition = new BookEditionFormViewModel()
        };
        await PopulateFormDropdowns();
        return View(model);
    }

    /// <summary>
    /// Yeni kitap kaydetme
    /// </summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(BookFormViewModel model)
    {
        if (!ModelState.IsValid)
        {
            await PopulateFormDropdowns();
            return View(model);
        }

        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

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
            CreatedByUserId = userId,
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

        TempData["SuccessMessage"] = $"'{book.Title}' kitabı eklendi.";
        return RedirectToAction(nameof(Details), new { id = book.Id });
    }

    /// <summary>
    /// Kitap detay sayfası
    /// </summary>
    public async Task<IActionResult> Details(int id)
    {
        var book = await _context.Books
            .Include(b => b.OriginalLanguage)
            .Include(b => b.BookAuthors).ThenInclude(ba => ba.Author)
            .Include(b => b.BookCategories).ThenInclude(bc => bc.Category)
            .Include(b => b.Editions).ThenInclude(e => e.Publisher)
            .Include(b => b.Editions).ThenInclude(e => e.Language)
            .Include(b => b.Editions).ThenInclude(e => e.Translators).ThenInclude(t => t.Author)
            .Include(b => b.Editions).ThenInclude(e => e.Copies).ThenInclude(c => c.Library)
            .FirstOrDefaultAsync(b => b.Id == id);

        if (book == null) return NotFound();

        // Rol bazlı erişim kontrolü
        if (!User.IsInRole(Roles.SuperAdmin) && !User.IsInRole(Roles.Admin))
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var userLibraryIds = await _context.UserLibraries
                .Where(ul => ul.UserId == userId)
                .Select(ul => ul.LibraryId)
                .ToListAsync();

            var hasAccess = book.Editions.Any(e => e.Copies.Any(c => userLibraryIds.Contains(c.LibraryId)));
            if (!hasAccess)
            {
                return Forbid();
            }
        }

        var viewModel = new BookDetailViewModel
        {
            Id = book.Id,
            Uuid = book.Uuid,
            Title = book.Title,
            OriginalTitle = book.OriginalTitle,
            Subtitle = book.Subtitle,
            Description = book.Description,
            ShortDescription = book.ShortDescription,
            CoverImageUrl = book.CoverImageUrl,
            OriginalLanguage = book.OriginalLanguage?.Name,
            FirstPublishedYear = book.FirstPublishedYear,
            SeriesName = book.SeriesName,
            SeriesOrder = book.SeriesOrder,
            VolumeCount = book.VolumeCount,
            Keywords = book.Keywords,
            Notes = book.Notes,
            IsActive = book.IsActive,
            CreatedAt = book.CreatedAt,
            Authors = book.BookAuthors.OrderBy(ba => ba.Order).Select(ba => new BookAuthorViewModel
            {
                AuthorId = ba.AuthorId,
                AuthorName = ba.Author?.FullName ?? "",
                PhotoUrl = ba.Author?.PhotoUrl,
                Role = ba.Role,
                Order = ba.Order
            }).ToList(),
            Categories = book.BookCategories.Select(bc => new BookCategoryViewModel
            {
                CategoryId = bc.CategoryId,
                CategoryName = bc.Category?.Name ?? "",
                CategoryPath = bc.Category?.FullPath,
                IsPrimary = bc.IsPrimary
            }).ToList(),
            Editions = book.Editions.OrderByDescending(e => e.PublishedYear).Select(e => new BookEditionViewModel
            {
                Id = e.Id,
                Uuid = e.Uuid,
                Isbn13 = e.Isbn13,
                Isbn10 = e.Isbn10,
                Barcode = e.Barcode,
                EditionTitle = e.EditionTitle,
                EditionNumber = e.EditionNumber,
                EditionDescription = e.EditionDescription,
                PublisherName = e.Publisher?.Name,
                PublisherId = e.PublisherId,
                PublishedYear = e.PublishedYear,
                LanguageName = e.Language?.Name,
                LanguageId = e.LanguageId,
                PageCount = e.PageCount,
                BindingType = e.BindingType,
                Dimensions = e.Dimensions,
                Price = e.Price,
                Currency = e.Currency,
                CoverImageUrl = e.CoverImageUrl,
                TranslatorNames = e.Translators.OrderBy(t => t.Order).Select(t => t.Author?.FullName ?? "").ToList(),
                CopyCount = e.Copies.Count,
                AvailableCopyCount = e.Copies.Count(c => c.Status == BookCopyStatus.Available)
            }).ToList()
        };

        return View(viewModel);
    }

    /// <summary>
    /// Kitap düzenleme formu
    /// </summary>
    public async Task<IActionResult> Edit(int id)
    {
        var book = await _context.Books
            .Include(b => b.BookAuthors)
                .ThenInclude(ba => ba.Author)
            .Include(b => b.BookCategories)
            .Include(b => b.Editions)
                .ThenInclude(e => e.Publisher)
            .Include(b => b.Editions)
                .ThenInclude(e => e.Language)
            .FirstOrDefaultAsync(b => b.Id == id);

        if (book == null) return NotFound();

        var model = new BookFormViewModel
        {
            Id = book.Id,
            Title = book.Title,
            OriginalTitle = book.OriginalTitle,
            Subtitle = book.Subtitle,
            Description = book.Description,
            ShortDescription = book.ShortDescription,
            OriginalLanguageId = book.OriginalLanguageId,
            FirstPublishedYear = book.FirstPublishedYear,
            SeriesName = book.SeriesName,
            SeriesOrder = book.SeriesOrder,
            VolumeCount = book.VolumeCount,
            Keywords = book.Keywords,
            Notes = book.Notes,
            CoverImageUrl = book.CoverImageUrl,
            IsActive = book.IsActive,
            Authors = book.BookAuthors.OrderBy(ba => ba.Order).Select(ba => new BookAuthorFormItem
            {
                AuthorId = ba.AuthorId,
                AuthorName = ba.Author != null ? ba.Author.FirstName + (ba.Author.LastName != null ? " " + ba.Author.LastName : "") : "",
                Role = ba.Role,
                Order = ba.Order
            }).ToList(),
            CategoryIds = book.BookCategories.Select(bc => bc.CategoryId).ToList(),
            PrimaryCategoryId = book.BookCategories.FirstOrDefault(bc => bc.IsPrimary)?.CategoryId
        };

        // Pass editions for the Basımlar tab
        ViewBag.Editions = book.Editions.Select(e => new BookEditionViewModel
        {
            Id = e.Id,
            Uuid = e.Uuid,
            Isbn13 = e.Isbn13,
            Isbn10 = e.Isbn10,
            PublisherName = e.Publisher?.Name,
            PublisherId = e.PublisherId,
            PublishedYear = e.PublishedYear,
            LanguageName = e.Language?.Name,
            PageCount = e.PageCount,
            BindingType = e.BindingType,
            CopyCount = e.Copies?.Count ?? 0
        }).ToList();

        await PopulateFormDropdowns();
        return View(model);
    }

    /// <summary>
    /// Kitap güncelleme
    /// </summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, BookFormViewModel model)
    {
        if (id != model.Id) return NotFound();

        if (!ModelState.IsValid)
        {
            await PopulateFormDropdowns();
            return View(model);
        }

        var book = await _context.Books
            .Include(b => b.BookAuthors)
            .Include(b => b.BookCategories)
            .FirstOrDefaultAsync(b => b.Id == id);

        if (book == null) return NotFound();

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

        TempData["SuccessMessage"] = $"'{book.Title}' kitabı güncellendi.";
        return RedirectToAction(nameof(Details), new { id = book.Id });
    }

    /// <summary>
    /// Kitap silme
    /// </summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = $"{Roles.SuperAdmin},{Roles.Admin}")]
    public async Task<IActionResult> Delete(int id)
    {
        var book = await _context.Books
            .Include(b => b.Editions).ThenInclude(e => e.Copies)
            .FirstOrDefaultAsync(b => b.Id == id);

        if (book == null) return NotFound();

        // Ödünç verilmiş kopya kontrolü
        var hasOnLoanCopies = book.Editions.Any(e => e.Copies.Any(c => c.Status == BookCopyStatus.OnLoan));
        if (hasOnLoanCopies)
        {
            TempData["ErrorMessage"] = "Ödünç verilmiş kopyaları olan kitap silinemez.";
            return RedirectToAction(nameof(Details), new { id });
        }

        var bookTitle = book.Title;
        var bookId = book.Id;
        _context.Books.Remove(book);
        await _context.SaveChangesAsync();

        await _activityLog.LogAsync("Book", bookId, bookTitle, ActivityType.Delete, "Kitap silindi");

        TempData["SuccessMessage"] = $"'{bookTitle}' kitabı silindi.";
        return RedirectToAction(nameof(Index));
    }

    // ===== AJAX Endpoints =====

    /// <summary>
    /// AJAX: Kitap arama (autocomplete)
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> Search(string? term, int limit = 10)
    {
        var query = _context.Books.Where(b => b.IsActive);

        if (!string.IsNullOrWhiteSpace(term))
        {
            var search = term.ToLower();
            query = query.Where(b =>
                b.Title.ToLower().Contains(search) ||
                (b.OriginalTitle != null && b.OriginalTitle.ToLower().Contains(search)) ||
                b.BookAuthors.Any(ba => ba.Author != null &&
                    (ba.Author.FirstName.ToLower().Contains(search) ||
                     (ba.Author.LastName != null && ba.Author.LastName.ToLower().Contains(search)))));
        }

        var books = await query
            .Include(b => b.BookAuthors).ThenInclude(ba => ba.Author)
            .OrderBy(b => b.Title)
            .Take(limit)
            .Select(b => new
            {
                id = b.Id,
                title = b.Title,
                author = b.BookAuthors.OrderBy(ba => ba.Order).FirstOrDefault()!.Author!.FirstName + " " +
                         (b.BookAuthors.OrderBy(ba => ba.Order).FirstOrDefault()!.Author!.LastName ?? ""),
                coverUrl = b.CoverImageUrl
            })
            .ToListAsync();

        return Json(books);
    }

    // ===== Helper Methods =====

    private async Task<List<int>> GetCategoryWithDescendantIds(int categoryId)
    {
        var result = new List<int> { categoryId };
        var children = await _context.Categories.Where(c => c.ParentId == categoryId).Select(c => c.Id).ToListAsync();
        foreach (var childId in children)
        {
            result.AddRange(await GetCategoryWithDescendantIds(childId));
        }
        return result;
    }

    private async Task PopulateFilterDropdowns(BookSearchParams search)
    {
        ViewBag.Categories = await _context.Categories
            .Where(c => c.IsActive && c.ParentId == null)
            .OrderBy(c => c.Order).ThenBy(c => c.Name)
            .Select(c => new SelectListItem { Value = c.Id.ToString(), Text = c.Name })
            .ToListAsync();

        ViewBag.Languages = await _context.Languages
            .Where(l => l.IsActive)
            .OrderBy(l => l.Name)
            .Select(l => new SelectListItem { Value = l.Id.ToString(), Text = l.Name })
            .ToListAsync();

        // Admin değilse sadece erişebildiği kütüphaneleri göster
        if (User.IsInRole(Roles.SuperAdmin) || User.IsInRole(Roles.Admin))
        {
            ViewBag.Libraries = await _context.Libraries
                .Where(l => l.IsActive)
                .OrderBy(l => l.Name)
                .Select(l => new SelectListItem { Value = l.Id.ToString(), Text = l.Name })
                .ToListAsync();
        }
        else
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            ViewBag.Libraries = await _context.UserLibraries
                .Where(ul => ul.UserId == userId)
                .Select(ul => new SelectListItem { Value = ul.LibraryId.ToString(), Text = ul.Library!.Name })
                .ToListAsync();
        }

        ViewBag.SearchParams = search;
    }

    private async Task PopulateFormDropdowns()
    {
        ViewBag.Languages = await _context.Languages
            .Where(l => l.IsActive)
            .OrderBy(l => l.Name)
            .Select(l => new SelectListItem { Value = l.Id.ToString(), Text = $"{l.Name} ({l.Code})" })
            .ToListAsync();

        ViewBag.Categories = await GetCategoryTreeForDropdown();

        ViewBag.Publishers = await _context.Publishers
            .Where(p => p.IsActive)
            .OrderBy(p => p.Name)
            .Select(p => new SelectListItem { Value = p.Id.ToString(), Text = p.Name })
            .ToListAsync();

        ViewBag.Authors = await _context.Authors
            .Where(a => a.IsActive)
            .OrderBy(a => a.FirstName).ThenBy(a => a.LastName)
            .Select(a => new SelectListItem 
            { 
                Value = a.Id.ToString(), 
                Text = a.FirstName + (a.LastName != null ? " " + a.LastName : "") 
            })
            .ToListAsync();

        ViewBag.BindingTypes = new List<SelectListItem>
        {
            new() { Value = "Ciltsiz", Text = "Ciltsiz (Karton Kapak)" },
            new() { Value = "Ciltli", Text = "Ciltli (Sert Kapak)" },
            new() { Value = "Spiralli", Text = "Spiralli" },
            new() { Value = "Deri", Text = "Deri Cilt" },
            new() { Value = "Cep Boy", Text = "Cep Boy" }
        };

        ViewBag.AuthorRoles = new List<SelectListItem>
        {
            new() { Value = "Yazar", Text = "Yazar" },
            new() { Value = "Editör", Text = "Editör" },
            new() { Value = "Derleyen", Text = "Derleyen" },
            new() { Value = "Önsöz", Text = "Önsöz Yazarı" }
        };
    }

    private async Task<List<SelectListItem>> GetCategoryTreeForDropdown()
    {
        var categories = await _context.Categories
            .Where(c => c.IsActive)
            .Include(c => c.Parent)
            .OrderBy(c => c.Level).ThenBy(c => c.Order).ThenBy(c => c.Name)
            .ToListAsync();

        return categories.Select(c => new SelectListItem
        {
            Value = c.Id.ToString(),
            Text = new string('—', c.Level) + (c.Level > 0 ? " " : "") + c.Name
        }).ToList();
    }

    #region Edition Management

    /// <summary>
    /// Yeni basım ekleme formu
    /// </summary>
    public async Task<IActionResult> CreateEdition(int bookId)
    {
        var book = await _context.Books.FindAsync(bookId);
        if (book == null) return NotFound();

        ViewBag.BookId = bookId;
        ViewBag.BookTitle = book.Title;
        await PopulateEditionDropdowns();
        return View(new BookEditionFormViewModel { BookId = bookId });
    }

    /// <summary>
    /// Yeni basım kaydetme
    /// </summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateEdition(BookEditionFormViewModel model)
    {
        if (!ModelState.IsValid)
        {
            ViewBag.BookId = model.BookId;
            var book = await _context.Books.FindAsync(model.BookId);
            ViewBag.BookTitle = book?.Title;
            await PopulateEditionDropdowns();
            return View(model);
        }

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
            IsActive = model.IsActive
        };

        _context.Set<BookEdition>().Add(edition);
        await _context.SaveChangesAsync();

        // Add translators
        if (model.TranslatorIds?.Any() == true)
        {
            foreach (var translatorId in model.TranslatorIds)
            {
                _context.Set<EditionTranslator>().Add(new EditionTranslator
                {
                    EditionId = edition.Id,
                    AuthorId = translatorId
                });
            }
            await _context.SaveChangesAsync();
        }

        TempData["Success"] = "Basım başarıyla eklendi.";
        return RedirectToAction("Edit", new { id = model.BookId });
    }

    /// <summary>
    /// Basım düzenleme formu
    /// </summary>
    public async Task<IActionResult> EditEdition(int id)
    {
        var edition = await _context.Set<BookEdition>()
            .Include(e => e.Book)
            .Include(e => e.Translators)
            .FirstOrDefaultAsync(e => e.Id == id);

        if (edition == null) return NotFound();

        var model = new BookEditionFormViewModel
        {
            Id = edition.Id,
            BookId = edition.BookId,
            Isbn10 = edition.Isbn10,
            Isbn13 = edition.Isbn13,
            Barcode = edition.Barcode,
            EditionTitle = edition.EditionTitle,
            EditionNumber = edition.EditionNumber,
            EditionDescription = edition.EditionDescription,
            PublisherId = edition.PublisherId,
            PublishedYear = edition.PublishedYear,
            PublishedMonth = edition.PublishedMonth,
            LanguageId = edition.LanguageId,
            PageCount = edition.PageCount,
            BindingType = edition.BindingType,
            Dimensions = edition.Dimensions,
            WeightGrams = edition.WeightGrams,
            Price = edition.Price,
            Currency = edition.Currency,
            CoverImageUrl = edition.CoverImageUrl,
            Notes = edition.Notes,
            IsActive = edition.IsActive,
            TranslatorIds = edition.Translators.Select(t => t.AuthorId).ToList()
        };

        ViewBag.BookId = edition.BookId;
        ViewBag.BookTitle = edition.Book?.Title;
        await PopulateEditionDropdowns();
        return View("CreateEdition", model);
    }

    /// <summary>
    /// Basım güncelleme
    /// </summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EditEdition(int id, BookEditionFormViewModel model)
    {
        if (id != model.Id) return NotFound();

        if (!ModelState.IsValid)
        {
            ViewBag.BookId = model.BookId;
            var book = await _context.Books.FindAsync(model.BookId);
            ViewBag.BookTitle = book?.Title;
            await PopulateEditionDropdowns();
            return View("CreateEdition", model);
        }

        var edition = await _context.Set<BookEdition>()
            .Include(e => e.Translators)
            .FirstOrDefaultAsync(e => e.Id == id);

        if (edition == null) return NotFound();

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

        // Update translators
        _context.Set<EditionTranslator>().RemoveRange(edition.Translators);
        if (model.TranslatorIds?.Any() == true)
        {
            foreach (var translatorId in model.TranslatorIds)
            {
                _context.Set<EditionTranslator>().Add(new EditionTranslator
                {
                    EditionId = edition.Id,
                    AuthorId = translatorId
                });
            }
        }

        await _context.SaveChangesAsync();
        TempData["Success"] = "Basım başarıyla güncellendi.";
        return RedirectToAction("Edit", new { id = model.BookId });
    }

    /// <summary>
    /// QR kod oluşturma
    /// </summary>
    public async Task<IActionResult> QRCode(int id)
    {
        var edition = await _context.Set<BookEdition>()
            .Include(e => e.Book)
            .FirstOrDefaultAsync(e => e.Id == id);

        if (edition == null) return NotFound();

        ViewBag.Edition = edition;
        ViewBag.BookTitle = edition.Book?.Title;
        return View(edition);
    }

    /// <summary>
    /// Basım detay sayfası
    /// </summary>
    public async Task<IActionResult> EditionDetails(int id)
    {
        var edition = await _context.Set<BookEdition>()
            .Include(e => e.Book)
            .Include(e => e.Publisher)
            .Include(e => e.Language)
            .Include(e => e.Translators)
                .ThenInclude(t => t.Author)
            .Include(e => e.Copies)
                .ThenInclude(c => c.Library)
            .FirstOrDefaultAsync(e => e.Id == id);

        if (edition == null) return NotFound();

        return View(edition);
    }

    /// <summary>
    /// Kopya ekleme formu
    /// </summary>
    public async Task<IActionResult> AddCopy(int editionId)
    {
        var edition = await _context.Set<BookEdition>()
            .Include(e => e.Book)
            .FirstOrDefaultAsync(e => e.Id == editionId);

        if (edition == null) return NotFound();

        ViewBag.EditionId = editionId;
        ViewBag.EditionTitle = edition.Book?.Title + " - " + (edition.Publisher?.Name ?? "Baskı");
        ViewBag.Libraries = await _context.Libraries
            .Where(l => l.IsActive)
            .OrderBy(l => l.Name)
            .Select(l => new SelectListItem { Value = l.Id.ToString(), Text = l.Name })
            .ToListAsync();

        return View(new BookCopyFormViewModel { EditionId = editionId });
    }

    /// <summary>
    /// Kopya kaydetme
    /// </summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddCopy(BookCopyFormViewModel model)
    {
        if (!ModelState.IsValid)
        {
            var edition = await _context.Set<BookEdition>()
                .Include(e => e.Book)
                .FirstOrDefaultAsync(e => e.Id == model.EditionId);
            ViewBag.EditionId = model.EditionId;
            ViewBag.EditionTitle = edition?.Book?.Title;
            ViewBag.Libraries = await _context.Libraries
                .Where(l => l.IsActive)
                .Select(l => new SelectListItem { Value = l.Id.ToString(), Text = l.Name })
                .ToListAsync();
            return View(model);
        }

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
            Status = model.Status,
            Condition = model.Condition,
            ConditionNotes = model.ConditionNotes,
            AcquisitionType = model.AcquisitionType,
            AcquisitionDate = model.AcquisitionDate,
            AcquisitionPrice = model.AcquisitionPrice,
            DonorName = model.DonorName,
            IsLoanable = model.IsLoanable,
            IsReference = model.IsReference,
            Notes = model.Notes,
            IsActive = model.IsActive
        };

        _context.Set<BookCopy>().Add(copy);
        await _context.SaveChangesAsync();

        TempData["Success"] = "Kopya başarıyla eklendi.";
        return RedirectToAction("EditionDetails", new { id = model.EditionId });
    }

    private async Task PopulateEditionDropdowns()
    {
        ViewBag.Languages = await _context.Languages
            .Where(l => l.IsActive)
            .OrderBy(l => l.Name)
            .Select(l => new SelectListItem { Value = l.Id.ToString(), Text = l.Name })
            .ToListAsync();

        ViewBag.BindingTypes = new List<SelectListItem>
        {
            new() { Value = "Karton Kapak", Text = "Karton Kapak" },
            new() { Value = "Ciltli", Text = "Ciltli" },
            new() { Value = "Ciltsiz", Text = "Ciltsiz" },
            new() { Value = "Deri Cilt", Text = "Deri Cilt" },
            new() { Value = "Spiral", Text = "Spiral" }
        };
    }

    #endregion
}

