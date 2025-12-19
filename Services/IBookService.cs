using Kutuphane.Models;
using Kutuphane.Models.ViewModels;

namespace Kutuphane.Services;

/// <summary>
/// Kitap işlemleri servisi
/// </summary>
public interface IBookService
{
    /// <summary>
    /// Kitap oluştur
    /// </summary>
    Task<ServiceResult<Book>> CreateBookAsync(BookFormViewModel model);

    /// <summary>
    /// Kitap güncelle
    /// </summary>
    Task<ServiceResult<Book>> UpdateBookAsync(int id, BookFormViewModel model);

    /// <summary>
    /// Kitap sil
    /// </summary>
    Task<ServiceResult> DeleteBookAsync(int id);

    /// <summary>
    /// Kitap detaylarını getir
    /// </summary>
    Task<Book?> GetBookByIdAsync(int id);

    /// <summary>
    /// Baskı oluştur
    /// </summary>
    Task<ServiceResult<BookEdition>> CreateEditionAsync(BookEditionFormViewModel model);

    /// <summary>
    /// Baskı güncelle
    /// </summary>
    Task<ServiceResult<BookEdition>> UpdateEditionAsync(int id, BookEditionFormViewModel model);

    /// <summary>
    /// Baskı sil
    /// </summary>
    Task<ServiceResult> DeleteEditionAsync(int id);

    /// <summary>
    /// Kopya oluştur
    /// </summary>
    Task<ServiceResult<BookCopy>> CreateCopyAsync(BookCopyFormViewModel model);

    /// <summary>
    /// Kopya güncelle
    /// </summary>
    Task<ServiceResult<BookCopy>> UpdateCopyAsync(int id, BookCopyFormViewModel model);

    /// <summary>
    /// Kopya sil
    /// </summary>
    Task<ServiceResult> DeleteCopyAsync(int id);
}
