using ED.Result;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using PersonalEngineeringPortfolio.DTOs.LoginDtos;
using PersonalEngineeringPortfolio.Extensions;
using PersonalEngineeringPortfolio.Services.AuthServices;

namespace PersonalEngineeringPortfolio.Controllers;

public sealed class LoginController(IAuthService authService) : Controller
{
    private const string AdminPanelUrl = "/admin-panel";

    [AllowAnonymous]
    [HttpGet("/login")]
    public IActionResult Index(string? returnUrl)
    {
        // Zaten giriş yapılmışsa tekrar login ekranı gösterme
        if (User.Identity?.IsAuthenticated == true)
            return LocalRedirect(SafeReturnUrl(returnUrl));

        ViewData["ReturnUrl"] = SafeReturnUrl(returnUrl);
        return View();
    }

    [AllowAnonymous]
    [HttpPost("/login")]
    [EnableRateLimiting(RateLimitPolicies.Login)]
    [RequestSizeLimit(8 * 1024)]
    public async Task<IActionResult> Login([FromBody] LoginRequestDto? request, [FromQuery] string? returnUrl, CancellationToken cancellationToken)
    {
        if (request is null || string.IsNullOrWhiteSpace(request.EmailOrUserName) || string.IsNullOrWhiteSpace(request.Password))
            return BadRequest(new { message = "Kullanıcı adı/e-posta ve şifre alanları zorunludur." });

        if (request.EmailOrUserName.Length > 256 || request.Password.Length > 256)
            return BadRequest(new { message = "Geçersiz giriş bilgisi." });

        Result<LoginResponseDto> result = await authService.LoginAsync(request, cancellationToken);

        if (!result.IsSuccessful || result.Data is null)
        {
            string message = string.Join(" ", result.ErrorMessages ?? []);
            int status = result.StatusCode is >= 400 and < 600 ? result.StatusCode : StatusCodes.Status401Unauthorized;
            return StatusCode(status, new { message = string.IsNullOrWhiteSpace(message) ? "Giriş başarısız." : message });
        }

        // Token JS'e verilmez; XSS'e karşı HttpOnly cookie içinde tutulur
        AuthCookie.Write(Response, result.Data.Token, result.Data.ExpiresAt, request.RememberMe);

        return Ok(new { redirectUrl = SafeReturnUrl(returnUrl) });
    }

    [Authorize]
    [HttpPost("/logout")]
    public IActionResult Logout()
    {
        AuthCookie.Delete(Response);
        return Redirect("/login");
    }

    /// <summary>Open redirect saldırısına karşı yalnızca admin paneli içindeki yerel adreslere izin verir.</summary>
    private string SafeReturnUrl(string? returnUrl) =>
        !string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl) &&
        returnUrl.StartsWith(AdminPanelUrl, StringComparison.OrdinalIgnoreCase)
            ? returnUrl
            : AdminPanelUrl;
}
