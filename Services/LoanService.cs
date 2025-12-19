using Microsoft.EntityFrameworkCore;
using Kutuphane.Data;
using Kutuphane.Models;
using System.Security.Claims;

namespace Kutuphane.Services;

/// <summary>
/// Ödünç işlemleri servisi implementasyonu
/// </summary>
public class LoanService : ILoanService
{
    private readonly ApplicationDbContext _context;
    private readonly IActivityLogService _activityLog;
    private readonly IHttpContextAccessor _httpContextAccessor;

    public LoanService(
        ApplicationDbContext context,
        IActivityLogService activityLog,
        IHttpContextAccessor httpContextAccessor)
    {
        _context = context;
        _activityLog = activityLog;
        _httpContextAccessor = httpContextAccessor;
    }

    private string? GetCurrentUserId() =>
        _httpContextAccessor.HttpContext?.User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

    public async Task<ServiceResult<Loan>> CreateLoanAsync(int memberId, int copyId, int libraryId, string? notes)
    {
        // 1. Üye kontrolü
        var member = await _context.Members
            .Include(m => m.MemberType)
            .FirstOrDefaultAsync(m => m.Id == memberId);

        if (member == null)
            return ServiceResult<Loan>.Fail("Üye bulunamadı.");

        if (!member.IsActive)
            return ServiceResult<Loan>.Fail("Üye aktif değil. Ödünç verilemez.");

        // 2. Kopya kontrolü
        var copy = await _context.BookCopies
            .Include(c => c.Edition)
                .ThenInclude(e => e.Book)
            .FirstOrDefaultAsync(c => c.Id == copyId);

        if (copy == null)
            return ServiceResult<Loan>.Fail("Kitap kopyası bulunamadı.");

        if (copy.Status != BookCopyStatus.Available)
            return ServiceResult<Loan>.Fail($"Bu kopya şu anda müsait değil. Durum: {copy.Status}");

        // 3. Gecikmiş kitap kontrolü
        var hasOverdue = await _context.Loans
            .AnyAsync(l => l.MemberId == member.Id &&
                          (l.Status == LoanStatus.Active || l.Status == LoanStatus.Overdue) &&
                          l.DueDate < DateTime.UtcNow);

        if (hasOverdue)
            return ServiceResult<Loan>.Fail("Üyenin gecikmiş kitabı var. Önce iade edilmeli.");

        // 4. Limit kontrolü
        var activeLoans = await _context.Loans
            .CountAsync(l => l.MemberId == member.Id &&
                            (l.Status == LoanStatus.Active || l.Status == LoanStatus.Overdue));

        var maxBooks = member.MemberType?.MaxBookLimit ?? 3;
        if (activeLoans >= maxBooks)
            return ServiceResult<Loan>.Fail($"Üye limiti dolu ({activeLoans}/{maxBooks}). Yeni kitap verilemez.");

        // 5. Ödünç oluştur
        var loanDays = member.MemberType?.LoanPeriodDays ?? 14;
        var loan = new Loan
        {
            BookCopyId = copyId,
            MemberId = memberId,
            LibraryId = libraryId,
            LoanDate = DateTime.UtcNow,
            DueDate = DateTime.UtcNow.AddDays(loanDays),
            Status = LoanStatus.Active,
            Notes = notes,
            CreatedByUserId = GetCurrentUserId()
        };

        _context.Loans.Add(loan);

        // 6. Kopya durumunu güncelle
        copy.Status = BookCopyStatus.OnLoan;

        await _context.SaveChangesAsync();

        // 7. Activity log
        var bookTitle = copy.Edition?.Book?.Title ?? "Kitap";
        await _activityLog.LogAsync("Loan", loan.Id, $"{bookTitle} -> {member.FullName}", ActivityType.Create, "Ödünç verildi");

        return ServiceResult<Loan>.Ok(loan, $"Kitap başarıyla ödünç verildi. Son iade tarihi: {loan.DueDate:dd.MM.yyyy}");
    }

    public async Task<ServiceResult<int>> CreateBulkLoansAsync(int memberId, int libraryId, List<int> copyIds)
    {
        if (copyIds == null || !copyIds.Any())
            return ServiceResult<int>.Fail("En az bir kitap seçmelisiniz.");

        var member = await _context.Members
            .Include(m => m.MemberType)
            .FirstOrDefaultAsync(m => m.Id == memberId);

        if (member == null || !member.IsActive)
            return ServiceResult<int>.Fail("Üye bulunamadı veya aktif değil.");

        // Gecikme kontrolü
        var hasOverdue = await _context.Loans
            .AnyAsync(l => l.MemberId == memberId &&
                          (l.Status == LoanStatus.Active || l.Status == LoanStatus.Overdue) &&
                          l.DueDate < DateTime.UtcNow);

        if (hasOverdue)
            return ServiceResult<int>.Fail("Üyenin gecikmiş kitabı var. Önce iade edilmeli.");

        // Limit kontrolü
        var activeLoans = await _context.Loans
            .CountAsync(l => l.MemberId == memberId &&
                            (l.Status == LoanStatus.Active || l.Status == LoanStatus.Overdue));

        var maxBooks = member.MemberType?.MaxBookLimit ?? 3;
        var remaining = maxBooks - activeLoans;

        if (copyIds.Count > remaining)
            return ServiceResult<int>.Fail($"Limit aşıldı! Kalan hak: {remaining}, Seçilen: {copyIds.Count}");

        var loanDays = member.MemberType?.LoanPeriodDays ?? 14;
        var dueDate = DateTime.UtcNow.AddDays(loanDays);
        var userId = GetCurrentUserId();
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

        await _activityLog.LogAsync("Loan", null, $"{member.FullName} - {created} kitap", ActivityType.Create, "Toplu ödünç verildi");

        return ServiceResult<int>.Ok(created, $"{created} kitap başarıyla ödünç verildi. Son iade: {dueDate:dd.MM.yyyy}");
    }

