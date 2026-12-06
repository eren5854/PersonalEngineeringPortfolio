using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding.Metadata;
using System.ComponentModel.DataAnnotations;

namespace PersonalEngineeringPortfolio.Extensions;

/// <summary>DataAnnotation ve model binding hata mesajlarını Türkçeleştirir.</summary>
public sealed class TurkishValidationMetadataProvider : IValidationMetadataProvider
{
    public void CreateValidationMetadata(ValidationMetadataProviderContext context)
    {
        foreach (var attribute in context.ValidationMetadata.ValidatorMetadata.OfType<ValidationAttribute>())
        {
            if (!string.IsNullOrEmpty(attribute.ErrorMessage) || !string.IsNullOrEmpty(attribute.ErrorMessageResourceName))
                continue;

            string? message = attribute switch
            {
                RequiredAttribute => "{0} alanı zorunludur.",
                MaxLengthAttribute => "{0} en fazla {1} karakter olabilir.",
                StringLengthAttribute => "{0} en fazla {1} karakter olabilir.",
                RangeAttribute => "{0} {1} ile {2} arasında olmalıdır.",
                EmailAddressAttribute => "Geçerli bir e-posta adresi girin.",
                UrlAttribute => "Geçerli bir adres girin (https://...).",
                PhoneAttribute => "Geçerli bir telefon numarası girin.",
                CompareAttribute => "{0} ile {1} eşleşmiyor.",
                _ => null
            };

            if (message is not null)
                attribute.ErrorMessage = message;
        }
    }
}

public static class TurkishValidationMessages
{
    public static void Apply(MvcOptions options)
    {
        options.ModelMetadataDetailsProviders.Add(new TurkishValidationMetadataProvider());

        var messages = options.ModelBindingMessageProvider;
        messages.SetValueMustNotBeNullAccessor(_ => "Bu alan zorunludur.");
        messages.SetMissingBindRequiredValueAccessor(field => $"{field} alanı zorunludur.");
        messages.SetAttemptedValueIsInvalidAccessor((value, field) => $"'{value}' değeri {field} için geçerli değil.");
        messages.SetUnknownValueIsInvalidAccessor(field => $"{field} için geçerli bir değer girin.");
        messages.SetValueIsInvalidAccessor(value => $"'{value}' geçerli bir değer değil.");
        messages.SetValueMustBeANumberAccessor(field => $"{field} sayı olmalıdır.");
        messages.SetNonPropertyAttemptedValueIsInvalidAccessor(value => $"'{value}' geçerli bir değer değil.");
        messages.SetNonPropertyUnknownValueIsInvalidAccessor(() => "Geçerli bir değer girin.");
        messages.SetNonPropertyValueMustBeANumberAccessor(() => "Bu alan sayı olmalıdır.");
        messages.SetMissingKeyOrValueAccessor(() => "Bu alan zorunludur.");
        messages.SetMissingRequestBodyRequiredValueAccessor(() => "İstek gövdesi boş olamaz.");
    }
}
