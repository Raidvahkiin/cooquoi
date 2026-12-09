using System.Text.Json.Serialization;
using Cooquoi.Context.Market.Features.SearchProducts;

namespace Cooquoi.Context.Market.Features.ListProductHistory;

/// <summary>Q4: one product the household added before.</summary>
public sealed record ProductHistoryEntry(
    ProductSummary Product,
    DateOnly LastAddedOn,
    int Count,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] PackSizeView? LastPackSize = null);
