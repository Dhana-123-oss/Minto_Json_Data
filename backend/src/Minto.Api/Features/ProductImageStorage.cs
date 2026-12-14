using Amazon.S3;
using Amazon.S3.Model;

namespace Minto.Api.Features;

public sealed class ProductImageStorage(IAmazonS3 s3, IConfiguration configuration)
{
    private const long MaxBytes = 10 * 1024 * 1024;

    public async Task<StoredImage> SaveAsync(Guid productId, IFormFile file, CancellationToken ct)
    {
        var bucket = configuration["Media:S3:Bucket"];
        var publicBaseUrl = configuration["Media:PublicBaseUrl"]?.TrimEnd('/');
        if (string.IsNullOrWhiteSpace(bucket) || !Uri.TryCreate(publicBaseUrl, UriKind.Absolute, out var publicUri) || publicUri.Scheme != Uri.UriSchemeHttps)
            throw new InvalidOperationException("Product image storage is not configured. Set Media:S3:Bucket and an HTTPS Media:PublicBaseUrl.");
        if (file.Length is <= 0 or > MaxBytes) throw new InvalidDataException("Image files must be between 1 byte and 10 MB.");

        await using var input = file.OpenReadStream();
        var header = new byte[12];
        var count = await input.ReadAsync(header.AsMemory(), ct);
        var (extension, contentType) = DetectImage(header, count);
        input.Position = 0;
        var key = $"product-images/{productId:D}/{Guid.NewGuid():N}{extension}";
        await s3.PutObjectAsync(new PutObjectRequest
        {
            BucketName = bucket,
            Key = key,
            InputStream = input,
            ContentType = contentType,
            AutoCloseStream = false
        }, ct);
        return new StoredImage(key, $"{publicBaseUrl}/{key}");
    }

    public async Task DeleteAsync(string key, CancellationToken ct)
    {
        var bucket = configuration["Media:S3:Bucket"];
        if (string.IsNullOrWhiteSpace(bucket)) throw new InvalidOperationException("Product image storage is not configured.");
        await s3.DeleteObjectAsync(new DeleteObjectRequest { BucketName = bucket, Key = key }, ct);
    }

    private static (string Extension, string ContentType) DetectImage(byte[] bytes, int count)
    {
        if (count >= 3 && bytes[0] == 0xff && bytes[1] == 0xd8 && bytes[2] == 0xff) return (".jpg", "image/jpeg");
        if (count >= 8 && bytes.AsSpan(0, 8).SequenceEqual(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 })) return (".png", "image/png");
        if (count >= 12 && bytes[0] == 'R' && bytes[1] == 'I' && bytes[2] == 'F' && bytes[3] == 'F' && bytes[8] == 'W' && bytes[9] == 'E' && bytes[10] == 'B' && bytes[11] == 'P') return (".webp", "image/webp");
        throw new InvalidDataException("Only valid JPEG, PNG, and WebP images are supported.");
    }
}

public sealed record StoredImage(string Key, string Url);
