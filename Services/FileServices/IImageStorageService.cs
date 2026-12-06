using ED.Result;

namespace PersonalEngineeringPortfolio.Services.FileServices;

public interface IImageStorageService
{
    /// <summary>Görseli doğrular ve wwwroot/uploads/{folder} altına rastgele adla kaydeder. Web yolunu döner.</summary>
    Task<Result<string>> SaveAsync(IFormFile file, string folder, CancellationToken cancellationToken);

    /// <summary>Yalnızca uploads klasöründeki dosyaları siler; diğer yolları yok sayar.</summary>
    void Delete(string? webPath);
}
