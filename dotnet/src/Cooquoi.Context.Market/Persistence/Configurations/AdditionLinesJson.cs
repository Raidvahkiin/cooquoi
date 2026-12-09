using System.Text.Json;
using System.Text.Json.Serialization;
using Cooquoi.Context.Market.Domain.Products;
using Cooquoi.Context.Market.Domain.StockAdditions;
using Cooquoi.SharedKernel;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace Cooquoi.Context.Market.Persistence.Configurations;

/// <summary>Stores the lines of a StockAddition as one jsonb array (always read whole, never queried).</summary>
internal static class AdditionLinesJson
{
    private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web) { Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) } };

    public static readonly ValueConverter<List<AdditionLine>, string> Converter = new(
        lines => Serialize(lines),
        json => Deserialize(json));

    public static readonly ValueComparer<List<AdditionLine>> Comparer = new(
        (left, right) => Serialize(left!) == Serialize(right!),
        lines => Serialize(lines).GetHashCode(),
        lines => Deserialize(Serialize(lines)));

    private static string Serialize(List<AdditionLine> lines) =>
        JsonSerializer.Serialize(
            lines.Select(line => new Row(
                line.ProductId.Value, line.Quantity, line.Expiry,
                line.IngredientLine is { } ingredient ? new Ingredient(ingredient.IngredientId, ingredient.Amount, ingredient.Unit.Code) : null,
                line.NotStocked)),
            Options);

    private static List<AdditionLine> Deserialize(string json) =>
        [.. (JsonSerializer.Deserialize<Row[]>(json, Options) ?? []).Select(row => new AdditionLine(
            new ProductId(row.ProductId), row.Quantity, row.Expiry,
            row.IngredientLine is { } ingredient ? new IngredientLine(ingredient.IngredientId, ingredient.Amount, Unit.FromCode(ingredient.Unit)!) : null,
            row.NotStocked))];

    private sealed record Row(Guid ProductId, decimal Quantity, DateOnly? Expiry, Ingredient? IngredientLine, NotStockedReason? NotStocked);

    private sealed record Ingredient(Guid IngredientId, decimal Amount, string Unit);
}
