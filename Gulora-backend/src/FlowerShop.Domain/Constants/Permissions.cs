using FlowerShop.Domain.Enums;

namespace FlowerShop.Domain.Constants;

public static class Permissions
{
    public const string CatalogManage = "catalog.manage";
    public const string OrdersViewOwn = "orders.view.own";
    public const string OrdersViewBranch = "orders.view.branch";
    public const string OrdersViewAll = "orders.view.all";
    public const string OrdersPrepare = "orders.prepare";
    public const string OrdersDeliver = "orders.deliver";
    public const string InventoryManage = "inventory.manage";
    public const string ProcurementManage = "procurement.manage";
    public const string FinanceView = "finance.view";
    public const string FinancePost = "finance.post";
    public const string RefundsApprove = "refunds.approve";
    public const string RefundsRequest = "refunds.request";
    public const string SupportManage = "support.manage";
    public const string CrmManage = "crm.manage";
    public const string CorporateManage = "corporate.manage";
    public const string MarketingManage = "marketing.manage";
    public const string AnalyticsView = "analytics.view";
    public const string SellerStoreManage = "seller.store.manage";
    public const string UsersManage = "users.manage";
    public const string RolesManage = "roles.manage";
    public const string SettingsManage = "settings.manage";
    public const string AuditView = "audit.view";
    public const string BackupManage = "backup.manage";

    public static IReadOnlyList<string> All { get; } =
    [
        CatalogManage, OrdersViewOwn, OrdersViewBranch, OrdersViewAll, OrdersPrepare, OrdersDeliver,
        InventoryManage, ProcurementManage, FinanceView, FinancePost, RefundsApprove, RefundsRequest,
        SupportManage, CrmManage, CorporateManage, MarketingManage, AnalyticsView, SellerStoreManage,
        UsersManage, RolesManage, SettingsManage, AuditView, BackupManage
    ];
}

/// <summary>Explicit role → permission matrix (mirrors docs/RBAC_MATRIX.md). Deny by default.</summary>
public static class RolePermissions
{
    private static readonly Dictionary<UserRole, HashSet<string>> Matrix = new()
    {
        [UserRole.Customer] = [Permissions.OrdersViewOwn],
        [UserRole.Florist] = [Permissions.OrdersViewBranch, Permissions.OrdersPrepare],
        [UserRole.Courier] = [Permissions.OrdersDeliver],
        [UserRole.Storekeeper] = [Permissions.InventoryManage, Permissions.ProcurementManage],
        [UserRole.SalesManager] = [Permissions.CrmManage, Permissions.CorporateManage, Permissions.OrdersViewAll, Permissions.AnalyticsView],
        [UserRole.SupportAgent] = [Permissions.SupportManage, Permissions.OrdersViewAll, Permissions.RefundsRequest, Permissions.CrmManage],
        [UserRole.Accountant] = [Permissions.FinanceView, Permissions.FinancePost, Permissions.RefundsApprove, Permissions.OrdersViewAll, Permissions.AnalyticsView],
        [UserRole.Marketer] = [Permissions.MarketingManage, Permissions.AnalyticsView],
        [UserRole.Partner] = [Permissions.SellerStoreManage],
        [UserRole.BranchManager] = [Permissions.OrdersViewBranch, Permissions.OrdersPrepare, Permissions.OrdersDeliver,
            Permissions.InventoryManage, Permissions.ProcurementManage, Permissions.AnalyticsView, Permissions.RefundsRequest],
        [UserRole.Administrator] = [Permissions.CatalogManage, Permissions.OrdersViewAll, Permissions.OrdersViewBranch, Permissions.OrdersPrepare,
            Permissions.OrdersDeliver, Permissions.InventoryManage, Permissions.ProcurementManage, Permissions.FinanceView,
            Permissions.RefundsApprove, Permissions.RefundsRequest, Permissions.SupportManage, Permissions.CrmManage,
            Permissions.CorporateManage, Permissions.MarketingManage, Permissions.AnalyticsView, Permissions.UsersManage,
            Permissions.SettingsManage, Permissions.AuditView],
    };

    public static IReadOnlySet<string> For(UserRole role) =>
        role == UserRole.SuperAdmin ? Permissions.All.ToHashSet()
        : Matrix.TryGetValue(role, out var set) ? set : [];

    public static bool Has(UserRole role, string permission) => For(role).Contains(permission);

    public static IEnumerable<UserRole> RolesWith(string permission) =>
        Enum.GetValues<UserRole>().Distinct().Where(r => Has(r, permission));
}
