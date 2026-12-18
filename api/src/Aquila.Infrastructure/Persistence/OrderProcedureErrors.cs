using Aquila.Application.Exceptions;
using Npgsql;

namespace Aquila.Infrastructure.Persistence;

public static class OrderProcedureErrors
{
    public const string OrderNotFound = "AQ001";
    public const string InvalidStatus = "AQ002";
    public const string OrderWithoutItems = "AQ003";
    public const string InactiveCustomer = "AQ004";
    public const string InactiveProduct = "AQ005";
    public const string InsufficientStock = "AQ006";

    public static AppException? Translate(PostgresException ex) => ex.SqlState switch
    {
        OrderNotFound => new NotFoundException(ex.MessageText, ex.SqlState),
        InvalidStatus or InsufficientStock => new ConflictException(ex.MessageText, ex.SqlState),
        OrderWithoutItems or InactiveCustomer or InactiveProduct => new BusinessRuleException(ex.MessageText, ex.SqlState),
        _ => null
    };
}
