using Aquila.Domain.Enums;

namespace Aquila.Api.Authorization;

public static class Policies
{
    public const string ManageRegistrations = nameof(ManageRegistrations);
    public const string ViewData = nameof(ViewData);
    public const string OperateOrders = nameof(OperateOrders);
    public const string ViewDashboard = nameof(ViewDashboard);

    public static readonly IReadOnlyDictionary<string, UserRole[]> Roles = new Dictionary<string, UserRole[]>
    {
        [ManageRegistrations] = [UserRole.Admin],
        [ViewData] = [UserRole.Admin, UserRole.Operator, UserRole.Manager],
        [OperateOrders] = [UserRole.Admin, UserRole.Operator],
        [ViewDashboard] = [UserRole.Admin, UserRole.Manager]
    };
}
