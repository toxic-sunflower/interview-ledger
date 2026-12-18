using FluentMigrator.Runner;
using Microsoft.Extensions.DependencyInjection;

namespace Ledger.Backend.Core.Persistence;

public static class LedgerMigrator
{
    public static void Migrate(string connectionString)
    {
        using var provider = new ServiceCollection()
            .AddFluentMigratorCore()
            .ConfigureRunner(r => r
                .AddPostgres()
                .WithGlobalConnectionString(connectionString)
                .ScanIn(typeof(LedgerMigrator).Assembly).For.Migrations())
            .BuildServiceProvider(validateScopes: false);

        using var scope = provider.CreateScope();
        scope.ServiceProvider.GetRequiredService<IMigrationRunner>().MigrateUp();
    }
}
