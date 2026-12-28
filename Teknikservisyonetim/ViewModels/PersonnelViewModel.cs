using System.ComponentModel.DataAnnotations;

namespace Teknikservisyonetim.ViewModels
{
    public class PersonnelViewModel
    {
        [Required(ErrorMessage = "Ad soyad zorunludur.")]
        [StringLength(100, MinimumLength = 3, ErrorMessage = "Ad soyad 3-100 karakter arasında olmalıdır.")]
        public string FullName { get; set; } = string.Empty;

        [Required(ErrorMessage = "E-posta adresi zorunludur.")]
        [EmailAddress(ErrorMessage = "Geçerli bir e-posta girin.")]
        public string Email { get; set; } = string.Empty;

        [Required(ErrorMessage = "Şifre zorunludur.")]
        [RegularExpression(@"^(?=.*[a-z])(?=.*[A-Z])(?=.*[0-9]).{8,}$",
            ErrorMessage = "Şifre en az 8 karakter olmalı; büyük harf, küçük harf ve rakam içermeli.")]
        [DataType(DataType.Password)]
        public string Password { get; set; } = string.Empty;
    }
}
