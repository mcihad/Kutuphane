using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Kutuphane.Data;
using Kutuphane.Models;
using Kutuphane.Models.ViewModels;
using Kutuphane.Services;

namespace Kutuphane.Controllers;

/// <summary>
/// Kütüphane yönetimi controller'ı - Sadece SuperAdmin erişebilir
/// </summary>
[Authorize(Roles = Roles.SuperAdmin)]
public class LibraryController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly ILogger<LibraryController> _logger;
    private readonly IActivityLogService _activityLog;

    public LibraryController(
        ApplicationDbContext context,
        UserManager<ApplicationUser> userManager,
        ILogger<LibraryController> logger,
        IActivityLogService activityLog)
    {
        _context = context;
        _userManager = userManager;
        _logger = logger;
        _activityLog = activityLog;
    }

    /// <summary>
    /// Kütüphane listesi ve dashboard
    /// </summary>
    public async Task<IActionResult> Index()
    {
        var libraries = await _context.Libraries
            .Include(l => l.UserLibraries)
                .ThenInclude(ul => ul.User)
            .OrderBy(l => l.Name)
            .ToListAsync();

        var viewModel = new LibrariesDashboardViewModel
        {
            TotalLibraries = libraries.Count,
            ActiveLibraries = libraries.Count(l => l.IsActive),
            TotalUsers = await _context.Users.CountAsync(),
            TotalBooks = 0, // TODO: Kitap modülü eklendiğinde
            Libraries = libraries.Select(l => new LibraryListViewModel
            {
                Id = l.Id,
                Name = l.Name,
                Code = l.Code,
                Address = l.Address,
                Phone = l.Phone,
                IsActive = l.IsActive,
                UserCount = l.UserLibraries.Count,
                PrimaryUserName = l.UserLibraries
                    .FirstOrDefault(ul => ul.IsPrimary)?.User?.FullName,
                CreatedAt = l.CreatedAt
            }).ToList()
        };

        return View(viewModel);
    }

    /// <summary>
    /// Kütüphane detayı
    /// </summary>
    public async Task<IActionResult> Details(int id)
    {
        var library = await _context.Libraries
            .Include(l => l.UserLibraries)
                .ThenInclude(ul => ul.User)
            .FirstOrDefaultAsync(l => l.Id == id);

        if (library == null)
        {
            return NotFound();
        }

        var viewModel = new LibraryDetailViewModel
        {
            Id = library.Id,
            Name = library.Name,
            Code = library.Code,
            Description = library.Description,
            Address = library.Address,
            Phone = library.Phone,
            Email = library.Email,
            IsActive = library.IsActive,
            CreatedAt = library.CreatedAt,
            UpdatedAt = library.UpdatedAt,
            Users = library.UserLibraries.Select(ul => new LibraryUserViewModel
            {
                UserId = ul.UserId,
                FullName = ul.User?.FullName ?? "",
                Title = ul.User?.Title,
                Email = ul.User?.Email,
                IsPrimary = ul.IsPrimary,
                AssignedAt = ul.AssignedAt
            }).ToList(),
            Stats = new LibraryStatsViewModel
            {
                // TODO: Gerçek veriler kitap modülü eklendiğinde
                TotalBooks = Random.Shared.Next(100, 5000),
                AvailableBooks = Random.Shared.Next(50, 4000),
                BorrowedBooks = Random.Shared.Next(10, 500),
                TotalMembers = Random.Shared.Next(50, 1000),
                ActiveLoans = Random.Shared.Next(5, 100),
                OverdueLoans = Random.Shared.Next(0, 20)
            }
        };

        return View(viewModel);
    }

    /// <summary>
    /// Yeni kütüphane ekleme formu
    /// </summary>
    public async Task<IActionResult> Create()
    {
        await PopulateUsersDropdown();
        return View(new LibraryFormViewModel());
    }

    /// <summary>
    /// Yeni kütüphane kaydetme
    /// </summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(LibraryFormViewModel model)
    {
        if (!ModelState.IsValid)
        {
            await PopulateUsersDropdown();
            return View(model);
        }

        // Kod benzersizliği kontrolü
        if (await _context.Libraries.AnyAsync(l => l.Code == model.Code))
        {
            ModelState.AddModelError("Code", "Bu kütüphane kodu zaten kullanılıyor.");
            await PopulateUsersDropdown();
            return View(model);
        }

        var library = new Library
        {
            Name = model.Name,
            Code = model.Code,
            Description = model.Description,
            Address = model.Address,
            Phone = model.Phone,
            Email = model.Email,
            IsActive = model.IsActive,
            CreatedAt = DateTime.UtcNow
        };

        _context.Libraries.Add(library);
        await _context.SaveChangesAsync();

        // Kullanıcı atamaları
        if (model.SelectedUserIds.Any())
        {
            var currentUserId = _userManager.GetUserId(User);
            foreach (var userId in model.SelectedUserIds)
            {
                var userLibrary = new UserLibrary
                {
                    UserId = userId,
                    LibraryId = library.Id,
                    IsPrimary = userId == model.PrimaryUserId,
                    AssignedAt = DateTime.UtcNow,
                    AssignedByUserId = currentUserId
                };
                _context.UserLibraries.Add(userLibrary);
            }
            await _context.SaveChangesAsync();
        }

        _logger.LogInformation("Kütüphane oluşturuldu: {LibraryName} ({LibraryCode})", library.Name, library.Code);
        await _activityLog.LogAsync("Library", library.Id, library.Name, ActivityType.Create, "Yeni kütüphane oluşturuldu");
        TempData["SuccessMessage"] = $"'{library.Name}' kütüphanesi başarıyla oluşturuldu.";

        return RedirectToAction(nameof(Index));
    }

    /// <summary>
    /// Kütüphane düzenleme formu
    /// </summary>
    public async Task<IActionResult> Edit(int id)
    {
        var library = await _context.Libraries
            .Include(l => l.UserLibraries)
            .FirstOrDefaultAsync(l => l.Id == id);

        if (library == null)
        {
            return NotFound();
        }

        var viewModel = new LibraryFormViewModel
        {
            Id = library.Id,
            Name = library.Name,
            Code = library.Code,
            Description = library.Description,
            Address = library.Address,
            Phone = library.Phone,
            Email = library.Email,
            IsActive = library.IsActive,
            SelectedUserIds = library.UserLibraries.Select(ul => ul.UserId).ToList(),
            PrimaryUserId = library.UserLibraries.FirstOrDefault(ul => ul.IsPrimary)?.UserId
        };

        await PopulateUsersDropdown();
        return View(viewModel);
    }

    /// <summary>
    /// Kütüphane güncelleme
    /// </summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, LibraryFormViewModel model)
    {
        if (id != model.Id)
        {
            return NotFound();
        }

        if (!ModelState.IsValid)
        {
            await PopulateUsersDropdown();
            return View(model);
        }

        var library = await _context.Libraries
            .Include(l => l.UserLibraries)
            .FirstOrDefaultAsync(l => l.Id == id);

        if (library == null)
        {
            return NotFound();
        }

        // Kod benzersizliği kontrolü (kendi hariç)
        if (await _context.Libraries.AnyAsync(l => l.Code == model.Code && l.Id != id))
        {
            ModelState.AddModelError("Code", "Bu kütüphane kodu zaten kullanılıyor.");
            await PopulateUsersDropdown();
            return View(model);
        }

        library.Name = model.Name;
        library.Code = model.Code;
        library.Description = model.Description;
        library.Address = model.Address;
        library.Phone = model.Phone;
        library.Email = model.Email;
        library.IsActive = model.IsActive;
        library.UpdatedAt = DateTime.UtcNow;

        // Mevcut kullanıcı atamalarını temizle
        _context.UserLibraries.RemoveRange(library.UserLibraries);

        // Yeni kullanıcı atamaları
        if (model.SelectedUserIds.Any())
        {
            var currentUserId = _userManager.GetUserId(User);
            foreach (var userId in model.SelectedUserIds)
            {
                var userLibrary = new UserLibrary
                {
                    UserId = userId,
                    LibraryId = library.Id,
                    IsPrimary = userId == model.PrimaryUserId,
                    AssignedAt = DateTime.UtcNow,
                    AssignedByUserId = currentUserId
                };
                _context.UserLibraries.Add(userLibrary);
            }
        }

        await _context.SaveChangesAsync();

        _logger.LogInformation("Kütüphane güncellendi: {LibraryName} ({LibraryCode})", library.Name, library.Code);
        await _activityLog.LogAsync("Library", library.Id, library.Name, ActivityType.Update, "Kütüphane güncellendi");
        TempData["SuccessMessage"] = $"'{library.Name}' kütüphanesi başarıyla güncellendi.";

        return RedirectToAction(nameof(Index));
    }

    /// <summary>
    /// Kütüphane silme onayı
    /// </summary>
    public async Task<IActionResult> Delete(int id)
    {
        var library = await _context.Libraries
            .Include(l => l.UserLibraries)
            .FirstOrDefaultAsync(l => l.Id == id);

        if (library == null)
        {
            return NotFound();
        }

        return View(library);
    }

    /// <summary>
    /// Kütüphane silme işlemi
    /// </summary>
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var library = await _context.Libraries.FindAsync(id);
        
        if (library == null)
        {
            return NotFound();
        }

        var libraryName = library.Name;
        _context.Libraries.Remove(library);
        await _context.SaveChangesAsync();

        _logger.LogInformation("Kütüphane silindi: {LibraryName}", libraryName);
        await _activityLog.LogAsync("Library", id, libraryName, ActivityType.Delete, "Kütüphane silindi");
        TempData["SuccessMessage"] = $"'{libraryName}' kütüphanesi başarıyla silindi.";

        return RedirectToAction(nameof(Index));
    }

    /// <summary>
    /// Kullanıcı listesini ViewBag'e ekle
    /// </summary>
    private async Task PopulateUsersDropdown()
    {
        var users = await _context.Users
            .Where(u => u.IsActive)
            .OrderBy(u => u.FirstName)
            .ThenBy(u => u.LastName)
            .Select(u => new SelectListItem
            {
                Value = u.Id,
                Text = $"{u.FirstName} {u.LastName}" + (string.IsNullOrEmpty(u.Title) ? "" : $" ({u.Title})")
            })
            .ToListAsync();

        ViewBag.Users = users;
    }
}
