
using System.ComponentModel.DataAnnotations;

namespace Teknikservisyonetim.Models
{
    public class DeviceCreateViewModel
    {
        // Cihaz bilgileri
        [Required(ErrorMessage = "Cihaz türü seçilmelidir.")]
        [StringLength(50, ErrorMessage = "Cihaz türü en fazla 50 karakter olabilir.")]
        [RegularExpression(@"^(Bilgisayar|Dizüstü Bilgisayar|Yazıcı|Monitör|Tablet|Telefon|Diğer)$", ErrorMessage = "Geçerli bir cihaz türü seçiniz.")]
        public string DeviceType { get; set; } = string.Empty;

        [Required(ErrorMessage = "Marka zorunludur.")]
        [StringLength(50, MinimumLength = 2, ErrorMessage = "Marka 2-50 karakter arasında olmalıdır.")]
        [RegularExpression(@"^(?=.*\S).+$", ErrorMessage = "Marka boş bırakılamaz.")]
        public string Brand { get; set; } = string.Empty;

        [Required(ErrorMessage = "Model zorunludur.")]
        [StringLength(100, MinimumLength = 1, ErrorMessage = "Model en fazla 100 karakter olabilir.")]
        [RegularExpression(@"^(?=.*\S).+$", ErrorMessage = "Model boş bırakılamaz.")]
        public string Model { get; set; } = string.Empty;

        [StringLength(100, ErrorMessage = "Seri numarası en fazla 100 karakter olabilir.")]
        public string? SerialNumber { get; set; }

        // Kayıtlı müşteri seçimi
        public int? CustomerId { get; set; }

        // Yeni müşteri bilgileri
        [StringLength(100, MinimumLength = 3, ErrorMessage = "Müşteri adı en az 3 karakter olmalıdır.")]
        [RegularExpression(@"^(?=.*\S).+$", ErrorMessage = "Müşteri adı boş bırakılamaz.")]
        public string? NewCustomerFullName { get; set; }

        [RegularExpression(@"^(\+90\s?|0)?5(?:\s?\d){9}$", ErrorMessage = "Geçerli bir cep telefonu numarası giriniz. Örnek: 05XX XXX XX XX")]
        public string? NewCustomerPhone { get; set; }

        [EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi giriniz.")]
        [StringLength(100, ErrorMessage = "E-posta adresi en fazla 100 karakter olabilir.")]
        public string? NewCustomerEmail { get; set; }

        [StringLength(200, ErrorMessage = "Adres en fazla 200 karakter olabilir.")]
        public string? NewCustomerAddress { get; set; }
    }
}
