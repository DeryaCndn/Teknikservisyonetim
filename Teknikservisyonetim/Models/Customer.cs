
using System.ComponentModel.DataAnnotations;

namespace Teknikservisyonetim.Models
{
    public class Customer
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Müşteri adı zorunludur.")]
        [StringLength(100, MinimumLength = 3, ErrorMessage = "Müşteri adı en az 3 karakter olmalıdır.")]
        [RegularExpression(@"^(?=.*\S).+$", ErrorMessage = "Müşteri adı boş bırakılamaz.")]
        public string FullName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Telefon numarası zorunludur.")]
        [StringLength(20, ErrorMessage = "Telefon numarası en fazla 20 karakter olabilir.")]
        [RegularExpression(@"^(\+90\s?|0)?5(?:\s?\d){9}$", ErrorMessage = "Geçerli bir cep telefonu numarası giriniz. Örnek: 05XX XXX XX XX")]
        public string Phone { get; set; } = string.Empty;

        [EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi giriniz.")]
        [StringLength(100, ErrorMessage = "E-posta adresi en fazla 100 karakter olabilir.")]
        public string? Email { get; set; }

        [StringLength(200, ErrorMessage = "Adres en fazla 200 karakter olabilir.")]
        public string? Address { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.Now;
    }
}
