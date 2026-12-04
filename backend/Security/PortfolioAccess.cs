using Microsoft.AspNetCore.Identity;

namespace WpfwApi.Security;

public static class PortfolioAccess
{
    public const string Gast = "Gast";
    public const string Editor = "Editor";
    public const string Admin = "Admin";
    public const string WritePolicy = "CanWritePortfolio";

    internal static IdentityRole[] DefaultRoles() =>
    [
        CreateRole(Gast),
        CreateRole(Editor),
        CreateRole(Admin)
    ];

    private static IdentityRole CreateRole(string name) => new(name)
    {
        Id = name,
        NormalizedName = name.ToUpperInvariant(),
        ConcurrencyStamp = name
    };
}
