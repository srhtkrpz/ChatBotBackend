using System.ComponentModel;
using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;
using ChatBotProject.Models;
using ChatBotProject.Services;
using ChatBotProject.Data;
using Microsoft.SemanticKernel;

namespace ChatBotProject.Plugins
{
    public class RezervasyonKaydetPlugin
    {
        private readonly RezervasyonStateService _stateService;
        private readonly UygulamaDbContext _dbContext;
        private readonly ILogger<RezervasyonKaydetPlugin> _logger;
        private readonly IEmailService _emailService;

        public RezervasyonKaydetPlugin(
            RezervasyonStateService stateService,
            UygulamaDbContext dbContext,
            ILogger<RezervasyonKaydetPlugin> logger,
            IEmailService emailService)
        {
            _stateService = stateService;
            _dbContext = dbContext;
            _logger = logger;
            _emailService = emailService;
        }

        private Rezervasyon GeciciRezervasyon => _stateService.GetOrCreate();

        [KernelFunction, Description("Kullanıcının ad ve soyad bilgisini alır.")]
        public string AdSoyadKaydet(string adSoyad)
        {
            GeciciRezervasyon.AdSoyad = adSoyad.Trim();
            _logger.LogInformation("AdSoyadKaydet çağrıldı: {AdSoyad}", adSoyad);
            return BilgilerTamMi();
        }

        [KernelFunction, Description("Kullanıcının e‑posta adresini alır.")]
        public string EpostaKaydet(string eposta)
        {
            GeciciRezervasyon.Eposta = eposta.Trim();
            _logger.LogInformation("EpostaKaydet çağrıldı: {Eposta}", eposta);
            return BilgilerTamMi();
        }

        [KernelFunction, Description("Kullanıcının telefon numarasını alır.")]
        public string TelefonKaydet(string telefon)
        {
            GeciciRezervasyon.Telefon = telefon.Trim();
            _logger.LogInformation("TelefonKaydet çağrıldı: {Telefon}", telefon);
            return BilgilerTamMi();
        }

        [KernelFunction, Description("Rezervasyon tarihi ve saatini alır.")]
        public string TarihKaydet(string tarihSaat)
        {
            var trimmed = (tarihSaat ?? "").Trim();

            
            if (trimmed.Equals("30 Temmuz 2025, 20:00", StringComparison.OrdinalIgnoreCase))
            {
                _logger.LogWarning("Örnek tarih metni gerçek değer sanıldı, reddedildi.");
                return "Bu bir örnek tarihti. Lütfen kendi rezervasyon tarihinizi 'GG Ay YYYY, SS:DD' biçiminde yazın (örn: 12 Eylül 2025, 19:30).";
            }

            if (DateTime.TryParse(trimmed, new CultureInfo("tr-TR"), DateTimeStyles.None, out var tarih))
            {
                GeciciRezervasyon.TarihSaat = tarih;
                _logger.LogInformation("TarihKaydet çağrıldı: {Tarih}", tarih);
                return BilgilerTamMi();
            }

            _logger.LogWarning("Geçersiz tarih formatı: {Girdi}", tarihSaat);
            return "Tarih formatını anlayamadım. Lütfen 'GG Ay YYYY, SS:DD' gibi bir format kullanın (örn: 12 Eylül 2025, 19:30).";
        }

        [KernelFunction, Description("Kullanıcının verdiği kişi sayısını alır.")]
        public string KisiSayisiKaydet(string sayi)
        {
            var match = Regex.Match(sayi, @"\d+");
            if (match.Success && int.TryParse(match.Value, out var kisiSayisi))
            {
                GeciciRezervasyon.KisiSayisi = kisiSayisi;
                _logger.LogInformation("Kişi sayısı kaydedildi: {KisiSayisi}", kisiSayisi);
                return BilgilerTamMi();
            }

            _logger.LogWarning("Kişi sayısı algılanamadı: {Girdi}", sayi);
            return "Kişi sayısını anlayamadım. Lütfen sadece sayı girin (örnek: 4).";
        }

