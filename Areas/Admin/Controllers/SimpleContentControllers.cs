using ED.GenericRepository;
using Microsoft.EntityFrameworkCore;
using PersonalEngineeringPortfolio.Areas.Admin.Models;
using PersonalEngineeringPortfolio.Models;
using PersonalEngineeringPortfolio.Repositories.ExpertiseRepositories;
using PersonalEngineeringPortfolio.Repositories.HeroRoleRepositories;
using PersonalEngineeringPortfolio.Repositories.MenuItemRepositories;
using PersonalEngineeringPortfolio.Repositories.SocialLinkRepositories;

namespace PersonalEngineeringPortfolio.Areas.Admin.Controllers;

/// <summary>Ana sayfa monitöründe yazılarak değişen unvanlar.</summary>
public sealed class HeroRolesController(IHeroRoleRepository repository, IUnitOfWork unitOfWork)
    : CrudControllerBase<HeroRole>(repository, unitOfWork)
{
    protected override string Title => "Unvanlar";
    protected override string ItemName => "unvan";
    protected override string Description => "Ana sayfadaki monitörde daktilo efektiyle sırayla yazılan unvanlar.";

    protected override IReadOnlyList<FieldDef> Fields =>
    [
        new(nameof(HeroRole.Title)) { Placeholder = "Örn. Gömülü Sistem Geliştirici", Wide = true },
        OrderField, ActiveField
    ];

    protected override IReadOnlyList<ColumnDef<HeroRole>> Columns =>
    [
        new("Unvan", x => x.Title, CellKind.Strong)
    ];
}

/// <summary>Navbar ve footer'daki sayfa bağlantıları.</summary>
public sealed class MenuItemsController(IMenuItemRepository repository, IUnitOfWork unitOfWork)
    : CrudControllerBase<MenuItem>(repository, unitOfWork)
{
    protected override string Title => "Menü";
    protected override string ItemName => "menü öğesi";
    protected override string Description => "Üst menü ve footer'daki \"Sayfalar\" bağlantıları.";

    protected override IReadOnlyList<FieldDef> Fields =>
    [
        new(nameof(MenuItem.Title)) { Placeholder = "Örn. Hakkımda" },
        new(nameof(MenuItem.Anchor))
        {
            Placeholder = "hakkimda",
            Pattern = "[a-z0-9]+(-[a-z0-9]+)*",
            Hint = "Bölüm kimlikleri: ana, hakkimda, yetenekler, projeler, iletisim"
        },
        OrderField, ActiveField
    ];

    protected override IReadOnlyList<ColumnDef<MenuItem>> Columns =>
    [
        new("Başlık", x => x.Title, CellKind.Strong),
        new("Bölüm", x => "#" + x.Anchor, CellKind.Mono)
    ];

    protected override async Task ValidateAsync(MenuItem entity, bool isNew, CancellationToken ct)
    {
        entity.Anchor = entity.Anchor.ToLowerInvariant();
        AdminFormHelper.ValidateSlug(ModelState, nameof(MenuItem.Anchor), entity.Anchor);
        if (await Repository.GetAll().AnyAsync(x => x.Id != entity.Id && x.Anchor == entity.Anchor, ct))
            ModelState.AddModelError(nameof(MenuItem.Anchor), "Bu bölüm kimliği başka bir menü öğesinde kullanılıyor.");
    }
}

/// <summary>Sosyal medya hesapları.</summary>
public sealed class SocialLinksController(ISocialLinkRepository repository, IUnitOfWork unitOfWork)
    : CrudControllerBase<SocialLink>(repository, unitOfWork)
{
    protected override string Title => "Sosyal Medya";
    protected override string ItemName => "sosyal medya hesabı";
    protected override string Description => "Monitörün altındaki tuşlar ve footer'daki sosyal medya bağlantıları.";

    protected override IReadOnlyList<FieldDef> Fields =>
    [
        new(nameof(SocialLink.Platform), FieldKind.Select),
        new(nameof(SocialLink.Url), FieldKind.Url) { Placeholder = "https://", Wide = true },
        new(nameof(SocialLink.ShowInHero), FieldKind.Toggle),
        new(nameof(SocialLink.ShowInFooter), FieldKind.Toggle),
        OrderField, ActiveField
    ];

    protected override IReadOnlyList<ColumnDef<SocialLink>> Columns =>
    [
        new("Platform", x => x.Platform.ToString(), CellKind.Badge),
        new("Adres", x => x.Url, CellKind.Link),
        new("Ana sayfa", x => YesNo(x.ShowInHero), CellKind.Muted),
        new("Footer", x => YesNo(x.ShowInFooter), CellKind.Muted)
    ];

    protected override Task ValidateAsync(SocialLink entity, bool isNew, CancellationToken ct)
    {
        if (!Enum.IsDefined(entity.Platform))
            ModelState.AddModelError(nameof(SocialLink.Platform), "Geçerli bir platform seçin.");
        AdminFormHelper.ValidateHttpUrl(ModelState, nameof(SocialLink.Url), entity.Url);
        return Task.CompletedTask;
    }
}

/// <summary>Footer'daki "Uzmanlık" listesi.</summary>
public sealed class ExpertisesController(IExpertiseRepository repository, IUnitOfWork unitOfWork)
    : CrudControllerBase<Expertise>(repository, unitOfWork)
{
    protected override string Title => "Uzmanlık Alanları";
    protected override string ItemName => "uzmanlık alanı";
    protected override string Description => "Footer'daki \"Uzmanlık\" sütununda listelenen maddeler.";

    protected override IReadOnlyList<FieldDef> Fields =>
    [
        new(nameof(Expertise.Title)) { Placeholder = "Örn. PCB ve prototip", Wide = true },
        OrderField, ActiveField
    ];

    protected override IReadOnlyList<ColumnDef<Expertise>> Columns =>
    [
        new("Uzmanlık", x => x.Title, CellKind.Strong)
    ];
}
