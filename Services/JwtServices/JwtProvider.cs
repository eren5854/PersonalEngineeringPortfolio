using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using PersonalEngineeringPortfolio.DTOs.LoginDtos;
using PersonalEngineeringPortfolio.Extensions;
using PersonalEngineeringPortfolio.Models;
using PersonalEngineeringPortfolio.Options;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;

namespace PersonalEngineeringPortfolio.Services.JwtServices;

internal sealed class JwtProvider(IOptions<JwtOption> jwtOption) : IJwtProvider
{
    public LoginResponseDto CreateToken(AppUser user, TimeSpan lifetime)
    {
        List<Claim> claims =
        [
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
            new(AuthCookie.IdClaim, user.Id.ToString()),
            new(AuthCookie.EmailClaim, user.Email ?? string.Empty),
            new(AuthCookie.UserNameClaim, user.UserName ?? string.Empty),
            // Şifre değişince security stamp değişir ve bu token otomatik geçersiz olur
            new(AuthCookie.SecurityStampClaim, user.SecurityStamp ?? string.Empty)
        ];

        DateTime now = DateTime.UtcNow;
        DateTime expires = now.Add(lifetime);

        var securityKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtOption.Value.SecretKey));

        JwtSecurityToken jwtSecurityToken = new(
            issuer: jwtOption.Value.Issuer,
            audience: jwtOption.Value.Audience,
            claims: claims,
            notBefore: now,
            expires: expires,
            signingCredentials: new SigningCredentials(securityKey, SecurityAlgorithms.HmacSha512));

        string token = new JwtSecurityTokenHandler().WriteToken(jwtSecurityToken);
        return new LoginResponseDto(token, expires);
    }
}
