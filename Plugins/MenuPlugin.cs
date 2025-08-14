using System.ComponentModel;
using Microsoft.SemanticKernel;
using ChatBotProject.Services;

namespace ChatBotProject.Plugins
{
    public class MenuPlugin
    {
        private readonly MenuMemoryService _menuMemory;

        public MenuPlugin(MenuMemoryService menuMemory)
        {
            _menuMemory = menuMemory;
        }

      
        [KernelFunction, Description("Günlük sabit menünün tamamını kullanıcıyla paylaşır.")]
        public async Task<string> TumMenuyuGetir()
        {
           
            var menu = await _menuMemory.Ara("");
            return string.IsNullOrWhiteSpace(menu)
                ? "Menü bilgisi bulunamadı."
                : menu;
        }

       
        [KernelFunction, Description("Kullanıcının belirttiği bir anahtar kelimeye göre menüde arama yapar ve eşleşen menü bilgisini döndürür.")]
        public async Task<string> MenudeAra(
            [Description("Aranacak ifade (ör. 'tavuk', 'çorba', 'tatlı')")]
            string ifade)
        {
            var query = (ifade ?? string.Empty).Trim();
            var sonuc = await _menuMemory.Ara(string.IsNullOrWhiteSpace(query) ? "" : query);
            return string.IsNullOrWhiteSpace(sonuc)
                ? "Menü bilgisi bulunamadı."
                : sonuc;
        }
    }
}