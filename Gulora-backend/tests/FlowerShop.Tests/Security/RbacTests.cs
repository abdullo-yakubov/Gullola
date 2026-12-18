using System.Security.Claims;
using FlowerShop.API.Security;
using FlowerShop.Domain.Constants;
using FlowerShop.Domain.Enums;

namespace FlowerShop.Tests.Security;

public class RbacTests
{
    private static ClaimsPrincipal User(string? role) => new(new ClaimsIdentity(
        role is null ? [] : [new Claim(ClaimTypes.Role, role)], "test"));

    private static readonly UserRole[] AllRoles = Enum.GetValues<UserRole>().Distinct().ToArray();

    [Fact]
    public void There_are_exactly_twelve_roles() => Assert.Equal(12, AllRoles.Length);

    [Fact]
    public void Every_permission_is_held_by_someone_and_superadmin_holds_all()
    {
        foreach (var p in Permissions.All)
        {
            Assert.NotEmpty(RolePermissions.RolesWith(p));
            Assert.True(RolePermissions.Has(UserRole.SuperAdmin, p));
        }
    }

    [Theory]
    [InlineData(UserRole.Customer, Permissions.InventoryManage)]
    [InlineData(UserRole.Customer, Permissions.OrdersViewAll)]
    [InlineData(UserRole.Customer, Permissions.UsersManage)]
    [InlineData(UserRole.Florist, Permissions.FinanceView)]
    [InlineData(UserRole.Courier, Permissions.OrdersViewAll)]
    [InlineData(UserRole.Storekeeper, Permissions.FinancePost)]
    [InlineData(UserRole.Accountant, Permissions.InventoryManage)]
    [InlineData(UserRole.Accountant, Permissions.CatalogManage)]
    [InlineData(UserRole.Marketer, Permissions.FinanceView)]
    [InlineData(UserRole.Partner, Permissions.OrdersViewAll)]
    [InlineData(UserRole.SupportAgent, Permissions.FinancePost)]
    [InlineData(UserRole.SupportAgent, Permissions.RefundsApprove)]
    [InlineData(UserRole.BranchManager, Permissions.UsersManage)]
    [InlineData(UserRole.Administrator, Permissions.RolesManage)]
    [InlineData(UserRole.Administrator, Permissions.BackupManage)]
    [InlineData(UserRole.Administrator, Permissions.FinancePost)]
    public void Role_is_denied(UserRole role, string permission) =>
        Assert.False(RolePermissions.Has(role, permission));

    [Theory]
    [InlineData(UserRole.Storekeeper, Permissions.InventoryManage)]
    [InlineData(UserRole.Florist, Permissions.OrdersPrepare)]
    [InlineData(UserRole.Courier, Permissions.OrdersDeliver)]
    [InlineData(UserRole.Accountant, Permissions.FinancePost)]
    [InlineData(UserRole.Accountant, Permissions.RefundsApprove)]
    [InlineData(UserRole.SupportAgent, Permissions.RefundsRequest)]
    [InlineData(UserRole.Marketer, Permissions.MarketingManage)]
    [InlineData(UserRole.Partner, Permissions.SellerStoreManage)]
    [InlineData(UserRole.SuperAdmin, Permissions.RolesManage)]
    public void Role_is_allowed(UserRole role, string permission) =>
        Assert.True(RolePermissions.Has(role, permission));

    [Fact]
    public void Administrator_is_listed_for_its_permissions() =>
        Assert.Contains(UserRole.Administrator, RolePermissions.RolesWith(Permissions.UsersManage));

    [Fact]
    public void Only_superadmin_manages_roles_and_backups() =>
        Assert.Equal([UserRole.SuperAdmin],
            RolePermissions.RolesWith(Permissions.RolesManage).Concat(RolePermissions.RolesWith(Permissions.BackupManage)).Distinct());

    [Theory]
    [InlineData("storekeeper", true)]
    [InlineData("Storekeeper", true)]
    [InlineData("administrator", true)]
    [InlineData("admin", true)]
    [InlineData("superadmin", true)]
    [InlineData("customer", false)]
    [InlineData("florist", false)]
    [InlineData("hacker", false)]
    [InlineData("", false)]
    public void Policy_check_is_case_insensitive_and_denies_unknown_roles(string role, bool expected) =>
        Assert.Equal(expected, AuthorizationPolicies.HasPermission(User(role), Permissions.InventoryManage));

    [Fact]
    public void Anonymous_and_roleless_users_are_denied()
    {
        Assert.False(AuthorizationPolicies.HasPermission(new ClaimsPrincipal(new ClaimsIdentity()), Permissions.OrdersViewOwn));
        Assert.False(AuthorizationPolicies.HasPermission(User(null), Permissions.OrdersViewOwn));
    }

    [Fact]
    public void Role_name_numeric_string_is_not_accepted_as_role() =>
        Assert.False(AuthorizationPolicies.HasPermission(User("10"), Permissions.UsersManage));
}
