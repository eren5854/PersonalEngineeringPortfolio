using PersonalEngineeringPortfolio.Models;
using System.ComponentModel.DataAnnotations;

namespace PersonalEngineeringPortfolio.Areas.Admin.Models;

public sealed class MessagesViewModel
{
    public IReadOnlyList<ContactMessage> Items { get; init; } = [];
    public string Filter { get; init; } = "all";
    public string? Query { get; init; }
    public int Page { get; init; }
    public int TotalPages { get; init; }
    public int Total { get; init; }
}

public sealed record StatCard(string Label, int Value, string Icon, string Url, string? Note = null, string Tone = "cyan");
public sealed record DistributionItem(string Label, int Value);
public sealed record ChecklistItem(string Label, bool Done, string Url);
public sealed record ActivityItem(string Type, string Title, DateTime UpdatedAt, string Url, bool IsNew);

public sealed class DashboardViewModel
{
    public string UserName { get; init; } = string.Empty;
    public string FullName { get; init; } = string.Empty;
    public string? PhotoPath { get; init; }
    public IReadOnlyList<StatCard> Stats { get; init; } = [];
    public int UnreadMessages { get; init; }
    public int TotalMessages { get; init; }
    public int MessagesLast30Days { get; init; }
    public IReadOnlyList<int> MessagesPerDay { get; init; } = []; // son 14 gün
    public IReadOnlyList<ContactMessage> RecentMessages { get; init; } = [];
    public IReadOnlyList<DistributionItem> SkillDistribution { get; init; } = [];
    public IReadOnlyList<DistributionItem> ProjectDistribution { get; init; } = [];
    public IReadOnlyList<ChecklistItem> Checklist { get; init; } = [];
    public IReadOnlyList<ActivityItem> RecentActivity { get; init; } = [];
    public int HiddenItems { get; init; }
    public int CompletionPercent => Checklist.Count == 0 ? 100 : (int)Math.Round(Checklist.Count(c => c.Done) * 100.0 / Checklist.Count);
}

public sealed class AccountProfileForm
{
    [Required, StringLength(50, MinimumLength = 3)]
    [RegularExpression("^[a-zA-Z0-9._-]+$", ErrorMessage = "Kullanıcı adında yalnızca harf, rakam, nokta, tire ve alt çizgi kullanılabilir.")]
    [Display(Name = "Kullanıcı adı")]
    public string UserName { get; set; } = string.Empty;

    [Required, EmailAddress, StringLength(150)]
    [Display(Name = "E-posta")]
    public string Email { get; set; } = string.Empty;

    [Required, DataType(DataType.Password)]
    [Display(Name = "Mevcut şifre")]
    public string CurrentPassword { get; set; } = string.Empty;
}

public sealed class ChangePasswordForm
{
    [Required, DataType(DataType.Password)]
    [Display(Name = "Mevcut şifre")]
    public string CurrentPassword { get; set; } = string.Empty;

    [Required, StringLength(128, MinimumLength = 10, ErrorMessage = "Yeni şifre en az {2} karakter olmalıdır.")]
    [DataType(DataType.Password)]
    [Display(Name = "Yeni şifre")]
    public string NewPassword { get; set; } = string.Empty;

    [Required, DataType(DataType.Password)]
    [Compare(nameof(NewPassword), ErrorMessage = "Şifreler eşleşmiyor.")]
    [Display(Name = "Yeni şifre (tekrar)")]
    public string ConfirmPassword { get; set; } = string.Empty;
}

public sealed class AccountViewModel
{
    public AccountProfileForm Profile { get; set; } = new();
    public ChangePasswordForm Password { get; set; } = new();
    public string? ActiveTab { get; set; }
}
