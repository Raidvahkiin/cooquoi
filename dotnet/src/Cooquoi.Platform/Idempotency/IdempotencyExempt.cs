namespace Cooquoi.Platform.Idempotency;

/// <summary>Endpoint metadata: a <c>POST</c> that only reads, so <see cref="IdempotencyMiddleware"/> does not ask for a key.</summary>
public sealed record IdempotencyExempt;
