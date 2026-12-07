namespace Shop_API.Logics.IServices.IAuthServices
{
    public interface IUserAccessService
    {
        Task<UserAccess?> GetAsync(int userId, CancellationToken cancellationToken = default);

        void Invalidate(int userId);

        void InvalidateAll();
    }
}
