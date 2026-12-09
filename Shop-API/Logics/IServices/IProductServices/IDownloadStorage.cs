namespace Shop_API.Logics.IServices.IProductServices
{
    public record StoredFile(string Key, DateTime LastWriteUtc);

    public interface IDownloadStorage
    {
        string ValidateUpload(IFormFile file);

        Task SaveAsync(IFormFile file, string storageKey, CancellationToken cancellationToken = default);

        Stream? OpenRead(string storageKey);

        void Delete(string storageKey);

        IReadOnlyList<StoredFile> List();

        long MaxUploadBytes { get; }

        IReadOnlyList<string> AllowedExtensions { get; }
    }
}
