using System.ComponentModel.DataAnnotations;

namespace Kutuphane.Models.ViewModels;

/// <summary>
/// Kütüphane oluşturma/düzenleme view modeli
/// </summary>
public class LibraryFormViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Kütüphane adı zorunludur")]
    [StringLength(200, ErrorMessage = "Kütüphane adı en fazla 200 karakter olabilir")]
    [Display(Name = "Kütüphane Adı")]
    public string Name { get; set; } = string.Empty;

    [Required(ErrorMessage = "Kütüphane kodu zorunludur")]
    [StringLength(50, ErrorMessage = "Kütüphane kodu en fazla 50 karakter olabilir")]
    [Display(Name = "Kütüphane Kodu")]
    public string Code { get; set; } = string.Empty;

    [StringLength(500)]
    [Display(Name = "Açıklama")]
    public string? Description { get; set; }

    [StringLength(500)]
    [Display(Name = "Adres")]
    public string? Address { get; set; }

    [StringLength(20)]
    [Display(Name = "Telefon")]
    public string? Phone { get; set; }

    [StringLength(100)]
    [EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi giriniz")]
    [Display(Name = "E-posta")]
    public string? Email { get; set; }

    [Display(Name = "Aktif")]
    public bool IsActive { get; set; } = true;

    /// <summary>
    /// Seçili yetkili kullanıcı ID'leri
    /// </summary>
    [Display(Name = "Yetkili Kullanıcılar")]
    public List<string> SelectedUserIds { get; set; } = new();

    /// <summary>
    /// Ana yetkili kullanıcı ID'si
    /// </summary>
    [Display(Name = "Ana Yetkili")]
    public string? PrimaryUserId { get; set; }
}

/// <summary>
/// Kütüphane listesi view modeli
/// </summary>
public class LibraryListViewModel
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;
    public string? Address { get; set; }
    public string? Phone { get; set; }
    public bool IsActive { get; set; }
    public int UserCount { get; set; }
    public string? PrimaryUserName { get; set; }
    public DateTime CreatedAt { get; set; }
}

/// <summary>
/// Kütüphane detay view modeli
/// </summary>
public class LibraryDetailViewModel
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? Address { get; set; }
    public string? Phone { get; set; }
    public string? Email { get; set; }
    public bool IsActive { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
    
    public List<LibraryUserViewModel> Users { get; set; } = new();
    public LibraryStatsViewModel Stats { get; set; } = new();
}

/// <summary>
/// Kütüphane kullanıcısı view modeli
/// </summary>
public class LibraryUserViewModel
{
    public string UserId { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string? Title { get; set; }
    public string? Email { get; set; }
    public bool IsPrimary { get; set; }
    public DateTime AssignedAt { get; set; }
}

/// <summary>
/// Kütüphane istatistikleri view modeli
/// </summary>
public class LibraryStatsViewModel
{
    public int TotalBooks { get; set; }
    public int AvailableBooks { get; set; }
    public int BorrowedBooks { get; set; }
    public int TotalMembers { get; set; }
    public int ActiveLoans { get; set; }
    public int OverdueLoans { get; set; }
}

/// <summary>
/// Genel kütüphane istatistikleri dashboard
/// </summary>
public class LibrariesDashboardViewModel
{
    public int TotalLibraries { get; set; }
    public int ActiveLibraries { get; set; }
    public int TotalUsers { get; set; }
    public int TotalBooks { get; set; }
    public List<LibraryListViewModel> Libraries { get; set; } = new();
}
