namespace PersonalEngineeringPortfolio.Models.ViewModels;

/// <summary>Ana sayfanın ihtiyaç duyduğu tüm içerik (yalnızca yayında olan kayıtlar).</summary>
public sealed class HomeViewModel
{
    public required SiteProfile Profile { get; init; }
    public IReadOnlyList<MenuItem> MenuItems { get; init; } = [];
    public IReadOnlyList<HeroRole> HeroRoles { get; init; } = [];
    public IReadOnlyList<SocialLink> SocialLinks { get; init; } = [];
    public IReadOnlyList<Education> Educations { get; init; } = [];
    public IReadOnlyList<WorkExperience> WorkExperiences { get; init; } = [];
    public IReadOnlyList<SkillCategory> SkillCategories { get; init; } = [];
    public IReadOnlyList<ProjectCategory> ProjectCategories { get; init; } = [];
    public IReadOnlyList<Project> Projects { get; init; } = [];
    public IReadOnlyList<Expertise> Expertises { get; init; } = [];
}
