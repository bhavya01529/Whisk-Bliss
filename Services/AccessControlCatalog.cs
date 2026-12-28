using Whisk_Bliss.Models;

namespace Whisk_Bliss.Services;

public static class AccessRoles
{
    public const string Ceo = "CEO";
    public const string Hr = "HR";
    public const string Admin = "Admin";
    public const string StoreManager = "Store Manager";
    public const string OrderStaff = "Order Staff";
    public const string ProductionManager = "Production Manager";
    public const string ProductionStaff = "Production Staff";
    public const string PackagingStaff = "Packaging Staff";
    public const string DeliveryStaff = "Delivery Staff";

    public static readonly string[] All =
    [
        Ceo, Hr, Admin, OrderStaff, ProductionManager,
        ProductionStaff, PackagingStaff, DeliveryStaff, StoreManager
    ];

    public static bool IsManagement(string roleName) =>
        roleName is Ceo or Hr or Admin;

    public static string Normalize(string roleName) =>
        All.FirstOrDefault(known =>
            string.Equals(known, roleName.Trim(), StringComparison.OrdinalIgnoreCase))
        ?? roleName.Trim();
}

public static class AccessPermissions
{
    public const string ManagementDashboardView = "management.dashboard.view";
    public const string StaffRead = "staff.read";
    public const string StaffCreateEmployee = "staff.create.employee";
    public const string StaffCreateManagement = "staff.create.management";
    public const string StaffUpdate = "staff.update";
    public const string StaffDeactivate = "staff.deactivate";
    public const string RolesRead = "roles.read";
    public const string EmployeeRoleAssign = "roles.assign.employee";
    public const string ManagementRoleAssign = "roles.assign.management";
    public const string OrdersRead = "orders.read";
    public const string OrdersUpdate = "orders.update";
    public const string MenuRead = "menu.read";
    public const string MenuManage = "menu.manage";
    public const string CategoriesRead = "categories.read";
    public const string CategoriesManage = "categories.manage";
    public const string ProductionRead = "production.read";
    public const string ProductionManage = "production.manage";
    public const string InventoryRead = "inventory.read";
    public const string InventoryManage = "inventory.manage";
    public const string DeliveryRead = "delivery.read";
    public const string DeliveryManage = "delivery.manage";
    public const string ReportsRead = "reports.read";

    public static readonly string[] All =
    [
        ManagementDashboardView, StaffRead, StaffCreateEmployee, StaffCreateManagement,
        StaffUpdate, StaffDeactivate, RolesRead, EmployeeRoleAssign, ManagementRoleAssign,
        OrdersRead, OrdersUpdate, MenuRead, MenuManage, CategoriesRead, CategoriesManage,
        ProductionRead, ProductionManage, InventoryRead, InventoryManage,
        DeliveryRead, DeliveryManage, ReportsRead
    ];
}

public static class AccessPolicies
{
    public const string ManagementDashboardView = "ManagementDashboardView";
    public const string StaffRead = "StaffRead";
    public const string StaffCreateEmployee = "StaffCreateEmployee";
    public const string StaffUpdate = "StaffUpdate";
    public const string StaffDeactivate = "StaffDeactivate";
    public const string RolesRead = "RolesRead";
    public const string EmployeeRoleAssign = "EmployeeRoleAssign";
    public const string OrdersRead = "OrdersRead";
    public const string OrdersUpdate = "OrdersUpdate";
    public const string MenuRead = "MenuRead";
    public const string MenuManage = "MenuManage";
    public const string CategoriesRead = "CategoriesRead";
    public const string CategoriesManage = "CategoriesManage";
    public const string ProductionRead = "ProductionRead";
    public const string ProductionManage = "ProductionManage";
    public const string InventoryRead = "InventoryRead";
    public const string InventoryManage = "InventoryManage";
    public const string DeliveryRead = "DeliveryRead";
    public const string DeliveryManage = "DeliveryManage";
    public const string ReportsRead = "ReportsRead";
}

