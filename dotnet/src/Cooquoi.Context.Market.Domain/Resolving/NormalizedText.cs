using Cooquoi.Context.Market.Domain.Products;

namespace Cooquoi.Context.Market.Domain.Resolving;

/// <summary>MK5: a typed line normalized, with the quantity and pack size tokens taken out of it.</summary>
public sealed record NormalizedText(string Text, decimal? Quantity, PackSize? Hint);
