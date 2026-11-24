using System.Security.Permissions;
using KodaStore.Application.Abstractions.Persistence;
using KodaStore.Application.Common;
using KodaStore.Application.DTOs;
using KodaStore.Application.Repositories;
using KodaStore.Domain.Entities;

namespace KodaStore.Application.Services;

public sealed class CategoryService : ICategoryService
{
    private readonly ICategoryRepository _repository;
    private readonly IUnitOfWork _unitOfWork;
    public CategoryService(ICategoryRepository repository, IUnitOfWork unitOfWork)
    {
        _repository = repository;
        _unitOfWork = unitOfWork;
    }

    public async Task<CategoryCreateResult> CreateWithProductsAsync(
        CreateCategoryWithProductsRequest request, CancellationToken ct)
    {
        var (name, codes) = ValidateAndNormalize(request);

        if (await _repository.ExistsByNameAsync(name, ct))
            return new(CategoryCreateStatus.DuplicateName, Detail: "Nama Category sudah terdaftar");

        var products = await _repository.GetProductsForAssignmentAsync(codes, ct);

        if (products.Count != codes.Length)
            return new(CategoryCreateStatus.ProductNotFound, Detail: "Satu atau beberapa product tidak ditemukan");

        try
        {
            var category = new Category(name);
            _repository.Add(category);
            foreach (var product in products)
                product.AssignCategory(category);

            await _unitOfWork.SaveChangeAsync(ct);

            return new(CategoryCreateStatus.Created, new CategoryCreatedResponse(category.CategoryId, category.Name, codes));
        }
        catch (UniqueConstraintViolationException)
        {
            return new(CategoryCreateStatus.DuplicateName, Detail: "Kategori dengan nama ini sudah dibuat");
        }
        catch (DataConcurrencyException)
        {
            return new(CategoryCreateStatus.Conflict, Detail: "Product berubah oleh request lain.");

        }
        // ArgumentNullException.ThrowIfNull(request);
        // if (string.IsNullOrWhiteSpace(request.Name) || request.Name.Trim().Length > 30)
        //     throw new ArgumentException("Nama kategori wajib diisi (maksimal 30 karakter).");
        // if (request.ProductCodes is null || request.ProductCodes.Count is < 1 or > 20)
        //     throw new ArgumentException("Pilih antara 1 sampai 20 produk.");

        // var codes = request.ProductCodes.Select(s => (s ?? string.Empty).Trim().ToUpperInvariant())
        //     .ToArray();
        // if (codes.Any(s => string.IsNullOrWhiteSpace(s) || s.Length > 30)
        //     || codes.Distinct(StringComparer.Ordinal).Count() != codes.Length)
        //     throw new ArgumentException("ProductCode tidak valid atau duplikat.");

        // return _repository.CreateWithProductAsync(request.Name.Trim(), codes, ct);
    }

    private static (string Name, string[] Codes) ValidateAndNormalize(CreateCategoryWithProductsRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);

        var name = request.Name?.Trim() ?? string.Empty;
        if (name.Length is 0 or > 30)
            throw new ArgumentException("Nama Category wajib diisi");

        if (request.ProductCodes is null || request.ProductCodes.Count is < 1 or > 20)
            throw new ArgumentException("Pilih antara 1 - 20 product");

        var codes = request.ProductCodes.Select(
            c => (c ?? string.Empty).ToUpperInvariant()).ToArray();

        if (codes.Any(c => c.Length is 0 or > 30) || codes.Distinct(StringComparer.Ordinal).Count() != codes.Length)
            throw new ArgumentException("ProductCOde tidak valid atau duplikat");

        return (name, codes);
    }

    public Task<CategoryProductsResponse?> GetProductsAsync(int categoryId,
        int page, int pageSize, CancellationToken ct)
    {
        if (categoryId <= 0 || page <= 0 || pageSize is < 1 or > 50)
            throw new ArgumentOutOfRangeException(nameof(page), "Pagination atau CategoryId tidak valid.");
        return _repository.GetProductsAsync(categoryId, page, pageSize, ct);
    }

    public Task<ProductCategoryStateResponse?> GetProductsAssignmentAsync(
        string productCode, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(productCode) || productCode.Trim().Length > 30)
            throw new ArgumentException("ProductCode tidak valid.");
        return _repository.GetProductAssignmentAsync(productCode.Trim().ToUpperInvariant(), ct);
    }

    public Task<CategoryAssignStatus> AssignProductsAsync(string productCode, AssignProductCategoryRequest request, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(productCode) || productCode.Trim().Length > 30)
            throw new ArgumentException("ProductCode tidak valid.");
        if (request.NewCategoryId <= 0 || request.ExpectedCategoryId < 0)
            throw new ArgumentException("CategoryId tidak valid.");
        return _repository.AssignProductCompareAndSwapAsync(
            productCode.Trim().ToUpperInvariant(), request.NewCategoryId,
            request.ExpectedCategoryId, ct);
    }
}
