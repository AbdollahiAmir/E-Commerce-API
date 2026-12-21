using Shop_API.DTOs.ReportDTOs;

namespace Shop_API.Logics.IServices.IReportServices
{
    public interface IReportService
    {
        Task<SummaryReportDto> GetSummaryAsync(ReportRangeDto range, CancellationToken cancellationToken = default);

        Task<IReadOnlyList<SalesPointDto>> GetSalesTrendAsync(ReportRangeDto range, string interval, CancellationToken cancellationToken = default);

        Task<IReadOnlyList<TopProductDto>> GetTopProductsAsync(ReportRangeDto range, string sortBy, int limit, CancellationToken cancellationToken = default);

        Task<IReadOnlyList<ChartItemDto>> GetSalesBreakdownAsync(ReportRangeDto range, string by, CancellationToken cancellationToken = default);

        Task<InventoryReportDto> GetInventoryAsync(int threshold, CancellationToken cancellationToken = default);

        Task<CustomerReportDto> GetCustomersAsync(ReportRangeDto range, CancellationToken cancellationToken = default);

        Task<IReadOnlyList<ChartItemDto>> GetDiscountsAsync(ReportRangeDto range, CancellationToken cancellationToken = default);

        Task<OperationsReportDto> GetOperationsAsync(ReportRangeDto range, CancellationToken cancellationToken = default);
    }
}
