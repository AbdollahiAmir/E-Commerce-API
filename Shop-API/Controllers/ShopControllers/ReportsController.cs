using Microsoft.AspNetCore.Mvc;
using Shop_API.Authorization;
using Shop_API.Constants;
using Shop_API.DTOs.ReportDTOs;
using Shop_API.Logics.IServices.IShopServices;

namespace Shop_API.Controllers.ShopControllers
{
    [Route("api/admin/reports")]
    [ApiController]
    public class ReportsController : ControllerBase
    {
        private readonly IReportService _service;

        public ReportsController(IReportService service) => _service = service;

        [HttpGet("summary")]
        [HasPermission(Permissions.Reports.View)]
        public async Task<ActionResult<SummaryReportDto>> Summary([FromQuery] ReportRangeDto range, CancellationToken cancellationToken)
            => Ok(await _service.GetSummaryAsync(range, cancellationToken));

        [HttpGet("sales-trend")]
        [HasPermission(Permissions.Reports.View)]
        public async Task<ActionResult<IReadOnlyList<SalesPointDto>>> SalesTrend([FromQuery] ReportRangeDto range, [FromQuery] string interval = "day", CancellationToken cancellationToken = default)
            => Ok(await _service.GetSalesTrendAsync(range, interval, cancellationToken));

        [HttpGet("top-products")]
        [HasPermission(Permissions.Reports.View)]
        public async Task<ActionResult<IReadOnlyList<TopProductDto>>> TopProducts([FromQuery] ReportRangeDto range, [FromQuery] string sortBy = "quantity", [FromQuery] int limit = 10, CancellationToken cancellationToken = default)
            => Ok(await _service.GetTopProductsAsync(range, sortBy, limit, cancellationToken));

        [HttpGet("sales-breakdown")]
        [HasPermission(Permissions.Reports.View)]
        public async Task<ActionResult<IReadOnlyList<ChartItemDto>>> SalesBreakdown([FromQuery] ReportRangeDto range, [FromQuery] string by = "category", CancellationToken cancellationToken = default)
            => Ok(await _service.GetSalesBreakdownAsync(range, by, cancellationToken));

        [HttpGet("inventory")]
        [HasPermission(Permissions.Reports.View)]
        public async Task<ActionResult<InventoryReportDto>> Inventory([FromQuery] int threshold = 5, CancellationToken cancellationToken = default)
            => Ok(await _service.GetInventoryAsync(threshold, cancellationToken));

        [HttpGet("customers")]
        [HasPermission(Permissions.Reports.View)]
        public async Task<ActionResult<CustomerReportDto>> Customers([FromQuery] ReportRangeDto range, CancellationToken cancellationToken)
            => Ok(await _service.GetCustomersAsync(range, cancellationToken));

        [HttpGet("discounts")]
        [HasPermission(Permissions.Reports.View)]
        public async Task<ActionResult<IReadOnlyList<ChartItemDto>>> Discounts([FromQuery] ReportRangeDto range, CancellationToken cancellationToken)
            => Ok(await _service.GetDiscountsAsync(range, cancellationToken));

        [HttpGet("operations")]
        [HasPermission(Permissions.Reports.View)]
        public async Task<ActionResult<OperationsReportDto>> Operations([FromQuery] ReportRangeDto range, CancellationToken cancellationToken)
            => Ok(await _service.GetOperationsAsync(range, cancellationToken));
    }
}
