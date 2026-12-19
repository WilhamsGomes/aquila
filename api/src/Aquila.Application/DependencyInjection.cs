using Aquila.Application.Auth;
using Aquila.Application.Categories;
using Aquila.Application.Common;
using Aquila.Application.Customers;
using Aquila.Application.Dashboard;
using Aquila.Application.Orders;
using Aquila.Application.Products;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Aquila.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.TryAddSingleton(TimeProvider.System);
        services.AddSingleton<BusinessCalendar>();
        services.AddScoped<AuthService>();
        services.AddScoped<CategoryService>();
        services.AddScoped<CustomerService>();
        services.AddScoped<ProductService>();
        services.AddScoped<OrderService>();
        services.AddScoped<DashboardService>();
        return services;
    }
}
