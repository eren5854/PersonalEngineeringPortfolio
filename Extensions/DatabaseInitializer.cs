using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using PersonalEngineeringPortfolio.Context;
using PersonalEngineeringPortfolio.Models;
using PersonalEngineeringPortfolio.Options;

namespace PersonalEngineeringPortfolio.Extensions;

/// <summary>
/// Uygulama açılışında: bekleyen migration'ları uygular, hiç kullanıcı yoksa .env'deki
/// bilgilerle ilk admini oluşturur ve site içeriği boşsa varsayılan içeriği ekler.
/// </summary>
public static class DatabaseInitializer
{
    public static async Task InitializeAsync(WebApplication app)
    {
        using var scope = app.Services.CreateScope();
        var services = scope.ServiceProvider;
        var logger = services.GetRequiredService<ILoggerFactory>().CreateLogger("DatabaseInitializer");
        var configuration = services.GetRequiredService<IConfiguration>();
        var context = services.GetRequiredService<ApplicationDbContext>();

        if (configuration.GetValue("DATABASE__AUTOMIGRATE", true))
        {
            await context.Database.MigrateAsync();
        }

        await CreateAdminAsync(services, configuration, logger);

        if (configuration.GetValue("DATABASE__SEEDDEFAULTCONTENT", true))
        {
            await DefaultContentSeeder.SeedAsync(context, logger);
        }
    }

    private static async Task CreateAdminAsync(IServiceProvider services, IConfiguration configuration, ILogger logger)
    {
        var userManager = services.GetRequiredService<UserManager<AppUser>>();
        if (await userManager.Users.AnyAsync())
            return;

        var admin = configuration.GetSection(AdminSeedOption.SectionName).Get<AdminSeedOption>() ?? new();
        if (string.IsNullOrWhiteSpace(admin.UserName) || string.IsNullOrWhiteSpace(admin.Email) ||
            string.IsNullOrWhiteSpace(admin.Password))
        {
            logger.LogWarning(
                "Veritabanında kullanıcı yok ve ADMIN__USERNAME / ADMIN__EMAIL / ADMIN__PASSWORD tanımlı değil. " +
                "Admin hesabı oluşturulmadı. .env dosyasına bu değerleri ekleyip uygulamayı yeniden başlatın.");
            return;
        }

        var user = new AppUser
        {
            UserName = admin.UserName.Trim(),
            Email = admin.Email.Trim(),
            EmailConfirmed = true,
            LockoutEnabled = true
        };

        var result = await userManager.CreateAsync(user, admin.Password);
        if (result.Succeeded)
        {
            logger.LogInformation("İlk admin hesabı oluşturuldu: {UserName}", user.UserName);
        }
        else
        {
            logger.LogError("Admin hesabı oluşturulamadı: {Errors}",
                string.Join(" | ", result.Errors.Select(e => e.Description)));
        }
    }
}
