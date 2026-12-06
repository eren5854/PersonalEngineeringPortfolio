using ED.Result;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using PersonalEngineeringPortfolio.DTOs.LoginDtos;
using PersonalEngineeringPortfolio.Models;
using PersonalEngineeringPortfolio.Services.JwtServices;

namespace PersonalEngineeringPortfolio.Services.AuthServices;

public sealed class AuthService(
    UserManager<AppUser> userManager,
    SignInManager<AppUser> signInManager,
    IJwtProvider jwtProvider,
    ILogger<AuthService> logger) : IAuthService
{
    public static readonly TimeSpan SessionLifetime = TimeSpan.FromHours(8);
    public static readonly TimeSpan RememberMeLifetime = TimeSpan.FromDays(7);

    // Kullanıcı bulunamasa bile hash doğrulaması yapılır; böylece yanıt süresinden
    // kullanıcı adının var olup olmadığı anlaşılamaz (timing attack koruması).
    private static readonly string DummyHash = new PasswordHasher<AppUser>().HashPassword(new AppUser(), Guid.NewGuid().ToString());

    private const string InvalidCredentials = "Kullanıcı adı/e-posta veya şifre hatalı.";

    public async Task<Result<LoginResponseDto>> LoginAsync(LoginRequestDto request, CancellationToken cancellationToken)
    {
        string emailOrUserName = request.EmailOrUserName.Trim();
        string normalized = userManager.NormalizeName(emailOrUserName);
        string normalizedEmail = userManager.NormalizeEmail(emailOrUserName);

        AppUser? appUser = await userManager.Users
            .FirstOrDefaultAsync(p => p.NormalizedEmail == normalizedEmail || p.NormalizedUserName == normalized, cancellationToken);

        if (appUser is null)
        {
            userManager.PasswordHasher.VerifyHashedPassword(new AppUser(), DummyHash, request.Password);
            logger.LogWarning("Başarısız giriş denemesi (bilinmeyen kullanıcı).");
            return Result<LoginResponseDto>.Failure(StatusCodes.Status401Unauthorized, InvalidCredentials);
        }

        SignInResult signInResult = await signInManager.CheckPasswordSignInAsync(appUser, request.Password, lockoutOnFailure: true);

        if (signInResult.IsLockedOut)
        {
            TimeSpan remaining = (appUser.LockoutEnd ?? DateTimeOffset.UtcNow) - DateTimeOffset.UtcNow;
            int minutes = Math.Max(1, (int)Math.Ceiling(remaining.TotalMinutes));
            logger.LogWarning("Kilitli hesaba giriş denemesi: {UserId}", appUser.Id);
            return Result<LoginResponseDto>.Failure(StatusCodes.Status423Locked,
                $"Çok fazla hatalı deneme yapıldı. Hesap güvenlik nedeniyle kilitlendi, {minutes} dakika sonra tekrar deneyin.");
        }

        if (!signInResult.Succeeded)
        {
            logger.LogWarning("Başarısız giriş denemesi: {UserId}", appUser.Id);
            return Result<LoginResponseDto>.Failure(StatusCodes.Status401Unauthorized, InvalidCredentials);
        }

        logger.LogInformation("Başarılı giriş: {UserId}", appUser.Id);
        return jwtProvider.CreateToken(appUser, request.RememberMe ? RememberMeLifetime : SessionLifetime);
    }
}
