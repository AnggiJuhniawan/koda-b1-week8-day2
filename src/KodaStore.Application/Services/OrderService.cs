using KodaStore.Application.DTOs;
using KodaStore.Domain.Entities;
using KodaStore.Application.Repositories;
using KodaStore.Application.Common;
using KodaStore.Domain.Exceptions;

namespace KodaStore.Application.Services;

public sealed class OrderService : IOrderService
{
    private readonly IOrderRepository _repository;
    public OrderService(IOrderRepository repository) => _repository = repository;

    public async Task<Result<OrderDetailResponse>> ConfirmAsync(long id, CancellationToken ct)
    {
        try
        {
            var order = await _repository.ConfirmAsync(id, ct);
            if (order is null)
            {
                return Result<OrderDetailResponse>.Failure(
                    ResultErrorType.NotFound,
                "Order tidak ditemukan");
            }
            return Result<OrderDetailResponse>.Success(order);
        }
        catch (OrderStateException e)
        {
            return Result<OrderDetailResponse>.Failure(ResultErrorType.Conflict, e.Message);
        }
    }

    public Task<OrderDetailResponse> CreateAsync(CreateOrderRequest request, CancellationToken ct)
    {
        if (request.Items is null || request.Items.Count == 0) throw new ArgumentException("Order minimal 1 item.");

        if (request.Items.Any(i => string.IsNullOrWhiteSpace(i.ProductCode) || i.Quantity <= 0)) throw new ArgumentException("ProductCode dan Quantity harus Valid");

        var codes = request.Items.Select(i => i.ProductCode.Trim().ToUpperInvariant().ToArray());

        // if (codes.Distinct().Count() != codes.Length) throw new ArgumentException("1 ProductCode hanya boleh muncul sekali per Order");

        return _repository.CreateAsync(request, ct);
    }

    public Task<OrderDetailResponse?> GetByIdAsync(long id, CancellationToken ct) => _repository.GetByIdAsync(id, ct);

    public Task<IReadOnlyList<OrderSummaryResponse>> GetPageAsync(int page, int size, CancellationToken ct)
    {
        page = Math.Max(1, page);
        size = Math.Clamp(size, 1, 50);
        if (page > 10_000) throw new ArgumentException("Page terlalu besar untuk pagination");
        return _repository.GetPageAsync(page, size, ct);
    }
}
