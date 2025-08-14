using System;
using System.IO;
using System.Threading.Tasks;
using Microsoft.SemanticKernel;

namespace Plugins
{
    public class LoggerPlugin
    {
        private readonly string _logFilePath = "chatlog.txt";

        [KernelFunction("log_message")]
        public async Task<string> LogMessageAsync(string role, string message)
        {
            try
            {
                var logEntry = $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} [{role}] {message}{Environment.NewLine}";
                await File.AppendAllTextAsync(_logFilePath, logEntry);
                return "Mesaj loglandı.";
            }
            catch (Exception ex)
            {
                return $"Loglama hatası: {ex.Message}";
            }
        }
    }
}