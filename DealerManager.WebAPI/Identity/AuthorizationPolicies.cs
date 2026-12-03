namespace DealerManager.WebAPI.Identity;

public static class AuthorizationPolicies
{
    public const string AuthenticatedUser = "AuthenticatedUser";
    public const string DealershipOwner = "DealershipOwner";
    public const string AdminOnly = "AdminOnly";
}
