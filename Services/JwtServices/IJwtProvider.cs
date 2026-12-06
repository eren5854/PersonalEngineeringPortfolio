using PersonalEngineeringPortfolio.DTOs.LoginDtos;
using PersonalEngineeringPortfolio.Models;

namespace PersonalEngineeringPortfolio.Services.JwtServices;

public interface IJwtProvider
{
    LoginResponseDto CreateToken(AppUser user, TimeSpan lifetime);
}
