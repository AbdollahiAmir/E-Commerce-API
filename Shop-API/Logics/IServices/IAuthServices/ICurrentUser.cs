namespace Shop_API.Logics.IServices.IAuthServices
{
    public interface ICurrentUser
    {
        int? UserId { get; }

        Task<bool> HasPermissionAsync(string permission, CancellationToken cancellationToken = default);

        Task EnsureCanActivateAsync(CancellationToken cancellationToken = default);
    }
}
