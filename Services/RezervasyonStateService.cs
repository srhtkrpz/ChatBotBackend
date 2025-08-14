using ChatBotProject.Models;
using Microsoft.SemanticKernel.ChatCompletion;

namespace ChatBotProject.Services
{
    public class RezervasyonStateService
    {
        private Rezervasyon _geciciRezervasyon = new Rezervasyon();
        public ChatHistory ChatHistory { get; } = new ChatHistory();


        private string? _logFilePath;

        public Rezervasyon GetOrCreate()
        {
            return _geciciRezervasyon;
        }
        public string GetOrCreateLogFile(IWebHostEnvironment env)
        {
            if (!string.IsNullOrEmpty(_logFilePath))
                return _logFilePath;

            var logsDir = Path.Combine(env.ContentRootPath, "Logs");
            Directory.CreateDirectory(logsDir);
            _logFilePath = Path.Combine(logsDir, $"conversation_{DateTime.Now:yyyy-MM-dd_HH-mm-ss}.txt");

            File.AppendAllText(
                _logFilePath,
                $"[{DateTime.Now:HH:mm:ss}] SYSTEM: Konuşma log dosyası oluşturuldu. (root: {env.ContentRootPath})\n"
            );

            return _logFilePath;
        }

        
        public void Clear()
        {
            _geciciRezervasyon = new Rezervasyon();
            ChatHistory.Clear();
            _logFilePath = null; 
        }
    }
}