using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using PersonalEngineeringPortfolio.Services.ContactMessageServices;
using System.Text.Json;

namespace PersonalEngineeringPortfolio.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize]
public abstract class AdminControllerBase : Controller
{
    public const string ToastKey = "admin.toast";

    /// <summary>Bir sonraki sayfada gösterilecek bildirim (PRG deseni için TempData'da tutulur).</summary>
    protected void Toast(string message, string type = "success") =>
        TempData[ToastKey] = JsonSerializer.Serialize(new { message, type });

    public override async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        // Sidebar'daki okunmamış mesaj rozeti
        var messages = HttpContext.RequestServices.GetRequiredService<IContactMessageService>();
        ViewData["UnreadCount"] = await messages.GetUnreadCount(HttpContext.RequestAborted);
        ViewData["Section"] ??= GetType().Name.Replace("Controller", string.Empty);

        await next();
    }
}
