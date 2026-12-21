using Microsoft.Extensions.Options;
using Shop_API.Logics.IServices.IDownloadServices;
using Shop_API.Logics.IServices.IProductServices;
using Shop_API.Options;

namespace Shop_API.Logics.Services.DownloadServices
{
    public class LocalDownloadStorage : IDownloadStorage
    {
        private static readonly string[] DefaultExtensions =
            [".zip", ".rar", ".7z", ".pdf", ".epub", ".mp3", ".mp4", ".mkv", ".docx", ".xlsx", ".pptx"];

        private readonly DownloadStorageOptions _options;
        private readonly string _directory;
        private readonly ILogger<LocalDownloadStorage> _logger;

        public LocalDownloadStorage(IOptions<DownloadStorageOptions> options, IOptions<ImageStorageOptions> imageOptions, ILogger<LocalDownloadStorage> logger)
        {
            _options = options.Value;
            _logger = logger;
            _directory = Path.GetFullPath(Path.Combine(imageOptions.Value.RootPath, _options.Folder));
        }

        private string GetPath(string storageKey)
        {
            if (string.IsNullOrWhiteSpace(storageKey) || Path.GetFileName(storageKey) != storageKey)
            {
                throw new ArgumentException("مسیر فایل معتبر نیست.");
            }

            return Path.Combine(_directory, storageKey);
        }

        public string ValidateUpload(IFormFile file)
        {
            if (file == null || file.Length == 0)
            {
                throw new ArgumentException("لطفاً یک فایل انتخاب کنید.");
            }

            if (file.Length > _options.MaxUploadBytes)
            {
                throw new ArgumentException($"حجم فایل نباید بیشتر از {_options.MaxUploadBytes / (1024 * 1024)} مگابایت باشد.");
            }

            var allowed = AllowedExtensions;

            var extension = Path.GetExtension(file.FileName).ToLowerInvariant();

            if (!allowed.Contains(extension))
            {
                throw new ArgumentException($"فرمت فایل مجاز نیست. فرمت‌های مجاز: {string.Join(" ", allowed)}");
            }

            return extension;
        }

        public async Task SaveAsync(IFormFile file, string storageKey, CancellationToken cancellationToken = default)
        {
            Directory.CreateDirectory(_directory);

            var path = GetPath(storageKey);

            try
            {
                await using var target = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None);

                await file.CopyToAsync(target, cancellationToken);
            }
            catch
            {
                Delete(storageKey);

                throw;
            }
        }

        public Stream? OpenRead(string storageKey)
        {
            var path = GetPath(storageKey);

            return File.Exists(path)
                ? new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read, 64 * 1024, FileOptions.Asynchronous)
                : null;
        }

        public long MaxUploadBytes => _options.MaxUploadBytes;

        public IReadOnlyList<string> AllowedExtensions => _options.AllowedExtensions.Length > 0 ? _options.AllowedExtensions : DefaultExtensions;

        public IReadOnlyList<StoredFile> List()
        {
            if (!Directory.Exists(_directory))
            {
                return [];
            }

            return new DirectoryInfo(_directory)
                .EnumerateFiles()
                .Select(f => new StoredFile(f.Name, f.LastWriteTimeUtc))
                .ToList();
        }

        public void Delete(string storageKey)
        {
            try
            {
                File.Delete(GetPath(storageKey));
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
            {
                _logger.LogWarning(exception, "حذف فایل دانلودی {Key} ناموفق بود.", storageKey);
            }
        }
    }
}
