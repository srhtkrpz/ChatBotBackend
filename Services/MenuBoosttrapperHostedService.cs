#pragma warning disable SKEXP0001, SKEXP0050
using System.Text;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Primitives;

namespace ChatBotProject.Services
{
    public class MenuBootstrapperHostedService : IHostedService, IDisposable
    {
        private readonly ILogger<MenuBootstrapperHostedService> _logger;
        private readonly IConfiguration _config;
        private readonly IFileProvider _fileProvider;
        private readonly IServiceScopeFactory _scopeFactory;
        private IDisposable? _changeTokenSubscription;

        public MenuBootstrapperHostedService(
            ILogger<MenuBootstrapperHostedService> logger,
            IConfiguration config,
            IFileProvider fileProvider,
            IServiceScopeFactory scopeFactory)
        {
            _logger = logger;
            _config = config;
            _fileProvider = fileProvider;
            _scopeFactory = scopeFactory;
        }

        public async Task StartAsync(CancellationToken cancellationToken)
        {
            var relativePath = _config["Menu:FilePath"] ?? "Data/menu.txt";
            var file = _fileProvider.GetFileInfo(relativePath);

            if (!file.Exists)
            {
                _logger.LogWarning("Menü dosyası bulunamadı: {Path}", relativePath);
            }
            else
            {
                await LoadMenuAsync(file);
            }

            WatchFile(relativePath);
        }

        private void WatchFile(string relativePath)
        {
            _changeTokenSubscription = ChangeToken.OnChange(
                () => _fileProvider.Watch(relativePath),
                async () =>
                {
                    try
                    {
                        var file = _fileProvider.GetFileInfo(relativePath);
                        if (file.Exists)
                        {
                            _logger.LogInformation("Menü dosyası değişti, RAG yeniden yüklenecek: {Path}", relativePath);
                            await LoadMenuAsync(file);
                        }
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, "Menü dosyası değişikliği yüklenirken hata oluştu.");
                    }
                });
        }

        private async Task LoadMenuAsync(IFileInfo file)
        {
            using var scope = _scopeFactory.CreateScope();
            var menuService = scope.ServiceProvider.GetRequiredService<MenuMemoryService>();

            using var stream = file.CreateReadStream();
            using var reader = new StreamReader(stream, Encoding.UTF8, detectEncodingFromByteOrderMarks: true);
            var content = await reader.ReadToEndAsync();

            if (string.IsNullOrWhiteSpace(content))
            {
                _logger.LogWarning("Menü dosyası boş görünüyor: {Path}", file.PhysicalPath);
                return;
            }

            await menuService.KaydetFixMenuyuAsync(content);
            _logger.LogInformation("Menü RAG hafızasına yüklendi. ({Length} karakter)", content.Length);
        }

        public Task StopAsync(CancellationToken cancellationToken)
        {
            _changeTokenSubscription?.Dispose();
            return Task.CompletedTask;
        }

        public void Dispose()
        {
            _changeTokenSubscription?.Dispose();
        }
    }
}
#pragma warning restore SKEXP0001, SKEXP0050