using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Kutuphane.Data;
using Kutuphane.Models;
using Kutuphane.Models.ViewModels;
using Kutuphane.Services;

namespace Kutuphane.Controllers;

/// <summary>
/// Yayınevi yönetimi controller'ı
/// </summary>
[Authorize]
public class PublisherController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly ILogger<PublisherController> _logger;
    private readonly IActivityLogService _activityLog;

    public PublisherController(ApplicationDbContext context, ILogger<PublisherController> logger, IActivityLogService activityLog)
    {
        _context = context;
        _logger = logger;
        _activityLog = activityLog;
    }

    /// <summary>
    /// Yayınevi listesi
    /// </summary>
    public async Task<IActionResult> Index(PaginationParams pagination)
    {
        var query = _context.Publishers.AsQueryable();

        // Arama
        if (!string.IsNullOrWhiteSpace(pagination.SearchTerm))
        {
            var search = pagination.SearchTerm.ToLower();
            query = query.Where(p => p.Name.ToLower().Contains(search) 
                                  || (p.ShortName != null && p.ShortName.ToLower().Contains(search))
                                  || (p.Country != null && p.Country.ToLower().Contains(search))
                                  || (p.City != null && p.City.ToLower().Contains(search)));
        }

        // Sıralama
        query = pagination.SortBy?.ToLower() switch
        {
            "shortname" => pagination.SortDescending ? query.OrderByDescending(p => p.ShortName) : query.OrderBy(p => p.ShortName),
            "country" => pagination.SortDescending ? query.OrderByDescending(p => p.Country) : query.OrderBy(p => p.Country),
            "foundedyear" => pagination.SortDescending ? query.OrderByDescending(p => p.FoundedYear) : query.OrderBy(p => p.FoundedYear),
            "createdat" => pagination.SortDescending ? query.OrderByDescending(p => p.CreatedAt) : query.OrderBy(p => p.CreatedAt),
            _ => pagination.SortDescending ? query.OrderByDescending(p => p.Name) : query.OrderBy(p => p.Name)
        };

        var totalCount = await query.CountAsync();

        var items = await query
            .Skip((pagination.Page - 1) * pagination.PageSize)
            .Take(pagination.PageSize)
            .Select(p => new PublisherViewModel
            {
                Id = p.Id,
                Name = p.Name,
                ShortName = p.ShortName,
                Country = p.Country,
                City = p.City,
                FoundedYear = p.FoundedYear,
                Website = p.Website,
                LogoUrl = p.LogoUrl,
                IsActive = p.IsActive,
                BookCount = p.BookEditions.Count,
                CreatedAt = p.CreatedAt
            })
            .ToListAsync();

        var result = new PagedResult<PublisherViewModel>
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
    /// Yeni yayınevi formu
    /// </summary>
    public IActionResult Create()
    {
        return View(new Publisher());
    }

    /// <summary>
    /// Yeni yayınevi kaydetme
    /// </summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(Publisher model)
    {
        if (!ModelState.IsValid)
            return View(model);

        model.CreatedAt = DateTime.UtcNow;
        _context.Publishers.Add(model);
        await _context.SaveChangesAsync();

        await _activityLog.LogAsync("Publisher", model.Id, model.Name, ActivityType.Create, "Yeni yayınevi eklendi");

        TempData["SuccessMessage"] = $"'{model.Name}' yayınevi eklendi.";
        return RedirectToAction(nameof(Index));
    }

    /// <summary>
    /// Yayınevi düzenleme formu
    /// </summary>
    public async Task<IActionResult> Edit(int id)
    {
        var publisher = await _context.Publishers.FindAsync(id);
        if (publisher == null) return NotFound();
        return View(publisher);
    }

    /// <summary>
    /// Yayınevi güncelleme
    /// </summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, Publisher model)
    {
        if (id != model.Id) return NotFound();

        if (!ModelState.IsValid)
            return View(model);

        var publisher = await _context.Publishers.FindAsync(id);
        if (publisher == null) return NotFound();

        publisher.Name = model.Name;
        publisher.ShortName = model.ShortName;
        publisher.Description = model.Description;
        publisher.FoundedYear = model.FoundedYear;
        publisher.Country = model.Country;
        publisher.City = model.City;
        publisher.Address = model.Address;
        publisher.Phone = model.Phone;
        publisher.Email = model.Email;
        publisher.Website = model.Website;
        publisher.LogoUrl = model.LogoUrl;
        publisher.IsActive = model.IsActive;

        await _context.SaveChangesAsync();

        await _activityLog.LogAsync("Publisher", publisher.Id, publisher.Name, ActivityType.Update, "Yayınevi güncellendi");

        TempData["SuccessMessage"] = $"'{publisher.Name}' yayınevi güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    /// <summary>
    /// Yayınevi detayı
    /// </summary>
    public async Task<IActionResult> Details(int id)
    {
        var publisher = await _context.Publishers
            .Include(p => p.BookEditions)
                .ThenInclude(e => e.Book)
            .FirstOrDefaultAsync(p => p.Id == id);

        if (publisher == null) return NotFound();

        return View(publisher);
    }

    /// <summary>
    /// Yayınevi silme
    /// </summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var publisher = await _context.Publishers
            .Include(p => p.BookEditions)
            .FirstOrDefaultAsync(p => p.Id == id);

        if (publisher == null) return NotFound();

        // Bağlı veri kontrolü
        if (publisher.BookEditions.Any())
        {
            TempData["ErrorMessage"] = "Bu yayınevi kullanımda olduğu için silinemez.";
            return RedirectToAction(nameof(Index));
        }

        var publisherName = publisher.Name;
        var publisherId = publisher.Id;
        _context.Publishers.Remove(publisher);
        await _context.SaveChangesAsync();

        await _activityLog.LogAsync("Publisher", publisherId, publisherName, ActivityType.Delete, "Yayınevi silindi");

        TempData["SuccessMessage"] = $"'{publisherName}' yayınevi silindi.";
        return RedirectToAction(nameof(Index));
    }

    /// <summary>
    /// AJAX: Dropdown için yayınevi listesi
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> GetSelectList(string? term)
    {
        var query = _context.Publishers.Where(p => p.IsActive);

        if (!string.IsNullOrWhiteSpace(term))
        {
            var search = term.ToLower();
            query = query.Where(p => p.Name.ToLower().Contains(search) 
                                  || (p.ShortName != null && p.ShortName.ToLower().Contains(search)));
        }

        var items = await query
            .OrderBy(p => p.Name)
            .Take(50)
            .Select(p => new SelectItemViewModel
            {
                Id = p.Id,
                Text = p.Name,
                Description = p.City != null && p.Country != null ? $"{p.City}, {p.Country}" : p.Country
            })
            .ToListAsync();

        return Json(ApiResponse<List<SelectItemViewModel>>.Ok(items));
    }

    /// <summary>
    /// AJAX: Modal içinde hızlı ekleme
    /// </summary>
    [HttpPost]
    public async Task<IActionResult> QuickCreate([FromBody] Publisher model)
    {
        if (string.IsNullOrWhiteSpace(model.Name))
            return Json(ApiResponse<SelectItemViewModel>.Error("Yayınevi adı zorunludur."));

        model.IsActive = true;
        model.CreatedAt = DateTime.UtcNow;
        _context.Publishers.Add(model);
        await _context.SaveChangesAsync();

        var result = new SelectItemViewModel
        {
            Id = model.Id,
            Text = model.Name,
            Description = model.City != null && model.Country != null ? $"{model.City}, {model.Country}" : model.Country
        };

        return Json(ApiResponse<SelectItemViewModel>.Ok(result, "Yayınevi eklendi."));
    }
}
