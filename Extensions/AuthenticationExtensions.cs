using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using PersonalEngineeringPortfolio.Models;
using PersonalEngineeringPortfolio.Options;
using System.Text;

namespace PersonalEngineeringPortfolio.Extensions;

/// <summary>JWT'nin tutulduğu HttpOnly cookie ve token içindeki claim adları.</summary>
public static class AuthCookie
{
    public const string Name = "portfolio_auth";

    public const string IdClaim = "Id";
    public const string UserNameClaim = "UserName";
    public const string EmailClaim = "Email";
    public const string SecurityStampClaim = "sst";

    /// <summary>
    /// Token'ı XSS'e karşı JS'in okuyamadığı, CSRF'e karşı SameSite=Strict bir cookie'ye yazar.
    /// <paramref name="persistent"/> false ise tarayıcı kapanınca silinen oturum cookie'si olur.
    /// </summary>
    public static void Write(HttpResponse response, string token, DateTime expiresAtUtc, bool persistent)
    {
        response.Cookies.Append(Name, token, new CookieOptions
        {
            HttpOnly = true,
            // HTTPS'te (proxy arkasında X-Forwarded-Proto ile de) Secure olur; düz HTTP'de tarayıcı cookie'yi reddetmesin
            Secure = response.HttpContext.Request.IsHttps,
            SameSite = SameSiteMode.Strict,
            Path = "/",
            IsEssential = true,
            Expires = persistent ? new DateTimeOffset(expiresAtUtc) : null
        });
    }

    public static void Delete(HttpResponse response) =>
        response.Cookies.Delete(Name, new CookieOptions { Path = "/", SameSite = SameSiteMode.Strict });

    private static bool IsDevelopment(HttpContext context) =>
        context.RequestServices.GetRequiredService<IWebHostEnvironment>().IsDevelopment();
}

public static class AuthenticationExtensions
{
    /// <summary>
    /// JWT doğrulamasını kurar. Token tarayıcıda HttpOnly cookie olarak durur;
    /// her istekte cookie'den okunup doğrulanır. Ayrıca token içindeki security stamp
    /// veritabanıyla karşılaştırılır: şifre değişince eski token'lar anında geçersiz olur.
    /// </summary>
    public static IServiceCollection AddJwtCookieAuthentication(this IServiceCollection services)
    {
        services
            .AddAuthentication(options =>
            {
                options.DefaultScheme = JwtBearerDefaults.AuthenticationScheme;
                options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
                options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
            })
            .AddJwtBearer();

        services
            .AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
            .Configure<IOptions<JwtOption>>((options, jwtOption) =>
            {
                var jwt = jwtOption.Value;

                options.MapInboundClaims = false; // claim adlarını olduğu gibi bırak ("Id", "UserName"...)
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidIssuer = jwt.Issuer,
                    ValidateAudience = true,
                    ValidAudience = jwt.Audience,
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.SecretKey)),
                    ValidAlgorithms = [SecurityAlgorithms.HmacSha512],
                    ValidateLifetime = true,
                    RequireExpirationTime = true,
                    ClockSkew = TimeSpan.Zero,
                    NameClaimType = AuthCookie.UserNameClaim
                };

                options.Events = new JwtBearerEvents
                {
                    // Token yalnızca HttpOnly cookie'den okunur
                    OnMessageReceived = context =>
                    {
                        if (context.Request.Cookies.TryGetValue(AuthCookie.Name, out var token) &&
                            !string.IsNullOrWhiteSpace(token))
                        {
                            context.Token = token;
                        }
                        return Task.CompletedTask;
                    },

                    // Kullanıcı silinmiş veya şifresi değişmişse (security stamp farklı) token'ı reddet
                    OnTokenValidated = async context =>
                    {
                        var userId = context.Principal?.FindFirst(AuthCookie.IdClaim)?.Value;
                        var stamp = context.Principal?.FindFirst(AuthCookie.SecurityStampClaim)?.Value;

                        var userManager = context.HttpContext.RequestServices.GetRequiredService<UserManager<AppUser>>();
                        var user = userId is null ? null : await userManager.FindByIdAsync(userId);

                        if (user is null || string.IsNullOrEmpty(stamp) || user.SecurityStamp != stamp ||
                            await userManager.IsLockedOutAsync(user))
                        {
                            context.Fail("Oturum geçersiz.");
                        }
                    },

                    // Geçersiz/süresi dolmuş cookie'yi temizle
                    OnAuthenticationFailed = context =>
                    {
                        AuthCookie.Delete(context.Response);
                        return Task.CompletedTask;
                    },

                    // Yetkisiz sayfa isteğinde 401 yerine login sayfasına yönlendir
                    OnChallenge = context =>
                    {
                        context.HandleResponse();
                        var request = context.Request;
                        bool isAjax = request.Headers.XRequestedWith == "XMLHttpRequest" ||
                                      request.Headers.Accept.ToString().Contains("application/json");
                        if (isAjax)
                        {
                            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                            return Task.CompletedTask;
                        }

                        var returnUrl = request.PathBase + request.Path + request.QueryString;
                        context.Response.Redirect("/login?returnUrl=" + Uri.EscapeDataString(returnUrl));
                        return Task.CompletedTask;
                    }
                };
            });

        services.AddAuthorization();

        return services;
    }
}
