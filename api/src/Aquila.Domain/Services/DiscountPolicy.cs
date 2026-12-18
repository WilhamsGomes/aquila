namespace Aquila.Domain.Services;

public static class DiscountPolicy
{
    public const decimal TenPercentThreshold = 1000.00m;
    public const decimal FivePercentThreshold = 500.00m;

    public static decimal GetRate(decimal subtotal) => subtotal switch
    {
        >= TenPercentThreshold => 0.10m,
        >= FivePercentThreshold => 0.05m,
        _ => 0m
    };

    public static decimal CalculateDiscount(decimal subtotal) =>
        Money.Round(subtotal * GetRate(subtotal));

    public static decimal CalculateTotal(decimal subtotal) =>
        Money.Round(subtotal) - CalculateDiscount(subtotal);
}