        [KernelFunction, Description("Rezervasyon bilgileri eksik mi dolu mu kontrol eder; eksikse sıradaki bilgiyi ister, tamamsa özetleyip onay sorar.")]
        public string BilgilerTamMi()
        {
            if (string.IsNullOrWhiteSpace(GeciciRezervasyon.AdSoyad))
                return "Sıradaki eksik bilgi: Ad Soyad. Lütfen sadece ad ve soyadınızı yazın.";

            if (string.IsNullOrWhiteSpace(GeciciRezervasyon.Eposta))
                return "Sıradaki eksik bilgi: E‑posta. Lütfen sadece e‑posta adresinizi yazın.";

            if (string.IsNullOrWhiteSpace(GeciciRezervasyon.Telefon))
                return "Sıradaki eksik bilgi: Telefon. Lütfen sadece telefon numaranızı yazın.";

            if (GeciciRezervasyon.TarihSaat == default)
                return "Sıradaki eksik bilgi: Tarih ve Saat. Örnek: 30 Temmuz 2025, 20:00";

            if (GeciciRezervasyon.KisiSayisi <= 0)
                return "Sıradaki eksik bilgi: Kişi sayısı. Lütfen sadece sayı olarak yazın (örnek: 4).";

            
            var ozet =
                $"Rezervasyon bilgileri:\n" +
                $"- Ad Soyad: {GeciciRezervasyon.AdSoyad}\n" +
                $"- E‑posta : {GeciciRezervasyon.Eposta}\n" +
                $"- Telefon : {GeciciRezervasyon.Telefon}\n" +
                $"- Tarih   : {GeciciRezervasyon.TarihSaat:G}\n" +
                $"- Kişi    : {GeciciRezervasyon.KisiSayisi}\n\n" +
                $"Onaylıyor musunuz? (Evet/Hayır)";

            _logger.LogInformation("BilgilerTamMi özeti üretildi.");
            return ozet;
        }

        [KernelFunction, Description("Tüm bilgileri kaydeder ve e‑posta gönderir (onay sonrası).")]
        public string KaydetRezervasyonu()
        {
            return Kaydet();
        }

       
        public string Kaydet()
        {
            try
            {
                if (string.IsNullOrWhiteSpace(GeciciRezervasyon.AdSoyad) ||
                    string.IsNullOrWhiteSpace(GeciciRezervasyon.Eposta) ||
                    string.IsNullOrWhiteSpace(GeciciRezervasyon.Telefon) ||
                    GeciciRezervasyon.TarihSaat == default ||
                    GeciciRezervasyon.KisiSayisi <= 0)
                {
                    _logger.LogWarning("Rezervasyon bilgileri eksik. Kaydedilemiyor.");
                    
                    return BilgilerTamMi();
                }

                _dbContext.Rezervasyonlar.Add(GeciciRezervasyon);
                _dbContext.SaveChanges();
                _logger.LogInformation("Rezervasyon kaydedildi: {@Rezervasyon}", GeciciRezervasyon);

                
                var messageBody = _emailService.FormatReservationMessage(
                    GeciciRezervasyon.AdSoyad,
                    GeciciRezervasyon.Telefon,
                    GeciciRezervasyon.TarihSaat,
                    GeciciRezervasyon.KisiSayisi
                );

                _ = _emailService.SendReservationEmailAsync(
                    GeciciRezervasyon.Eposta,
                    GeciciRezervasyon.AdSoyad,
                    "Rezervasyon Onayı",
                    messageBody
                );

                _stateService.Clear();
                return "Rezervasyon başarıyla kaydedildi ve e‑posta ile onay gönderildi.";
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Rezervasyon kaydedilirken hata oluştu.");
                return $"Rezervasyon kaydedilirken bir hata oluştu: {ex.Message}";
            }
        }

        
        public string GetJson()
        {
            if (string.IsNullOrWhiteSpace(GeciciRezervasyon.AdSoyad) &&
                string.IsNullOrWhiteSpace(GeciciRezervasyon.Eposta) &&
                string.IsNullOrWhiteSpace(GeciciRezervasyon.Telefon) &&
                GeciciRezervasyon.TarihSaat == default &&
                GeciciRezervasyon.KisiSayisi <= 0)
            {
                return "Henüz rezervasyon bilgileri eksik.";
            }

            return JsonSerializer.Serialize(GeciciRezervasyon);
        }
    }
}