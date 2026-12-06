using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using PersonalEngineeringPortfolio.Context;
using PersonalEngineeringPortfolio.Models;
using PersonalEngineeringPortfolio.Models.ViewModels;

namespace PersonalEngineeringPortfolio.Services.PortfolioServices;

public sealed class PortfolioService(ApplicationDbContext context, IMemoryCache cache) : IPortfolioService
{
    private const string CacheKey = "portfolio:home";

    public async Task<HomeViewModel> GetHomeAsync(CancellationToken cancellationToken)
    {
        if (cache.TryGetValue(CacheKey, out HomeViewModel? cached) && cached is not null)
            return cached;

        var model = await LoadAsync(cancellationToken);
        cache.Set(CacheKey, model, TimeSpan.FromMinutes(10));
        return model;
    }

    public void InvalidateCache() => cache.Remove(CacheKey);

    private async Task<HomeViewModel> LoadAsync(CancellationToken ct)
    {
        var profile = await context.Set<SiteProfile>().AsNoTracking()
            .OrderBy(p => p.CreatedAt)
            .FirstOrDefaultAsync(ct) ?? new SiteProfile { SiteTitle = "Portfolyo", FullName = "Adınız Soyadınız" };

        var skillCategories = await context.Set<SkillCategory>().AsNoTracking()
            .Where(c => c.IsActive)
            .OrderBy(c => c.DisplayOrder).ThenBy(c => c.CreatedAt)
            .Select(c => new SkillCategory
            {
                Id = c.Id,
                Name = c.Name,
                ChannelCode = c.ChannelCode,
                WaveType = c.WaveType,
                DisplayOrder = c.DisplayOrder,
                Skills = c.Skills.Where(s => s.IsActive && !s.IsDeleted)
                    .OrderBy(s => s.DisplayOrder).ThenBy(s => s.CreatedAt).ToList()
            })
            .ToListAsync(ct);

        var projectCategories = await Ordered(context.Set<ProjectCategory>()).ToListAsync(ct);
        var activeCategoryIds = projectCategories.Select(c => c.Id).ToHashSet();

        var projects = (await Ordered(context.Set<Project>()).ToListAsync(ct))
            .Where(p => p.ProjectCategoryId is not null && activeCategoryIds.Contains(p.ProjectCategoryId.Value))
            .ToList();

        return new HomeViewModel
        {
            Profile = profile,
            MenuItems = await Ordered(context.Set<MenuItem>()).ToListAsync(ct),
            HeroRoles = await Ordered(context.Set<HeroRole>()).ToListAsync(ct),
            SocialLinks = await Ordered(context.Set<SocialLink>()).ToListAsync(ct),
            Educations = await Ordered(context.Set<Education>()).ToListAsync(ct),
            WorkExperiences = await Ordered(context.Set<WorkExperience>()).ToListAsync(ct),
            SkillCategories = skillCategories,
            ProjectCategories = projectCategories,
            Projects = projects,
            Expertises = await Ordered(context.Set<Expertise>()).ToListAsync(ct)
        };
    }

    private static IQueryable<T> Ordered<T>(IQueryable<T> query) where T : OrderedEntity =>
        query.AsNoTracking().Where(x => x.IsActive).OrderBy(x => x.DisplayOrder).ThenBy(x => x.CreatedAt);
}
