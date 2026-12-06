using ED.GenericRepository;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PersonalEngineeringPortfolio.Areas.Admin.Models;
using PersonalEngineeringPortfolio.Models;
using PersonalEngineeringPortfolio.Services.FileServices;
using PersonalEngineeringPortfolio.Services.PortfolioServices;
using System.Globalization;

namespace PersonalEngineeringPortfolio.Areas.Admin.Controllers;

public sealed record ColumnDef<TEntity>(string Header, Func<TEntity, string?> Value, CellKind Kind = CellKind.Text);

/// <summary>
/// Sıralanabilir içerikler (unvanlar, projeler, yetenekler...) için ortak listeleme, ekleme,
/// düzenleme, yayından kaldırma, sıralama ve silme işlemleri.
/// Formdan yalnızca <see cref="Fields"/> içindeki alanlar bağlanır (over-posting koruması).
/// </summary>
public abstract class CrudControllerBase<TEntity>(IRepository<TEntity> repository, IUnitOfWork unitOfWork)
    : AdminControllerBase where TEntity : OrderedEntity, new()
{
    private static readonly CultureInfo Tr = CultureInfo.GetCultureInfo("tr-TR");

    protected IRepository<TEntity> Repository => repository;

    // Not: ED.GenericRepository GetAll() takip edilmeyen (AsNoTracking) sorgu döner;
    // güncelleme yapılacak sorgularda AsTracking() kullanılmalıdır.

    // ---------- Alt sınıfların tanımlayacağı kısımlar ----------
    protected abstract string Title { get; }
    protected abstract string ItemName { get; }
    protected virtual string? Description => null;
    protected virtual string? EmptyHint => null;
    protected virtual int? MaxItems => null;
    protected abstract IReadOnlyList<FieldDef> Fields { get; }
    protected abstract IReadOnlyList<ColumnDef<TEntity>> Columns { get; }

    protected virtual IQueryable<TEntity> Include(IQueryable<TEntity> query) => query;
    protected virtual IEnumerable<TEntity> Sort(IEnumerable<TEntity> items) =>
        items.OrderBy(x => x.DisplayOrder).ThenBy(x => x.CreatedAt);

    /// <summary>Sıralama (yukarı/aşağı) bu anahtara göre gruplar içinde yapılır (örn. kategori).</summary>
    protected virtual object? GroupKey(TEntity entity) => null;

    protected virtual Task<IReadOnlyDictionary<string, IReadOnlyList<SelectOption>>> GetOptionsAsync(CancellationToken ct) =>
        Task.FromResult<IReadOnlyDictionary<string, IReadOnlyList<SelectOption>>>(new Dictionary<string, IReadOnlyList<SelectOption>>());

    /// <summary>İş kuralları (benzersizlik, ilişki kontrolü...). Hataları ModelState'e ekleyin.</summary>
    protected virtual Task ValidateAsync(TEntity entity, bool isNew, CancellationToken ct) => Task.CompletedTask;

    /// <summary>Silme engelleniyorsa nedenini döner.</summary>
    protected virtual Task<string?> GetDeleteBlockReasonAsync(TEntity entity, CancellationToken ct) => Task.FromResult<string?>(null);

    protected static FieldDef OrderField => new(nameof(OrderedEntity.DisplayOrder), FieldKind.Number) { Hint = "Küçük sayı önce gösterilir." };
    protected static FieldDef ActiveField => new(nameof(Entity.IsActive), FieldKind.Toggle) { Label = "Sitede yayınla" };

    private IImageStorageService Images => HttpContext.RequestServices.GetRequiredService<IImageStorageService>();
    private IPortfolioService Portfolio => HttpContext.RequestServices.GetRequiredService<IPortfolioService>();

    // ---------- Actions ----------
    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var items = Sort(await Include(repository.GetAll().AsNoTracking()).ToListAsync(cancellationToken)).ToList();

        var rows = new List<CrudRow>();
        foreach (var group in items.GroupBy(GroupKey))
        {
            var list = group.ToList();
            for (int i = 0; i < list.Count; i++)
            {
                var item = list[i];
                rows.Add(new CrudRow
                {
                    Id = item.Id,
                    IsActive = item.IsActive,
                    CanMoveUp = i > 0,
                    CanMoveDown = i < list.Count - 1,
                    Cells = Columns.Select(c => new CrudCell(c.Value(item), c.Kind, c.Header)).ToList()
                });
            }
        }
        // Gruplama sırayı bozmasın diye orijinal sıraya göre diz
        var order = items.Select((x, i) => (x.Id, i)).ToDictionary(x => x.Id, x => x.i);
        rows = rows.OrderBy(r => order[r.Id]).ToList();

        return View("CrudIndex", new CrudIndexViewModel
        {
            Title = Title,
            Description = Description,
            Section = Section,
            ItemName = ItemName,
            Headers = Columns.Select(c => c.Header).ToList(),
            Rows = rows,
            MaxItems = MaxItems,
            EmptyHint = EmptyHint
        });
    }

    [HttpGet]
    public async Task<IActionResult> Create(CancellationToken cancellationToken)
    {
        if (await LimitReachedAsync(cancellationToken))
            return RedirectToAction(nameof(Index));

        int nextOrder = (await repository.GetAll().MaxAsync(x => (int?)x.DisplayOrder, cancellationToken) ?? 0) + 1;
        return await FormViewAsync(new TEntity { DisplayOrder = nextOrder }, isNew: true, cancellationToken);
    }

    [HttpPost, ActionName(nameof(Create))]
    public async Task<IActionResult> CreatePost(CancellationToken cancellationToken)
    {
        if (await LimitReachedAsync(cancellationToken))
            return RedirectToAction(nameof(Index));

        return await SaveAsync(new TEntity(), isNew: true, cancellationToken);
    }

    [HttpGet]
    public async Task<IActionResult> Edit(Guid id, CancellationToken cancellationToken)
    {
        var entity = await repository.GetAll().AsNoTracking().FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (entity is null) return NotFoundToast();
        return await FormViewAsync(entity, isNew: false, cancellationToken);
    }

    [HttpPost, ActionName(nameof(Edit))]
    public async Task<IActionResult> EditPost(Guid id, CancellationToken cancellationToken)
    {
        var entity = await repository.GetAll().AsTracking().FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (entity is null) return NotFoundToast();
        return await SaveAsync(entity, isNew: false, cancellationToken);
    }

    [HttpPost]
    public async Task<IActionResult> Toggle(Guid id, CancellationToken cancellationToken)
    {
        var entity = await repository.GetAll().AsTracking().FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (entity is null) return NotFoundToast();

        entity.IsActive = !entity.IsActive;
        await unitOfWork.SaveChangesAsync(cancellationToken);
        Portfolio.InvalidateCache();
        Toast(entity.IsActive ? "Kayıt yayına alındı." : "Kayıt yayından kaldırıldı.", "info");
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> Move(Guid id, bool up, CancellationToken cancellationToken)
    {
        var all = Sort(await Include(repository.GetAll().AsTracking()).ToListAsync(cancellationToken)).ToList();
        var entity = all.FirstOrDefault(x => x.Id == id);
        if (entity is null) return NotFoundToast();

        var key = GroupKey(entity);
        var siblings = all.Where(x => Equals(GroupKey(x), key)).ToList();
        int index = siblings.IndexOf(entity);
        int target = up ? index - 1 : index + 1;

        if (target >= 0 && target < siblings.Count)
        {
            (siblings[index], siblings[target]) = (siblings[target], siblings[index]);
            for (int i = 0; i < siblings.Count; i++)
                siblings[i].DisplayOrder = i + 1; // sırayı 1..n olarak yeniden numarala

            await unitOfWork.SaveChangesAsync(cancellationToken);
            Portfolio.InvalidateCache();
        }
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        var entity = await repository.GetAll().AsTracking().FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (entity is null) return NotFoundToast();

        var reason = await GetDeleteBlockReasonAsync(entity, cancellationToken);
        if (reason is not null)
        {
            Toast(reason, "error");
            return RedirectToAction(nameof(Index));
        }

        // Kayda bağlı görselleri temizle
        var imagePaths = new List<string>();
        foreach (var def in Fields.Where(f => f.Kind == FieldKind.Image))
        {
            var prop = typeof(TEntity).GetProperty(def.Name)!;
            if (prop.GetValue(entity) is string path) imagePaths.Add(path);
            prop.SetValue(entity, null);
        }

        entity.IsDeleted = true; // soft delete
        await unitOfWork.SaveChangesAsync(cancellationToken);
        imagePaths.ForEach(Images.Delete);
        Portfolio.InvalidateCache();

        Toast($"{Capitalize(ItemName)} silindi.");
        return RedirectToAction(nameof(Index));
    }

    // ---------- Yardımcılar ----------
    private async Task<IActionResult> SaveAsync(TEntity entity, bool isNew, CancellationToken cancellationToken)
    {
        var editable = Fields.Where(f => f.Kind != FieldKind.Image).Select(f => f.Name).ToHashSet();
        await TryUpdateModelAsync(entity, string.Empty, metadata => metadata.PropertyName is not null && editable.Contains(metadata.PropertyName));

        AdminFormHelper.TrimStrings(entity, Fields);
        await ValidateAsync(entity, isNew, cancellationToken);

        AdminFormHelper.ImageChanges images = new();
        if (ModelState.IsValid)
            images = await AdminFormHelper.ApplyImagesAsync(entity, Fields, Request, ModelState, Images, cancellationToken);

        if (ModelState.IsValid)
        {
            try
            {
                if (isNew) await repository.AddAsync(entity, cancellationToken);
                await unitOfWork.SaveChangesAsync(cancellationToken);

                images.ToDelete.ForEach(Images.Delete);
                Portfolio.InvalidateCache();
                Toast(isNew ? $"{Capitalize(ItemName)} eklendi." : "Değişiklikler kaydedildi.");
                return RedirectToAction(nameof(Index));
            }
            catch (DbUpdateException)
            {
                ModelState.AddModelError(string.Empty,
                    "Kayıt veritabanına yazılamadı. Benzersiz olması gereken bir değer (ad, kod, kısa ad) başka bir kayıtta kullanılıyor olabilir.");
            }
        }

        // Başarısız: bu istekte yüklenen dosyaları geri al
        images.Rollback(entity, Images);
        return await FormViewAsync(entity, isNew, cancellationToken);
    }

    private async Task<IActionResult> FormViewAsync(TEntity entity, bool isNew, CancellationToken cancellationToken)
    {
        var options = await GetOptionsAsync(cancellationToken);
        return View("CrudForm", new CrudFormViewModel
        {
            Title = isNew ? $"Yeni {ItemName}" : $"{Capitalize(ItemName)} düzenle",
            Subtitle = Title,
            Section = Section,
            EntityId = isNew ? null : entity.Id,
            FormAction = isNew ? Url.Action(nameof(Create))! : Url.Action(nameof(Edit), new { id = entity.Id })!,
            BackUrl = Url.Action(nameof(Index)),
            HasFile = Fields.Any(f => f.Kind == FieldKind.Image),
            Fields = FormBuilder.Build(entity, Fields, ModelState, options),
            FormErrors = ModelState[string.Empty]?.Errors.Select(e => e.ErrorMessage).ToList() ?? [],
            UpdatedAt = isNew ? null : entity.UpdatedAt
        });
    }

    private async Task<bool> LimitReachedAsync(CancellationToken cancellationToken)
    {
        if (MaxItems is not int max) return false;
        if (await repository.GetAll().CountAsync(cancellationToken) < max) return false;

        Toast($"En fazla {max} {ItemName} eklenebilir. Yeni eklemek için mevcut bir kaydı silin.", "error");
        return true;
    }

    private IActionResult NotFoundToast()
    {
        Toast("Kayıt bulunamadı.", "error");
        return RedirectToAction(nameof(Index));
    }

    protected string Section => ControllerContext.ActionDescriptor.ControllerName;

    protected static string Capitalize(string text) =>
        string.IsNullOrEmpty(text) ? text : char.ToUpper(text[0], Tr) + text[1..];

    protected static string YesNo(bool value) => value ? "Evet" : "Hayır";
}
