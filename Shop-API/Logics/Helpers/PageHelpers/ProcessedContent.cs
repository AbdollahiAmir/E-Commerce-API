using Shop_API.Constants;
using Shop_API.DTOs.PageDTOs;
using System.Globalization;
using System.Net.Mail;
using System.Reflection;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;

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
