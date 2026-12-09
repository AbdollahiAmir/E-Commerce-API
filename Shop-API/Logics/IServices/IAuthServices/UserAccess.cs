namespace Shop_API.Logics.IServices.IAuthServices
{
    public sealed record UserAccess(bool IsActive, bool IsAdmin, HashSet<string> Permissions);
}
