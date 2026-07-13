using Amazon.S3;
using Amazon.S3.Model;
using InvoiceMS.Application.Interfaces;

namespace InvoiceMS.Web.Services;

/// <summary>
/// Stores avatar images on DigitalOcean Spaces when configured,
/// or falls back to local wwwroot/uploads/avatars for development.
/// </summary>
public class StorageService : IStorageService
{
    private readonly IWebHostEnvironment _env;
    private readonly IConfiguration      _config;

    public StorageService(IWebHostEnvironment env, IConfiguration config)
    {
        _env    = env;
        _config = config;
    }

    public async Task<string> UploadAvatarAsync(string userId, string extension, Stream content)
    {
        var bucket = _config["Spaces:Bucket"];
        return string.IsNullOrWhiteSpace(bucket)
            ? await SaveLocallyAsync(userId, extension, content)
            : await UploadToSpacesAsync(userId, extension, content, bucket);
    }

    // ── DigitalOcean Spaces ───────────────────────────────────────────────────

    private async Task<string> UploadToSpacesAsync(
        string userId, string extension, Stream content, string bucket)
    {
        var accessKey   = _config["Spaces:AccessKey"]   ?? throw new InvalidOperationException("Spaces:AccessKey not configured");
        var secretKey   = _config["Spaces:SecretKey"]   ?? throw new InvalidOperationException("Spaces:SecretKey not configured");
        var endpoint    = _config["Spaces:Endpoint"]    ?? throw new InvalidOperationException("Spaces:Endpoint not configured");
        var publicBase  = _config["Spaces:PublicBaseUrl"];  // CDN or direct URL, optional

        var s3Config = new AmazonS3Config
        {
            ServiceURL    = endpoint,
            ForcePathStyle = false,   // DO Spaces uses virtual-hosted style
        };

        using var s3  = new AmazonS3Client(accessKey, secretKey, s3Config);
        var key       = $"avatars/{userId}{extension}";

        // Delete any previous avatar files for this user (any extension)
        var listResp = await s3.ListObjectsV2Async(new ListObjectsV2Request
        {
            BucketName = bucket,
            Prefix     = $"avatars/{userId}.",
        });
        foreach (var obj in listResp.S3Objects.Where(o => o.Key != key))
            await s3.DeleteObjectAsync(bucket, obj.Key);

        // Upload with public-read ACL
        await s3.PutObjectAsync(new PutObjectRequest
        {
            BucketName  = bucket,
            Key         = key,
            InputStream = content,
            ContentType = MimeType(extension),
            CannedACL   = S3CannedACL.PublicRead,
        });

        // Build public URL — prefer CDN if provided, else use direct Spaces URL
        var baseUrl = string.IsNullOrWhiteSpace(publicBase)
            ? $"https://{bucket}.{new Uri(endpoint).Host}"
            : publicBase.TrimEnd('/');

        var version = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        return $"{baseUrl}/{key}?v={version}";
    }

    // ── Local filesystem fallback (development) ───────────────────────────────

    private async Task<string> SaveLocallyAsync(string userId, string extension, Stream content)
    {
        var dir = Path.Combine(_env.WebRootPath, "uploads", "avatars");
        Directory.CreateDirectory(dir);

        // Remove old avatar files for this user (any extension)
        foreach (var old in Directory.GetFiles(dir, $"{userId}.*"))
            File.Delete(old);

        var fileName = $"{userId}{extension}";
        var filePath = Path.Combine(dir, fileName);

        await using var fs = new FileStream(filePath, FileMode.Create, FileAccess.Write,
            FileShare.None, 4096, useAsync: true);
        await content.CopyToAsync(fs);
        await fs.FlushAsync();

        var version = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        return $"/uploads/avatars/{fileName}?v={version}";
    }

    private static string MimeType(string ext) => ext.ToLowerInvariant() switch
    {
        ".jpg" or ".jpeg" => "image/jpeg",
        ".png"            => "image/png",
        ".webp"           => "image/webp",
        _                 => "application/octet-stream",
    };
}
