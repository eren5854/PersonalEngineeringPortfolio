using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PersonalEngineeringPortfolio.Areas.Admin.Models;
using PersonalEngineeringPortfolio.Context;
using PersonalEngineeringPortfolio.Models;

namespace PersonalEngineeringPortfolio.Services.DashboardServices;

/// <summary>Admin dashboard'u için özet istatistikler, içerik kontrol listesi ve son aktiviteler.</summary>
public sealed class DashboardService(ApplicationDbContext context) : IDashboardService
{
    private sealed record ActivityRow(Guid Id, string Title, DateTime Created, DateTime Updated);

    public async Task<DashboardViewModel> GetAsync(string userName, IUrlHelper url, CancellationToken ct)
    {
        string U(string controller, string action = "Index") => url.Action(action, controller, new { area = "Admin" })!;

        var profile = await context.Set<SiteProfile>().AsNoTracking().OrderBy(p => p.CreatedAt).FirstOrDefaultAsync(ct);

        int projects = await context.Set<Project>().CountAsync(ct);
        int projectsWithImage = await context.Set<Project>().CountAsync(p => p.ImagePath != null, ct);
        int skills = await context.Set<Skill>().CountAsync(ct);
        int skillCategories = await context.Set<SkillCategory>().CountAsync(ct);
        int educations = await context.Set<Education>().CountAsync(ct);
        int experiences = await context.Set<WorkExperience>().CountAsync(ct);
        int socialLinks = await context.Set<SocialLink>().CountAsync(ct);
        int placeholderLinks = await context.Set<SocialLink>().CountAsync(s => s.Url.Contains("kullaniciadi"), ct);
        int heroRoles = await context.Set<HeroRole>().CountAsync(ct);

        int hidden =
            await context.Set<Project>().CountAsync(x => !x.IsActive, ct) +
            await context.Set<Skill>().CountAsync(x => !x.IsActive, ct) +
            await context.Set<SkillCategory>().CountAsync(x => !x.IsActive, ct) +
            await context.Set<ProjectCategory>().CountAsync(x => !x.IsActive, ct) +
            await context.Set<Education>().CountAsync(x => !x.IsActive, ct) +
            await context.Set<WorkExperience>().CountAsync(x => !x.IsActive, ct) +
            await context.Set<SocialLink>().CountAsync(x => !x.IsActive, ct) +
            await context.Set<HeroRole>().CountAsync(x => !x.IsActive, ct) +
            await context.Set<MenuItem>().CountAsync(x => !x.IsActive, ct) +
            await context.Set<Expertise>().CountAsync(x => !x.IsActive, ct);

        // Mesaj istatistikleri
        var messages = context.Set<ContactMessage>().AsNoTracking();
        int unread = await messages.CountAsync(m => !m.IsRead, ct);
        int totalMessages = await messages.CountAsync(ct);
        DateTime today = DateTime.UtcNow.Date;
        DateTime from14 = today.AddDays(-13);
        int last30 = await messages.CountAsync(m => m.CreatedAt >= today.AddDays(-29), ct);
        var recentDates = await messages.Where(m => m.CreatedAt >= from14).Select(m => m.CreatedAt).ToListAsync(ct);
        var perDay = Enumerable.Range(0, 14).Select(i => recentDates.Count(d => d.Date == from14.AddDays(i))).ToList();
        var recentMessages = await messages.OrderByDescending(m => m.CreatedAt).Take(5).ToListAsync(ct);

        // Dağılımlar
        var skillDistribution = await context.Set<SkillCategory>().AsNoTracking()
            .OrderBy(c => c.DisplayOrder)
            .Select(c => new DistributionItem(c.ChannelCode + " · " + c.Name, c.Skills.Count(s => !s.IsDeleted)))
            .ToListAsync(ct);
        var projectDistribution = await context.Set<ProjectCategory>().AsNoTracking()
            .OrderBy(c => c.DisplayOrder)
            .Select(c => new DistributionItem(c.Name, c.Projects.Count(p => !p.IsDeleted)))
            .ToListAsync(ct);

        // İçerik kontrol listesi
        var checklist = new List<ChecklistItem>
        {
            new("Ad soyad girildi", profile is not null && profile.FullName != "Adınız Soyadınız" && profile.FullName.Length > 0, U("Profile")),
            new("Profil fotoğrafı yüklendi", profile?.PhotoPath is not null, U("Profile")),
            new("Hakkımda yazısı düzenlendi", profile is not null && !profile.AboutText.StartsWith("Merhaba, ben elektrik-elektronik mühendisiyim. Gömülü sistemler, güç elektroniği ve otomasyon alanlarında;"), U("Profile")),
            new("Gerçek iletişim bilgileri girildi", profile is not null && profile.Email != "ornek@eposta.com", U("Profile")),
            new("Sosyal medya bağlantıları güncellendi", socialLinks > 0 && placeholderLinks == 0, U("SocialLinks")),
            new("En az 3 proje eklendi", projects >= 3, U("Projects")),
            new("Projelere görsel eklendi", projects > 0 && projectsWithImage == projects, U("Projects")),
            new("Eğitim ve deneyim girildi", educations > 0 && experiences > 0, U("Educations")),
        };

        // Son aktiviteler (tüm içerik tablolarından en son güncellenenler)
        var activity = new List<ActivityItem>();
        async Task AddActivity<T>(string type, string controller, Func<IQueryable<T>, IQueryable<ActivityRow>> select) where T : Entity
        {
            var rows = await select(context.Set<T>().AsNoTracking().OrderByDescending(x => x.UpdatedAt).Take(6)).ToListAsync(ct);
            activity.AddRange(rows.Select(r => new ActivityItem(type, r.Title, r.Updated,
                url.Action("Edit", controller, new { area = "Admin", id = r.Id })!, (r.Updated - r.Created).TotalSeconds < 2)));
        }

        await AddActivity<Project>("Proje", "Projects", q => q.Select(x => new ActivityRow(x.Id, x.Title, x.CreatedAt, x.UpdatedAt)));
        await AddActivity<Skill>("Yetenek", "Skills", q => q.Select(x => new ActivityRow(x.Id, x.Name, x.CreatedAt, x.UpdatedAt)));
        await AddActivity<Education>("Eğitim", "Educations", q => q.Select(x => new ActivityRow(x.Id, x.Title, x.CreatedAt, x.UpdatedAt)));
        await AddActivity<WorkExperience>("Deneyim", "Experiences", q => q.Select(x => new ActivityRow(x.Id, x.Title, x.CreatedAt, x.UpdatedAt)));
        await AddActivity<SocialLink>("Sosyal", "SocialLinks", q => q.Select(x => new ActivityRow(x.Id, x.Url, x.CreatedAt, x.UpdatedAt)));
        await AddActivity<HeroRole>("Unvan", "HeroRoles", q => q.Select(x => new ActivityRow(x.Id, x.Title, x.CreatedAt, x.UpdatedAt)));
        if (profile is not null)
            activity.Add(new ActivityItem("Profil", "Site profili", profile.UpdatedAt, U("Profile"), (profile.UpdatedAt - profile.CreatedAt).TotalSeconds < 2));

        return new DashboardViewModel
        {
            UserName = userName,
            FullName = profile?.FullName ?? userName,
            PhotoPath = profile?.PhotoPath,
            Stats =
            [
                new("Proje", projects, "projects", U("Projects"), projectsWithImage == projects ? "Tümü görselli" : $"{projects - projectsWithImage} görselsiz", "cyan"),
                new("Yetenek", skills, "skills", U("Skills"), $"{skillCategories} kanal", "blue"),
                new("Zaman çizelgesi", educations + experiences, "timeline", U("Educations"), $"{educations} eğitim · {experiences} deneyim", "violet"),
                new("Okunmamış mesaj", unread, "mail", U("Messages"), $"Toplam {totalMessages} mesaj", unread > 0 ? "pink" : "cyan")
            ],
            UnreadMessages = unread,
            TotalMessages = totalMessages,
            MessagesLast30Days = last30,
            MessagesPerDay = perDay,
            RecentMessages = recentMessages,
            SkillDistribution = skillDistribution,
            ProjectDistribution = projectDistribution,
            Checklist = checklist,
            RecentActivity = activity.OrderByDescending(a => a.UpdatedAt).Take(7).ToList(),
            HiddenItems = hidden
        };
    }
}
