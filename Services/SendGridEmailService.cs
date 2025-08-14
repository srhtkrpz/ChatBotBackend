using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using SendGrid;
using SendGrid.Helpers.Mail;
using System.Text;
using System.Threading.Tasks;

namespace ChatBotProject.Services
{
    public class SendGridEmailService : IEmailService
    {
        private readonly string _apiKey;
        private readonly string _fromEmail;
        private readonly string _fromName;
        private readonly ILogger<SendGridEmailService> _logger;

        public SendGridEmailService(IConfiguration config, ILogger<SendGridEmailService> logger)
        {
            _apiKey = config["SendGrid:ApiKey"]!;
            _fromEmail = config["SendGrid:FromEmail"]!;
            _fromName = config["SendGrid:FromName"] ?? "Rezervasyon Botu";
            _logger = logger;
        }

        public async Task<bool> SendReservationEmailAsync(string toEmail, string toName, string subject, string messageBody)
        {
            var client = new SendGridClient(_apiKey);
            var from = new EmailAddress(_fromEmail, _fromName);
            var to = new EmailAddress(toEmail, toName);

            var msg = MailHelper.CreateSingleEmail(from, to, subject, plainTextContent: messageBody, htmlContent: null);

            var response = await client.SendEmailAsync(msg);

            _logger.LogInformation("E-posta gönderildi. Alıcı: {Email}, Durum Kodu: {StatusCode}", toEmail, response.StatusCode);
            return response.IsSuccessStatusCode;
        }

        public string FormatReservationMessage(string adSoyad, string telefon, DateTime tarih, int kisiSayisi)
        {
            var sb = new StringBuilder();
            sb.AppendLine("🎉 Rezervasyon Bilgileriniz 🎉");
            sb.AppendLine("------------------------------");
            sb.AppendLine($"👤 Ad Soyad: {adSoyad}");
            sb.AppendLine($"📞 Telefon: {telefon}");
            sb.AppendLine($"📅 Tarih: {tarih:dd MMMM yyyy, HH:mm}");
            sb.AppendLine($"👥 Kişi Sayısı: {kisiSayisi}");
            sb.AppendLine("------------------------------");
            sb.AppendLine("Restoranımıza gösterdiğiniz ilgi için teşekkür ederiz! Sizi ağırlamaktan mutluluk duyacağız.");

            return sb.ToString();
        }
    }
}