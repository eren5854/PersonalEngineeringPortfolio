using ED.GenericRepository;
using PersonalEngineeringPortfolio.Areas.Admin.Models;
using PersonalEngineeringPortfolio.Models;
using PersonalEngineeringPortfolio.Repositories.EducationRepositories;
using PersonalEngineeringPortfolio.Repositories.WorkExperienceRepositories;

namespace PersonalEngineeringPortfolio.Areas.Admin.Controllers;

/// <summary>Eğitim ve çalışma geçmişi için ortak zaman çizelgesi ekranı.</summary>
public abstract class TimelineControllerBase<T>(IRepository<T> repository, IUnitOfWork unitOfWork)
    : CrudControllerBase<T>(repository, unitOfWork) where T : TimelineEntityBase, new()
{
    protected override IReadOnlyList<FieldDef> Fields =>
    [
        new(nameof(TimelineEntityBase.Title)),
        new(nameof(TimelineEntityBase.Organization)),
        new(nameof(TimelineEntityBase.StartYear), FieldKind.Number) { Placeholder = DateTime.UtcNow.Year.ToString() },
        new(nameof(TimelineEntityBase.EndYear), FieldKind.Number) { Hint = "Devam ediyorsa boş bırakın, \"Günümüz\" yazılır." },
        new(nameof(TimelineEntityBase.Description), FieldKind.TextArea) { Wide = true, Rows = 3, Hint = "İsteğe bağlı kısa açıklama." },
        OrderField, ActiveField
    ];

    protected override IReadOnlyList<ColumnDef<T>> Columns =>
    [
        new("Dönem", x => x.PeriodText, CellKind.Mono),
        new("Başlık", x => x.Title, CellKind.Strong),
        new("Kurum", x => x.Organization, CellKind.Muted)
    ];

    protected override Task ValidateAsync(T entity, bool isNew, CancellationToken ct)
    {
        if (entity.EndYear is not null && entity.EndYear < entity.StartYear)
            ModelState.AddModelError(nameof(TimelineEntityBase.EndYear), "Bitiş yılı başlangıç yılından önce olamaz.");
        return Task.CompletedTask;
    }
}

public sealed class EducationsController(IEducationRepository repository, IUnitOfWork unitOfWork)
    : TimelineControllerBase<Education>(repository, unitOfWork)
{
    protected override string Title => "Eğitim";
    protected override string ItemName => "eğitim kaydı";
    protected override string Description => "Hakkımda bölümündeki eğitim zaman çizelgesi.";
}

public sealed class ExperiencesController(IWorkExperienceRepository repository, IUnitOfWork unitOfWork)
    : TimelineControllerBase<WorkExperience>(repository, unitOfWork)
{
    protected override string Title => "Çalışma Geçmişi";
    protected override string ItemName => "deneyim";
    protected override string Description => "Hakkımda bölümündeki iş deneyimi zaman çizelgesi.";
}
