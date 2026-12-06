using ED.Result;
using PersonalEngineeringPortfolio.DTOs.ContactMessageDtos;
using PersonalEngineeringPortfolio.Models;

namespace PersonalEngineeringPortfolio.Services.ContactMessageServices;

public interface IContactMessageService
{
    Task<Result<string>> Create(CreateContactMessageDto request, CancellationToken cancellationToken);
    IQueryable<ContactMessage> GetAll();
    Task<Result<ContactMessage>> GetById(Guid id, CancellationToken cancellationToken);
    Task<Result<string>> SetReadState(Guid id, bool isRead, CancellationToken cancellationToken);
    Task<Result<string>> Delete(Guid id, CancellationToken cancellationToken);
    Task<int> GetUnreadCount(CancellationToken cancellationToken);
}
