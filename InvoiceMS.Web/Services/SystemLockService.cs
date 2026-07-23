namespace InvoiceMS.Web.Services;

public class SystemLockService
{
    private readonly string _lockFilePath;

    public SystemLockService(IWebHostEnvironment env)
    {
        _lockFilePath = Path.Combine(env.ContentRootPath, "system.lock");
    }

    public bool IsLocked => File.Exists(_lockFilePath);

    public void Lock()   => File.WriteAllText(_lockFilePath, DateTime.UtcNow.ToString("O"));
    public void Unlock() { if (File.Exists(_lockFilePath)) File.Delete(_lockFilePath); }
}
