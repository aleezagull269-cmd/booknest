namespace BookNest.Web.Services;

public interface IFileStorageService
{
    Task<(bool Success, string? FileName, string? ErrorMessage)> SaveProductImageAsync(IFormFile file);
    void DeleteProductImage(string? fileName);
    string GetUploadsFolder();
}

/// <summary>
/// Saves and deletes product images in the configured Uploads__Path folder using safe random filenames.
/// </summary>
public class LocalFileStorageService : IFileStorageService
{
    private static readonly HashSet<string> AllowedExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".jpg", ".jpeg", ".png", ".webp"
    };

    private const long MaxFileSizeBytes = 2 * 1024 * 1024; // 2 MB

    private readonly string _uploadsPath;

    public LocalFileStorageService(IConfiguration configuration, IWebHostEnvironment env)
    {
        var configured = configuration["Uploads:Path"];
        _uploadsPath = !string.IsNullOrWhiteSpace(configured)
            ? configured
            : Path.Combine(env.WebRootPath, "uploads");

        Directory.CreateDirectory(_uploadsPath);
    }

    public string GetUploadsFolder() => _uploadsPath;

    public async Task<(bool Success, string? FileName, string? ErrorMessage)> SaveProductImageAsync(IFormFile file)
    {
        if (file is null || file.Length == 0)
            return (false, null, "Please select an image file.");

        if (file.Length > MaxFileSizeBytes)
            return (false, null, "Image size must not exceed 2 MB.");

        var ext = Path.GetExtension(file.FileName);
        if (string.IsNullOrWhiteSpace(ext) || !AllowedExtensions.Contains(ext))
            return (false, null, "Only .jpg, .png, and .webp images are allowed.");

        var safeFileName = $"{Guid.NewGuid():N}{ext.ToLowerInvariant()}";
        var fullPath = Path.Combine(_uploadsPath, safeFileName);

        await using var stream = new FileStream(fullPath, FileMode.Create);
        await file.CopyToAsync(stream);

        return (true, safeFileName, null);
    }

    public void DeleteProductImage(string? fileName)
    {
        if (string.IsNullOrWhiteSpace(fileName))
            return;

        // Strip any directory info to prevent path traversal
        var safeName = Path.GetFileName(fileName);
        var fullPath = Path.Combine(_uploadsPath, safeName);
        if (File.Exists(fullPath))
        {
            File.Delete(fullPath);
        }
    }
}
