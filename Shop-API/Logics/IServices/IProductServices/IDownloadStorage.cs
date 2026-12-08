namespace Shop_API.Logics.IServices.IProductServices
{
    public interface IDownloadStorage
    {
        Task<string> SaveAsync(IFormFile file, CancellationToken cancellationToken = default);

        Stream? OpenRead(string storageKey);

        void Delete(string storageKey);
    }
}
