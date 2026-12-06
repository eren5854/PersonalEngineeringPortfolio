using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using PersonalEngineeringPortfolio.DTOs.ContactMessageDtos;
using PersonalEngineeringPortfolio.Extensions;
using PersonalEngineeringPortfolio.Models;
using PersonalEngineeringPortfolio.Services.ContactMessageServices;
using PersonalEngineeringPortfolio.Services.PortfolioServices;
using System.Diagnostics;

namespace PersonalEngineeringPortfolio.Controllers;

public sealed class HomeController(
    IPortfolioService portfolioService,
    IContactMessageService contactMessageService) : Controller
{
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var model = await portfolioService.GetHomeAsync(cancellationToken);
        return View(model);
    }

    /// <summary>İletişim terminalinden gelen mesajı kaydeder (CSRF + rate limit + honeypot korumalı).</summary>
    [HttpPost("/contact")]
    [EnableRateLimiting(RateLimitPolicies.Contact)]
    [RequestSizeLimit(16 * 1024)]
    public async Task<IActionResult> Contact([FromBody] CreateContactMessageDto? request, CancellationToken cancellationToken)
    {
        if (request is null)
            return BadRequest(new { message = "Geçersiz istek." });

        // Bot tuzağı doldurulmuşsa başarılıymış gibi davran ama kaydetme
        if (!string.IsNullOrWhiteSpace(request.Website))
            return Ok(new { message = "Mesajınız iletildi." });

        var result = await contactMessageService.Create(request, cancellationToken);
        if (!result.IsSuccessful)
            return BadRequest(new { message = string.Join(" ", result.ErrorMessages ?? []) });

        return Ok(new { message = result.Data });
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error(int? code)
    {
        int statusCode = code ?? (HttpContext.Features.Get<IExceptionHandlerPathFeature>() is not null ? 500 : Response.StatusCode);
        if (statusCode < 400) statusCode = 500;

        return View(new ErrorViewModel
        {
            StatusCode = statusCode,
            RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier
        });
    }
}
