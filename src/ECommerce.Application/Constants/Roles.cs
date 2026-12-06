namespace ECommerce.Application.Constants;

public static class Roles
{
    public const string Admin = "Admin";

    // Future: public const string Customer = "Customer";
    public static readonly IReadOnlyCollection<string> All = [Admin];
}
