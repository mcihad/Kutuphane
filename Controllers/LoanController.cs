using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Kutuphane.Data;
using Kutuphane.Models;
using Kutuphane.Models.ViewModels;
using System.Security.Claims;

namespace Kutuphane.Controllers;

/// <summary>
/// Ödünç yönetimi controller'ı
/// </summary>
[Authorize]
public class LoanController : Controller
{
    private readonly ApplicationDbContext _context;

    public LoanController(ApplicationDbContext context)
    {
        _context = context;
    }

    /// <summary>
    /// Aktif ödünçler listesi
    /// </summary>
    public async Task<IActionResult> Index(string? filter = null)
    {
        var query = _context.Loans
            .Include(l => l.Member)
            .Include(l => l.BookCopy)
                .ThenInclude(bc => bc.Edition)
                    .ThenInclude(e => e.Book)
            .Include(l => l.Library)
            .Where(l => l.Status == LoanStatus.Active || l.Status == LoanStatus.Overdue);

        // Apply filters
        if (filter == "overdue")
        {
            query = query.Where(l => l.DueDate < DateTime.UtcNow);
        }
        else if (filter == "dueSoon")
        {
            var threeDaysLater = DateTime.UtcNow.AddDays(3);
            query = query.Where(l => l.DueDate >= DateTime.UtcNow && l.DueDate <= threeDaysLater);
        }

        var loans = await query.OrderByDescending(l => l.LoanDate).ToListAsync();

        // Gecikmiş olanları işaretle
        foreach (var loan in loans.Where(l => l.IsOverdue && l.Status == LoanStatus.Active))
        {
            loan.Status = LoanStatus.Overdue;
        }
        await _context.SaveChangesAsync();

        ViewBag.Filter = filter ?? "all";
        return View(loans);
    }

    /// <summary>
    /// Tüm ödünç geçmişi
    /// </summary>
    public async Task<IActionResult> History()
    {
        var loans = await _context.Loans
            .Include(l => l.Member)
            .Include(l => l.BookCopy)
                .ThenInclude(bc => bc.Edition)
                    .ThenInclude(e => e.Book)
            .OrderByDescending(l => l.LoanDate)
            .Take(500)
            .ToListAsync();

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
        // 1. Üye kontrolü
        var member = await _context.Members
            .Include(m => m.MemberType)
            .FirstOrDefaultAsync(m => m.Id == model.MemberId);

        if (member == null)
        {
            ModelState.AddModelError("MemberId", "Üye bulunamadı.");
            return await ReturnWithError(model);
        }

        // Üye aktif mi?
        if (!member.IsActive)
        {
            ModelState.AddModelError("MemberId", "Üye aktif değil. Ödünç verilemez.");
            return await ReturnWithError(model);
        }

        // 2. Kopya kontrolü
        var copy = await _context.BookCopies
            .Include(c => c.Edition)
                .ThenInclude(e => e.Book)
            .FirstOrDefaultAsync(c => c.Id == model.BookCopyId);

        if (copy == null)
        {
            ModelState.AddModelError("BookCopyId", "Kitap kopyası bulunamadı.");
            return await ReturnWithError(model);
        }

        // Kopya müsait mi?
        if (copy.Status != BookCopyStatus.Available)
        {
            ModelState.AddModelError("BookCopyId", "Bu kopya şu anda müsait değil. Durum: " + copy.Status);
            return await ReturnWithError(model);
        }

        // 3. Gecikmiş kitap kontrolü
        var hasOverdue = await _context.Loans
            .AnyAsync(l => l.MemberId == member.Id && 
                          (l.Status == LoanStatus.Active || l.Status == LoanStatus.Overdue) && 
                          l.DueDate < DateTime.UtcNow);

        if (hasOverdue)
        {
            ModelState.AddModelError("MemberId", "Üyenin gecikmiş kitabı var. Önce iade edilmeli.");
            return await ReturnWithError(model);
        }

        // 4. Limit kontrolü
        var activeLoans = await _context.Loans
            .CountAsync(l => l.MemberId == member.Id && 
                            (l.Status == LoanStatus.Active || l.Status == LoanStatus.Overdue));

        var maxBooks = member.MemberType?.MaxBookLimit ?? 3;
        if (activeLoans >= maxBooks)
        {
            ModelState.AddModelError("MemberId", $"Üye limiti dolu ({activeLoans}/{maxBooks}). Yeni kitap verilemez.");
            return await ReturnWithError(model);
        }

        // 5. Ödünç oluştur
        var loanDays = member.MemberType?.LoanPeriodDays ?? 14;
        var loan = new Loan
        {
            BookCopyId = model.BookCopyId,
            MemberId = model.MemberId,
            LibraryId = model.LibraryId,
            LoanDate = DateTime.UtcNow,
            DueDate = DateTime.UtcNow.AddDays(loanDays),
            Status = LoanStatus.Active,
            Notes = model.Notes,
            CreatedByUserId = User.FindFirstValue(ClaimTypes.NameIdentifier)
        };

        _context.Loans.Add(loan);

        // 6. Kopya durumunu güncelle
        copy.Status = BookCopyStatus.OnLoan;

        await _context.SaveChangesAsync();

        TempData["Success"] = $"Kitap başarıyla ödünç verildi. Son iade tarihi: {loan.DueDate:dd.MM.yyyy}";
        return RedirectToAction("Index");
    }

