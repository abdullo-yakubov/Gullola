using FlowerShop.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FlowerShop.API.Controllers;

[ApiController]
[Route("api/v1/ai")]
public class AiController(IAiAssistantService ai) : ControllerBase
{
    public record GreetingRequest(string Occasion, string Recipient, string Language = "ru");

    [HttpPost("greeting")]
    [AllowAnonymous]
    public async Task<IActionResult> GenerateGreeting([FromBody] GreetingRequest req, CancellationToken ct)
    {
        var text = await ai.GenerateGreetingMessageAsync(req.Occasion, req.Recipient, req.Language, ct);
        return Ok(new { success = true, data = new { greeting = text, mode = "deterministic-fallback" } });
    }
}
