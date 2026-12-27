using System.Net;
using System.Net.Mail;

namespace Teknikservisyonetim.Services
{
    public class EmailService
    {
        private readonly IConfiguration _config;

        public EmailService(IConfiguration config)
        {
            _config = config;
        }

        public async Task SendResetCodeAsync(string toEmail, string code)
        {
            var address = _config["Email:Address"]
                ?? throw new InvalidOperationException("Email:Address ayarı bulunamadı.");
            var password = _config["Email:AppPassword"]
                ?? throw new InvalidOperationException("Email:AppPassword ayarı bulunamadı.");

            using var message = new MailMessage
            {
                From = new MailAddress(address, "TeknikServis"),
                Subject = "Şifre sıfırlama kodu",
                Body = $"Doğrulama kodunuz: {code}\nKod 10 dakika geçerlidir."
            };
            message.To.Add(toEmail);

            using var client = new SmtpClient("smtp.gmail.com", 587)
            {
                EnableSsl = true,
                Credentials = new NetworkCredential(address, password)
            };

            await client.SendMailAsync(message);
        }
    }
}