using System.ComponentModel.DataAnnotations;

namespace Teknikservisyonetim.ViewModels
{
    public class ForgotPasswordViewModel
    {
        [Required(ErrorMessage = "E-posta adresi zorunludur.")]
        [EmailAddress(ErrorMessage = "Geçerli bir e-posta girin.")]
        public string Email { get; set; } = string.Empty;

        [Required(ErrorMessage = "Doğrulama yöntemi seçilmelidir.")]
        public string Method { get; set; } = string.Empty;
    }
}