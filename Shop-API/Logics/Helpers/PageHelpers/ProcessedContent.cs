namespace Shop_API.Logics.Helpers.PageHelpers
{
    public sealed class ProcessedContent
    {
        public string Json { get; init; } = null!;

        public HashSet<Guid> MediaIds { get; } = new();

        public HashSet<int> ProductIds { get; } = new();

        public HashSet<int> CategoryIds { get; } = new();

        public HashSet<int> BlogPostIds { get; } = new();

        public HashSet<int> BlogCategoryIds { get; } = new();
    }
}
