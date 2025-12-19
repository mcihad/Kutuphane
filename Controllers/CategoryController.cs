using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Kutuphane.Data;
using Kutuphane.Models;
using Kutuphane.Models.ViewModels;
using Kutuphane.Services;

namespace Kutuphane.Controllers;

/// <summary>
/// Kategori yönetimi controller'ı (Tree yapısı destekli)
/// </summary>
[Authorize]
public class CategoryController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly ILogger<CategoryController> _logger;
    private readonly IActivityLogService _activityLog;

    public CategoryController(ApplicationDbContext context, ILogger<CategoryController> logger, IActivityLogService activityLog)
    {
        _context = context;
        _logger = logger;
        _activityLog = activityLog;
    }

    /// <summary>
    /// Kategori listesi (Tree görünümü)
    /// </summary>
    public async Task<IActionResult> Index(PaginationParams pagination)
    {
        var query = _context.Categories
            .Include(c => c.Parent)
            .Include(c => c.Children)
            .Include(c => c.BookCategories)
            .AsQueryable();

        // Arama varsa düz liste göster
        if (!string.IsNullOrWhiteSpace(pagination.SearchTerm))
        {
            var search = pagination.SearchTerm.ToLower();
            query = query.Where(c => c.Name.ToLower().Contains(search) 
                                  || (c.Code != null && c.Code.ToLower().Contains(search))
                                  || (c.Description != null && c.Description.ToLower().Contains(search)));

            var totalCount = await query.CountAsync();
            var items = await query
                .OrderBy(c => c.Name)
                .Skip((pagination.Page - 1) * pagination.PageSize)
                .Take(pagination.PageSize)
                .ToListAsync();

            var flatResult = new PagedResult<CategoryViewModel>
            {
                Items = items.Select(MapToViewModel).ToList(),
                TotalCount = totalCount,
                Page = pagination.Page,
                PageSize = pagination.PageSize,
                SearchTerm = pagination.SearchTerm
            };

            return View("IndexFlat", flatResult);
        }

        // Tree görünümü - sadece kök kategoriler
        var rootCategories = await _context.Categories
            .Where(c => c.ParentId == null)
            .Include(c => c.Children)
                .ThenInclude(c => c.Children)
                    .ThenInclude(c => c.Children)
            .Include(c => c.BookCategories)
            .OrderBy(c => c.Order).ThenBy(c => c.Name)
            .ToListAsync();

        var treeItems = rootCategories.Select(c => MapToViewModelWithChildren(c)).ToList();

        ViewBag.TotalCount = await _context.Categories.CountAsync();
        return View(treeItems);
    }

    /// <summary>
    /// Yeni kategori formu
    /// </summary>
    public async Task<IActionResult> Create(int? parentId = null)
    {
        await PopulateParentDropdown();
        
        var model = new Category();
        if (parentId.HasValue)
        {
            var parent = await _context.Categories.FindAsync(parentId.Value);
            if (parent != null)
            {
                model.ParentId = parentId;
                model.Level = parent.Level + 1;
            }
        }
        
        return View(model);
    }

    /// <summary>
    /// Yeni kategori kaydetme
    /// </summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(Category model)
    {
        if (!ModelState.IsValid)
        {
            await PopulateParentDropdown();
            return View(model);
        }

        // Level hesapla
        if (model.ParentId.HasValue)
        {
            var parent = await _context.Categories.FindAsync(model.ParentId.Value);
            model.Level = parent != null ? parent.Level + 1 : 0;
        }
        else
        {
            model.Level = 0;
        }

        model.CreatedAt = DateTime.UtcNow;
        _context.Categories.Add(model);
        await _context.SaveChangesAsync();

        await _activityLog.LogAsync("Category", model.Id, model.Name, ActivityType.Create, "Yeni kategori eklendi");

        TempData["SuccessMessage"] = $"'{model.Name}' kategorisi eklendi.";
        return RedirectToAction(nameof(Index));
    }

    /// <summary>
    /// Kategori düzenleme formu
    /// </summary>
    public async Task<IActionResult> Edit(int id)
    {
        var category = await _context.Categories.FindAsync(id);
        if (category == null) return NotFound();

        await PopulateParentDropdown(id);
        return View(category);
    }

    /// <summary>
    /// Kategori güncelleme
    /// </summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, Category model)
    {
        if (id != model.Id) return NotFound();

        if (!ModelState.IsValid)
        {
            await PopulateParentDropdown(id);
            return View(model);
        }

        // Kendini üst kategori olarak seçemez
        if (model.ParentId == id)
        {
            ModelState.AddModelError("ParentId", "Kategori kendisinin üst kategorisi olamaz.");
            await PopulateParentDropdown(id);
            return View(model);
        }

        var category = await _context.Categories.FindAsync(id);
        if (category == null) return NotFound();

        // Level hesapla
        if (model.ParentId.HasValue)
        {
            var parent = await _context.Categories.FindAsync(model.ParentId.Value);
            category.Level = parent != null ? parent.Level + 1 : 0;
        }
        else
        {
            category.Level = 0;
        }

        category.Name = model.Name;
        category.Code = model.Code;
        category.Description = model.Description;
        category.Icon = model.Icon;
        category.Color = model.Color;
        category.ParentId = model.ParentId;
        category.Order = model.Order;
        category.IsActive = model.IsActive;

        await _context.SaveChangesAsync();

        // Alt kategorilerin level'larını güncelle
        await UpdateChildLevels(category.Id, category.Level);

        await _activityLog.LogAsync("Category", category.Id, category.Name, ActivityType.Update, "Kategori güncellendi");

        TempData["SuccessMessage"] = $"'{category.Name}' kategorisi güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    /// <summary>
    /// Kategori silme
    /// </summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var category = await _context.Categories
            .Include(c => c.Children)
            .Include(c => c.BookCategories)
            .FirstOrDefaultAsync(c => c.Id == id);

        if (category == null) return NotFound();

        // Bağlı veri kontrolü
        if (category.Children.Any())
        {
            TempData["ErrorMessage"] = "Alt kategorileri olan bir kategori silinemez. Önce alt kategorileri silin.";
            return RedirectToAction(nameof(Index));
        }

        if (category.BookCategories.Any())
        {
            TempData["ErrorMessage"] = "Bu kategori kullanımda olduğu için silinemez.";
            return RedirectToAction(nameof(Index));
        }

        var categoryName = category.Name;
        var categoryId = category.Id;
        _context.Categories.Remove(category);
        await _context.SaveChangesAsync();

        await _activityLog.LogAsync("Category", categoryId, categoryName, ActivityType.Delete, "Kategori silindi");

        TempData["SuccessMessage"] = $"'{categoryName}' kategorisi silindi.";
        return RedirectToAction(nameof(Index));
    }

    /// <summary>
    /// AJAX: Dropdown için kategori listesi (Tree yapısında)
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> GetSelectList(string? term, int? excludeId = null)
    {
        var query = _context.Categories.Where(c => c.IsActive);

        if (excludeId.HasValue)
        {
            query = query.Where(c => c.Id != excludeId.Value);
        }

        if (!string.IsNullOrWhiteSpace(term))
        {
            var search = term.ToLower();
            query = query.Where(c => c.Name.ToLower().Contains(search));
        }

        var categories = await query
            .Include(c => c.Parent)
            .OrderBy(c => c.Level).ThenBy(c => c.Order).ThenBy(c => c.Name)
            .Take(100)
            .ToListAsync();

        var items = categories.Select(c => new SelectItemViewModel
        {
            Id = c.Id,
            Text = c.FullPath,
            Description = c.Code
        }).ToList();

        return Json(ApiResponse<List<SelectItemViewModel>>.Ok(items));
    }

    /// <summary>
    /// AJAX: Modal içinde hızlı ekleme
    /// </summary>
    [HttpPost]
    public async Task<IActionResult> QuickCreate([FromBody] Category model)
    {
        if (string.IsNullOrWhiteSpace(model.Name))
            return Json(ApiResponse<SelectItemViewModel>.Error("Kategori adı zorunludur."));

        if (model.ParentId.HasValue)
        {
            var parent = await _context.Categories.FindAsync(model.ParentId.Value);
            model.Level = parent != null ? parent.Level + 1 : 0;
        }

        model.IsActive = true;
        model.CreatedAt = DateTime.UtcNow;
        _context.Categories.Add(model);
        await _context.SaveChangesAsync();

        var result = new SelectItemViewModel
        {
            Id = model.Id,
            Text = model.Name,
            Description = model.Code
        };

        return Json(ApiResponse<SelectItemViewModel>.Ok(result, "Kategori eklendi."));
    }

    private async Task PopulateParentDropdown(int? excludeId = null)
    {
        var query = _context.Categories.Where(c => c.IsActive);
        
        if (excludeId.HasValue)
        {
            // Kendisi ve alt kategorilerini hariç tut
            var excludeIds = await GetDescendantIds(excludeId.Value);
            excludeIds.Add(excludeId.Value);
            query = query.Where(c => !excludeIds.Contains(c.Id));
        }

        var categories = await query
            .Include(c => c.Parent)
            .OrderBy(c => c.Level).ThenBy(c => c.Order).ThenBy(c => c.Name)
            .ToListAsync();

        var items = categories.Select(c => new SelectListItem
        {
            Value = c.Id.ToString(),
            Text = new string('—', c.Level) + (c.Level > 0 ? " " : "") + c.Name
        }).ToList();

        items.Insert(0, new SelectListItem { Value = "", Text = "Üst Kategori Yok (Kök)" });

        ViewBag.ParentCategories = items;
    }

    private async Task<List<int>> GetDescendantIds(int parentId)
    {
        var result = new List<int>();
        var children = await _context.Categories.Where(c => c.ParentId == parentId).Select(c => c.Id).ToListAsync();
        
        foreach (var childId in children)
        {
            result.Add(childId);
            result.AddRange(await GetDescendantIds(childId));
        }
        
        return result;
    }

    private async Task UpdateChildLevels(int parentId, int parentLevel)
    {
        var children = await _context.Categories.Where(c => c.ParentId == parentId).ToListAsync();
        foreach (var child in children)
        {
            child.Level = parentLevel + 1;
            await UpdateChildLevels(child.Id, child.Level);
        }
        await _context.SaveChangesAsync();
    }

    private CategoryViewModel MapToViewModel(Category c)
    {
        return new CategoryViewModel
        {
            Id = c.Id,
            Name = c.Name,
            Code = c.Code,
            Description = c.Description,
            Icon = c.Icon,
            Color = c.Color,
            ParentId = c.ParentId,
            ParentName = c.Parent?.Name,
            Level = c.Level,
            Order = c.Order,
            IsActive = c.IsActive,
            BookCount = c.BookCategories?.Count ?? 0,
            ChildCount = c.Children?.Count ?? 0,
            FullPath = c.FullPath,
            CreatedAt = c.CreatedAt
        };
    }

    private CategoryViewModel MapToViewModelWithChildren(Category c)
    {
        var vm = MapToViewModel(c);
        vm.Children = c.Children?.OrderBy(ch => ch.Order).ThenBy(ch => ch.Name)
            .Select(MapToViewModelWithChildren).ToList() ?? new List<CategoryViewModel>();
        return vm;
    }
}
