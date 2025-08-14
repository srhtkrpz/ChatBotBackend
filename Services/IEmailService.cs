using System;
using System.Threading.Tasks;

namespace ChatBotProject.Services
{
    public interface IEmailService
    {
        Task<bool> SendReservationEmailAsync(string toEmail, string toName, string subject, string messageBody);
        string FormatReservationMessage(string adSoyad, string telefon, DateTime tarih, int kisiSayisi);
    }
}