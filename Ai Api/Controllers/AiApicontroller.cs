using DataAccess.Cloudflare_Ai_Api;
using DataAccess.Groq_Ai_Api;
using DataAccess.Services;
using Microsoft.AspNetCore.Mvc;

namespace Ai_Api.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class AiApiController : ControllerBase
    {
        [HttpPost("generate/Gemini")]
        public async Task<IActionResult> GeminiGenerator(
            [FromBody] Dtos.AiGenerateRequest request,
            [FromServices] GeminiService geminiService,
            CancellationToken cancellationToken)
        {
            if (string.IsNullOrWhiteSpace(request.Prompt))
            {
                return BadRequest(new { error = "Prompt cannot be empty." });
            }

            try
            {
                var result = await geminiService.GenerateAsync(
                    request.Prompt,
                    request.Schema,
                    request.Tokens,
                    request.Temperature,
                    cancellationToken
                );

                return Content(result, "application/json");
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                return StatusCode(499, new { error = "Request was cancelled by the client." });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    error = ex.Message,
                    details = ex.InnerException?.Message
                });
            }
        }

        [HttpPost("generate/Groq")]
        public async Task<IActionResult> GroqGenerator(
            [FromBody] Dtos.AiGenerateRequest request,
            [FromServices] GroqService groqService,
            CancellationToken cancellationToken)
        {
            if (string.IsNullOrWhiteSpace(request.Prompt))
            {
                return BadRequest(new { error = "Prompt cannot be empty." });
            }

            try
            {
                var result = await groqService.GenerateAsync(
                    request.Prompt,
                    request.Schema,
                    request.Tokens,
                    request.Temperature,
                    cancellationToken
                );

                return Content(result, "application/json");
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                return StatusCode(499, new { error = "Request was cancelled by the client." });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    error = ex.Message,
                    details = ex.InnerException?.Message
                });
            }
        }

        [HttpPost("generate/Cloudflare")]
        public async Task<IActionResult> CloudflareGenerator(
            [FromBody] Dtos.AiGenerateRequest request,
            [FromServices] CloudflareService cloudflareService,
            CancellationToken cancellationToken)
        {
            if (string.IsNullOrWhiteSpace(request.Prompt))
            {
                return BadRequest(new { error = "Prompt cannot be empty." });
            }

            try
            {
                var result = await cloudflareService.GenerateAsync(
                    request.Prompt,
                    request.Schema,
                    request.Tokens,
                    request.Temperature,
                    cancellationToken
                );

                return Content(result, "application/json");
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                return StatusCode(499, new { error = "Request was cancelled by the client." });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    error = ex.Message,
                    details = ex.InnerException?.Message
                });
            }
        }
    }
}
