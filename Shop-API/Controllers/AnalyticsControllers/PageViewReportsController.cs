using Microsoft.AspNetCore.Mvc;
using Shop_API.Authorization;
using Shop_API.Constants;
using Shop_API.DTOs.AnalyticsDTOs;
using Shop_API.Exceptions;
using Shop_API.Logics.Helpers.CommonHelpers;
using Shop_API.Logics.Helpers.ProductHelpers;
using Shop_API.Logics.IServices.IAnalyticsServices;
using Shop_API.Logics.IServices.IAuthServices;
using Shop_API.Models.AnalyticsModels;

namespace Shop_API.Controllers.AnalyticsControllers
{
    [Route("api/admin/reports/views")]
    [ApiController]
    public class PageViewReportsController : ControllerBase
    {
        private const string AllContentAccess = Permissions.Blog.ManageAll + "|" + Permissions.Seo.Manage;

        private readonly IPageViewService _service;
        private readonly IUserAccessService _access;

        public PageViewReportsController(IPageViewService service, IUserAccessService access)
        {
            _service = service;
            _access = access;
        }

        private static PageType? ParseType(string? value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return null;
            }

            return value.Trim().ToLowerInvariant() switch
            {
                "product" => PageType.Product,
                "category" => PageType.Category,
                "brand" => PageType.Brand,
                "blog" => PageType.Blog,
                _ => throw new ArgumentException("نوع صفحه باید product، category، brand یا blog باشد.")
            };
        }

        private static string RequiredFor(PageType? type) => type switch
        {
            PageType.Product => Permissions.Products.View + "|" + Permissions.Seo.Manage,
            PageType.Category => Permissions.CategoryRead,
            PageType.Brand => Permissions.BrandRead,
            PageType.Blog => Permissions.BlogAny,
            _ => Permissions.Seo.Manage
        };

        private async Task<int?> AuthorizeAsync(PageType? type, CancellationToken cancellationToken)
        {
            var userId = User.GetUserId();

            var access = await _access.GetAsync(userId, cancellationToken);

            if (access is not { IsActive: true } || !Permissions.IsSatisfied(access.Permissions, RequiredFor(type)))
            {
                throw new ForbiddenException("شما به این گزارش دسترسی ندارید.");
            }

            if (type == PageType.Blog && !Permissions.IsSatisfied(access.Permissions, AllContentAccess))
            {
                return userId;
            }

            return null;
        }

        [HttpGet("trend")]
        [HasPermission(Permissions.SeoRead)]
        public async Task<ActionResult<PageViewTrendDto>> Trend([FromQuery] string? type, [FromQuery] DateOnly? from, [FromQuery] DateOnly? to, CancellationToken cancellationToken)
        {
            var parsed = ParseType(type);

            var onlyAuthor = await AuthorizeAsync(parsed, cancellationToken);

            return Ok(await _service.GetTrendAsync(parsed, from, to, onlyAuthor, cancellationToken));
        }

        [HttpGet("top")]
        [HasPermission(Permissions.SeoRead)]
        public async Task<ActionResult<IReadOnlyList<PageViewItemDto>>> Top([FromQuery] string type, [FromQuery] DateOnly? from, [FromQuery] DateOnly? to, [FromQuery] int limit = 10, CancellationToken cancellationToken = default)
        {
            var parsed = ParseType(type) ?? throw new ArgumentException("نوع صفحه الزامی است.");

            var onlyAuthor = await AuthorizeAsync(parsed, cancellationToken);

            return Ok(await _service.GetTopAsync(parsed, from, to, limit, onlyAuthor, cancellationToken));
        }
    }
}
