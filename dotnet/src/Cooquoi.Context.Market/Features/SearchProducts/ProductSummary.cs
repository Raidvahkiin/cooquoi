using System.Text.Json.Serialization;
using Cooquoi.Platform.OpenApi;

namespace Cooquoi.Context.Market.Features.SearchProducts;

/// <summary>Q2: one Product aggregate in a search result.</summary>
public sealed record ProductSummary(
    Guid Id,
    [property: ContractCodes(typeof(ScopeCodes), nameof(ScopeCodes.All))] string Scope,
    string Name,
    bool IngredientRetired,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? Brand = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] Guid? IngredientId = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? IngredientName = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] PackSizeView? PackSize = null);
