using CollegeERP.Data;
using CollegeERP.Models;
using Microsoft.EntityFrameworkCore;
using SkiaSharp;

namespace CollegeERP.Services;

public sealed record FileStorageFolder(string Path)
{
    public const string Setting = "FileStorage:Folder";

    // A file inside the web folder would be open to anyone with the link.
    public static bool IsValid(string? folder, string webFolder) =>
        !string.IsNullOrWhiteSpace(folder) && System.IO.Path.IsPathFullyQualified(folder) &&
        System.IO.Path.GetRelativePath(webFolder, folder) is var path && (path.StartsWith("..") || System.IO.Path.IsPathFullyQualified(path));
}

public sealed class FileStorage(AppDbContext db, ICurrentInstitution institution, ICurrentUser user, FileStorageFolder folder) : IFileStorage
{
    public const int MaxMegabytes = 5;
    public const int MaxImageSide = 600;
    private const long MaxBytes = MaxMegabytes * 1024 * 1024;
    private const long MaxPixels = 60_000_000;

    public async Task<ServiceResult<StoredFile>> SaveDocumentAsync(IFormFile file)
    {
        if (file.Length > MaxBytes)
        {
            return TooLarge();
        }

        var content = await ReadAsync(file);
        return DetectType(content) is { } type
            ? ServiceResult<StoredFile>.Ok(await StoreAsync(file.FileName, type, content))
            : ServiceResult<StoredFile>.Fail("Choose a PDF, JPG or PNG file. The content of this file is something else.");
    }

    public async Task<ServiceResult<StoredFile>> SaveImageAsync(IFormFile file)
    {
        if (file.Length > MaxBytes)
        {
            return TooLarge();
        }

        var content = await ReadAsync(file);
        var smaller = DetectType(content) is "image/jpeg" or "image/png" ? MakeSmaller(content) : null;
        return smaller is null
            ? ServiceResult<StoredFile>.Fail("Choose a JPG or PNG picture.")
            : ServiceResult<StoredFile>.Ok(await StoreAsync(Path.ChangeExtension(Path.GetFileName(file.FileName), ".jpg"), "image/jpeg", smaller));
    }

    public async Task<OpenedFile?> OpenAsync(Guid id) =>
        await db.StoredFiles.AsNoTracking().FirstOrDefaultAsync(f => f.Id == id) is { } file
            ? new OpenedFile(file, File.OpenRead(PathOf(file.InstitutionId, file.Id)))
            : null;

    // Looks at the content, because a name can say anything.
    private static string? DetectType(ReadOnlySpan<byte> content) =>
        content.StartsWith("%PDF-"u8) ? "application/pdf"
        : content.StartsWith((ReadOnlySpan<byte>)[0xFF, 0xD8, 0xFF]) ? "image/jpeg"
        : content.StartsWith((ReadOnlySpan<byte>)[0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A]) ? "image/png"
        : null;

    private static byte[]? MakeSmaller(byte[] content)
    {
        using var codec = SKCodec.Create(new MemoryStream(content));
        // A small file can claim a huge picture and use up the memory.
        if (codec is null || (long)codec.Info.Width * codec.Info.Height > MaxPixels)
        {
            return null;
        }

        using var picture = SKBitmap.Decode(codec);
        if (picture is null)
        {
            return null;
        }

        var scale = Math.Min(1f, (float)MaxImageSide / Math.Max(picture.Width, picture.Height));
        var (width, height) = (Math.Max(1, (int)(picture.Width * scale)), Math.Max(1, (int)(picture.Height * scale)));

        // Phones store a turned picture with a note on how to turn it back.
        var origin = codec.EncodedOrigin;
        var sideways = origin is SKEncodedOrigin.RightTop or SKEncodedOrigin.LeftBottom or SKEncodedOrigin.LeftTop or SKEncodedOrigin.RightBottom;
        using var surface = SKSurface.Create(new SKImageInfo(sideways ? height : width, sideways ? width : height));
        var canvas = surface.Canvas;
        canvas.Clear(SKColors.White);
        switch (origin)
        {
            case SKEncodedOrigin.RightTop or SKEncodedOrigin.RightBottom:
                canvas.Translate(height, 0);
                canvas.RotateDegrees(90);
                break;
            case SKEncodedOrigin.LeftBottom or SKEncodedOrigin.LeftTop:
                canvas.Translate(0, width);
                canvas.RotateDegrees(-90);
                break;
            case SKEncodedOrigin.BottomRight or SKEncodedOrigin.BottomLeft:
                canvas.Translate(width, height);
                canvas.RotateDegrees(180);
                break;
        }

        using var image = SKImage.FromBitmap(picture);
        canvas.DrawImage(image, new SKRect(0, 0, width, height), new SKSamplingOptions(SKFilterMode.Linear, SKMipmapMode.Linear));
        using var result = surface.Snapshot();
        using var data = result.Encode(SKEncodedImageFormat.Jpeg, 85);
        return data.ToArray();
    }

    private async Task<StoredFile> StoreAsync(string name, string type, byte[] content)
    {
        name = Path.GetFileName(name);
        var file = new StoredFile
        {
            FileName = name.Length > 255 ? name[^255..] : name, ContentType = type, Size = content.Length, CreatedBy = user.Id
        };
        var path = PathOf(institution.Id, file.Id);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        await File.WriteAllBytesAsync(path, content);
        try
        {
            db.StoredFiles.Add(file);
            await db.SaveChangesAsync();
        }
        catch
        {
            File.Delete(path);
            throw;
        }

        return file;
    }

    private string PathOf(Guid institutionId, Guid id) => Path.Combine(folder.Path, institutionId.ToString("N"), id.ToString("N"));

    private static async Task<byte[]> ReadAsync(IFormFile file)
    {
        using var memory = new MemoryStream();
        await file.CopyToAsync(memory);
        return memory.ToArray();
    }

    private static ServiceResult<StoredFile> TooLarge() =>
        ServiceResult<StoredFile>.Fail("The file must not be larger than {0} MB.", MaxMegabytes);
}
