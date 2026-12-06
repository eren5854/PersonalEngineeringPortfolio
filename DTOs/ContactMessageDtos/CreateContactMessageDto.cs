namespace PersonalEngineeringPortfolio.DTOs.ContactMessageDtos;

/// <param name="Website">Bot tuzağı (honeypot): gerçek kullanıcılar bu alanı görmez ve boş bırakır.</param>
public sealed record CreateContactMessageDto(
    string Name,
    string Email,
    string Message,
    string? Website = null
);
