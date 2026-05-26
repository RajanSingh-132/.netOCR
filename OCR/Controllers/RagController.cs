using Microsoft.AspNetCore.Mvc;
using OCR.Models;
using OCR.Services;

namespace OCR.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class RagController : ControllerBase
    {
        private readonly RagService _ragService;
        private readonly ChatService _chatService;

        public RagController(RagService ragService, ChatService chatService)
        {
            _ragService = ragService;
            _chatService = chatService;
        }

        // ─────────────────────────────────────────────────────
        // API 1: Upload PDF or Image
        // Extract → chunk → embed → store → return JSON
        // ─────────────────────────────────────────────────────
        [HttpPost("upload")]
        public async Task<IActionResult> Upload(IFormFile file)
        {
            if (file == null || file.Length == 0)
                return BadRequest(new { error = "No file uploaded." });

            var allowedExtensions = new[]
            {
                ".pdf", ".jpg", ".jpeg",
                ".png", ".bmp", ".tiff", ".tif"
            };

            var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
            if (!allowedExtensions.Contains(extension))
                return BadRequest(new
                {
                    error = $"Unsupported file type '{extension}'.",
                    supported = string.Join(", ", allowedExtensions)
                });

            try
            {
                var result = await _ragService.ProcessUploadAsync(file);
                return Ok(result);
            }
            catch (Exception ex)
            {
                return BadRequest(new { error = ex.Message });
            }
        }

        // ─────────────────────────────────────────────────────
        // API 2: Ask Question (Chat RAG)
        // 1st call → auto loads JSON → chunks → embeds → stores
        // 2nd+ calls → reuses stored chunks from DB
        // No conversation stored in DB ever
        // ─────────────────────────────────────────────────────
        [HttpPost("ask")]
        public async Task<IActionResult> Ask([FromBody] ChatRequest request)
        {
            if (request == null)
                return BadRequest(new { error = "Request body is required." });

            if (string.IsNullOrWhiteSpace(request.Question))
                return BadRequest(new { error = "Question cannot be empty." });

            if (string.IsNullOrWhiteSpace(request.ConversationId))
                return BadRequest(new { error = "ConversationId cannot be empty." });

            try
            {
                var response = await _chatService.AskAsync(request);
                return Ok(response);
            }
            catch (Exception ex)
            {
                return BadRequest(new { error = ex.Message });
            }
        }
    }
}