using System.ComponentModel.DataAnnotations;

namespace Teknikservisyonetim.ViewModels
{
    public class VerifyResetCodeViewModel
    {
        [Required]
        [EmailAddress]
        public string Email { get; set; } = string.Empty;

        [Required(ErrorMessage = "Doğrulama kodunu girin.")]
        [StringLength(6, MinimumLength = 6, ErrorMessage = "Kod 6 haneli olmalıdır.")]
        [RegularExpression(@"^\d{6}$", ErrorMessage = "Kod yalnızca 6 rakamdan oluşmalıdır.")]
        public string Code { get; set; } = string.Empty;
    }
}