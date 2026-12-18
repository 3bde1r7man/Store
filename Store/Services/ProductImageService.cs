
using Microsoft.AspNetCore.Http;

namespace Store.Services;

public sealed class ProductImageService
{
    public const long MaximumFileSize = 25 * 1024 * 1024;
    public const int MaximumImagesPerProduct = 10;
    public const long MaximumRequestSize =
        (MaximumFileSize * MaximumImagesPerProduct) + (1024 * 1024);

    private const string ImageDirectory = "uploads/products";

    private readonly string _uploadPath;

    public ProductImageService(IWebHostEnvironment environment)
    {
        _uploadPath = Path.Combine(
            environment.WebRootPath,
            "uploads",
            "products");
    }

    public async Task<bool> IsValidAsync(
        IFormFile? image,
        CancellationToken cancellationToken = default)
    {
        if (image is null || image.Length <= 0 ||
            image.Length > MaximumFileSize)
        {
            return false;
        }

        await using var stream = image.OpenReadStream();

        var header = new byte[12];
        var bytesRead = await ReadHeaderAsync(
            stream, header, cancellationToken);

        return GetExtension(header.AsSpan(0, bytesRead)) is not null;
    }

    public async Task<bool> AreValidAsync(
        IEnumerable<IFormFile> images,
        CancellationToken cancellationToken = default)
    {
        foreach (var image in images)
        {
            if (!await IsValidAsync(image, cancellationToken))
                return false;
        }

        return true;
    }

    public async Task<string> SaveAsync(
        IFormFile image,
        CancellationToken cancellationToken = default)
    {
        if (!await IsValidAsync(image, cancellationToken))
        {
            throw new InvalidDataException(
                "Invalid image or image exceeds 25 MB.");
        }

        await using var input = image.OpenReadStream();

        var header = new byte[12];

        var bytesRead = await ReadHeaderAsync(
            input, header, cancellationToken);

        var extension = GetExtension(
            header.AsSpan(0, bytesRead))
            ?? throw new InvalidDataException(
                "Unsupported image format.");

        input.Position = 0;

        Directory.CreateDirectory(_uploadPath);

        var fileName = $"{Guid.NewGuid():N}{extension}";

        var destination = Path.Combine(_uploadPath, fileName);

        await using (var output = new FileStream(
            destination,
            FileMode.CreateNew,
            FileAccess.Write,
            FileShare.None))
        {
            await input.CopyToAsync(output, cancellationToken);
        }

        return $"/{ImageDirectory}/{fileName}";
    }

    public async Task<List<string>> SaveManyAsync(
        IEnumerable<IFormFile> images,
        CancellationToken cancellationToken = default)
    {
        var savedImages = new List<string>();

        try
        {
            foreach (var image in images)
            {
                savedImages.Add(
                    await SaveAsync(image, cancellationToken));
            }

            return savedImages;
        }
        catch
        {
            foreach (var imageUrl in savedImages)
                Delete(imageUrl);

            throw;
        }
    }

    public void Delete(string? imageUrl)
    {
        if (string.IsNullOrWhiteSpace(imageUrl) ||
            !imageUrl.StartsWith(
                $"/{ImageDirectory}/",
                StringComparison.Ordinal))
        {
            return;
        }

        var fileName = imageUrl[(ImageDirectory.Length + 2)..];

        if (Path.GetFileName(fileName) != fileName ||
            !Guid.TryParseExact(
                Path.GetFileNameWithoutExtension(fileName),
                "N",
                out _) ||
            Path.GetExtension(fileName) is not
                (".jpg" or ".png" or ".webp"))
        {
            return;
        }

        var path = Path.Combine(_uploadPath, fileName);

        if (File.Exists(path))
            File.Delete(path);
    }

    private static async Task<int> ReadHeaderAsync(
        Stream stream,
        byte[] header,
        CancellationToken cancellationToken)
    {
        var totalBytesRead = 0;

        while (totalBytesRead < header.Length)
        {
            var bytesRead = await stream.ReadAsync(
                header.AsMemory(totalBytesRead),
                cancellationToken);

            if (bytesRead == 0)
                break;

            totalBytesRead += bytesRead;
        }

        return totalBytesRead;
    }

    private static string? GetExtension(ReadOnlySpan<byte> header)
    {
        if (header.Length >= 3 &&
            header[0] == 0xFF &&
            header[1] == 0xD8 &&
            header[2] == 0xFF)
        {
            return ".jpg";
        }

        if (header.Length >= 8 &&
            header[0] == 0x89 &&
            header[1] == 0x50 &&
            header[2] == 0x4E &&
            header[3] == 0x47 &&
            header[4] == 0x0D &&
            header[5] == 0x0A &&
            header[6] == 0x1A &&
            header[7] == 0x0A)
        {
            return ".png";
        }

        if (header.Length >= 12 &&
            header[..4].SequenceEqual("RIFF"u8) &&
            header[8..12].SequenceEqual("WEBP"u8))
        {
            return ".webp";
        }

        return null;
    }
}