    public async Task<ServiceResult> ReturnLoanAsync(int loanId, bool feeIsPaid, string? notes)
    {
        var loan = await _context.Loans
            .Include(l => l.BookCopy)
                .ThenInclude(c => c.Edition)
                    .ThenInclude(e => e.Book)
            .Include(l => l.Member)
                .ThenInclude(m => m.MemberType)
            .FirstOrDefaultAsync(l => l.Id == loanId);

        if (loan == null)
            return ServiceResult.Fail("Ödünç kaydı bulunamadı.");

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

        var bookTitle = loan.BookCopy?.Edition?.Book?.Title ?? "Kitap";
        await _activityLog.LogAsync("Loan", loan.Id, $"{bookTitle} -> {loan.Member?.FullName}", ActivityType.Update, "İade alındı");

        return ServiceResult.Ok("Kitap başarıyla iade alındı.");
    }

    public async Task<ServiceResult> RenewLoanAsync(int loanId)
    {
        var loan = await _context.Loans
            .Include(l => l.Member)
                .ThenInclude(m => m.MemberType)
            .FirstOrDefaultAsync(l => l.Id == loanId);

        if (loan == null)
            return ServiceResult.Fail("Ödünç kaydı bulunamadı.");

        if (loan.Status != LoanStatus.Active)
            return ServiceResult.Fail("Bu ödünç uzatılamaz.");

        if (loan.RenewalCount >= loan.MaxRenewals)
            return ServiceResult.Fail($"Maksimum uzatma hakkı ({loan.MaxRenewals}) kullanıldı.");

        if (loan.IsOverdue)
            return ServiceResult.Fail("Gecikmiş kitaplar uzatılamaz.");

        var loanDays = loan.Member?.MemberType?.LoanPeriodDays ?? 14;
        loan.DueDate = loan.DueDate.AddDays(loanDays);
        loan.RenewalCount++;
        loan.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();

        await _activityLog.LogAsync("Loan", loan.Id, null, ActivityType.Update, $"Süre uzatıldı ({loan.RenewalCount}. uzatma)");

        return ServiceResult.Ok($"Ödünç süresi uzatıldı. Yeni son tarih: {loan.DueDate:dd.MM.yyyy}");
    }

    public async Task<List<Loan>> GetActiveLoansAsync(string? filter = null)
    {
        var query = _context.Loans
            .Include(l => l.Member)
            .Include(l => l.BookCopy)
                .ThenInclude(bc => bc.Edition)
                    .ThenInclude(e => e.Book)
            .Include(l => l.Library)
            .Where(l => l.Status == LoanStatus.Active || l.Status == LoanStatus.Overdue);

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

        return loans;
    }

    public async Task<List<Loan>> GetLoanHistoryAsync(int limit = 500)
    {
        return await _context.Loans
            .Include(l => l.Member)
            .Include(l => l.BookCopy)
                .ThenInclude(bc => bc.Edition)
                    .ThenInclude(e => e.Book)
            .OrderByDescending(l => l.LoanDate)
            .Take(limit)
            .ToListAsync();
    }

    public async Task<Loan?> GetLoanByIdAsync(int id)
    {
        return await _context.Loans
            .Include(l => l.Member)
                .ThenInclude(m => m.MemberType)
            .Include(l => l.BookCopy)
                .ThenInclude(bc => bc.Edition)
                    .ThenInclude(e => e.Book)
            .FirstOrDefaultAsync(l => l.Id == id);
    }

    public async Task<MemberLoanInfo?> GetMemberLoanInfoAsync(int memberId)
    {
        var member = await _context.Members
            .Include(m => m.MemberType)
            .FirstOrDefaultAsync(m => m.Id == memberId);

        if (member == null)
            return null;

        var activeLoans = await _context.Loans
            .CountAsync(l => l.MemberId == memberId &&
                            (l.Status == LoanStatus.Active || l.Status == LoanStatus.Overdue));

        var hasOverdue = await _context.Loans
            .AnyAsync(l => l.MemberId == memberId &&
                          (l.Status == LoanStatus.Active || l.Status == LoanStatus.Overdue) &&
                          l.DueDate < DateTime.UtcNow);

        return new MemberLoanInfo
        {
            FullName = member.FullName,
            CardNumber = member.CardNumber,
            IdentityNumber = member.IdentityNumber,
            MaxBooks = member.MemberType?.MaxBookLimit ?? 3,
            LoanDays = member.MemberType?.LoanPeriodDays ?? 14,
            ActiveLoans = activeLoans,
            HasOverdue = hasOverdue
        };
    }
}
