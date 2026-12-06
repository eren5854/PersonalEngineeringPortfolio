using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using PersonalEngineeringPortfolio.Areas.Admin.Models;
using PersonalEngineeringPortfolio.Extensions;
using PersonalEngineeringPortfolio.Models;
using PersonalEngineeringPortfolio.Services.AuthServices;
using PersonalEngineeringPortfolio.Services.JwtServices;

namespace PersonalEngineeringPortfolio.Areas.Admin.Controllers;

/// <summary>Admin hesabı: kullanıcı adı / e-posta ve şifre değişikliği.</summary>
public sealed class AccountController(UserManager<AppUser> userManager, IJwtProvider jwtProvider) : AdminControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var user = await CurrentUserAsync();
        if (user is null) return Redirect("/login");

        return View(new AccountViewModel
        {
            Profile = new AccountProfileForm { UserName = user.UserName ?? string.Empty, Email = user.Email ?? string.Empty }
        });
    }

    [HttpPost]
    public async Task<IActionResult> UpdateProfile([Bind(Prefix = "Profile")] AccountProfileForm form)
    {
        var user = await CurrentUserAsync();
        if (user is null) return Redirect("/login");

        var model = new AccountViewModel { Profile = form, ActiveTab = "profile" };
        if (!ModelState.IsValid) return View(nameof(Index), model);

        if (!await userManager.CheckPasswordAsync(user, form.CurrentPassword))
        {
            ModelState.AddModelError("Profile.CurrentPassword", "Mevcut şifre hatalı.");
            return View(nameof(Index), model);
        }

        var errors = new List<string>();
        if (!string.Equals(user.UserName, form.UserName.Trim(), StringComparison.Ordinal))
            errors.AddRange((await userManager.SetUserNameAsync(user, form.UserName.Trim())).Errors.Select(Translate));
        if (errors.Count == 0 && !string.Equals(user.Email, form.Email.Trim(), StringComparison.OrdinalIgnoreCase))
            errors.AddRange((await userManager.SetEmailAsync(user, form.Email.Trim())).Errors.Select(Translate));

        if (errors.Count > 0)
        {
            errors.ForEach(e => ModelState.AddModelError(string.Empty, e));
            return View(nameof(Index), model);
        }

        RefreshSession(user);
        Toast("Hesap bilgileri güncellendi.");
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> ChangePassword([Bind(Prefix = "Password")] ChangePasswordForm form)
    {
        var user = await CurrentUserAsync();
        if (user is null) return Redirect("/login");

        var model = new AccountViewModel
        {
            Profile = new AccountProfileForm { UserName = user.UserName ?? string.Empty, Email = user.Email ?? string.Empty },
            ActiveTab = "password"
        };
        if (!ModelState.IsValid) return View(nameof(Index), model);

        var result = await userManager.ChangePasswordAsync(user, form.CurrentPassword, form.NewPassword);
        if (!result.Succeeded)
        {
            foreach (var error in result.Errors)
                ModelState.AddModelError(error.Code == "PasswordMismatch" ? "Password.CurrentPassword" : "Password.NewPassword", Translate(error));
            return View(nameof(Index), model);
        }

        // Security stamp değişti: diğer tüm oturumlar geçersiz, bu oturum için yeni token ver
        RefreshSession(user);
        Toast("Şifreniz değiştirildi. Diğer cihazlardaki oturumlar kapatıldı.");
        return RedirectToAction(nameof(Index));
    }

    private void RefreshSession(AppUser user)
    {
        var token = jwtProvider.CreateToken(user, AuthService.SessionLifetime);
        AuthCookie.Write(Response, token.Token, token.ExpiresAt, persistent: false);
    }

    private async Task<AppUser?> CurrentUserAsync()
    {
        var id = User.FindFirst(AuthCookie.IdClaim)?.Value;
        return id is null ? null : await userManager.FindByIdAsync(id);
    }

    private static string Translate(IdentityError error) => error.Code switch
    {
        "PasswordTooShort" => "Şifre en az 10 karakter olmalıdır.",
        "PasswordRequiresDigit" => "Şifre en az bir rakam içermelidir.",
        "PasswordRequiresLower" => "Şifre en az bir küçük harf içermelidir.",
        "PasswordRequiresUpper" => "Şifre en az bir büyük harf içermelidir.",
        "PasswordRequiresNonAlphanumeric" => "Şifre en az bir özel karakter içermelidir (!, *, # gibi).",
        "PasswordRequiresUniqueChars" => "Şifre en az 4 farklı karakter içermelidir.",
        "PasswordMismatch" => "Mevcut şifre hatalı.",
        "DuplicateUserName" => "Bu kullanıcı adı zaten kullanılıyor.",
        "DuplicateEmail" => "Bu e-posta adresi zaten kullanılıyor.",
        "InvalidUserName" => "Kullanıcı adı geçersiz karakter içeriyor.",
        "InvalidEmail" => "E-posta adresi geçersiz.",
        _ => error.Description
    };
}
