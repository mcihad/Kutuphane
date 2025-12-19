using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Kutuphane.Models;
using Kutuphane.Services;

namespace Kutuphane.Controllers;

/// <summary>
/// İşlem geçmişi yönetimi
/// </summary>
[Authorize(Roles = "SuperAdmin,Admin")]
public class ActivityLogController : Controller
{
    private readonly IActivityLogService _activityLogService;

    public ActivityLogController(IActivityLogService activityLogService)
    {
        _activityLogService = activityLogService;
    }

    /// <summary>
    /// İşlem geçmişi listesi
    /// </summary>
    public async Task<IActionResult> Index(
        string? entityType, 
        string? search,
        DateTime? fromDate,
        DateTime? toDate,
        int page = 1)
    {
        var (items, totalCount) = await _activityLogService.GetLogsAsync(
            entityType: entityType,
            search: search,
            fromDate: fromDate,
            toDate: toDate,
            page: page,
            pageSize: 50);

        ViewBag.EntityType = entityType;
        ViewBag.Search = search;
        ViewBag.FromDate = fromDate?.ToString("yyyy-MM-dd");
        ViewBag.ToDate = toDate?.ToString("yyyy-MM-dd");
        ViewBag.Page = page;
        ViewBag.TotalCount = totalCount;
        ViewBag.TotalPages = (int)Math.Ceiling(totalCount / 50.0);

        ViewBag.EntityTypes = new List<SelectListItem>
        {
            new("Tümü", ""),
            new("Kitap", "Book", entityType == "Book"),
            new("Baskı", "BookEdition", entityType == "BookEdition"),
            new("Kullanıcı", "User", entityType == "User"),
            new("Üye", "Member", entityType == "Member"),
            new("Yazar", "Author", entityType == "Author"),
            new("Yayınevi", "Publisher", entityType == "Publisher"),
            new("Kategori", "Category", entityType == "Category"),
            new("Dil", "Language", entityType == "Language"),
            new("Kütüphane", "Library", entityType == "Library"),
            new("Ödünç", "Loan", entityType == "Loan")
        };

        return View(items);
    }

    /// <summary>
    /// Belirli bir varlığın işlem geçmişi (JSON API)
    /// </summary>
    public async Task<IActionResult> GetEntityLogs(string entityType, int entityId, int limit = 10)
    {
        var logs = await _activityLogService.GetEntityLogsAsync(entityType, entityId, limit);
        
        var result = logs.Select(log => new
        {
            id = log.Id,
            action = (int)log.Action,
            actionDisplay = log.ActionDisplay,
            entityType = log.EntityType,
            entityTypeDisplay = log.EntityTypeDisplay,
            entityId = log.EntityId,
            entityName = log.EntityName,
            description = log.Description,
            createdAt = log.CreatedAt,
            user = log.User != null ? new { fullName = log.User.FullName } : null
        });
        
        return Json(new { success = true, data = result });
    }
}
