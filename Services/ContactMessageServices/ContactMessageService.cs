using ED.GenericRepository;
using ED.Result;
using Microsoft.EntityFrameworkCore;
using PersonalEngineeringPortfolio.DTOs.ContactMessageDtos;
using PersonalEngineeringPortfolio.Models;
using PersonalEngineeringPortfolio.Repositories.ContactMessageRepositories;
using System.ComponentModel.DataAnnotations;

namespace PersonalEngineeringPortfolio.Services.ContactMessageServices;

public sealed class ContactMessageService(
    IContactMessageRepository repository,
    IUnitOfWork unitOfWork) : IContactMessageService
{
    private static readonly EmailAddressAttribute EmailValidator = new();

    public async Task<Result<string>> Create(CreateContactMessageDto request, CancellationToken cancellationToken)
    {
        string name = (request.Name ?? string.Empty).Trim();
        string email = (request.Email ?? string.Empty).Trim();
        string message = (request.Message ?? string.Empty).Trim();

        List<string> errors = [];
        if (name.Length is < 2 or > 100) errors.Add("İsim 2-100 karakter arasında olmalı.");
        if (email.Length > 150 || !EmailValidator.IsValid(email)) errors.Add("Geçerli bir e-posta adresi girin.");
        if (message.Length is < 10 or > 2000) errors.Add("Mesaj 10-2000 karakter arasında olmalı.");
        if (errors.Count > 0)
            return Result<string>.Failure(StatusCodes.Status400BadRequest, errors);

        await repository.AddAsync(new ContactMessage { Name = name, Email = email, Message = message }, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return "Mesajınız iletildi.";
    }

    public IQueryable<ContactMessage> GetAll() =>
        repository.GetAll().AsNoTracking().OrderByDescending(p => p.CreatedAt);

    public async Task<Result<ContactMessage>> GetById(Guid id, CancellationToken cancellationToken)
    {
        var message = await repository.GetAll().AsNoTracking().FirstOrDefaultAsync(p => p.Id == id, cancellationToken);
        return message is null
            ? Result<ContactMessage>.Failure(StatusCodes.Status404NotFound, "Mesaj bulunamadı.")
            : message;
    }

    public async Task<Result<string>> SetReadState(Guid id, bool isRead, CancellationToken cancellationToken)
    {
        var message = await repository.GetAll().AsTracking().FirstOrDefaultAsync(p => p.Id == id, cancellationToken);
        if (message is null)
            return Result<string>.Failure(StatusCodes.Status404NotFound, "Mesaj bulunamadı.");

        if (message.IsRead != isRead)
        {
            message.IsRead = isRead;
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }
        return isRead ? "Mesaj okundu olarak işaretlendi." : "Mesaj okunmadı olarak işaretlendi.";
    }

    public async Task<Result<string>> Delete(Guid id, CancellationToken cancellationToken)
    {
        var message = await repository.GetAll().AsTracking().FirstOrDefaultAsync(p => p.Id == id, cancellationToken);
        if (message is null)
            return Result<string>.Failure(StatusCodes.Status404NotFound, "Mesaj bulunamadı.");

        message.IsDeleted = true; // soft delete
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return "Mesaj silindi.";
    }

    public Task<int> GetUnreadCount(CancellationToken cancellationToken) =>
        repository.GetAll().CountAsync(p => !p.IsRead, cancellationToken);
}
