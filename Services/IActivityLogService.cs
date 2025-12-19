namespace Kutuphane.Services;

using Kutuphane.Models;

/// <summary>
/// İşlem geçmişi servisi interface
/// </summary>
public interface IActivityLogService
{
    /// <summary>
    /// İşlem kaydı oluştur
    /// </summary>
    Task LogAsync(string entityType, int? entityId, string? entityName, 
                  ActivityType action, string? description = null);

    /// <summary>
    /// İşlem geçmişini getir
    /// </summary>
    Task<(List<ActivityLog> Items, int TotalCount)> GetLogsAsync(
        string? entityType = null, 
        int? entityId = null,
        string? userId = null,
        string? search = null,
        DateTime? fromDate = null,
        DateTime? toDate = null,
        int page = 1, 
        int pageSize = 50);

    /// <summary>
    /// Belirli bir varlığın işlem geçmişi
    /// </summary>
    Task<List<ActivityLog>> GetEntityLogsAsync(string entityType, int entityId, int limit = 10);
}
