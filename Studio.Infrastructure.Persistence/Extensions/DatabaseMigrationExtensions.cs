using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Studio.Infrastructure.Persistence.Options;

namespace Studio.Infrastructure.Persistence.Extensions;

public static class DatabaseMigrationExtensions
{
    /// <summary>
    /// Applies pending EF Core migrations when <see cref="DatabaseOptions.MigrateOnStartup"/> is enabled.
    /// Fails fast: any migration error is logged as critical and rethrown so the host does not start
    /// against a schema it does not understand.
    /// </summary>
    public static async Task ApplyDatabaseMigrationsAsync(this IServiceProvider services, CancellationToken cancellationToken = default)
    {
        await using var scope = services.CreateAsyncScope();
        var provider = scope.ServiceProvider;
        var logger = provider.GetRequiredService<ILoggerFactory>().CreateLogger("Studio.Persistence.Migrations");

        if (!provider.GetRequiredService<IOptions<DatabaseOptions>>().Value.MigrateOnStartup)
        {
            logger.LogInformation("Automatic migrations disabled ({Setting} = false).",
                $"{DatabaseOptions.SectionName}:{nameof(DatabaseOptions.MigrateOnStartup)}");
            return;
        }

        try
        {
            var dbContext = provider.GetRequiredService<StudioDbContext>();
            var pending = (await dbContext.Database.GetPendingMigrationsAsync(cancellationToken)).ToList();

            if (pending.Count == 0)
            {
                logger.LogInformation("No pending migrations. Database is up to date.");
                return;
            }

            logger.LogInformation("Applying {Count} pending migrations: {Migrations}", pending.Count, pending);
            // Data migrations (e.g. FinanceV3_BackfillAllocations) can exceed the 30 s default on a large ledger.
            // Scoped context of this start-up step only; request contexts keep the default.
            dbContext.Database.SetCommandTimeout(TimeSpan.FromMinutes(10));
            await dbContext.Database.MigrateAsync(cancellationToken);
            logger.LogInformation("Migrations applied successfully.");
        }
        catch (Exception ex)
        {
            logger.LogCritical(ex, "Applying database migrations failed. Application start is aborted.");
            throw;
        }
    }
}
