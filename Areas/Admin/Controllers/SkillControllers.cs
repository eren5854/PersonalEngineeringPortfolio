using ED.GenericRepository;
using Microsoft.EntityFrameworkCore;
using PersonalEngineeringPortfolio.Areas.Admin.Models;
using PersonalEngineeringPortfolio.Models;
using PersonalEngineeringPortfolio.Repositories.SkillCategoryRepositories;
using PersonalEngineeringPortfolio.Repositories.SkillRepositories;

namespace PersonalEngineeringPortfolio.Areas.Admin.Controllers;

public static class WaveTypeLabels
{
    public static string Of(WaveType type) => type switch
    {
        WaveType.Sine => "Sinüs",
        WaveType.Square => "Kare",
        WaveType.Triangle => "Üçgen",
        WaveType.Complex => "Karma",
        _ => type.ToString()
    };

    public static IReadOnlyList<SelectOption> Options =>
        Enum.GetValues<WaveType>().Select(w => new SelectOption(w.ToString(), Of(w))).ToList();
}

/// <summary>Osiloskop kanalları = yetenek kategorileri (en fazla 4).</summary>
public sealed class SkillCategoriesController(ISkillCategoryRepository repository, IUnitOfWork unitOfWork)
    : CrudControllerBase<SkillCategory>(repository, unitOfWork)
{
    protected override string Title => "Yetenek Kategorileri";
    protected override string ItemName => "kategori";
    protected override string Description => "Osiloskop ekranındaki kanallar. Her kanal kendi dalga şekliyle çizilir.";
    protected override int? MaxItems => 4;

    protected override IReadOnlyList<FieldDef> Fields =>
    [
        new(nameof(SkillCategory.Name)) { Placeholder = "Örn. Donanım" },
        new(nameof(SkillCategory.ChannelCode)) { Placeholder = "CH1", Hint = "Osiloskop düğmesinde görünen kısa kod (CH1–CH4)." },
        new(nameof(SkillCategory.WaveType), FieldKind.Select),
        OrderField, ActiveField
    ];

    protected override IReadOnlyList<ColumnDef<SkillCategory>> Columns =>
    [
        new("Kanal", x => x.ChannelCode, CellKind.Mono),
        new("Kategori", x => x.Name, CellKind.Strong),
        new("Dalga", x => WaveTypeLabels.Of(x.WaveType), CellKind.Badge),
        new("Yetenek", x => x.Skills.Count.ToString(), CellKind.Muted)
    ];

    protected override IQueryable<SkillCategory> Include(IQueryable<SkillCategory> query) => query.Include(x => x.Skills);

    protected override Task<IReadOnlyDictionary<string, IReadOnlyList<SelectOption>>> GetOptionsAsync(CancellationToken ct) =>
        Task.FromResult<IReadOnlyDictionary<string, IReadOnlyList<SelectOption>>>(
            new Dictionary<string, IReadOnlyList<SelectOption>> { [nameof(SkillCategory.WaveType)] = WaveTypeLabels.Options });

    protected override async Task ValidateAsync(SkillCategory entity, bool isNew, CancellationToken ct)
    {
        entity.ChannelCode = entity.ChannelCode.ToUpperInvariant();
        if (!Enum.IsDefined(entity.WaveType))
            ModelState.AddModelError(nameof(SkillCategory.WaveType), "Geçerli bir dalga şekli seçin.");
        if (await Repository.GetAll().AnyAsync(x => x.Id != entity.Id && x.Name == entity.Name, ct))
            ModelState.AddModelError(nameof(SkillCategory.Name), "Bu isimde bir kategori zaten var.");
        if (await Repository.GetAll().AnyAsync(x => x.Id != entity.Id && x.ChannelCode == entity.ChannelCode, ct))
            ModelState.AddModelError(nameof(SkillCategory.ChannelCode), "Bu kanal kodu başka bir kategoride kullanılıyor.");
    }

    protected override async Task<string?> GetDeleteBlockReasonAsync(SkillCategory entity, CancellationToken ct)
    {
        int count = await Repository.GetAll().Where(x => x.Id == entity.Id).SelectMany(x => x.Skills).CountAsync(ct);
        return count > 0 ? $"Bu kategoride {count} yetenek var. Önce yetenekleri silin veya başka kategoriye taşıyın." : null;
    }
}

/// <summary>Osiloskop ekranında listelenen yetenekler.</summary>
public sealed class SkillsController(ISkillRepository repository, ISkillCategoryRepository categories, IUnitOfWork unitOfWork)
    : CrudControllerBase<Skill>(repository, unitOfWork)
{
    protected override string Title => "Yetenekler";
    protected override string ItemName => "yetenek";
    protected override string Description => "Seçili osiloskop kanalında listelenen yetenekler. Sıralama kategori içinde yapılır.";
    protected override string EmptyHint => "Yetenek eklemeden önce en az bir yetenek kategorisi oluşturun.";

    protected override IReadOnlyList<FieldDef> Fields =>
    [
        new(nameof(Skill.Name)) { Placeholder = "Örn. Embedded Linux" },
        new(nameof(Skill.SkillCategoryId), FieldKind.Select) { EmptyOption = "Kategori seçin" },
        OrderField, ActiveField
    ];

    protected override IReadOnlyList<ColumnDef<Skill>> Columns =>
    [
        new("Yetenek", x => x.Name, CellKind.Strong),
        new("Kategori", x => x.SkillCategory is null ? "—" : $"{x.SkillCategory.ChannelCode} · {x.SkillCategory.Name}", CellKind.Badge)
    ];

    protected override IQueryable<Skill> Include(IQueryable<Skill> query) => query.Include(x => x.SkillCategory);

    protected override IEnumerable<Skill> Sort(IEnumerable<Skill> items) =>
        items.OrderBy(x => x.SkillCategory?.DisplayOrder ?? int.MaxValue)
             .ThenBy(x => x.SkillCategory?.Name)
             .ThenBy(x => x.DisplayOrder).ThenBy(x => x.CreatedAt);

    protected override object? GroupKey(Skill entity) => entity.SkillCategoryId;

    protected override async Task<IReadOnlyDictionary<string, IReadOnlyList<SelectOption>>> GetOptionsAsync(CancellationToken ct)
    {
        var list = await categories.GetAll().AsNoTracking()
            .OrderBy(c => c.DisplayOrder)
            .Select(c => new SelectOption(c.Id.ToString(), c.ChannelCode + " · " + c.Name))
            .ToListAsync(ct);
        return new Dictionary<string, IReadOnlyList<SelectOption>> { [nameof(Skill.SkillCategoryId)] = list };
    }

    protected override async Task ValidateAsync(Skill entity, bool isNew, CancellationToken ct)
    {
        if (entity.SkillCategoryId is null || !await categories.GetAll().AnyAsync(c => c.Id == entity.SkillCategoryId, ct))
        {
            ModelState.AddModelError(nameof(Skill.SkillCategoryId), "Bir kategori seçin.");
            return;
        }
        if (await Repository.GetAll().AnyAsync(x => x.Id != entity.Id && x.SkillCategoryId == entity.SkillCategoryId && x.Name == entity.Name, ct))
            ModelState.AddModelError(nameof(Skill.Name), "Bu yetenek seçili kategoride zaten var.");
    }
}