    /// <summary>
    /// İade formu
    /// </summary>
    public async Task<IActionResult> Return(int id)
    {
        var loan = await _context.Loans
            .Include(l => l.Member)
                .ThenInclude(m => m.MemberType)
            .Include(l => l.BookCopy)
                .ThenInclude(bc => bc.Edition)
                    .ThenInclude(e => e.Book)
            .FirstOrDefaultAsync(l => l.Id == id);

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
        var loan = await _context.Loans
            .Include(l => l.BookCopy)
            .Include(l => l.Member)
                .ThenInclude(m => m.MemberType)
            .FirstOrDefaultAsync(l => l.Id == id);

        if (loan == null) return NotFound();

        // Gecikme cezası hesapla
        if (loan.IsOverdue && loan.Member?.MemberType != null)
        {
            var dailyFee = loan.Member.MemberType.DailyFineAmount;
            loan.LateFee = loan.OverdueDays * dailyFee;
            loan.LateFeeIsPaid = feeIsPaid;
        }

        loan.ReturnDate = DateTime.UtcNow;
        loan.Status = LoanStatus.Returned;
        loan.Notes = notes;
        loan.UpdatedAt = DateTime.UtcNow;

        // Kopya durumunu güncelle
        if (loan.BookCopy != null)
        {
            loan.BookCopy.Status = BookCopyStatus.Available;
        }

        await _context.SaveChangesAsync();

        TempData["Success"] = "Kitap başarıyla iade alındı.";
        return RedirectToAction("Index");
    }

    /// <summary>
    /// Uzatma işlemi
    /// </summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Renew(int id)
    {
        var loan = await _context.Loans
            .Include(l => l.Member)
                .ThenInclude(m => m.MemberType)
            .FirstOrDefaultAsync(l => l.Id == id);

        if (loan == null) return NotFound();

        if (loan.Status != LoanStatus.Active)
        {
            TempData["Error"] = "Bu ödünç uzatılamaz.";
            return RedirectToAction("Index");
        }

        if (loan.RenewalCount >= loan.MaxRenewals)
        {
            TempData["Error"] = $"Maksimum uzatma hakkı ({loan.MaxRenewals}) kullanıldı.";
            return RedirectToAction("Index");
        }

        if (loan.IsOverdue)
        {
            TempData["Error"] = "Gecikmiş kitaplar uzatılamaz.";
            return RedirectToAction("Index");
        }

        var loanDays = loan.Member?.MemberType?.LoanPeriodDays ?? 14;
        loan.DueDate = loan.DueDate.AddDays(loanDays);
        loan.RenewalCount++;
        loan.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();

        TempData["Success"] = $"Ödünç süresi uzatıldı. Yeni son tarih: {loan.DueDate:dd.MM.yyyy}";
        return RedirectToAction("Index");
    }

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

