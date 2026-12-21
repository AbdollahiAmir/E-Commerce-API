using Shop_API.DTOs.MediaDTOs;
using Shop_API.DTOs.ReturnDTOs;
using Shop_API.Models.OrderModels;
using Shop_API.Models.ReturnModels;

namespace Shop_API.Logics.IServices.IReturnServices
{
    public interface IReturnService
    {
        Task<ReturnDto> CreateAsync(int userId, int orderId, CreateReturnDto dto, CancellationToken cancellationToken = default);

        Task<PagedResult<ReturnListDto>> GetPagedAsync(int? userId, int page, int pageSize, ReturnStatus? status, int? orderId, CancellationToken cancellationToken = default);

        Task<ReturnDto> GetByIdAsync(int? userId, int id, CancellationToken cancellationToken = default);

        Task<ReturnDto> CancelAsync(int userId, int id, CancellationToken cancellationToken = default);

        Task<ReturnDto> ApproveAsync(int id, int adminId, ApproveReturnDto dto, CancellationToken cancellationToken = default);

        Task<ReturnDto> RejectAsync(int id, int adminId, RejectReturnDto dto, CancellationToken cancellationToken = default);

        Task<ReturnDto> CloseAsync(int id, int adminId, CloseReturnDto dto, CancellationToken cancellationToken = default);

        Task<ReturnDto> ReceiveAsync(int id, int adminId, ReceiveReturnDto dto, CancellationToken cancellationToken = default);

        Task<ReturnDto> RefundAsync(int id, int adminId, RefundReturnDto dto, CancellationToken cancellationToken = default);
    }
}