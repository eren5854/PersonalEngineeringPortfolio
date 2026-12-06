using ED.Result;

namespace PersonalEngineeringPortfolio.Services.FileServices;

/// <summary>
/// Güvenli görsel yükleme:
/// - Yalnızca JPG / PNG / WEBP / GIF (SVG XSS riski nedeniyle kabul edilmez)
/// - Uzantı + dosya imzası (magic bytes) birlikte doğrulanır
/// - Boyut sınırı, rastgele dosya adı, path traversal koruması
/// </summary>
public sealed class ImageStorageService(IWebHostEnvironment environment, ILogger<ImageStorageService> logger) : IImageStorageService
{
    public const long MaxFileSize = 5 * 1024 * 1024; // 5 MB
    private const string UploadRoot = "uploads";

    private static readonly Dictionary<string, byte[][]> Signatures = new(StringComparer.OrdinalIgnoreCase)
    {
        [".jpg"] = [[0xFF, 0xD8, 0xFF]],
        [".jpeg"] = [[0xFF, 0xD8, 0xFF]],
        [".png"] = [[0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A]],
        [".gif"] = [[0x47, 0x49, 0x46, 0x38, 0x37, 0x61], [0x47, 0x49, 0x46, 0x38, 0x39, 0x61]],
        [".webp"] = [[0x52, 0x49, 0x46, 0x46]] // "RIFF" + 4 byte + "WEBP" (aşağıda ek kontrol)
    };

    private static readonly HashSet<string> AllowedFolders = ["profile", "projects"];

    public async Task<Result<string>> SaveAsync(IFormFile file, string folder, CancellationToken cancellationToken)
    {
        if (!AllowedFolders.Contains(folder))
            return Result<string>.Failure("Geçersiz yükleme klasörü.");

        if (file.Length == 0)
            return Result<string>.Failure("Dosya boş.");

        if (file.Length > MaxFileSize)
            return Result<string>.Failure("Görsel en fazla 5 MB olabilir.");

        string extension = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (!Signatures.TryGetValue(extension, out var signatures))
            return Result<string>.Failure("Yalnızca JPG, PNG, WEBP veya GIF görselleri yüklenebilir.");

        byte[] header = new byte[12];
        await using (var stream = file.OpenReadStream())
        {
            int read = await stream.ReadAtLeastAsync(header, header.Length, throwOnEndOfStream: false, cancellationToken);
            bool signatureOk = signatures.Any(sig => read >= sig.Length && header.AsSpan(0, sig.Length).SequenceEqual(sig));
            if (signatureOk && extension == ".webp")
                signatureOk = read >= 12 && header.AsSpan(8, 4).SequenceEqual("WEBP"u8);

            if (!signatureOk)
                return Result<string>.Failure("Dosya içeriği geçerli bir görsel değil.");
        }

        string directory = Path.Combine(WebRoot, UploadRoot, folder);
        Directory.CreateDirectory(directory);

        string fileName = $"{Guid.NewGuid():N}{(extension == ".jpeg" ? ".jpg" : extension)}";
        string fullPath = Path.Combine(directory, fileName);

        await using (var target = new FileStream(fullPath, FileMode.CreateNew, FileAccess.Write, FileShare.None))
        {
            await file.CopyToAsync(target, cancellationToken);
        }

        return $"/{UploadRoot}/{folder}/{fileName}";
    }

    public void Delete(string? webPath)
    {
        if (string.IsNullOrWhiteSpace(webPath) || !webPath.StartsWith($"/{UploadRoot}/", StringComparison.Ordinal))
            return;

        string uploadsDir = Path.GetFullPath(Path.Combine(WebRoot, UploadRoot));
        string fullPath = Path.GetFullPath(Path.Combine(WebRoot, webPath.TrimStart('/')));

        // ../ ile uploads dışına çıkılmasını engelle
        if (!fullPath.StartsWith(uploadsDir + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
            return;

        try
        {
            if (File.Exists(fullPath))
                File.Delete(fullPath);
        }
        catch (IOException ex)
        {
            logger.LogWarning(ex, "Görsel silinemedi: {Path}", webPath);
        }
    }

    private string WebRoot => environment.WebRootPath ?? Path.Combine(environment.ContentRootPath, "wwwroot");
}
