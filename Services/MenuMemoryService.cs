#pragma warning disable SKEXP0001
using Microsoft.SemanticKernel.Memory;

namespace ChatBotProject.Services
{
  
    public class MenuMemoryService
    {
        private readonly ISemanticTextMemory _memory;

      
        private const string MenuCollection = "fix-menu";
   
        private const string FixMenuId = "gunluk-menu";

        public MenuMemoryService(ISemanticTextMemory memory)
        {
            _memory = memory;
        }

       
        public async Task KaydetFixMenuyuAsync(string menuMetni)
        {
            if (string.IsNullOrWhiteSpace(menuMetni))
                return;

            await _memory.SaveInformationAsync(
                collection: MenuCollection,
                text: menuMetni.Trim(),
                id: FixMenuId
            );
        }

       
        public async Task<string> Ara(string aramaIfadesi)
        {
            var query = string.IsNullOrWhiteSpace(aramaIfadesi) ? "menü" : aramaIfadesi.Trim();

            await foreach (var item in _memory.SearchAsync(
                               collection: MenuCollection,
                               query: query,
                               limit: 1,
                               minRelevanceScore: 0.0))
            {
                if (!string.IsNullOrWhiteSpace(item.Metadata.Text))
                    return item.Metadata.Text;
            }

            return "Menü bilgisi bulunamadı.";
        }
    }
}
#pragma warning restore SKEXP0001