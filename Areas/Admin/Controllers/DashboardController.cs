using Microsoft.AspNetCore.Mvc;
using PersonalEngineeringPortfolio.Extensions;
using PersonalEngineeringPortfolio.Services.DashboardServices;

namespace PersonalEngineeringPortfolio.Areas.Admin.Controllers;

public sealed class DashboardController(IDashboardService dashboardService) : AdminControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var userName = User.FindFirst(AuthCookie.UserNameClaim)?.Value ?? "admin";
        var model = await dashboardService.GetAsync(userName, Url, cancellationToken);
        return View(model);
    }
}
