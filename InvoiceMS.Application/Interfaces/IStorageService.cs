namespace InvoiceMS.Application.Interfaces;

public interface IStorageService
{
    /// <summary>
    /// Uploads an avatar image and returns its public URL (with cache-busting querystring).
    /// Falls back to local wwwroot storage when Spaces is not configured.
    /// </summary>
    Task<string> UploadAvatarAsync(string userId, string extension, Stream content);
}
