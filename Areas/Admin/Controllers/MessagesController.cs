using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PersonalEngineeringPortfolio.Areas.Admin.Models;
using PersonalEngineeringPortfolio.Services.ContactMessageServices;

namespace PersonalEngineeringPortfolio.Areas.Admin.Controllers;

/// <summary>İletişim formundan gelen mesajlar.</summary>
public sealed class MessagesController(IContactMessageService messageService) : AdminControllerBase
{
    private const int PageSize = 15;

    [HttpGet]
    public async Task<IActionResult> Index(string? filter, string? q, int page = 1, CancellationToken cancellationToken = default)
    {
        var query = messageService.GetAll();
        if (filter == "unread") query = query.Where(m => !m.IsRead);
        else if (filter == "read") query = query.Where(m => m.IsRead);

        if (!string.IsNullOrWhiteSpace(q))
        {
            string term = q.Trim();
            if (term.Length > 100) term = term[..100];
            string pattern = "%" + term.Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_") + "%";
            query = query.Where(m => EF.Functions.ILike(m.Name, pattern) || EF.Functions.ILike(m.Email, pattern) || EF.Functions.ILike(m.Message, pattern));
        }

        int total = await query.CountAsync(cancellationToken);
        int pages = Math.Max(1, (int)Math.Ceiling(total / (double)PageSize));
        page = Math.Clamp(page, 1, pages);

        var items = await query.Skip((page - 1) * PageSize).Take(PageSize).ToListAsync(cancellationToken);

        return View(new MessagesViewModel
        {
            Items = items,
            Filter = filter is "unread" or "read" ? filter : "all",
            Query = q,
            Page = page,
            TotalPages = pages,
            Total = total
        });
    }

    [HttpGet]
    public async Task<IActionResult> Detail(Guid id, CancellationToken cancellationToken)
    {
        var result = await messageService.GetById(id, cancellationToken);
        if (!result.IsSuccessful || result.Data is null)
        {
            Toast("Mesaj bulunamadı.", "error");
            return RedirectToAction(nameof(Index));
        }

        if (!result.Data.IsRead)
        {
            await messageService.SetReadState(id, true, cancellationToken);
            ViewData["UnreadCount"] = Math.Max(0, (ViewData["UnreadCount"] as int? ?? 1) - 1);
        }
        return View(result.Data);
    }

    [HttpPost]
    public async Task<IActionResult> SetRead(Guid id, bool isRead, string? returnUrl, CancellationToken cancellationToken)
    {
        var result = await messageService.SetReadState(id, isRead, cancellationToken);
        Toast(result.IsSuccessful ? result.Data! : string.Join(" ", result.ErrorMessages ?? []), result.IsSuccessful ? "info" : "error");
        return Url.IsLocalUrl(returnUrl) ? LocalRedirect(returnUrl) : RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        var result = await messageService.Delete(id, cancellationToken);
        Toast(result.IsSuccessful ? result.Data! : string.Join(" ", result.ErrorMessages ?? []), result.IsSuccessful ? "success" : "error");
        return RedirectToAction(nameof(Index));
    }
}
