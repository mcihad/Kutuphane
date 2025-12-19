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
/// Ödünç yönetimi controller'ı
/// </summary>
[Authorize]
public class LoanController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly ILoanService _loanService;

    public LoanController(ApplicationDbContext context, ILoanService loanService)
    {
        _context = context;
        _loanService = loanService;
    }

    /// <summary>
    /// Aktif ödünçler listesi
    /// </summary>
    public async Task<IActionResult> Index(string? filter = null)
    {
        var loans = await _loanService.GetActiveLoansAsync(filter);
        ViewBag.Filter = filter ?? "all";
        return View(loans);
    }

    /// <summary>
    /// Tüm ödünç geçmişi
    /// </summary>
    public async Task<IActionResult> History()
    {
        var loans = await _loanService.GetLoanHistoryAsync();
        return View(loans);
    }

    /// <summary>
    /// Yeni ödünç verme formu
    /// </summary>
    public async Task<IActionResult> Create(int? copyId)
    {
        ViewBag.Libraries = await GetLibrariesSelectList();
        
        var model = new LoanFormViewModel();
        
        if (copyId.HasValue)
        {
            var copy = await _context.BookCopies
                .Include(c => c.Edition)
                    .ThenInclude(e => e.Book)
                .FirstOrDefaultAsync(c => c.Id == copyId);
            
            if (copy != null)
            {
                model.BookCopyId = copy.Id;
                model.LibraryId = copy.LibraryId;
                ViewBag.CopyInfo = $"{copy.Edition?.Book?.Title} - {copy.InventoryNumber ?? copy.Barcode ?? "Kopya #" + copy.Id}";
            }
        }

        return View(model);
    }

    /// <summary>
    /// Ödünç verme işlemi
    /// </summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(LoanFormViewModel model)
    {
        var result = await _loanService.CreateLoanAsync(model.MemberId, model.BookCopyId, model.LibraryId, model.Notes);

        if (!result.Success)
        {
            ModelState.AddModelError("", result.Errors.FirstOrDefault() ?? "Bir hata oluştu.");
            ViewBag.Libraries = await GetLibrariesSelectList();
            return View(model);
        }

        TempData["Success"] = result.Message;
        return RedirectToAction("Index");
    }

    /// <summary>
    /// İade formu
    /// </summary>
    public async Task<IActionResult> Return(int id)
    {
        var loan = await _loanService.GetLoanByIdAsync(id);
        if (loan == null) return NotFound();

        // Gecikme cezası hesapla
        if (loan.IsOverdue && loan.Member?.MemberType != null)
        {
            var dailyFee = loan.Member.MemberType.DailyFineAmount;
            loan.LateFee = loan.OverdueDays * dailyFee;
        }

        return View(loan);
    }

    /// <summary>
    /// İade işlemi
    /// </summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Return(int id, bool feeIsPaid = false, string? notes = null)
    {
        var result = await _loanService.ReturnLoanAsync(id, feeIsPaid, notes);

        if (!result.Success)
        {
            TempData["Error"] = result.Errors.FirstOrDefault();
            return RedirectToAction("Return", new { id });
        }

        TempData["Success"] = result.Message;
        return RedirectToAction("Index");
    }

    /// <summary>
    /// Uzatma işlemi
    /// </summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Renew(int id)
    {
        var result = await _loanService.RenewLoanAsync(id);

        if (!result.Success)
        {
            TempData["Error"] = result.Errors.FirstOrDefault();
        }
        else
        {
            TempData["Success"] = result.Message;
        }

        return RedirectToAction("Index");
    }

    /// <summary>
    /// Toplu ödünç verme
    /// </summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateBulk(int memberId, int libraryId, List<int> copyIds)
    {
        var result = await _loanService.CreateBulkLoansAsync(memberId, libraryId, copyIds);

        if (!result.Success)
        {
            TempData["Error"] = result.Errors.FirstOrDefault();
            return RedirectToAction("Create");
        }

        TempData["Success"] = result.Message;
        return RedirectToAction("Index");
    }

    // ===== AJAX Endpoints =====

    /// <summary>
    /// Üye arama (AJAX)
    /// </summary>
    public async Task<IActionResult> SearchMember(string term)
    {
        if (string.IsNullOrWhiteSpace(term) || term.Length < 2)
            return Json(new List<object>());

        var members = await _context.Members
            .Where(m => m.IsActive &&
                       (m.FirstName.Contains(term) || m.LastName.Contains(term) || 
                        (m.CardNumber != null && m.CardNumber.Contains(term)) || 
                        m.IdentityNumber.Contains(term)))
            .Take(10)
            .Select(m => new { id = m.Id, text = m.FullName + " (" + (m.CardNumber ?? m.IdentityNumber) + ")" })
            .ToListAsync();

        return Json(new { success = true, data = members });
    }

    /// <summary>
    /// Kopya arama (AJAX)
    /// </summary>
    public async Task<IActionResult> SearchCopy(string term)
    {
        if (string.IsNullOrWhiteSpace(term) || term.Length < 2)
            return Json(new List<object>());

        var copies = await _context.BookCopies
            .Include(c => c.Edition)
                .ThenInclude(e => e.Book)
            .Where(c => c.IsActive && c.Status == BookCopyStatus.Available &&
                       (c.Barcode != null && c.Barcode.Contains(term) ||
                        c.InventoryNumber != null && c.InventoryNumber.Contains(term) ||
                        c.Edition.Book.Title.Contains(term)))
            .Take(10)
            .Select(c => new { 
                id = c.Id, 
                text = c.Edition.Book.Title + " - " + (c.InventoryNumber ?? c.Barcode ?? "#" + c.Id),
                libraryId = c.LibraryId
            })
            .ToListAsync();

        return Json(new { success = true, data = copies });
    }

    /// <summary>
    /// Üye bilgisi (AJAX)
    /// </summary>
    public async Task<IActionResult> GetMemberInfo(int id)
    {
        var info = await _loanService.GetMemberLoanInfoAsync(id);
        
        if (info == null)
            return Json(new { success = false });

        return Json(new { 
            success = true,
            name = info.FullName,
            card = info.CardNumber,
            identity = info.IdentityNumber,
            maxBooks = info.MaxBooks,
            loanDays = info.LoanDays,
            activeLoans = info.ActiveLoans,
            hasOverdue = info.HasOverdue
        });
    }

    private async Task<List<SelectListItem>> GetLibrariesSelectList()
    {
        return await _context.Libraries
            .Where(l => l.IsActive)
            .OrderBy(l => l.Name)
            .Select(l => new SelectListItem { Value = l.Id.ToString(), Text = l.Name })
            .ToListAsync();
    }
}
