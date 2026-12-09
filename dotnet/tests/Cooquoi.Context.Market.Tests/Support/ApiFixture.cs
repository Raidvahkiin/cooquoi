using Alba;
using Cooquoi.Context.Market.Persistence;
using Cooquoi.Testing;
using Wolverine.Tracking;

[assembly: AssemblyFixture(typeof(Cooquoi.Context.Market.Tests.Support.ApiFixture))]

namespace Cooquoi.Context.Market.Tests.Support;

/// <summary>The API on a fresh Postgres, migrated at startup (development environment).</summary>
public sealed class ApiFixture : IAsyncLifetime
{
    private readonly TestApi _api = new();

    public IAlbaHost Host => _api.Host;

    public async ValueTask InitializeAsync() => await _api.StartAsync();

    public ValueTask DisposeAsync() => _api.DisposeAsync();

    /// <summary>Publishes the message to every handler (an event several contexts react to cannot be invoked) and waits until all are done.</summary>
    public Task<ITrackedSession> PublishTracked(object message) => _api.TrackAsync(tracking => tracking.PublishMessageAndWaitAsync(message));

    public MarketDbContext CreateDbContext() => _api.CreateDbContext<MarketDbContext>();
}
