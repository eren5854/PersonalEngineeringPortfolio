using PersonalEngineeringPortfolio.Models.ViewModels;

namespace PersonalEngineeringPortfolio.Services.PortfolioServices;

public interface IPortfolioService
{
    Task<HomeViewModel> GetHomeAsync(CancellationToken cancellationToken);

    /// <summary>Admin panelinde içerik değişince ana sayfa önbelleğini temizler.</summary>
    void InvalidateCache();
}
