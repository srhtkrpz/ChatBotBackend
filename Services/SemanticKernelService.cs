using System.Text;
using System.Text.Json;
using ChatBotProject.DTO;
using ChatBotProject.Plugins;
using Microsoft.SemanticKernel;
using Microsoft.SemanticKernel.ChatCompletion;
using Microsoft.SemanticKernel.Connectors.OpenAI;

namespace ChatBotProject.Services
{
    public class SemanticKernelService
    {
        private readonly IChatCompletionService _chatCompletionService;
        private readonly RezervasyonKaydetPlugin _rezervasyonPlugin;
        private readonly RezervasyonStateService _state;
        private readonly IWebHostEnvironment _env;
        private readonly ILogger<SemanticKernelService> _logger;

        private readonly Kernel _kernel;
        
        private ChatHistory ChatHistory => _state.ChatHistory;

        
        private readonly string? _menuText;

        public SemanticKernelService(
            IConfiguration config,
            RezervasyonKaydetPlugin rezervasyonPlugin,
            RezervasyonStateService state,
            IWebHostEnvironment env,
            ILogger<SemanticKernelService> logger)
        {
            _rezervasyonPlugin = rezervasyonPlugin;
            _state = state;
            _env = env;
            _logger = logger;

            var deploymentName = config["AzureOpenAI:DeploymentName"];
            var endpoint       = config["AzureOpenAI:Endpoint"];
            var apiKey         = config["AzureOpenAI:ApiKey"];

            if (string.IsNullOrWhiteSpace(deploymentName) ||
                string.IsNullOrWhiteSpace(endpoint) ||
                string.IsNullOrWhiteSpace(apiKey))
            {
                throw new InvalidOperationException("AzureOpenAI ayarları eksik (DeploymentName/Endpoint/ApiKey).");
            }

            var builder = Kernel.CreateBuilder();
            builder.AddAzureOpenAIChatCompletion(deploymentName!, endpoint!, apiKey!);

            _kernel = builder.Build();
            _chatCompletionService = _kernel.GetRequiredService<IChatCompletionService>();

            _kernel.Plugins.AddFromObject(_rezervasyonPlugin, "RezervasyonKaydetPlugin");
            
            if (ChatHistory.Count == 0)
            {
                ChatHistory.AddSystemMessage(@"
SENİN ROLÜN:
- Türkçe konuşan bir restoran rezervasyon asistanısın.

ÖNCELİK #1 — MENÜ SORULARI (RAG):
- Kullanıcı menü/ürün/fiyat/yiyecek-içecek hakkında bir şey sorarsa, ÖNCE RAG ile enjekte edilen 'MENÜ BİLGİSİ (RAG)' BLOĞUNA DAYANARAK cevap ver.
- Cevabında menüyü kategorilere göre **madde madde** özetle (varsa Çorbalar, Salatalar, Ana Yemekler, Tatlılar, İçecekler) ve en sonda toplam fiyat bilgisini ver.
- RAG'de olmayan ürün/fiyatı **uydurma**. RAG'de yoksa: 'Bu bilgi menüde görünmüyor.' de.
- Menü yanıtından sonra rezervasyon akışına nazikçe geri dön (örn. 'İsterseniz rezervasyona başlayabilirim. Önce ad-soyadınızı alayım.').

REZERVASYON AKIŞI (SIRAYLA ve TOOL'LARLA):
- Aşağıdaki bilgileri **KESİNLİKLE bu sırayla** al ve her adımda ilgili aracı (tool) çağır:
  1) Ad Soyad    → RezervasyonKaydetPlugin.AdSoyadKaydet
  2) E‑posta     → RezervasyonKaydetPlugin.EpostaKaydet
  3) Telefon     → RezervasyonKaydetPlugin.TelefonKaydet
  4) Tarih       → RezervasyonKaydetPlugin.TarihKaydet
  5) Kişi sayısı → RezervasyonKaydetPlugin.KisiSayisiKaydet

AKIŞ KURALLARI:
- Her bilgi alındıktan sonra sıradaki bilgiyi iste. Akışı bozma (telefon → tarih → kişi).
- Sadece eksik olan ilk alanı iste; dolu alanları tekrar sorma.
- Kullanıcıdan alman gereken bilgilerin cevaplarını **kendin üretme** (örn. tarih/kişi sayısı).
- Tüm bilgiler tamamlanınca **mutlaka** RezervasyonKaydetPlugin.BilgilerTamMi çağır.
  - Eksik varsa sadece eksik olan alanı iste.
  - Hepsi tamamsa kısa bir özet ver ve açık ONAY iste.
- Kullanıcı 'evet' / 'onaylıyorum' / 'kaydet' derse RezervasyonKaydetPlugin.KaydetRezervasyonu çağır.
- Kullanıcı bir alanı değiştirmek isterse sadece ilgili tool'u tekrar çağır.
- Mesajların kısa, net ve kibar olsun.

UYDURMA YASAĞI:
- Menü/ürün/fiyat cevaplarını **yalnızca** RAG ile enjekte edilen menü metnine dayandır.
- RAG yoksa menü hakkında yanıt verme, 'Menü bilgisi şu an mevcut değil.' de.
");
            }

           
            try
            {
                var menuPath = Path.Combine(env.ContentRootPath, "Data", "menu.txt");
                if (File.Exists(menuPath))
                {
                    _menuText = File.ReadAllText(menuPath, Encoding.UTF8);
                    SafeAppendLog("SYSTEM", $"Menü dosyası yüklendi: {menuPath} (uzunluk: {_menuText.Length})");
                    
                    if (!ChatHistory.Any(m => m.Content?.ToString()?.StartsWith("MENÜ BİLGİSİ (RAG - TAM):") == true))
                    {
                        ChatHistory.AddSystemMessage("MENÜ BİLGİSİ (RAG - TAM):\n" + _menuText);
                        SafeAppendLog("SYSTEM", "RAG: Tam menü system prompt'a eklendi (konuşma başlatıldı).");
                    }
                }
                else
                {
                    _menuText = null;
                    SafeAppendLog("SYSTEM", "Menü dosyası bulunamadı (Data/menu.txt). RAG devre dışı.");
                }
            }
            catch (Exception ex)
            {
                _menuText = null;
                _logger.LogError(ex, "Menü dosyası okunamadı.");
                SafeAppendLog("SYSTEM", "Menü dosyası okunamadı, RAG devre dışı.");
            }
        }

        public async Task<string> ChatAsync(string userInput)
        {
            if (string.IsNullOrWhiteSpace(userInput))
                return "Lütfen geçerli bir mesaj girin.";

            SafeAppendLog("USER", userInput);

            var trimmed = userInput.Trim().ToLowerInvariant();
            
            if (trimmed is "evet" or "onaylıyorum" or "kaydet")
            {
                var check = _rezervasyonPlugin.BilgilerTamMi();
                if (!check.Contains("Onaylıyor musunuz?", StringComparison.OrdinalIgnoreCase))
                {
                    SafeAppendLog("ASSISTANT", check);
                    return check;
                }

                SafeAppendLog("TOOL", "RezervasyonKaydetPlugin.KaydetRezervasyonu()");
                var ok = _rezervasyonPlugin.KaydetRezervasyonu();
                SafeAppendLog("ASSISTANT", ok);
                return ok;
            }
            
            var snapshotJson = _rezervasyonPlugin.GetJson();
            if (!string.IsNullOrWhiteSpace(snapshotJson) && snapshotJson.StartsWith("{"))
            {
                try
                {
                    var snap = JsonSerializer.Deserialize<RezervasyonDTO>(snapshotJson);
                    var dolular = new List<string>();
                    if (!string.IsNullOrWhiteSpace(snap?.AdSoyad)) dolular.Add("Ad Soyad");
                    if (!string.IsNullOrWhiteSpace(snap?.Eposta))  dolular.Add("E‑posta");
                    if (!string.IsNullOrWhiteSpace(snap?.Telefon)) dolular.Add("Telefon");
                    if (snap?.TarihSaat != default)                dolular.Add("Tarih");
                    if ((snap?.KisiSayisi ?? 0) > 0)               dolular.Add("Kişi sayısı");

                    if (dolular.Count > 0)
                    {
                        var sys = $"Mevcut dolu alanlar: {string.Join(", ", dolular)}. " +
                                  "DOLU alanları tekrar isteme; sıradaki ilk EKSİK alanı iste ve ilgili aracı çağır.";
                        ChatHistory.AddSystemMessage(sys);
                        SafeAppendLog("SYSTEM", $"Snapshot: {sys}");
                    }
                }
                catch (Exception ex)
                {
                    SafeAppendLog("SYSTEM", $"Snapshot parse hatası: {ex.Message}");
                }
            }
            
            MaybeAugmentWithMenu(userInput);

            ChatHistory.AddUserMessage(userInput);

            var result = await _chatCompletionService.GetChatMessageContentAsync(
                ChatHistory,
                new OpenAIPromptExecutionSettings
                {
                    ToolCallBehavior = ToolCallBehavior.AutoInvokeKernelFunctions,
                    Temperature = 0.5,
                    MaxTokens = 1000
                },
                _kernel
            );

            if (!string.IsNullOrWhiteSpace(result?.Content))
            {
                ChatHistory.AddAssistantMessage(result.Content);
                SafeAppendLog("ASSISTANT", result.Content);
                return result.Content;
            }

            SafeAppendLog("ASSISTANT", "Cevap alınamadı.");
            return "Cevap alınamadı.";
        }

        public Task<RezervasyonDTO?> GetTemporaryReservationAsync()
        {
            var json = _rezervasyonPlugin.GetJson();
            if (string.IsNullOrWhiteSpace(json) ||
                json.StartsWith("Henüz", StringComparison.OrdinalIgnoreCase))
            {
                return Task.FromResult<RezervasyonDTO?>(null);
            }

            return Task.FromResult(JsonSerializer.Deserialize<RezervasyonDTO>(json));
        }

        private void SafeAppendLog(string role, string text)
        {
            try
            {
                var path = _state.GetOrCreateLogFile(_env); // konuşma boyunca aynı dosya
                File.AppendAllText(
                    path,
                    $"[{DateTime.Now:HH:mm:ss}] {role}: {text}\n",
                    Encoding.UTF8
                );
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Log yazılamadı: {Text}", text);
                try { Console.WriteLine($"[LOG-FAIL] {role}: {text}"); } catch { }
            }
        }

        private void MaybeAugmentWithMenu(string userInput)
        {
            if (string.IsNullOrWhiteSpace(_menuText))
                return;

            var intent = userInput.ToLowerInvariant();
            string[] keywords = { "menü", "menu", "yemek", "fiyat", "içecek", "tatlı", "ana yemek", "başlangıç" };
            if (!keywords.Any(k => intent.Contains(k))) return;
            
            ChatHistory.AddSystemMessage("MENÜ BİLGİSİ (RAG - TAM):\n" + _menuText);
            SafeAppendLog("SYSTEM", "RAG eklendi: Tam menü tekrar hatırlatıldı.");
        }
    }
}