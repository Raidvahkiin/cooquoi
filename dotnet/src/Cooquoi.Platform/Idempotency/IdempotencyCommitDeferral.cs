using Microsoft.AspNetCore.Http;

namespace Cooquoi.Platform.Idempotency;

/// <summary>
/// For a command that saves another context first (a published command) and its own data last: the key commits with the
/// last save, so a failure of that save releases the key and the same request can be retried (the first save must be idempotent).
/// </summary>
public static class IdempotencyCommitDeferral
{
    /// <summary>Saves inside the returned scope do not commit the request's key.</summary>
    public static IDisposable Defer(HttpContext context)
    {
        var claim = IdempotencyClaim.Of(context);
        claim?.Deferred = true;
        return new Scope(claim);
    }

    private sealed class Scope(IdempotencyClaim? claim) : IDisposable
    {
        public void Dispose() => claim?.Deferred = false;
    }
}
