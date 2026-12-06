using Microsoft.AspNetCore.Mvc.ModelBinding;
using System.ComponentModel.DataAnnotations;
using System.Globalization;
using System.Reflection;

namespace PersonalEngineeringPortfolio.Areas.Admin.Models;

public enum FieldKind { Text, TextArea, Number, Url, Email, Tel, Select, Toggle, Image }

public sealed record SelectOption(string Value, string Text);

/// <summary>Admin formundaki tek bir alanın tanımı. Etiket ve kurallar modeldeki DataAnnotation'lardan okunur.</summary>
public sealed record FieldDef(string Name, FieldKind Kind = FieldKind.Text)
{
    public string? Label { get; init; }
    public string? Hint { get; init; }
    public string? Placeholder { get; init; }
    public string? Pattern { get; init; }
    public bool Wide { get; init; }
    public int Rows { get; init; } = 4;

    /// <summary>Görsel alanları için uploads altındaki klasör adı.</summary>
    public string? UploadFolder { get; init; }

    /// <summary>Boş bırakılabilen select'lerde gösterilecek ilk seçenek metni.</summary>
    public string? EmptyOption { get; init; }
}

/// <summary>Formun ekrana basılmaya hazır hali (değer, hata, HTML doğrulama nitelikleri).</summary>
public sealed class FieldInput
{
    public required FieldDef Def { get; init; }
    public required string Label { get; init; }
    public string? Value { get; init; }
    public bool Checked { get; init; }
    public bool Required { get; init; }
    public int? MaxLength { get; init; }
    public string? Min { get; init; }
    public string? Max { get; init; }
    public IReadOnlyList<SelectOption> Options { get; init; } = [];
    public IReadOnlyList<string> Errors { get; init; } = [];
    public string Id => "f_" + Def.Name;
}

public sealed class CrudFormViewModel
{
    public required string Title { get; init; }
    public string? Subtitle { get; init; }
    public required string Section { get; init; }
    public Guid? EntityId { get; init; }
    public required string FormAction { get; init; }
    public string? BackUrl { get; init; }
    public bool HasFile { get; init; }
    public IReadOnlyList<FieldInput> Fields { get; init; } = [];
    public IReadOnlyList<string> FormErrors { get; init; } = [];
    public DateTime? UpdatedAt { get; init; }
}

public enum CellKind { Text, Strong, Mono, Muted, Badge, Image, Link, Year }

public sealed record CrudCell(string? Value, CellKind Kind, string Header);

public sealed class CrudRow
{
    public required Guid Id { get; init; }
    public bool IsActive { get; init; }
    public bool CanMoveUp { get; init; }
    public bool CanMoveDown { get; init; }
    public IReadOnlyList<CrudCell> Cells { get; init; } = [];
    public string SearchText => string.Join(' ', Cells.Select(c => c.Value)).ToLower(CultureInfo.GetCultureInfo("tr-TR"));
}

public sealed class CrudIndexViewModel
{
    public required string Title { get; init; }
    public string? Description { get; init; }
    public required string Section { get; init; }
    public required string ItemName { get; init; }
    public IReadOnlyList<string> Headers { get; init; } = [];
    public IReadOnlyList<CrudRow> Rows { get; init; } = [];
    public int? MaxItems { get; init; }
    public bool CanCreate => MaxItems is null || Rows.Count < MaxItems;
    public string? EmptyHint { get; init; }
}

/// <summary>Formu entity + DataAnnotation'lardan oluşturan yardımcı.</summary>
public static class FormBuilder
{
    public static IReadOnlyList<FieldInput> Build<T>(
        T entity,
        IEnumerable<FieldDef> fields,
        ModelStateDictionary modelState,
        IReadOnlyDictionary<string, IReadOnlyList<SelectOption>>? options = null)
    {
        var result = new List<FieldInput>();
        foreach (var def in fields)
        {
            var prop = typeof(T).GetProperty(def.Name)
                ?? throw new InvalidOperationException($"{typeof(T).Name}.{def.Name} bulunamadı.");

            object? raw = prop.GetValue(entity);
            var state = modelState[def.Name];
            string? attempted = state?.AttemptedValue;

            var type = Nullable.GetUnderlyingType(prop.PropertyType) ?? prop.PropertyType;
            var range = prop.GetCustomAttribute<RangeAttribute>();

            IReadOnlyList<SelectOption> selectOptions = [];
            if (def.Kind == FieldKind.Select)
            {
                if (options is not null && options.TryGetValue(def.Name, out var provided))
                    selectOptions = provided;
                else if (type.IsEnum)
                    selectOptions = Enum.GetNames(type).Select(n => new SelectOption(n, n)).ToList();
            }

            string? value = attempted ?? Format(raw);
            bool isChecked = def.Kind == FieldKind.Toggle &&
                             (attempted is not null ? attempted.StartsWith("true", StringComparison.OrdinalIgnoreCase) : raw is true);

            result.Add(new FieldInput
            {
                Def = def,
                Label = def.Label ?? prop.GetCustomAttribute<DisplayAttribute>()?.Name ?? def.Name,
                Value = value,
                Checked = isChecked,
                Required = prop.GetCustomAttribute<RequiredAttribute>() is not null,
                MaxLength = prop.GetCustomAttribute<MaxLengthAttribute>()?.Length,
                Min = range?.Minimum?.ToString(),
                Max = range?.Maximum?.ToString(),
                Options = selectOptions,
                Errors = state?.Errors.Select(e => string.IsNullOrEmpty(e.ErrorMessage) ? "Geçersiz değer." : e.ErrorMessage).ToList() ?? []
            });
        }
        return result;
    }

    private static string? Format(object? value) => value switch
    {
        null => null,
        bool b => b ? "true" : "false",
        IFormattable f => f.ToString(null, CultureInfo.InvariantCulture),
        _ => value.ToString()
    };
}
