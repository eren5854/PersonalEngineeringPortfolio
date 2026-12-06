namespace PersonalEngineeringPortfolio.Options;

/// <summary>
/// Veritabanında hiç kullanıcı yoksa oluşturulacak ilk admin hesabı.
/// Değerler .env dosyasından okunur (ADMIN__USERNAME, ADMIN__EMAIL, ADMIN__PASSWORD).
/// </summary>
public sealed class AdminSeedOption
{
    public const string SectionName = "Admin";

    public string UserName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
}