public static class AccessControlSeed
{
    public static readonly AccessRole[] Roles =
    [
        new() { Id = 1, Name = AccessRoles.Ceo, Description = "Complete business access." },
        new() { Id = 2, Name = AccessRoles.Hr, Description = "Employee and HR access." },
        new() { Id = 3, Name = AccessRoles.Admin, Description = "Business operations access." },
        new() { Id = 4, Name = AccessRoles.OrderStaff, Description = "Order processing access." },
        new() { Id = 5, Name = AccessRoles.ProductionManager, Description = "Production management access." },
        new() { Id = 6, Name = AccessRoles.ProductionStaff, Description = "Assigned production task access." },
        new() { Id = 7, Name = AccessRoles.PackagingStaff, Description = "Packaging and quality check access." },
        new() { Id = 8, Name = AccessRoles.DeliveryStaff, Description = "Assigned delivery access." },
        new() { Id = 9, Name = AccessRoles.StoreManager, Description = "Operational access to products, categories, and orders." }
    ];

    public static readonly AccessPermission[] Permissions = AccessPermissions.All
        .Select((name, index) => new AccessPermission
        {
            Id = index + 1,
            Name = name,
            Description = $"Allows {name.Replace('.', ' ')}."
        })
        .ToArray();

    public static readonly RolePermission[] RolePermissions = BuildRolePermissions();

    private static RolePermission[] BuildRolePermissions()
    {
        var permissionsByRole = new Dictionary<string, string[]>(StringComparer.Ordinal)
        {
            [AccessRoles.Ceo] = AccessPermissions.All,
            [AccessRoles.Hr] =
            [
                AccessPermissions.ManagementDashboardView,
                AccessPermissions.StaffRead,
                AccessPermissions.StaffCreateEmployee,
                AccessPermissions.StaffUpdate,
                AccessPermissions.StaffDeactivate,
                AccessPermissions.RolesRead,
                AccessPermissions.EmployeeRoleAssign
            ],
            [AccessRoles.Admin] =
            [
                AccessPermissions.ManagementDashboardView,
                AccessPermissions.OrdersRead,
                AccessPermissions.OrdersUpdate,
                AccessPermissions.MenuRead,
                AccessPermissions.MenuManage,
                AccessPermissions.CategoriesRead,
                AccessPermissions.CategoriesManage,
                AccessPermissions.ProductionRead,
                AccessPermissions.ProductionManage,
                AccessPermissions.InventoryRead,
                AccessPermissions.InventoryManage,
                AccessPermissions.DeliveryRead,
                AccessPermissions.DeliveryManage,
                AccessPermissions.ReportsRead
            ],
            [AccessRoles.OrderStaff] =
            [AccessPermissions.OrdersRead, AccessPermissions.OrdersUpdate],
            [AccessRoles.ProductionManager] =
            [AccessPermissions.OrdersRead, AccessPermissions.ProductionRead, AccessPermissions.ProductionManage],
            [AccessRoles.ProductionStaff] =
            [AccessPermissions.ProductionRead],
            [AccessRoles.PackagingStaff] =
            [AccessPermissions.ProductionRead],
            [AccessRoles.DeliveryStaff] =
            [AccessPermissions.DeliveryRead, AccessPermissions.DeliveryManage],
            [AccessRoles.StoreManager] =
            [
                AccessPermissions.MenuRead,
                AccessPermissions.MenuManage,
                AccessPermissions.CategoriesRead,
                AccessPermissions.CategoriesManage,
                AccessPermissions.OrdersRead,
                AccessPermissions.OrdersUpdate
            ]
        };

        var roleIds = Roles.ToDictionary(role => role.Name, role => role.Id, StringComparer.Ordinal);
        var permissionIds = Permissions.ToDictionary(permission => permission.Name, permission => permission.Id, StringComparer.Ordinal);

        return permissionsByRole
            .SelectMany(entry => entry.Value.Select(permissionName => new RolePermission
            {
                RoleId = roleIds[entry.Key],
                PermissionId = permissionIds[permissionName]
            }))
            .ToArray();
    }
}
