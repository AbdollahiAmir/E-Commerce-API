using Microsoft.AspNetCore.Mvc;
using Shop_API.Authorization;
using Shop_API.Constants;
using Shop_API.DTOs.ReportDTOs;
using Shop_API.Exceptions;
using Shop_API.Logics.Helpers.CommonHelpers;
using Shop_API.Logics.Helpers.ProductHelpers;
using Shop_API.Logics.IServices.IAuthServices;
using Shop_API.Logics.IServices.IReportServices;

namespace Shop_API.Controllers.ReportControllers
{
    [Route("api/admin/reports")]
    [ApiController]
    public class ReportsController : ControllerBase
    {
        private const string SalesAccess = Permissions.Orders.View;
        private const string ProductSalesAccess = Permissions.Orders.View + "|" + Permissions.Products.View;
        private const string InventoryAccess = Permissions.Products.View;
        private const string CustomerAccess = Permissions.Users.View;
        private const string DiscountAccess = Permissions.Discounts.View;

        private readonly IReportService _service;
        private readonly IUserAccessService _access;

        public ReportsController(IReportService service, IUserAccessService access)
        {
            _service = service;
            _access = access;
        }

        private async Task<bool> CanSeeProfitAsync(CancellationToken cancellationToken)
        {
            var access = await _access.GetAsync(User.GetUserId(), cancellationToken);

            return access != null && Permissions.IsSatisfied(access.Permissions, Permissions.Reports.Profit);
        }

        [HttpGet("summary")]
        [HasPermission(SalesAccess)]
        public async Task<ActionResult<SummaryReportDto>> Summary([FromQuery] ReportRangeDto range, CancellationToken cancellationToken)
        {
            var report = await _service.GetSummaryAsync(range, cancellationToken);

            if (!await CanSeeProfitAsync(cancellationToken))
            {
                foreach (var values in new[] { report.Current, report.Previous })
                {
                    values.GrossProfit = 0;
                    values.CostCoveragePercent = 0;
                }
            }

            return Ok(report);
        }

        [HttpGet("sales-trend")]
        [HasPermission(SalesAccess)]
        public async Task<ActionResult<IReadOnlyList<SalesPointDto>>> SalesTrend([FromQuery] ReportRangeDto range, [FromQuery] string interval = "day", CancellationToken cancellationToken = default)
        {
            var points = await _service.GetSalesTrendAsync(range, interval, cancellationToken);

            if (!await CanSeeProfitAsync(cancellationToken))
            {
                foreach (var point in points)
                {
                    point.GrossProfit = 0;
                }
            }

            return Ok(points);
        }

        [HttpGet("top-products")]
        [HasPermission(ProductSalesAccess)]
        public async Task<ActionResult<IReadOnlyList<TopProductDto>>> TopProducts([FromQuery] ReportRangeDto range, [FromQuery] string sortBy = "quantity", [FromQuery] int limit = 10, CancellationToken cancellationToken = default)
        {
            var canSeeProfit = await CanSeeProfitAsync(cancellationToken);

            if (!canSeeProfit && string.Equals(sortBy, "profit", StringComparison.OrdinalIgnoreCase))
            {
                throw new ForbiddenException("شما مجوز مشاهده‌ی سود را ندارید.");
            }

            var items = await _service.GetTopProductsAsync(range, sortBy, limit, cancellationToken);

            if (!canSeeProfit)
            {
                foreach (var item in items)
                {
                    item.Profit = 0;
                }
            }

            return Ok(items);
        }

        [HttpGet("sales-breakdown")]
        [HasPermission(SalesAccess)]
        public async Task<ActionResult<IReadOnlyList<ChartItemDto>>> SalesBreakdown([FromQuery] ReportRangeDto range, [FromQuery] string by = "category", CancellationToken cancellationToken = default)
            => Ok(await _service.GetSalesBreakdownAsync(range, by, cancellationToken));

        [HttpGet("inventory")]
        [HasPermission(InventoryAccess)]
        public async Task<ActionResult<InventoryReportDto>> Inventory([FromQuery] int threshold = 5, CancellationToken cancellationToken = default)
        {
            var report = await _service.GetInventoryAsync(threshold, cancellationToken);

            if (!await CanSeeProfitAsync(cancellationToken))
            {
                report.StockValueAtCost = 0;
                report.ItemsWithoutCost = 0;
            }

            return Ok(report);
        }

        [HttpGet("customers")]
        [HasPermission(CustomerAccess)]
        public async Task<ActionResult<CustomerReportDto>> Customers([FromQuery] ReportRangeDto range, CancellationToken cancellationToken)
            => Ok(await _service.GetCustomersAsync(range, cancellationToken));

        [HttpGet("discounts")]
        [HasPermission(DiscountAccess)]
        public async Task<ActionResult<IReadOnlyList<ChartItemDto>>> Discounts([FromQuery] ReportRangeDto range, CancellationToken cancellationToken)
            => Ok(await _service.GetDiscountsAsync(range, cancellationToken));

        [HttpGet("operations")]
        [HasPermission(SalesAccess)]
        public async Task<ActionResult<OperationsReportDto>> Operations([FromQuery] ReportRangeDto range, CancellationToken cancellationToken)
            => Ok(await _service.GetOperationsAsync(range, cancellationToken));
    }
}
