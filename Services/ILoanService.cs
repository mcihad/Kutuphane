using Kutuphane.Models;
using Kutuphane.Models.ViewModels;

namespace Kutuphane.Services;

/// <summary>
/// Ödünç işlemleri servisi
/// </summary>
public interface ILoanService
{
    /// <summary>
    /// Ödünç verme işlemi
    /// </summary>
    Task<ServiceResult<Loan>> CreateLoanAsync(int memberId, int copyId, int libraryId, string? notes);

    /// <summary>
    /// Toplu ödünç verme
    /// </summary>
    Task<ServiceResult<int>> CreateBulkLoansAsync(int memberId, int libraryId, List<int> copyIds);

    /// <summary>
    /// İade işlemi
    /// </summary>
    Task<ServiceResult> ReturnLoanAsync(int loanId, bool feeIsPaid, string? notes);

    /// <summary>
    /// Uzatma işlemi
    /// </summary>
    Task<ServiceResult> RenewLoanAsync(int loanId);

    /// <summary>
    /// Aktif ödünçleri getir
    /// </summary>
    Task<List<Loan>> GetActiveLoansAsync(string? filter = null);

    /// <summary>
    /// Ödünç geçmişini getir
    /// </summary>
    Task<List<Loan>> GetLoanHistoryAsync(int limit = 500);

    /// <summary>
    /// Ödünç detayını getir
    /// </summary>
    Task<Loan?> GetLoanByIdAsync(int id);

    /// <summary>
    /// Üye ödünç bilgilerini getir
    /// </summary>
    Task<MemberLoanInfo?> GetMemberLoanInfoAsync(int memberId);
}

/// <summary>
/// Üye ödünç bilgileri DTO
/// </summary>
public class MemberLoanInfo
{
    public string FullName { get; set; } = string.Empty;
    public string? CardNumber { get; set; }
    public string IdentityNumber { get; set; } = string.Empty;
    public int MaxBooks { get; set; }
    public int LoanDays { get; set; }
    public int ActiveLoans { get; set; }
    public bool HasOverdue { get; set; }
}
