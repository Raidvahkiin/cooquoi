using Cooquoi.Context.Market.Domain.Products;
using Cooquoi.Platform.Persistence;
using Microsoft.EntityFrameworkCore;
using Raidvahkiin.Ddd.EntityFrameworkCore.Interceptors;

namespace Cooquoi.Context.Market.Persistence;

/// <summary>Unit of work of the Market context; schema <c>market</c> (ADR 0010).</summary>
public sealed class MarketDbContext(DbContextOptions<MarketDbContext> options) : DbContext(options)
{
    public const string Schema = "market";

    public DbSet<ProductAggregate> Products => Set<ProductAggregate>();

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder) => configurationBuilder.UseCamelCaseEnums();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema(Schema);
        modelBuilder.HasPostgresExtension("unaccent");
        modelBuilder.HasPostgresExtension("pg_trgm");
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(MarketDbContext).Assembly);
        ProductSearchText.Register(modelBuilder);
        modelBuilder.AddAggregateAudit();
        modelBuilder.MapIdempotencyCommits();
    }
}