    private async Task<IActionResult> ReturnWithError(LoanFormViewModel model)
    {
        ViewBag.Libraries = await GetLibrariesSelectList();
        return View("Create", model);
    }

    private async Task<List<SelectListItem>> GetLibrariesSelectList()
    {
        return await _context.Libraries
            .Where(l => l.IsActive)
            .OrderBy(l => l.Name)
            .Select(l => new SelectListItem { Value = l.Id.ToString(), Text = l.Name })
            .ToListAsync();
    }

    /// <summary>
    /// Üye bilgisi (AJAX)
    /// </summary>
    public async Task<IActionResult> GetMemberInfo(int id)
    {
        var member = await _context.Members
            .Include(m => m.MemberType)
            .FirstOrDefaultAsync(m => m.Id == id);

        if (member == null)
            return Json(new { success = false });

        var activeLoans = await _context.Loans
            .CountAsync(l => l.MemberId == id && 
                            (l.Status == LoanStatus.Active || l.Status == LoanStatus.Overdue));

        var hasOverdue = await _context.Loans
            .AnyAsync(l => l.MemberId == id && 
                          (l.Status == LoanStatus.Active || l.Status == LoanStatus.Overdue) && 
                          l.DueDate < DateTime.UtcNow);

        return Json(new { 
            success = true,
            name = member.FullName,
            card = member.CardNumber,
            identity = member.IdentityNumber,
            maxBooks = member.MemberType?.MaxBookLimit ?? 3,
            loanDays = member.MemberType?.LoanPeriodDays ?? 14,
            activeLoans = activeLoans,
            hasOverdue = hasOverdue
        });
    }

    /// <summary>
    /// Toplu ödünç verme
    /// </summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateBulk(int memberId, int libraryId, List<int> copyIds)
    {
        if (copyIds == null || !copyIds.Any())
        {
            TempData["Error"] = "En az bir kitap seçmelisiniz.";
            return RedirectToAction("Create");
        }

        var member = await _context.Members
            .Include(m => m.MemberType)
            .FirstOrDefaultAsync(m => m.Id == memberId);

        if (member == null || !member.IsActive)
        {
            TempData["Error"] = "Üye bulunamadı veya aktif değil.";
            return RedirectToAction("Create");
        }

        // Check overdue
        var hasOverdue = await _context.Loans
            .AnyAsync(l => l.MemberId == memberId && 
                          (l.Status == LoanStatus.Active || l.Status == LoanStatus.Overdue) && 
                          l.DueDate < DateTime.UtcNow);

        if (hasOverdue)
        {
            TempData["Error"] = "Üyenin gecikmiş kitabı var. Önce iade edilmeli.";
            return RedirectToAction("Create");
        }

        // Check limit
        var activeLoans = await _context.Loans
            .CountAsync(l => l.MemberId == memberId && 
                            (l.Status == LoanStatus.Active || l.Status == LoanStatus.Overdue));

        var maxBooks = member.MemberType?.MaxBookLimit ?? 3;
        var remaining = maxBooks - activeLoans;

        if (copyIds.Count > remaining)
        {
            TempData["Error"] = $"Limit aşıldı! Kalan hak: {remaining}, Seçilen: {copyIds.Count}";
            return RedirectToAction("Create");
        }

        var loanDays = member.MemberType?.LoanPeriodDays ?? 14;
        var dueDate = DateTime.UtcNow.AddDays(loanDays);
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var created = 0;

        foreach (var copyId in copyIds)
        {
            var copy = await _context.BookCopies.FindAsync(copyId);
            if (copy == null || copy.Status != BookCopyStatus.Available) continue;

            _context.Loans.Add(new Loan
            {
                BookCopyId = copyId,
                MemberId = memberId,
                LibraryId = libraryId,
                LoanDate = DateTime.UtcNow,
                DueDate = dueDate,
                Status = LoanStatus.Active,
                CreatedByUserId = userId
            });

            copy.Status = BookCopyStatus.OnLoan;
            created++;
        }

        await _context.SaveChangesAsync();

        TempData["Success"] = $"{created} kitap başarıyla ödünç verildi. Son iade: {dueDate:dd.MM.yyyy}";
        return RedirectToAction("Index");
    }
}
