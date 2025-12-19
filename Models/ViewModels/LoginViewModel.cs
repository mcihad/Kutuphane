using System.ComponentModel.DataAnnotations;

namespace Kutuphane.Models.ViewModels;

/// <summary>
/// Giriş formu view modeli
/// </summary>
public class LoginViewModel
{
    /// <summary>
    /// Kullanıcı adı
    /// </summary>
    [Required(ErrorMessage = "Kullanıcı adı zorunludur")]
    [Display(Name = "Kullanıcı Adı")]
    public string UserName { get; set; } = string.Empty;

    /// <summary>
    /// Şifre
    /// </summary>
    [Required(ErrorMessage = "Şifre zorunludur")]
    [DataType(DataType.Password)]
    [Display(Name = "Şifre")]
    public string Password { get; set; } = string.Empty;

    /// <summary>
    /// Beni hatırla
    /// </summary>
    [Display(Name = "Beni Hatırla")]
    public bool RememberMe { get; set; }

    /// <summary>
    /// Giriş sonrası yönlendirilecek URL
    /// </summary>
    public string? ReturnUrl { get; set; }
}
