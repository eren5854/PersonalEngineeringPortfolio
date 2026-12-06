namespace PersonalEngineeringPortfolio.DTOs.LoginDtos;

public sealed record LoginResponseDto(
    string Token,
    DateTime ExpiresAt);
