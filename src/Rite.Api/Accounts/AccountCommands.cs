using System.Security.Cryptography;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Rite.Api.Data;

namespace Rite.Api.Accounts;

// Server-console commands for what no endpoint can do: naming a coordinator, and
// replacing a forgotten password (the site sends no email). Run from the site
// folder; neither is reachable over HTTP, so ps-010's rule still holds.
//   Rite.Api.exe make-coordinator <email>
//   Rite.Api.exe reset-password <email>
public static class AccountCommands
{
    public static bool IsCommand(string[] args) => args is ["make-coordinator" or "reset-password", ..];

    public static async Task<int> RunAsync(string[] args, RiteDbContext db, TextWriter output)
    {
        if (args.Length != 2)
        {
            await output.WriteLineAsync($"Usage: Rite.Api.exe {args[0]} <email>");
            return 1;
        }

        var email = args[1].Trim().ToLowerInvariant();
        var account = await db.Accounts.FirstOrDefaultAsync(a => a.Email == email);
        if (account is null)
        {
            await output.WriteLineAsync($"No account uses {email}. Register it on the site first. Nothing was changed.");
            return 1;
        }

        if (args[0] == "make-coordinator")
        {
            account.IsCoordinator = true;
            account.IsActive = true;
            await db.SaveChangesAsync();
            await output.WriteLineAsync($"Done. {email} is a coordinator.");
            return 0;
        }

        var password = Convert.ToHexStringLower(RandomNumberGenerator.GetBytes(10));
        account.PasswordHash = new PasswordHasher<Account>().HashPassword(account, password);
        await db.SaveChangesAsync();
        await output.WriteLineAsync($"Done. New password for {email}: {password}");
        await output.WriteLineAsync("It is not shown again. Give it to the person privately.");
        return 0;
    }
}
