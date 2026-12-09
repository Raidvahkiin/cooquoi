using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Raidvahkiin.Ddd.EntityFrameworkCore;

namespace Cooquoi.Context.Market.Persistence;

/// <summary>Used only by <c>dotnet ef</c> to generate migrations (no database connection needed).</summary>
internal sealed class MarketDbContextFactory : IDesignTimeDbContextFactory<MarketDbContext>
{
    public MarketDbContext CreateDbContext(string[] args) =>
        new((DbContextOptions<MarketDbContext>)new DbContextOptionsBuilder<MarketDbContext>()
            .UseSchemaNpgsql("Host=localhost;Database=cooquoi", MarketDbContext.Schema)
            .Options);
}
