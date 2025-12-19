using Microsoft.AspNetCore.Identity;

namespace Kutuphane.Models;

/// <summary>
/// Uygulama rol modeli - Identity tabanlı
/// </summary>
public class ApplicationRole : IdentityRole
{
    /// <summary>
    /// Rol açıklaması
    /// </summary>
    public string? Description { get; set; }

    /// <summary>
    /// Oluşturulma tarihi
    /// </summary>
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public ApplicationRole() : base()
    {
    }

    public ApplicationRole(string roleName) : base(roleName)
    {
    }

    public ApplicationRole(string roleName, string description) : base(roleName)
    {
        Description = description;
    }
}

/// <summary>
/// Sistem rolleri
/// </summary>
public static class Roles
{
    /// <summary>
    /// Süper Yönetici - Tüm sistem yönetimi
    /// </summary>
    public const string SuperAdmin = "SuperAdmin";

    /// <summary>
    /// Yönetici - Kütüphane yönetimi
    /// </summary>
    public const string Admin = "Admin";

    /// <summary>
    /// Kütüphaneci - Ödünç işlemleri
    /// </summary>
    public const string Kutuphaneci = "Kutuphaneci";

    /// <summary>
    /// Memur - Sınırlı işlemler
    /// </summary>
    public const string Memur = "Memur";

    /// <summary>
    /// Tüm roller
    /// </summary>
    public static readonly string[] All = [SuperAdmin, Admin, Kutuphaneci, Memur];

    /// <summary>
    /// Rol açıklamaları
    /// </summary>
    public static readonly Dictionary<string, string> Descriptions = new()
    {
        { SuperAdmin, "Tüm sistem üzerinde tam yetki" },
        { Admin, "Kütüphane yönetimi yetkisi" },
        { Kutuphaneci, "Ödünç verme ve iade işlemleri yetkisi" },
        { Memur, "Sınırlı işlem yetkisi" }
    };
}
