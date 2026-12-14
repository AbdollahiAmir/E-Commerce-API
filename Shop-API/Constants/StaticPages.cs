namespace Shop_API.Constants
{
    public static class StaticPages
    {
        public static readonly IReadOnlyList<string> Keys = ["home", "products", "blog"];

        public const int MaxSlotsPerPage = 100;

        public const int MaxTextLength = 2000;
    }
}
