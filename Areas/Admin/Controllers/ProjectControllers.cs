using ED.GenericRepository;
using Microsoft.EntityFrameworkCore;
using PersonalEngineeringPortfolio.Areas.Admin.Models;
using PersonalEngineeringPortfolio.Models;
using PersonalEngineeringPortfolio.Repositories.ProjectCategoryRepositories;
using PersonalEngineeringPortfolio.Repositories.ProjectRepositories;

namespace PersonalEngineeringPortfolio.Areas.Admin.Controllers;

/// <summary>Projeler bölümündeki filtre butonları (en fazla 4).</summary>
public sealed class ProjectCategoriesController(IProjectCategoryRepository repository, IUnitOfWork unitOfWork)
    : CrudControllerBase<ProjectCategory>(repository, unitOfWork)
{
    protected override string Title => "Proje Kategorileri";
    protected override string ItemName => "kategori";
    protected override string Description => "Projeler bölümündeki filtre butonları.";
    protected override int? MaxItems => 4;

    protected override IReadOnlyList<FieldDef> Fields =>
    [
        new(nameof(ProjectCategory.Name)) { Placeholder = "Örn. Gömülü" },
        new(nameof(ProjectCategory.Slug)) { Placeholder = "gomulu", Pattern = "[a-z0-9]+(-[a-z0-9]+)*", Hint = "Küçük harf, rakam ve tire. Örn: gomulu, guc-elektronigi" },
        OrderField, ActiveField
    ];

    protected override IReadOnlyList<ColumnDef<ProjectCategory>> Columns =>
    [
        new("Kategori", x => x.Name, CellKind.Strong),
        new("Kısa ad", x => x.Slug, CellKind.Mono),
        new("Proje", x => x.Projects.Count.ToString(), CellKind.Muted)
    ];

    protected override IQueryable<ProjectCategory> Include(IQueryable<ProjectCategory> query) => query.Include(x => x.Projects);

    protected override async Task ValidateAsync(ProjectCategory entity, bool isNew, CancellationToken ct)
    {
        entity.Slug = entity.Slug.ToLowerInvariant();
        AdminFormHelper.ValidateSlug(ModelState, nameof(ProjectCategory.Slug), entity.Slug);
        if (await Repository.GetAll().AnyAsync(x => x.Id != entity.Id && x.Slug == entity.Slug, ct))
            ModelState.AddModelError(nameof(ProjectCategory.Slug), "Bu kısa ad başka bir kategoride kullanılıyor.");
    }

    protected override async Task<string?> GetDeleteBlockReasonAsync(ProjectCategory entity, CancellationToken ct)
    {
        int count = await Repository.GetAll().Where(x => x.Id == entity.Id).SelectMany(x => x.Projects).CountAsync(ct);
        return count > 0 ? $"Bu kategoride {count} proje var. Önce projeleri silin veya başka kategoriye taşıyın." : null;
    }
}

/// <summary>Projeler bölümündeki kartlar.</summary>
public sealed class ProjectsController(IProjectRepository repository, IProjectCategoryRepository categories, IUnitOfWork unitOfWork)
    : CrudControllerBase<Project>(repository, unitOfWork)
{
    protected override string Title => "Projeler";
    protected override string ItemName => "proje";
    protected override string Description => "Projeler bölümündeki kartlar. Görsel eklenmezse renkli bir kapak otomatik oluşturulur.";
    protected override string EmptyHint => "Proje eklemeden önce en az bir proje kategorisi oluşturun.";

    protected override IReadOnlyList<FieldDef> Fields =>
    [
        new(nameof(Project.Title)) { Placeholder = "Örn. Akıllı Enerji Sayacı" },
        new(nameof(Project.ProjectCategoryId), FieldKind.Select) { EmptyOption = "Kategori seçin" },
        new(nameof(Project.Url), FieldKind.Url) { Placeholder = "https://github.com/...", Wide = true },
        new(nameof(Project.ImagePath), FieldKind.Image) { UploadFolder = "projects", Wide = true, Hint = "JPG, PNG, WEBP veya GIF · en fazla 5 MB · önerilen oran 16:9" },
        OrderField, ActiveField
    ];

    protected override IReadOnlyList<ColumnDef<Project>> Columns =>
    [
        new("Görsel", x => x.ImagePath, CellKind.Image),
        new("Proje", x => x.Title, CellKind.Strong),
        new("Kategori", x => x.ProjectCategory?.Name ?? "—", CellKind.Badge),
        new("Bağlantı", x => x.Url, CellKind.Link)
    ];

    protected override IQueryable<Project> Include(IQueryable<Project> query) => query.Include(x => x.ProjectCategory);

    protected override async Task<IReadOnlyDictionary<string, IReadOnlyList<SelectOption>>> GetOptionsAsync(CancellationToken ct)
    {
        var list = await categories.GetAll().AsNoTracking()
            .OrderBy(c => c.DisplayOrder)
            .Select(c => new SelectOption(c.Id.ToString(), c.Name))
            .ToListAsync(ct);
        return new Dictionary<string, IReadOnlyList<SelectOption>> { [nameof(Project.ProjectCategoryId)] = list };
    }

    protected override async Task ValidateAsync(Project entity, bool isNew, CancellationToken ct)
    {
        AdminFormHelper.ValidateHttpUrl(ModelState, nameof(Project.Url), entity.Url);
        if (entity.ProjectCategoryId is null || !await categories.GetAll().AnyAsync(c => c.Id == entity.ProjectCategoryId, ct))
            ModelState.AddModelError(nameof(Project.ProjectCategoryId), "Bir kategori seçin.");
    }
}
