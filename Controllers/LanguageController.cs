using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Kutuphane.Data;
using Kutuphane.Models;
using Kutuphane.Models.ViewModels;
using Kutuphane.Services;

namespace Kutuphane.Controllers;

/// <summary>
/// Dil yönetimi controller'ı
/// </summary>
[Authorize]
public class LanguageController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly ILogger<LanguageController> _logger;
    private readonly IActivityLogService _activityLog;

    public LanguageController(ApplicationDbContext context, ILogger<LanguageController> logger, IActivityLogService activityLog)
    {
        _context = context;
        _logger = logger;
        _activityLog = activityLog;
    }

    /// <summary>
    /// Dil listesi
    /// </summary>
    public async Task<IActionResult> Index(PaginationParams pagination)
    {
        var query = _context.Languages.AsQueryable();

        // Arama
        if (!string.IsNullOrWhiteSpace(pagination.SearchTerm))
        {
            var search = pagination.SearchTerm.ToLower();
            query = query.Where(l => l.Name.ToLower().Contains(search) 
                                  || l.Code.ToLower().Contains(search)
                                  || (l.NativeName != null && l.NativeName.ToLower().Contains(search)));
        }

        // Sıralama
        query = pagination.SortBy?.ToLower() switch
        {
            "code" => pagination.SortDescending ? query.OrderByDescending(l => l.Code) : query.OrderBy(l => l.Code),
            "createdat" => pagination.SortDescending ? query.OrderByDescending(l => l.CreatedAt) : query.OrderBy(l => l.CreatedAt),
            _ => pagination.SortDescending ? query.OrderByDescending(l => l.Name) : query.OrderBy(l => l.Name)
        };

        var totalCount = await query.CountAsync();

        var items = await query
            .Skip((pagination.Page - 1) * pagination.PageSize)
            .Take(pagination.PageSize)
            .Select(l => new LanguageViewModel
            {
                Id = l.Id,
                Name = l.Name,
                Code = l.Code,
                NativeName = l.NativeName,
                IsActive = l.IsActive,
                BookCount = l.OriginalBooks.Count + l.TranslatedEditions.Count,
                CreatedAt = l.CreatedAt
            })
            .ToListAsync();

        var result = new PagedResult<LanguageViewModel>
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
    /// Yeni dil formu
    /// </summary>
    public IActionResult Create()
    {
        return View(new Language());
    }

    /// <summary>
    /// Yeni dil kaydetme
    /// </summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(Language model)
    {
        if (!ModelState.IsValid)
            return View(model);

        if (await _context.Languages.AnyAsync(l => l.Code == model.Code))
        {
            ModelState.AddModelError("Code", "Bu dil kodu zaten kullanılıyor.");
            return View(model);
        }

        model.CreatedAt = DateTime.UtcNow;
        _context.Languages.Add(model);
        await _context.SaveChangesAsync();

        await _activityLog.LogAsync("Language", model.Id, model.Name, ActivityType.Create, "Yeni dil eklendi");

        TempData["SuccessMessage"] = $"'{model.Name}' dili eklendi.";
        return RedirectToAction(nameof(Index));
    }

    /// <summary>
    /// Dil düzenleme formu
    /// </summary>
    public async Task<IActionResult> Edit(int id)
    {
        var language = await _context.Languages.FindAsync(id);
        if (language == null) return NotFound();
        return View(language);
    }

    /// <summary>
    /// Dil güncelleme
    /// </summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, Language model)
    {
        if (id != model.Id) return NotFound();

        if (!ModelState.IsValid)
            return View(model);

        if (await _context.Languages.AnyAsync(l => l.Code == model.Code && l.Id != id))
        {
            ModelState.AddModelError("Code", "Bu dil kodu zaten kullanılıyor.");
            return View(model);
        }

        var language = await _context.Languages.FindAsync(id);
        if (language == null) return NotFound();

        language.Name = model.Name;
        language.Code = model.Code;
        language.NativeName = model.NativeName;
        language.IsActive = model.IsActive;

        await _context.SaveChangesAsync();

        await _activityLog.LogAsync("Language", language.Id, language.Name, ActivityType.Update, "Dil güncellendi");

        TempData["SuccessMessage"] = $"'{language.Name}' dili güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    /// <summary>
    /// Dil silme
    /// </summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var language = await _context.Languages
            .Include(l => l.OriginalBooks)
            .Include(l => l.TranslatedEditions)
            .FirstOrDefaultAsync(l => l.Id == id);

        if (language == null) return NotFound();

        // Bağlı veri kontrolü
        if (language.OriginalBooks.Any() || language.TranslatedEditions.Any())
        {
            TempData["ErrorMessage"] = "Bu dil kullanımda olduğu için silinemez.";
            return RedirectToAction(nameof(Index));
        }

        var languageName = language.Name;
        var languageId = language.Id;
        _context.Languages.Remove(language);
        await _context.SaveChangesAsync();

        await _activityLog.LogAsync("Language", languageId, languageName, ActivityType.Delete, "Dil silindi");

        TempData["SuccessMessage"] = $"'{languageName}' dili silindi.";
        return RedirectToAction(nameof(Index));
    }

    /// <summary>
    /// AJAX: Dropdown için dil listesi
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> GetSelectList(string? term)
    {
        var query = _context.Languages.Where(l => l.IsActive);

        if (!string.IsNullOrWhiteSpace(term))
        {
            var search = term.ToLower();
            query = query.Where(l => l.Name.ToLower().Contains(search) || l.Code.ToLower().Contains(search));
        }

        var items = await query
            .OrderBy(l => l.Name)
            .Take(50)
            .Select(l => new SelectItemViewModel
            {
                Id = l.Id,
                Text = $"{l.Name} ({l.Code})"
            })
            .ToListAsync();

        return Json(ApiResponse<List<SelectItemViewModel>>.Ok(items));
    }

    /// <summary>
    /// AJAX: Modal içinde hızlı ekleme
    /// </summary>
    [HttpPost]
    public async Task<IActionResult> QuickCreate([FromBody] Language model)
    {
        if (string.IsNullOrWhiteSpace(model.Name) || string.IsNullOrWhiteSpace(model.Code))
            return Json(ApiResponse<SelectItemViewModel>.Error("Ad ve kod zorunludur."));

        if (await _context.Languages.AnyAsync(l => l.Code == model.Code))
            return Json(ApiResponse<SelectItemViewModel>.Error("Bu dil kodu zaten kullanılıyor."));

        model.IsActive = true;
        model.CreatedAt = DateTime.UtcNow;
        _context.Languages.Add(model);
        await _context.SaveChangesAsync();

        var result = new SelectItemViewModel
        {
            Id = model.Id,
            Text = $"{model.Name} ({model.Code})"
        };

        return Json(ApiResponse<SelectItemViewModel>.Ok(result, "Dil eklendi."));
    }
}
