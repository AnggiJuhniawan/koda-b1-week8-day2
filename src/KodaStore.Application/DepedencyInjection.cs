
using KodaStore.Application.Services;
using Microsoft.Extensions.DependencyInjection;

public static class DepedencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        // Business/Application Service
        services.AddScoped<IProductService, ProductService>();
        services.AddScoped<IOrderService, OrderService>();
        services.AddScoped<IProductQueryService, ProductQueryService>();
        services.AddScoped<ICategoryService, CategoryService>();

        return services;
    }
}