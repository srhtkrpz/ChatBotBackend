using Microsoft.AspNetCore.Mvc;
using ChatBotProject.Services;

namespace ChatBotProject.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class ChatController : ControllerBase
    {
        private readonly SemanticKernelService _semanticKernelService;

        public ChatController(SemanticKernelService semanticKernelService)
        {
            _semanticKernelService = semanticKernelService;
        }

        [HttpPost]
        public async Task<IActionResult> Chat([FromBody] ChatRequest request)
        {
            if (request == null || string.IsNullOrWhiteSpace(request.Message))
                return BadRequest(new { response = "Mesaj boş olamaz." });

            var response = await _semanticKernelService.ChatAsync(request.Message);

  
            return Ok(new { response });
        }

     
        [HttpOptions]
        public IActionResult Options()
        {
            Response.Headers.Add("Allow", "POST,OPTIONS");
            Response.Headers.Add("Access-Control-Allow-Origin", "*");
            Response.Headers.Add("Access-Control-Allow-Methods", "POST,OPTIONS");
            Response.Headers.Add("Access-Control-Allow-Headers", "Content-Type, Authorization");
            return Ok();
        }
    }

    public class ChatRequest
    {
        public string Message { get; set; } = string.Empty;
    }
}