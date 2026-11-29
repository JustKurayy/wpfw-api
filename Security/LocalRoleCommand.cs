using Microsoft.AspNetCore.Identity;
using WpfwApi.Data;

namespace WpfwApi.Security;

internal static class LocalRoleCommand
{
    public static async Task<int> RunAsync(IServiceProvider services, string[] args)
    {
        if (args.Length != 3 || args[2] is not (PortfolioAccess.Gast or PortfolioAccess.Editor or PortfolioAccess.Admin))
        {
            Console.Error.WriteLine("Gebruik: dotnet run --no-launch-profile -- --set-role <email> <Gast|Editor|Admin>");
            return 1;
        }

        await using var scope = services.CreateAsyncScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<IdentityUser>>();
        var database = scope.ServiceProvider.GetRequiredService<PortfolioDbContext>();
        var user = await users.FindByEmailAsync(args[1]);
        if (user is null)
        {
            Console.Error.WriteLine("Account niet gevonden. Registreer het account eerst via de API.");
            return 1;
        }

        var role = args[2];
        await using var transaction = await database.Database.BeginTransactionAsync();
        var oldRoles = await users.GetRolesAsync(user);
        if (oldRoles.Count == 1 && oldRoles.Contains(role))
        {
            Console.WriteLine($"Het account heeft al de rol {role}.");
            return 0;
        }

        var result = await users.RemoveFromRolesAsync(user, oldRoles);
        if (result.Succeeded)
        {
            result = await users.AddToRoleAsync(user, role);
        }

        if (result.Succeeded)
        {
            result = await users.UpdateSecurityStampAsync(user);
        }

        if (!result.Succeeded)
        {
            foreach (var error in result.Errors)
            {
                Console.Error.WriteLine(error.Description);
            }

            return 1;
        }

        await transaction.CommitAsync();
        Console.WriteLine($"Rol ingesteld op {role}. Meld opnieuw aan.");
        return 0;
    }
}
