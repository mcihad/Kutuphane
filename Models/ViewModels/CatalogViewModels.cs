namespace Kutuphane.Models.ViewModels;

/// <summary>
/// Sayfalama parametre modeli
/// </summary>
public class PaginationParams
{
    private int _page = 1;
    private int _pageSize = 20;
    private const int MaxPageSize = 100;

    public int Page
    {
        get => _page;
        set => _page = value < 1 ? 1 : value;
    }

    public int PageSize
    {
        get => _pageSize;
        set => _pageSize = value > MaxPageSize ? MaxPageSize : (value < 1 ? 20 : value);
    }

    public string? SearchTerm { get; set; }
    public string? SortBy { get; set; }
    public bool SortDescending { get; set; } = false;
}

/// <summary>
/// Sayfalı sonuç modeli
/// </summary>
public class PagedResult<T>
{
    public List<T> Items { get; set; } = new();
    public int TotalCount { get; set; }
    public int Page { get; set; }
    public int PageSize { get; set; }
    public int TotalPages => (int)Math.Ceiling((double)TotalCount / PageSize);
    public bool HasPreviousPage => Page > 1;
    public bool HasNextPage => Page < TotalPages;
    public string? SearchTerm { get; set; }
    public string? SortBy { get; set; }
    public bool SortDescending { get; set; }

    /// <summary>
    /// Sayfa numaraları listesi (UI için)
    /// </summary>
    public IEnumerable<int> PageNumbers
    {
        get
        {
            var start = Math.Max(1, Page - 2);
            var end = Math.Min(TotalPages, Page + 2);
            return Enumerable.Range(start, end - start + 1);
        }
    }
}

/// <summary>
/// Dil view modeli
/// </summary>
public class LanguageViewModel
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;
    public string? NativeName { get; set; }
    public bool IsActive { get; set; }
    public int BookCount { get; set; }
    public DateTime CreatedAt { get; set; }
}

/// <summary>
/// Yazar view modeli
/// </summary>
public class AuthorViewModel
{
    public int Id { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string FirstName { get; set; } = string.Empty;
    public string? LastName { get; set; }
    public string? Nationality { get; set; }
    public DateTime? BirthDate { get; set; }
    public DateTime? DeathDate { get; set; }
    public string? PhotoUrl { get; set; }
    public bool IsActive { get; set; }
    public int BookCount { get; set; }
    public DateTime CreatedAt { get; set; }
}

/// <summary>
/// Kategori view modeli (Tree yapısı için)
/// </summary>
public class CategoryViewModel
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Code { get; set; }
    public string? Description { get; set; }
    public string? Icon { get; set; }
    public string? Color { get; set; }
    public int? ParentId { get; set; }
    public string? ParentName { get; set; }
    public int Level { get; set; }
    public int Order { get; set; }
    public bool IsActive { get; set; }
    public int BookCount { get; set; }
    public int ChildCount { get; set; }
    public string FullPath { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public List<CategoryViewModel> Children { get; set; } = new();
}

/// <summary>
/// Yayınevi view modeli
/// </summary>
public class PublisherViewModel
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? ShortName { get; set; }
    public string? Country { get; set; }
    public string? City { get; set; }
    public int? FoundedYear { get; set; }
    public string? Website { get; set; }
    public string? LogoUrl { get; set; }
    public bool IsActive { get; set; }
    public int BookCount { get; set; }
    public DateTime CreatedAt { get; set; }
}

/// <summary>
/// Select2/Dropdown için basit model
/// </summary>
public class SelectItemViewModel
{
    public int Id { get; set; }
    public string Text { get; set; } = string.Empty;
    public string? Description { get; set; }
    public bool Disabled { get; set; } = false;
}

/// <summary>
/// JSON API yanıtı
/// </summary>
public class ApiResponse<T>
{
    public bool Success { get; set; }
    public string? Message { get; set; }
    public T? Data { get; set; }
    public List<string>? Errors { get; set; }

    public static ApiResponse<T> Ok(T data, string? message = null) => new()
    {
        Success = true,
        Data = data,
        Message = message
    };

    public static ApiResponse<T> Error(string message, List<string>? errors = null) => new()
    {
        Success = false,
        Message = message,
        Errors = errors
    };
}
