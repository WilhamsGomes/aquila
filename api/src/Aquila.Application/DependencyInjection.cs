using Aquila.Application.Auth;
using Aquila.Application.Categories;
using Aquila.Application.Common;
using Aquila.Application.Customers;
using Aquila.Application.Orders;
using Aquila.Application.Products;
using Microsoft.Extensions.DependencyInjection;

namespace Aquila.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services, string businessTimeZoneId)
    {
        services.AddSingleton(new BusinessCalendar(TimeZoneInfo.FindSystemTimeZoneById(businessTimeZoneId)));
        services.AddScoped<AuthService>();
        services.AddScoped<CategoryService>();
        services.AddScoped<CustomerService>();
        services.AddScoped<ProductService>();
        services.AddScoped<OrderService>();
        return services;
    }
}
