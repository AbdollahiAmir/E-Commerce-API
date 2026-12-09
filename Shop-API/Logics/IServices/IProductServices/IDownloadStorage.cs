namespace Shop_API.Logics.IServices.IProductServices
{
    public record StoredFile(string Key, DateTime LastWriteUtc);

    public interface IDownloadStorage
    {
        Task<string> SaveAsync(IFormFile file, CancellationToken cancellationToken = default);

        Stream? OpenRead(string storageKey);

        void Delete(string storageKey);

        IReadOnlyList<StoredFile> List();

        long MaxUploadBytes { get; }

        IReadOnlyList<string> AllowedExtensions { get; }
    }
}
