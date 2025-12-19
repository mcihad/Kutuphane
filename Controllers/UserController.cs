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
/// Kullanıcı yönetimi - Rol tabanlı erişim kontrolü
/// </summary>
[Authorize(Roles = "SuperAdmin,Admin,Kutuphane")]
public class UserController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly RoleManager<ApplicationRole> _roleManager;
    private readonly ILogger<UserController> _logger;
    private readonly IActivityLogService _activityLog;

    public UserController(
        ApplicationDbContext context,
        UserManager<ApplicationUser> userManager,
        RoleManager<ApplicationRole> roleManager,
        ILogger<UserController> logger,
        IActivityLogService activityLog)
    {
        _context = context;
        _userManager = userManager;
        _roleManager = roleManager;
        _logger = logger;
        _activityLog = activityLog;
    }

    /// <summary>
    /// Kullanıcı listesi
    /// </summary>
    public async Task<IActionResult> Index(string? search, string? role)
    {
        var currentUser = await _userManager.GetUserAsync(User);
        if (currentUser == null) return Forbid();

        var allowedRoles = GetAllowedRolesToManage();
        
        // Sadece yönetebileceği rollerdeki kullanıcıları getir
        var query = _context.Users.AsQueryable();

        if (!string.IsNullOrEmpty(search))
        {
            search = search.ToLower();
            query = query.Where(u => 
                u.FirstName.ToLower().Contains(search) ||
                u.LastName.ToLower().Contains(search) ||
                u.UserName!.ToLower().Contains(search) ||
                (u.Email != null && u.Email.ToLower().Contains(search)));
        }

        var users = await query
            .OrderBy(u => u.FirstName)
            .ThenBy(u => u.LastName)
            .ToListAsync();

        // Kullanıcıları rollerine göre filtrele
        var filteredUsers = new List<UserListViewModel>();
        foreach (var user in users)
        {
            var userRoles = await _userManager.GetRolesAsync(user);
            var primaryRole = userRoles.FirstOrDefault() ?? "Yok";
            
            // Sadece izin verilen rollerdeki kullanıcıları ekle
            if (!allowedRoles.Contains(primaryRole) && !User.IsInRole(Roles.SuperAdmin))
                continue;

            // Rol filtresi
            if (!string.IsNullOrEmpty(role) && primaryRole != role)
                continue;

            filteredUsers.Add(new UserListViewModel
            {
                Id = user.Id,
                UserName = user.UserName ?? "",
                FullName = user.FullName,
                Email = user.Email ?? "",
                Role = primaryRole,
                RoleDisplay = Roles.Descriptions.GetValueOrDefault(primaryRole, primaryRole),
                IsActive = user.IsActive,
                LastLoginAt = user.LastLoginAt,
                CreatedAt = user.CreatedAt
            });
        }

        ViewBag.Search = search;
        ViewBag.Role = role;
        ViewBag.AllowedRoles = allowedRoles.Select(r => new SelectListItem(
            Roles.Descriptions.GetValueOrDefault(r, r), r, r == role)).ToList();

        return View(filteredUsers);
    }

    /// <summary>
    /// Yeni kullanıcı formu
    /// </summary>
    public async Task<IActionResult> Create()
    {
        await PopulateDropdowns();
        return View(new UserFormViewModel());
    }

    /// <summary>
    /// Yeni kullanıcı kaydet
    /// </summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(UserFormViewModel model)
    {
        var allowedRoles = GetAllowedRolesToManage();
        if (!allowedRoles.Contains(model.Role))
        {
            ModelState.AddModelError("Role", "Bu rolde kullanıcı ekleme yetkiniz yok.");
        }

        if (!ModelState.IsValid)
        {
            await PopulateDropdowns(model.Role);
            return View(model);
        }

        var user = new ApplicationUser
        {
            UserName = model.UserName,
            Email = model.Email,
            EmailConfirmed = true,
            FirstName = model.FirstName,
            LastName = model.LastName,
            Title = model.Title,
            IsActive = model.IsActive,
            CreatedAt = DateTime.UtcNow
        };

        var result = await _userManager.CreateAsync(user, model.Password);
        if (!result.Succeeded)
        {
            foreach (var error in result.Errors)
            {
                ModelState.AddModelError("", error.Description);
            }
            await PopulateDropdowns(model.Role);
            return View(model);
        }

        // Rol ata
        await _userManager.AddToRoleAsync(user, model.Role);

        // Kütüphane ata
        if (model.LibraryIds?.Any() == true)
        {
            foreach (var libId in model.LibraryIds)
            {
                _context.UserLibraries.Add(new UserLibrary
                {
                    UserId = user.Id,
                    LibraryId = libId,
                    IsPrimary = libId == model.LibraryIds.First(),
                    AssignedAt = DateTime.UtcNow
                });
            }
            await _context.SaveChangesAsync();
        }

        await _activityLog.LogAsync("User", null, user.FullName, ActivityType.Create, "Yeni kullanıcı eklendi");

        TempData["SuccessMessage"] = $"{user.FullName} başarıyla eklendi.";
        return RedirectToAction(nameof(Index));
    }

    /// <summary>
    /// Kullanıcı düzenleme formu
    /// </summary>
    public async Task<IActionResult> Edit(string id)
    {
        var user = await _userManager.FindByIdAsync(id);
        if (user == null) return NotFound();

        var userRoles = await _userManager.GetRolesAsync(user);
        var primaryRole = userRoles.FirstOrDefault() ?? "";

        // Yetkisiz erişim kontrolü
        var allowedRoles = GetAllowedRolesToManage();
        if (!allowedRoles.Contains(primaryRole) && !User.IsInRole(Roles.SuperAdmin))
            return Forbid();

        var userLibraries = await _context.UserLibraries
            .Where(ul => ul.UserId == id)
            .Select(ul => ul.LibraryId)
            .ToListAsync();

        var model = new UserFormViewModel
        {
            Id = user.Id,
            UserName = user.UserName ?? "",
            Email = user.Email ?? "",
            FirstName = user.FirstName,
            LastName = user.LastName,
            Title = user.Title,
            Role = primaryRole,
            IsActive = user.IsActive,
            LibraryIds = userLibraries
        };

        await PopulateDropdowns(model.Role);
        return View(model);
    }

    /// <summary>
    /// Kullanıcı güncelle
    /// </summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(string id, UserFormViewModel model)
    {
        if (id != model.Id) return BadRequest();

        var user = await _userManager.FindByIdAsync(id);
        if (user == null) return NotFound();

        var allowedRoles = GetAllowedRolesToManage();
        if (!allowedRoles.Contains(model.Role))
        {
            ModelState.AddModelError("Role", "Bu rolde kullanıcı düzenleme yetkiniz yok.");
        }

        // Şifre kontrolü - düzenlemede opsiyonel
        ModelState.Remove("Password");

        if (!ModelState.IsValid)
        {
            await PopulateDropdowns(model.Role);
            return View(model);
        }

        user.UserName = model.UserName;
        user.Email = model.Email;
        user.FirstName = model.FirstName;
        user.LastName = model.LastName;
        user.Title = model.Title;
        user.IsActive = model.IsActive;

        var result = await _userManager.UpdateAsync(user);
        if (!result.Succeeded)
        {
            foreach (var error in result.Errors)
            {
                ModelState.AddModelError("", error.Description);
            }
            await PopulateDropdowns(model.Role);
            return View(model);
        }

        // Şifre değişikliği
        if (!string.IsNullOrEmpty(model.Password))
        {
            var token = await _userManager.GeneratePasswordResetTokenAsync(user);
            await _userManager.ResetPasswordAsync(user, token, model.Password);
        }

        // Rol güncelle
        var currentRoles = await _userManager.GetRolesAsync(user);
        await _userManager.RemoveFromRolesAsync(user, currentRoles);
        await _userManager.AddToRoleAsync(user, model.Role);

        // Kütüphaneleri güncelle
        var existingLibraries = await _context.UserLibraries.Where(ul => ul.UserId == id).ToListAsync();
        _context.UserLibraries.RemoveRange(existingLibraries);

        if (model.LibraryIds?.Any() == true)
        {
            foreach (var libId in model.LibraryIds)
            {
                _context.UserLibraries.Add(new UserLibrary
                {
                    UserId = user.Id,
                    LibraryId = libId,
                    IsPrimary = libId == model.LibraryIds.First(),
                    AssignedAt = DateTime.UtcNow
                });
            }
        }
        await _context.SaveChangesAsync();

        await _activityLog.LogAsync("User", null, user.FullName, ActivityType.Update, "Kullanıcı güncellendi");

        TempData["SuccessMessage"] = $"{user.FullName} başarıyla güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    /// <summary>
    /// Kullanıcı detayları
    /// </summary>
    public async Task<IActionResult> Details(string id)
    {
        var user = await _userManager.FindByIdAsync(id);
        if (user == null) return NotFound();

        var userRoles = await _userManager.GetRolesAsync(user);
        var primaryRole = userRoles.FirstOrDefault() ?? "Yok";

        var libraries = await _context.UserLibraries
            .Where(ul => ul.UserId == id)
            .Include(ul => ul.Library)
            .Select(ul => new { ul.Library!.Name, ul.IsPrimary })
            .ToListAsync();

        var model = new UserDetailViewModel
        {
            Id = user.Id,
            UserName = user.UserName ?? "",
            FullName = user.FullName,
            Email = user.Email ?? "",
            Title = user.Title,
            Role = primaryRole,
            RoleDisplay = Roles.Descriptions.GetValueOrDefault(primaryRole, primaryRole),
            IsActive = user.IsActive,
            LastLoginAt = user.LastLoginAt,
            CreatedAt = user.CreatedAt,
            Libraries = libraries.Select(l => l.Name).ToList(),
            PrimaryLibrary = libraries.FirstOrDefault(l => l.IsPrimary)?.Name
        };

        return View(model);
    }

    /// <summary>
    /// Şifre değiştirme formu
    /// </summary>
    public async Task<IActionResult> ChangePassword(string id)
    {
        var user = await _userManager.FindByIdAsync(id);
        if (user == null) return NotFound();

        var model = new ChangePasswordViewModel
        {
            UserId = user.Id,
            UserName = user.UserName ?? "",
            FullName = user.FullName
        };

        return View(model);
    }

    /// <summary>
    /// Şifre değiştir
    /// </summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ChangePassword(ChangePasswordViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var user = await _userManager.FindByIdAsync(model.UserId);
        if (user == null) return NotFound();

        var token = await _userManager.GeneratePasswordResetTokenAsync(user);
        var result = await _userManager.ResetPasswordAsync(user, token, model.NewPassword);

        if (result.Succeeded)
        {
            TempData["SuccessMessage"] = $"{user.FullName} için şifre başarıyla değiştirildi.";
            return RedirectToAction(nameof(Index));
        }

        foreach (var error in result.Errors)
        {
            ModelState.AddModelError("", error.Description);
        }

        return View(model);
    }

    /// <summary>
    /// Kullanıcı sil
    /// </summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "SuperAdmin,Admin")]
    public async Task<IActionResult> Delete(string id)
    {
        var user = await _userManager.FindByIdAsync(id);
        if (user == null) return NotFound();

        var currentUser = await _userManager.GetUserAsync(User);
        if (currentUser?.Id == id)
        {
            TempData["ErrorMessage"] = "Kendinizi silemezsiniz.";
            return RedirectToAction(nameof(Index));
        }

        // Kütüphane atamalarını sil
        var libraries = await _context.UserLibraries.Where(ul => ul.UserId == id).ToListAsync();
        _context.UserLibraries.RemoveRange(libraries);
        await _context.SaveChangesAsync();

        var userName = user.FullName;
        var result = await _userManager.DeleteAsync(user);
        if (result.Succeeded)
        {
            await _activityLog.LogAsync("User", null, userName, ActivityType.Delete, "Kullanıcı silindi");
            TempData["SuccessMessage"] = $"{userName} silindi.";
        }
        else
        {
            TempData["ErrorMessage"] = "Silme işlemi başarısız.";
        }

        return RedirectToAction(nameof(Index));
    }

    /// <summary>
    /// Mevcut kullanıcının yönetebileceği roller
    /// </summary>
    private List<string> GetAllowedRolesToManage()
    {
        if (User.IsInRole(Roles.SuperAdmin))
            return Roles.All.ToList();
        
        if (User.IsInRole(Roles.Admin))
            return new List<string> { Roles.Kutuphane, Roles.Memur };
        
        if (User.IsInRole(Roles.Kutuphane))
            return new List<string> { Roles.Memur };
        
        return new List<string>();
    }

    private async Task PopulateDropdowns(string? selectedRole = null)
    {
        var allowedRoles = GetAllowedRolesToManage();
        ViewBag.Roles = allowedRoles.Select(r => new SelectListItem(
            Roles.Descriptions.GetValueOrDefault(r, r), r, r == selectedRole)).ToList();

        ViewBag.Libraries = await _context.Libraries
            .Where(l => l.IsActive)
            .OrderBy(l => l.Name)
            .Select(l => new SelectListItem(l.Name, l.Id.ToString()))
            .ToListAsync();
    }
}
