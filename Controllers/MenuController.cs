using Microsoft.AspNetCore.Mvc;
using ChatBotProject.Services;

namespace ChatBotProject.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class MenuController : ControllerBase
    {
        private readonly MenuMemoryService _menuMemory;

        public MenuController(MenuMemoryService menuMemory)
        {
            _menuMemory = menuMemory;
        }

      
        [HttpPost("kaydet")]
        public async Task<IActionResult> Kaydet([FromBody] string menuMetni)
        {
            if (string.IsNullOrWhiteSpace(menuMetni))
                return BadRequest("Menü metni boş olamaz.");

            await _menuMemory.KaydetFixMenuyuAsync(menuMetni);
            return Ok("Menü başarıyla kaydedildi.");
        }

        [HttpGet("ara")]
        public async Task<IActionResult> Ara([FromQuery] string query)
        {
            var sonuc = await _menuMemory.Ara(query);
            return Ok(sonuc);
        }
    }
}