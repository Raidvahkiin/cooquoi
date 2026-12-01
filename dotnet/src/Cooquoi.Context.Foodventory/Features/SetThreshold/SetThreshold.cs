using System.Text.Json.Serialization;

namespace Cooquoi.Context.Foodventory.Features.SetThreshold;

/// <summary>S8: body of <c>POST /v1/stock/{ingredientId}:set-threshold</c>; both levels absent clears the threshold (FV10: 422 <c>foodventory.invalidThreshold</c>).</summary>
public sealed record SetThreshold(
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] decimal? Low = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] decimal? Over = null);
