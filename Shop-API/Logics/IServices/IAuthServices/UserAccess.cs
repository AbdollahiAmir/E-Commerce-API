namespace Shop_API.Logics.IServices.IAuthServices
{
    public sealed record UserAccess(bool IsActive, int Level, HashSet<string> Permissions);
}
