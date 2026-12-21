using Shop_API.Models.SecurityModels;

namespace Shop_API.Logics.IServices.ISecurityServices
{
    public sealed record AuditChange(string Field, string? Old, string? New);
}
