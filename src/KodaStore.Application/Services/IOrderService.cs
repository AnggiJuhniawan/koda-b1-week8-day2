using KodaStore.Application.Common;
using KodaStore.Application.DTOs;

namespace KodaStore.Application.Services;

public interface IOrderService
{
    Task<IReadOnlyList<OrderSummaryResponse>> GetPageAsync(int page, int size, CancellationToken ct);
    Task<OrderDetailResponse?> GetByIdAsync(long id, CancellationToken ct);
    Task<OrderDetailResponse> CreateAsync(CreateOrderRequest request, CancellationToken ct);
    Task<Result<OrderDetailResponse>> ConfirmAsync(long id, CancellationToken ct);
}
