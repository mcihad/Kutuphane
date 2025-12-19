using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Kutuphane.Data;
using Kutuphane.Models;
using Kutuphane.Models.ViewModels;
using Kutuphane.Services;
using System.Security.Claims;

namespace Kutuphane.Controllers;

[Authorize]
public class MemberController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly IActivityLogService _activityLog;

    public MemberController(ApplicationDbContext context, IActivityLogService activityLog)
    {
        _context = context;
        _activityLog = activityLog;
    }

    /// <summary>
    /// Üye listesi
    /// </summary>
    public async Task<IActionResult> Index(PaginationParams pagination, int? memberTypeId, int? libraryId, bool? isActive)
    {
        var query = _context.Members
            .Include(m => m.MemberType)
            .Include(m => m.Library)
            .AsQueryable();

        // Yetki kontrolü (Admin değilse sadece kendi kütüphanesini görür - Şimdilik admin harici herkes görebilsin ama yetki eklenebilir)
        // İleride buraya kütüphane bazlı filtreleme eklenebilir.

        // Arama
        if (!string.IsNullOrWhiteSpace(pagination.SearchTerm))
        {
            var search = pagination.SearchTerm.ToLower();
            query = query.Where(m => 
                m.FirstName.ToLower().Contains(search) || 
                m.LastName.ToLower().Contains(search) ||
                m.IdentityNumber.Contains(search) ||
                (m.CardNumber != null && m.CardNumber.Contains(search)) ||
                (m.Email != null && m.Email.ToLower().Contains(search))
            );
        }

        // Filtreler
        if (memberTypeId.HasValue)
            query = query.Where(m => m.MemberTypeId == memberTypeId.Value);
        
        if (libraryId.HasValue)
            query = query.Where(m => m.LibraryId == libraryId.Value);

        if (isActive.HasValue)
            query = query.Where(m => m.IsActive == isActive.Value);

        // Sıralama
        query = pagination.SortBy?.ToLower() switch
        {
            "name" => pagination.SortDescending ? query.OrderByDescending(m => m.FirstName).ThenByDescending(m => m.LastName) : query.OrderBy(m => m.FirstName).ThenBy(m => m.LastName),
            "createdat" => pagination.SortDescending ? query.OrderByDescending(m => m.CreatedAt) : query.OrderBy(m => m.CreatedAt),
            _ => pagination.SortDescending ? query.OrderByDescending(m => m.CreatedAt) : query.OrderByDescending(m => m.CreatedAt)
        };

        var totalCount = await query.CountAsync();

        var items = await query
            .Skip((pagination.Page - 1) * pagination.PageSize)
            .Take(pagination.PageSize)
            .ToListAsync();

        var result = new PagedResult<Member>
        {
            Items = items,
            TotalCount = totalCount,
            Page = pagination.Page,
            PageSize = pagination.PageSize,
            SearchTerm = pagination.SearchTerm,
            SortBy = pagination.SortBy,
            SortDescending = pagination.SortDescending
        };

        await PopulateFilterDropdowns();
        return View(result);
    }

    /// <summary>
    /// Yeni üye formu
    /// </summary>
    public async Task<IActionResult> Create()
    {
        await PopulateFormDropdowns();
        return View(new Member());
    }

    /// <summary>
    /// Yeni üye kaydetme
    /// </summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(Member model)
    {
        if (!ModelState.IsValid)
        {
            await PopulateFormDropdowns();
            return View(model);
        }

        // Uniqness checks
        if (await _context.Members.AnyAsync(m => m.IdentityNumber == model.IdentityNumber))
        {
            ModelState.AddModelError("IdentityNumber", "Bu TC Kimlik numarası zaten kayıtlı.");
            await PopulateFormDropdowns();
            return View(model);
        }

        if (!string.IsNullOrEmpty(model.CardNumber) && await _context.Members.AnyAsync(m => m.CardNumber == model.CardNumber))
        {
            ModelState.AddModelError("CardNumber", "Bu kart numarası zaten kayıtlı.");
            await PopulateFormDropdowns();
            return View(model);
        }

        model.CreatedAt = DateTime.UtcNow;
        model.IsActive = true;
        _context.Members.Add(model);
        await _context.SaveChangesAsync();

        await _activityLog.LogAsync("Member", model.Id, model.FullName, ActivityType.Create, "Yeni üye eklendi");

        TempData["SuccessMessage"] = $"'{model.FullName}' üyesi eklendi.";
        return RedirectToAction(nameof(Index));
    }

    /// <summary>
    /// Üye düzenleme formu
    /// </summary>
    public async Task<IActionResult> Edit(int id)
    {
        var member = await _context.Members.FindAsync(id);
        if (member == null) return NotFound();

        await PopulateFormDropdowns();
        return View(member);
    }

    /// <summary>
    /// Üye güncelleme
    /// </summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, Member model)
    {
        if (id != model.Id) return NotFound();

        if (!ModelState.IsValid)
        {
            await PopulateFormDropdowns();
            return View(model);
        }

        // Uniqness checks
        if (await _context.Members.AnyAsync(m => m.IdentityNumber == model.IdentityNumber && m.Id != id))
        {
            ModelState.AddModelError("IdentityNumber", "Bu TC Kimlik numarası zaten kayıtlı.");
            await PopulateFormDropdowns();
            return View(model);
        }

        if (!string.IsNullOrEmpty(model.CardNumber) && await _context.Members.AnyAsync(m => m.CardNumber == model.CardNumber && m.Id != id))
        {
            ModelState.AddModelError("CardNumber", "Bu kart numarası zaten kayıtlı.");
            await PopulateFormDropdowns();
            return View(model);
        }

        var member = await _context.Members.FindAsync(id);
        if (member == null) return NotFound();

        member.FirstName = model.FirstName;
        member.LastName = model.LastName;
        member.IdentityNumber = model.IdentityNumber;
        member.CardNumber = model.CardNumber;
        member.MemberTypeId = model.MemberTypeId;
        member.LibraryId = model.LibraryId;
        member.Email = model.Email;
        member.Phone = model.Phone;
        member.Address = model.Address;
        member.ExpiryDate = model.ExpiryDate;
        member.IsActive = model.IsActive;
        member.Notes = model.Notes;

        await _context.SaveChangesAsync();

        await _activityLog.LogAsync("Member", member.Id, member.FullName, ActivityType.Update, "Üye güncellendi");

        TempData["SuccessMessage"] = $"'{member.FullName}' üye bilgileri güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    /// <summary>
    /// Üye detayı
    /// </summary>
    public async Task<IActionResult> Details(int id)
    {
        var member = await _context.Members
            .Include(m => m.MemberType)
            .Include(m => m.Library)
            .FirstOrDefaultAsync(m => m.Id == id);

        if (member == null) return NotFound();

        return View(member);
    }

    /// <summary>
    /// Üye silme
    /// </summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = $"{Roles.SuperAdmin},{Roles.Admin}")]
    public async Task<IActionResult> Delete(int id)
    {
        var member = await _context.Members.FindAsync(id);
        if (member == null) return NotFound();

        // TODO: Ödünç kitap kontrolü yapılacak
        // if (member.Loans.Any(l => !l.ReturnDate.HasValue)) ...

        var memberName = member.FullName;
        var memberId = member.Id;
        _context.Members.Remove(member);
        await _context.SaveChangesAsync();

        await _activityLog.LogAsync("Member", memberId, memberName, ActivityType.Delete, "Üye silindi");

        TempData["SuccessMessage"] = "Üye silindi.";
        return RedirectToAction(nameof(Index));
    }

    // Helpers
    private async Task PopulateFormDropdowns()
    {
        ViewBag.MemberTypes = await _context.MemberTypes
            .Where(m => m.IsActive)
            .OrderBy(m => m.Name)
            .Select(m => new SelectListItem { Value = m.Id.ToString(), Text = m.Name })
            .ToListAsync();

        ViewBag.Libraries = await _context.Libraries
            .Where(l => l.IsActive)
            .OrderBy(l => l.Name)
            .Select(l => new SelectListItem { Value = l.Id.ToString(), Text = l.Name })
            .ToListAsync();
    }

    private async Task PopulateFilterDropdowns()
    {
        await PopulateFormDropdowns();
    }
}
