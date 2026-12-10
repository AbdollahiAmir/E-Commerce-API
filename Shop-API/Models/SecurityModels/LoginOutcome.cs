namespace Shop_API.Models.SecurityModels
{
    public enum LoginOutcome
    {
        Success = 1,
        InvalidPassword = 2,
        UnknownUser = 3,
        Locked = 4,
        Inactive = 5
    }
}
