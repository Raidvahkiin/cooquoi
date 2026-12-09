using System.Text.Json.Serialization;
using Cooquoi.Context.Market.Domain.Products;
using Cooquoi.Platform.OpenApi;

namespace Cooquoi.Context.Market.Features.GetProduct;

/// <summary>Q3: one Product aggregate; <paramref name="Version"/> is the ETag.</summary>
public sealed record ProductDetail(
    Guid Id,
    [property: ContractCodes(typeof(ScopeCodes), nameof(ScopeCodes.All))] string Scope,
    string Name,
    [property: ContractEnum<ProductSource>] string Source,
    bool IngredientRetired,
    long Version,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? Brand = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? Barcode = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] Guid? IngredientId = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? IngredientName = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] PackSizeView? PackSize = null);
