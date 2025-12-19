using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Kutuphane.Data;
using Kutuphane.Models;

namespace Kutuphane.Services;

/// <summary>
/// İşlem geçmişi servisi
/// </summary>
public class ActivityLogService : IActivityLogService
{
    private readonly ApplicationDbContext _context;
    private readonly IHttpContextAccessor _httpContextAccessor;

    public ActivityLogService(
        ApplicationDbContext context,
        IHttpContextAccessor httpContextAccessor)
    {
        _context = context;
        _httpContextAccessor = httpContextAccessor;
    }

    public async Task LogAsync(string entityType, int? entityId, string? entityName,
                               ActivityType action, string? description = null)
    {
        try
        {
            var httpContext = _httpContextAccessor.HttpContext;
            if (httpContext == null) return;

            // ClaimsPrincipal'dan userId al
            var userId = httpContext.User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;

            var log = new ActivityLog
            {
                UserId = userId,
                EntityType = entityType,
                EntityId = entityId,
                EntityName = entityName,
                Action = action,
                Description = description,
                CreatedAt = DateTime.UtcNow,
                IpAddress = httpContext.Connection.RemoteIpAddress?.ToString(),
                UserAgent = httpContext.Request.Headers["User-Agent"].ToString()
            };

            _context.ActivityLogs.Add(log);
            await _context.SaveChangesAsync();
        }
        catch (Exception ex)
        {
            // Loglama hatası uygulamayı durdurmaz
            System.Diagnostics.Debug.WriteLine($"ActivityLog error: {ex.Message}");
        }
    }

    public async Task<(List<ActivityLog> Items, int TotalCount)> GetLogsAsync(
        string? entityType = null,
        int? entityId = null,
        string? userId = null,
        string? search = null,
        DateTime? fromDate = null,
        DateTime? toDate = null,
        int page = 1,
        int pageSize = 50)
    {
        var query = _context.ActivityLogs.AsQueryable();

        if (!string.IsNullOrEmpty(entityType))
            query = query.Where(a => a.EntityType == entityType);

        if (entityId.HasValue)
            query = query.Where(a => a.EntityId == entityId);

        if (!string.IsNullOrEmpty(userId))
            query = query.Where(a => a.UserId == userId);

        if (!string.IsNullOrEmpty(search))
        {
            search = search.ToLower();
            query = query.Where(a =>
                (a.EntityName != null && a.EntityName.ToLower().Contains(search)) ||
                (a.Description != null && a.Description.ToLower().Contains(search)));
        }

        if (fromDate.HasValue)
            query = query.Where(a => a.CreatedAt >= fromDate.Value);

        if (toDate.HasValue)
            query = query.Where(a => a.CreatedAt <= toDate.Value.AddDays(1));

        var totalCount = await query.CountAsync();

        var items = await query
            .OrderByDescending(a => a.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        // User bilgilerini manuel olarak doldur
        var userIds = items.Where(a => !string.IsNullOrEmpty(a.UserId)).Select(a => a.UserId!).Distinct().ToList();
        var users = await _context.Users.Where(u => userIds.Contains(u.Id)).ToDictionaryAsync(u => u.Id);
        
        foreach (var item in items)
        {
            if (!string.IsNullOrEmpty(item.UserId) && users.TryGetValue(item.UserId, out var user))
            {
                item.User = user;
            }
        }

        return (items, totalCount);
    }

    public async Task<List<ActivityLog>> GetEntityLogsAsync(string entityType, int entityId, int limit = 10)
    {
        var items = await _context.ActivityLogs
            .Where(a => a.EntityType == entityType && a.EntityId == entityId)
            .OrderByDescending(a => a.CreatedAt)
            .Take(limit)
            .ToListAsync();

        // User bilgilerini manuel olarak doldur
        var userIds = items.Where(a => !string.IsNullOrEmpty(a.UserId)).Select(a => a.UserId!).Distinct().ToList();
        var users = await _context.Users.Where(u => userIds.Contains(u.Id)).ToDictionaryAsync(u => u.Id);
        
        foreach (var item in items)
        {
            if (!string.IsNullOrEmpty(item.UserId) && users.TryGetValue(item.UserId, out var user))
            {
                item.User = user;
            }
        }

        return items;
    }
}
