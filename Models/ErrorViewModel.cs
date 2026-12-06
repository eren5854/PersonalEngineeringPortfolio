namespace PersonalEngineeringPortfolio.Models;

public class ErrorViewModel
{
    public string? RequestId { get; set; }
    public int StatusCode { get; set; } = 500;

    public bool ShowRequestId => !string.IsNullOrEmpty(RequestId);

    public string Title => StatusCode switch
    {
        404 => "Sayfa bulunamadı",
        403 => "Erişim reddedildi",
        429 => "Çok fazla istek",
        _ => "Bir şeyler ters gitti"
    };

    public string Description => StatusCode switch
    {
        404 => "Aradığınız sayfa taşınmış, silinmiş ya da hiç var olmamış olabilir.",
        403 => "Bu sayfayı görüntüleme yetkiniz yok.",
        429 => "Kısa sürede çok fazla istek gönderdiniz. Lütfen biraz bekleyin.",
        _ => "İsteğiniz işlenirken beklenmeyen bir hata oluştu. Lütfen daha sonra tekrar deneyin."
    };
}
