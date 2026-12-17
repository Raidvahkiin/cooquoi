using System.Reflection;
using Cooquoi.Context.Market.Integration;
using Cooquoi.Context.Market.Persistence;
using Cooquoi.Context.Market.Persistence.Configurations;
using Cooquoi.Platform;
using Cooquoi.Platform.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Raidvahkiin.Ddd;
using Raidvahkiin.Ddd.EntityFrameworkCore;
using Wolverine.EntityFrameworkCore;

namespace Cooquoi.Context.Market;

public static class MarketModule
{
    /// <summary>Unique constraints mapped to their error when a race passes the use-case pre-check.</summary>
    private static readonly Dictionary<string, DomainError> UniqueConstraints = new(StringComparer.Ordinal)
    {
        // a client-supplied id that is already taken (offline replay, ADR 0024 R1)
        ["pk_products"] = CommonError.AlreadyExists,
        ["pk_stock_additions"] = CommonError.AlreadyExists,
        // two first adds of a product raced: the retry finds the history the winner created
        [ProductHistoryConfiguration.UniqueHouseholdProductIndex] = CommonError.ConcurrencyConflict,
        // two learns of one text raced: the retry finds the alias the winner created and repoints it
        [ProductAliasConfiguration.UniqueScopeTextIndex] = CommonError.ConcurrencyConflict,
        // shortcut: MK2 has no error code of its own yet, add one with the scan epic (the first command setting a barcode)
        [ProductConfiguration.UniqueSharedBarcodeIndex] = CommonError.AlreadyExists,
    };

    /// <summary>Assembly scanned by Wolverine for this context's endpoints and handlers.</summary>
    public static Assembly Assembly => typeof(MarketModule).Assembly;

    public static IHostApplicationBuilder AddMarketContext(this IHostApplicationBuilder builder, string connectionName, string wolverineSchema)
    {
        var connectionString = builder.Configuration.RequiredConnectionString(connectionName);
        // Wolverine integration maps its envelope tables into the DbContext: events go to the outbox in the same SaveChanges.
        builder.Services.AddDbContextWithWolverineIntegration<MarketDbContext>(
            (services, options) => options
                .UseSchemaNpgsql(connectionString, MarketDbContext.Schema)
                .AddCooquoiInterceptors(services, UniqueConstraints),
            wolverineSchema);
        builder.Services.AddScoped<FoodpediaIngredientFacts>();
        builder.Services.AddScoped<CurrentHousehold>();
        builder.Services.AddScoped<FoodventoryRestockGateway>();
        return builder;
    }

    /// <summary>Development only: production applies a migration bundle before start (ADR 0014).</summary>
    public static async Task MigrateMarketDatabaseAsync(this IServiceProvider services, CancellationToken cancellationToken)
    {
        await using var scope = services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<MarketDbContext>().Database.MigrateAsync(cancellationToken);
    }
}
