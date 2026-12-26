using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;

namespace Rite.Api.Data;

// EnsureCreated only creates a database that doesn't exist, so a live one needs the
// tables and columns added since. Only ever adds, so the previous version of the
// site keeps working on an upgraded database if an update is rolled back.
public static partial class DatabaseUpgrade
{
    public static async Task RunAsync(RiteDbContext db, CancellationToken cancellationToken = default)
    {
        await db.Database.EnsureCreatedAsync(cancellationToken);
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);

        var tables = await db.Database
            .SqlQueryRaw<string>("SELECT name AS Value FROM sqlite_master WHERE type = 'table'")
            .ToListAsync(cancellationToken);
        foreach (var statement in db.Database.GenerateCreateScript().Split(";", StringSplitOptions.RemoveEmptyEntries))
        {
            var table = CreatedTable().Match(statement).Groups[1].Value;
            if (table.Length > 0 && !tables.Contains(table))
            {
                await db.Database.ExecuteSqlRawAsync(statement, cancellationToken);
            }
        }

        var columns = await db.Database
            .SqlQueryRaw<string>("SELECT name AS Value FROM pragma_table_info('Accounts')")
            .ToListAsync(cancellationToken);
        if (!columns.Contains("IsEditor"))
        {
            await db.Database.ExecuteSqlRawAsync(
                "ALTER TABLE \"Accounts\" ADD COLUMN \"IsEditor\" INTEGER NOT NULL DEFAULT 0", cancellationToken);
        }
        if (!columns.Contains("BoardAccess"))
        {
            await db.Database.ExecuteSqlRawAsync(
                "ALTER TABLE \"Accounts\" ADD COLUMN \"BoardAccess\" INTEGER NOT NULL DEFAULT 0", cancellationToken);
        }

        await transaction.CommitAsync(cancellationToken);
    }

    [GeneratedRegex("CREATE (?:TABLE|(?:UNIQUE )?INDEX \"\\w+\" ON) \"(\\w+)\"")]
    private static partial Regex CreatedTable();
}
