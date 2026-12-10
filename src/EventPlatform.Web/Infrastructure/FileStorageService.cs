using EventPlatform.Models.Common;

namespace EventPlatform.Web.Infrastructure;

public class FileStorageService
{
    private const long MaxImageBytes = 2 * 1024 * 1024;
    private const long MaxPrivateFileBytes = 5 * 1024 * 1024;
    private static readonly string[] ImageExtensions = { ".jpg", ".jpeg", ".png", ".gif", ".webp" };
    private static readonly string[] PrivateFileExtensions = { ".pdf", ".jpg", ".jpeg", ".png", ".doc", ".docx" };

    private readonly IWebHostEnvironment _environment;

    public FileStorageService(IWebHostEnvironment environment)
    {
        _environment = environment;
    }

    private string PrivateRoot => Path.GetFullPath(Path.Combine(_environment.ContentRootPath, "App_Data", "registration-files"));

    public async Task<string> SaveImageAsync(IFormFile file, string folder)
    {
        var extension = await CheckFileAsync(file, ImageExtensions, MaxImageBytes,
            "Only JPG, PNG, GIF and WEBP images are allowed.", "Images must be 2 MB or smaller.");

        var safeFolder = string.Concat(folder.Where(c => char.IsLetterOrDigit(c) || c == '-'));
        var directory = Path.Combine(_environment.WebRootPath, "uploads", safeFolder);
        var fileName = await SaveAsync(file, directory, extension);

        return $"/uploads/{safeFolder}/{fileName}";
    }

    public async Task<string> SavePrivateFileAsync(IFormFile file, int eventId)
    {
        var extension = await CheckFileAsync(file, PrivateFileExtensions, MaxPrivateFileBytes,
            "Only PDF, JPG, PNG and Word files are allowed.", "Files must be 5 MB or smaller.");

        var folder = $"e{eventId}";
        var fileName = await SaveAsync(file, Path.Combine(PrivateRoot, folder), extension);
        return $"{folder}/{fileName}";
    }

    public string? GetPrivateFilePath(string key)
    {
        var fullPath = Path.GetFullPath(Path.Combine(PrivateRoot, key));
        if (!fullPath.StartsWith(PrivateRoot + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
            return null;

        return File.Exists(fullPath) ? fullPath : null;
    }

    private static async Task<string> CheckFileAsync(IFormFile file, string[] allowedExtensions, long maxBytes, string typeError, string sizeError)
    {
        if (file.Length == 0)
            throw new BusinessException("The selected file is empty.");

        if (file.Length > maxBytes)
            throw new BusinessException(sizeError);

        var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (!allowedExtensions.Contains(extension))
            throw new BusinessException(typeError);

        var header = new byte[12];
        await using (var stream = file.OpenReadStream())
        {
            var read = await stream.ReadAsync(header);
            if (read < 4 || !HasValidSignature(header, extension))
                throw new BusinessException("The file content does not match its type.");
        }

        return extension;
    }

    private static async Task<string> SaveAsync(IFormFile file, string directory, string extension)
    {
        Directory.CreateDirectory(directory);
        var fileName = $"{Guid.NewGuid():N}{extension}";

        await using var output = File.Create(Path.Combine(directory, fileName));
        await file.CopyToAsync(output);

        return fileName;
    }

    private static bool HasValidSignature(byte[] h, string extension) => extension switch
    {
        ".jpg" or ".jpeg" => h[0] == 0xFF && h[1] == 0xD8 && h[2] == 0xFF,
        ".png" => h[0] == 0x89 && h[1] == 0x50 && h[2] == 0x4E && h[3] == 0x47,
        ".gif" => h[0] == 'G' && h[1] == 'I' && h[2] == 'F' && h[3] == '8',
        ".webp" => h[0] == 'R' && h[1] == 'I' && h[2] == 'F' && h[3] == 'F' && h[8] == 'W' && h[9] == 'E' && h[10] == 'B' && h[11] == 'P',
        ".pdf" => h[0] == '%' && h[1] == 'P' && h[2] == 'D' && h[3] == 'F',
        ".doc" => h[0] == 0xD0 && h[1] == 0xCF && h[2] == 0x11 && h[3] == 0xE0,
        ".docx" => h[0] == 'P' && h[1] == 'K' && h[2] == 3 && h[3] == 4,
        _ => false
    };
}
