using ED.GenericRepository;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PersonalEngineeringPortfolio.Areas.Admin.Models;
using PersonalEngineeringPortfolio.Models;
using PersonalEngineeringPortfolio.Repositories.SiteProfileRepositories;
using PersonalEngineeringPortfolio.Services.FileServices;
using PersonalEngineeringPortfolio.Services.PortfolioServices;

namespace PersonalEngineeringPortfolio.Areas.Admin.Controllers;

/// <summary>Sitenin tekil genel bilgileri: ad, logo, hakkımda, fotoğraf, iletişim ve footer.</summary>
public sealed class ProfileController(
    ISiteProfileRepository repository,
    IUnitOfWork unitOfWork,
    IImageStorageService images,
    IPortfolioService portfolio) : AdminControllerBase
{
    private static readonly IReadOnlyList<FieldDef> Fields =
    [
        new(nameof(SiteProfile.FullName)) { Placeholder = "Adınız Soyadınız" },
        new(nameof(SiteProfile.SiteTitle)) { Hint = "Tarayıcı sekmesinde görünen başlık." },
        new(nameof(SiteProfile.LogoText)) { Hint = "Logo görseli yoksa kutu içinde gösterilen 1-3 karakter." },
        new(nameof(SiteProfile.LogoImagePath), FieldKind.Image) { UploadFolder = "profile", Hint = "Kare görsel önerilir · en fazla 5 MB" },
        new(nameof(SiteProfile.PhotoPath), FieldKind.Image) { UploadFolder = "profile", Hint = "Hakkımda bölümündeki fotoğraf · kare görsel önerilir" },
        new(nameof(SiteProfile.AboutText), FieldKind.TextArea) { Wide = true, Rows = 6 },
        new(nameof(SiteProfile.Email), FieldKind.Email) { Placeholder = "ornek@eposta.com" },
        new(nameof(SiteProfile.Phone), FieldKind.Tel) { Placeholder = "+90 5xx xxx xx xx" },
        new(nameof(SiteProfile.Address)) { Placeholder = "İstanbul, Türkiye", Wide = true },
        new(nameof(SiteProfile.FooterDescription), FieldKind.TextArea) { Wide = true, Rows = 3 },
        new(nameof(SiteProfile.FooterSlogan)) { Wide = true, Placeholder = "Elektrikle çalışır, kodla yaşar." }
    ];

    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var profile = await repository.GetAll().AsNoTracking().OrderBy(p => p.CreatedAt).FirstOrDefaultAsync(cancellationToken);
        return FormView(profile ?? new SiteProfile(), exists: profile is not null);
    }

    [HttpPost, ActionName(nameof(Index))]
    public async Task<IActionResult> Save(CancellationToken cancellationToken)
    {
        var profile = await repository.GetAll().AsTracking().OrderBy(p => p.CreatedAt).FirstOrDefaultAsync(cancellationToken);
        bool isNew = profile is null;
        profile ??= new SiteProfile();

        var editable = Fields.Where(f => f.Kind != FieldKind.Image).Select(f => f.Name).ToHashSet();
        await TryUpdateModelAsync(profile, string.Empty, m => m.PropertyName is not null && editable.Contains(m.PropertyName));
        AdminFormHelper.TrimStrings(profile, Fields);

        AdminFormHelper.ImageChanges changes = new();
        if (ModelState.IsValid)
            changes = await AdminFormHelper.ApplyImagesAsync(profile, Fields, Request, ModelState, images, cancellationToken);

        if (!ModelState.IsValid)
        {
            changes.Rollback(profile, images);
            return FormView(profile, exists: !isNew);
        }

        if (isNew) await repository.AddAsync(profile, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        changes.ToDelete.ForEach(images.Delete);
        portfolio.InvalidateCache();

        Toast("Site profili kaydedildi.");
        return RedirectToAction(nameof(Index));
    }

    private IActionResult FormView(SiteProfile profile, bool exists) => View("CrudForm", new CrudFormViewModel
    {
        Title = "Site Profili",
        Subtitle = "Genel bilgiler, logo, hakkımda yazısı ve iletişim bilgileri",
        Section = "Profile",
        FormAction = Url.Action(nameof(Index))!,
        HasFile = true,
        Fields = FormBuilder.Build(profile, Fields, ModelState),
        FormErrors = ModelState[string.Empty]?.Errors.Select(e => e.ErrorMessage).ToList() ?? [],
        UpdatedAt = exists ? profile.UpdatedAt : null
    });
}
