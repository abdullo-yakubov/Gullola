using System.Security.Claims;
using FlowerShop.Domain.Constants;
using FlowerShop.Domain.Enums;
using Microsoft.AspNetCore.Authorization;

namespace FlowerShop.API.Security;

/// <summary>One authorization policy per permission, evaluated against <see cref="RolePermissions"/>.</summary>
public static class AuthorizationPolicies
{
    // Policy names used by controllers.
    public const string FloristAccess = "perm:" + Permissions.OrdersPrepare;
    public const string CourierAccess = "perm:" + Permissions.OrdersDeliver;
    public const string StorekeeperAccess = "perm:" + Permissions.InventoryManage;
    public const string AccountantAccess = "perm:" + Permissions.FinanceView;
    public const string PartnerAccess = "perm:" + Permissions.SellerStoreManage;
    public const string BranchManagerAccess = "perm:" + Permissions.OrdersViewBranch;
    public const string AdminAccess = "perm:" + Permissions.UsersManage;

    public static string For(string permission) => "perm:" + permission;

    /// <summary>Role claims are case-insensitive ("admin", "Administrator"); unknown roles hold no permissions.</summary>
    public static bool HasPermission(ClaimsPrincipal user, string permission)
    {
        if (user.Identity?.IsAuthenticated != true) return false;
        return user.FindAll(ClaimTypes.Role)
            .Select(c => ParseRole(c.Value))
            .Any(role => role is not null && RolePermissions.Has(role.Value, permission));
    }

    // Name-only parsing: Enum.TryParse would also accept numeric strings such as "10".
    private static UserRole? ParseRole(string value) =>
        Enum.GetNames<UserRole>().FirstOrDefault(n => n.Equals(value, StringComparison.OrdinalIgnoreCase)) is { } name
            ? Enum.Parse<UserRole>(name) : null;

    public static void Configure(AuthorizationOptions options)
    {
        foreach (var permission in Permissions.All)
            options.AddPolicy(For(permission), p => p.RequireAssertion(ctx => HasPermission(ctx.User, permission)));
    }
}
