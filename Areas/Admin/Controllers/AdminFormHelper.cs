using System.Reflection;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using PersonalEngineeringPortfolio.Areas.Admin.Models;
using PersonalEngineeringPortfolio.Services.FileServices;
using System.Text.RegularExpressions;

namespace PersonalEngineeringPortfolio.Areas.Admin.Controllers;

/// <summary>Admin formlarında ortak kullanılan bağlama sonrası işlemler (trim, URL, görsel yükleme).</summary>
public static partial class AdminFormHelper
{
    /// <summary>Formdaki metin alanlarının başındaki/sonundaki boşlukları temizler; boş opsiyonel alanları null yapar.</summary>
    public static void TrimStrings<T>(T entity, IEnumerable<FieldDef> fields)
    {
        foreach (var def in fields.Where(f => f.Kind is not (FieldKind.Image or FieldKind.Toggle or FieldKind.Select or FieldKind.Number)))
        {
            var prop = typeof(T).GetProperty(def.Name);
            if (prop?.PropertyType != typeof(string) || !prop.CanWrite) continue;

            var value = (string?)prop.GetValue(entity);
            if (value is null) continue;

            var trimmed = value.Trim();
            bool nullable = new NullabilityInfoContext().Create(prop).WriteState == NullabilityState.Nullable;
            prop.SetValue(entity, trimmed.Length == 0 && nullable ? null : trimmed);
        }
    }

    /// <summary>Yalnızca http/https adreslerine izin verir (javascript: vb. şemaları engeller).</summary>
    public static void ValidateHttpUrl(ModelStateDictionary modelState, string field, string? value, bool required = true)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            if (required && modelState.GetFieldValidationState(field) != ModelValidationState.Invalid)
                modelState.AddModelError(field, "Adres zorunludur.");
            return;
        }

        if (!Uri.TryCreate(value, UriKind.Absolute, out var uri) || (uri.Scheme != Uri.UriSchemeHttps && uri.Scheme != Uri.UriSchemeHttp))
        {
            modelState.Remove(field);
            modelState.AddModelError(field, "Adres http:// veya https:// ile başlamalıdır.");
        }
    }

    public static void ValidateSlug(ModelStateDictionary modelState, string field, string? value)
    {
        if (!string.IsNullOrEmpty(value) && !SlugRegex().IsMatch(value))
            modelState.AddModelError(field, "Yalnızca küçük harf (a-z), rakam ve tire (-) kullanılabilir.");
    }

    [GeneratedRegex("^[a-z0-9]+(?:-[a-z0-9]+)*$")]
    private static partial Regex SlugRegex();

    public sealed class ImageChanges
    {
        public List<string> Uploaded { get; } = [];
        public List<string> ToDelete { get; } = [];
        internal Dictionary<string, string?> Originals { get; } = [];

        /// <summary>Kayıt başarısız olursa: yüklenen dosyaları siler ve alanları eski değerlerine döndürür.</summary>
        public void Rollback<T>(T entity, IImageStorageService images)
        {
            Uploaded.ForEach(images.Delete);
            foreach (var (name, original) in Originals)
                typeof(T).GetProperty(name)!.SetValue(entity, original);
        }
    }

    /// <summary>
    /// Görsel alanlarını işler: yeni dosya yüklendiyse kaydeder, "görseli kaldır" seçildiyse temizler.
    /// Eski dosyalar ancak kayıt başarılı olduktan sonra silinmelidir (<see cref="ImageChanges.ToDelete"/>).
    /// </summary>
    public static async Task<ImageChanges> ApplyImagesAsync<T>(
        T entity, IEnumerable<FieldDef> fields, HttpRequest request, ModelStateDictionary modelState,
        IImageStorageService images, CancellationToken cancellationToken)
    {
        var changes = new ImageChanges();
        if (!request.HasFormContentType) return changes;

        foreach (var def in fields.Where(f => f.Kind == FieldKind.Image))
        {
            var prop = typeof(T).GetProperty(def.Name)!;
            var current = (string?)prop.GetValue(entity);
            var file = request.Form.Files.GetFile(def.Name + "File");
            bool remove = request.Form["Remove" + def.Name] == "true";
            changes.Originals[def.Name] = current;

            if (file is { Length: > 0 })
            {
                var saved = await images.SaveAsync(file, def.UploadFolder ?? "projects", cancellationToken);
                if (!saved.IsSuccessful)
                {
                    modelState.AddModelError(def.Name, string.Join(" ", saved.ErrorMessages ?? []));
                    continue;
                }
                changes.Uploaded.Add(saved.Data!);
                if (current is not null) changes.ToDelete.Add(current);
                prop.SetValue(entity, saved.Data);
            }
            else if (remove && current is not null)
            {
                changes.ToDelete.Add(current);
                prop.SetValue(entity, null);
            }
        }
        return changes;
    }
}
