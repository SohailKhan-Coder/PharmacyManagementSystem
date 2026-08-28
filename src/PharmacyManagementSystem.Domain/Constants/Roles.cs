namespace PharmacyManagementSystem.Domain.Constants;

public static class Roles
{
    public const string SuperAdmin = "SuperAdmin";
    public const string Admin = "Admin";
    public const string Pharmacist = "Pharmacist";
    public const string Cashier = "Cashier";

    public static readonly IReadOnlyList<string> All =
    [
        SuperAdmin,
        Admin,
        Pharmacist,
        Cashier
    ];
}
