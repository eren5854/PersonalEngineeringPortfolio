using Microsoft.AspNetCore.Mvc;
using PersonalEngineeringPortfolio.Areas.Admin.Models;

namespace PersonalEngineeringPortfolio.Services.DashboardServices;

public interface IDashboardService
{
    Task<DashboardViewModel> GetAsync(string userName, IUrlHelper url, CancellationToken cancellationToken);
}
