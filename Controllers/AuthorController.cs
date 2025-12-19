using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Kutuphane.Data;
using Kutuphane.Models;
using Kutuphane.Models.ViewModels;
using Kutuphane.Services;

namespace Kutuphane.Controllers;

/// <summary>
/// Yazar yönetimi controller'ı
/// </summary>
[Authorize]
public class AuthorController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly ILogger<AuthorController> _logger;
    private readonly IActivityLogService _activityLog;

    public AuthorController(ApplicationDbContext context, ILogger<AuthorController> logger, IActivityLogService activityLog)
    {
        _context = context;
        _logger = logger;
        _activityLog = activityLog;
    }

    /// <summary>
    /// Yazar listesi
    /// </summary>
    public async Task<IActionResult> Index(PaginationParams pagination)
    {
        var query = _context.Authors.AsQueryable();

        // Arama
        if (!string.IsNullOrWhiteSpace(pagination.SearchTerm))
        {
            var search = pagination.SearchTerm.ToLower();
            query = query.Where(a => a.FirstName.ToLower().Contains(search) 
                                  || (a.LastName != null && a.LastName.ToLower().Contains(search))
                                  || (a.Nationality != null && a.Nationality.ToLower().Contains(search)));
        }

        // Sıralama
        query = pagination.SortBy?.ToLower() switch
        {
            "firstname" => pagination.SortDescending ? query.OrderByDescending(a => a.FirstName) : query.OrderBy(a => a.FirstName),
            "lastname" => pagination.SortDescending ? query.OrderByDescending(a => a.LastName) : query.OrderBy(a => a.LastName),
            "nationality" => pagination.SortDescending ? query.OrderByDescending(a => a.Nationality) : query.OrderBy(a => a.Nationality),
            "createdat" => pagination.SortDescending ? query.OrderByDescending(a => a.CreatedAt) : query.OrderBy(a => a.CreatedAt),
            _ => pagination.SortDescending 
                ? query.OrderByDescending(a => a.FirstName).ThenByDescending(a => a.LastName) 
                : query.OrderBy(a => a.FirstName).ThenBy(a => a.LastName)
        };

        var totalCount = await query.CountAsync();

        var items = await query
            .Skip((pagination.Page - 1) * pagination.PageSize)
            .Take(pagination.PageSize)
            .Select(a => new AuthorViewModel
            {
                Id = a.Id,
                FirstName = a.FirstName,
                LastName = a.LastName,
                FullName = a.FirstName + (a.LastName != null ? " " + a.LastName : ""),
                Nationality = a.Nationality,
                BirthDate = a.BirthDate,
                DeathDate = a.DeathDate,
                PhotoUrl = a.PhotoUrl,
                IsActive = a.IsActive,
                BookCount = a.BookAuthors.Count,
                CreatedAt = a.CreatedAt
            })
            .ToListAsync();

        var result = new PagedResult<AuthorViewModel>
        {
            Items = items,
            TotalCount = totalCount,
            Page = pagination.Page,
            PageSize = pagination.PageSize,
            SearchTerm = pagination.SearchTerm,
            SortBy = pagination.SortBy,
            SortDescending = pagination.SortDescending
        };

        return View(result);
    }

    /// <summary>
    /// Yeni yazar formu
    /// </summary>
    public IActionResult Create()
    {
        return View(new Author());
    }

    /// <summary>
    /// Yeni yazar kaydetme
    /// </summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(Author model)
    {
        if (!ModelState.IsValid)
            return View(model);

        model.CreatedAt = DateTime.UtcNow;
        _context.Authors.Add(model);
        await _context.SaveChangesAsync();

        await _activityLog.LogAsync("Author", model.Id, model.FullName, ActivityType.Create, "Yeni yazar eklendi");

        TempData["SuccessMessage"] = $"'{model.FullName}' yazarı eklendi.";
        return RedirectToAction(nameof(Index));
    }

    /// <summary>
    /// Yazar düzenleme formu
    /// </summary>
    public async Task<IActionResult> Edit(int id)
    {
        var author = await _context.Authors.FindAsync(id);
        if (author == null) return NotFound();
        return View(author);
    }

    /// <summary>
    /// Yazar güncelleme
    /// </summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, Author model)
    {
        if (id != model.Id) return NotFound();

        if (!ModelState.IsValid)
            return View(model);

        var author = await _context.Authors.FindAsync(id);
        if (author == null) return NotFound();

        author.FirstName = model.FirstName;
        author.LastName = model.LastName;
        author.BirthDate = model.BirthDate;
        author.DeathDate = model.DeathDate;
        author.BirthPlace = model.BirthPlace;
        author.Nationality = model.Nationality;
        author.Biography = model.Biography;
        author.PhotoUrl = model.PhotoUrl;
        author.Website = model.Website;
        author.IsActive = model.IsActive;

        await _context.SaveChangesAsync();

        await _activityLog.LogAsync("Author", author.Id, author.FullName, ActivityType.Update, "Yazar güncellendi");

        TempData["SuccessMessage"] = $"'{author.FullName}' yazarı güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    /// <summary>
    /// Yazar detayı
    /// </summary>
    public async Task<IActionResult> Details(int id)
    {
        var author = await _context.Authors
            .Include(a => a.BookAuthors)
                .ThenInclude(ba => ba.Book)
            .FirstOrDefaultAsync(a => a.Id == id);

        if (author == null) return NotFound();

        return View(author);
    }

    /// <summary>
    /// Yazar silme
    /// </summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var author = await _context.Authors
            .Include(a => a.BookAuthors)
            .FirstOrDefaultAsync(a => a.Id == id);

        if (author == null) return NotFound();

        // Bağlı veri kontrolü
        if (author.BookAuthors.Any())
        {
            TempData["ErrorMessage"] = "Bu yazar kullanımda olduğu için silinemez.";
            return RedirectToAction(nameof(Index));
        }

        var authorName = author.FullName;
        var authorId = author.Id;
        _context.Authors.Remove(author);
        await _context.SaveChangesAsync();

        await _activityLog.LogAsync("Author", authorId, authorName, ActivityType.Delete, "Yazar silindi");

        TempData["SuccessMessage"] = $"'{authorName}' yazarı silindi.";
        return RedirectToAction(nameof(Index));
    }

    /// <summary>
    /// AJAX: Dropdown için yazar listesi
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> GetSelectList(string? term)
    {
        var query = _context.Authors.Where(a => a.IsActive);

        if (!string.IsNullOrWhiteSpace(term))
        {
            var search = term.ToLower();
            query = query.Where(a => a.FirstName.ToLower().Contains(search) 
                                  || (a.LastName != null && a.LastName.ToLower().Contains(search)));
        }

        var items = await query
            .OrderBy(a => a.FirstName).ThenBy(a => a.LastName)
            .Take(50)
            .Select(a => new SelectItemViewModel
            {
                Id = a.Id,
                Text = a.FirstName + (a.LastName != null ? " " + a.LastName : ""),
                Description = a.Nationality
            })
            .ToListAsync();

        return Json(ApiResponse<List<SelectItemViewModel>>.Ok(items));
    }

    /// <summary>
    /// AJAX: Modal içinde hızlı ekleme
    /// </summary>
    [HttpPost]
    public async Task<IActionResult> QuickCreate([FromBody] Author model)
    {
        if (string.IsNullOrWhiteSpace(model.FirstName))
            return Json(ApiResponse<SelectItemViewModel>.Error("Yazar adı zorunludur."));

        model.IsActive = true;
        model.CreatedAt = DateTime.UtcNow;
        _context.Authors.Add(model);
        await _context.SaveChangesAsync();

        var result = new SelectItemViewModel
        {
            Id = model.Id,
            Text = model.FullName,
            Description = model.Nationality
        };

        return Json(ApiResponse<SelectItemViewModel>.Ok(result, "Yazar eklendi."));
    }
}
