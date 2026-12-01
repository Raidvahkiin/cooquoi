using System.Text.Json;
using Cooquoi.Context.Foodventory.Domain.Common.ValueObjects;
using Cooquoi.Context.Foodventory.Domain.IngredientStocks;
using Cooquoi.Platform.OpenApi;
using Cooquoi.SharedKernel;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace Cooquoi.Context.Foodventory.Persistence.Configurations;

/// <summary>jsonb columns of the IngredientStock aggregate, always read whole: <c>[{"unit":"fillet","unitAmount":1,"baseAmount":200}]</c> and <c>[{"storage":"fridge","days":3}]</c>.</summary>
internal static class StockJson
{
    private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web);

    public static readonly ValueConverter<HouseholdConversionTable, string> Conversions = new(
        table => WriteConversions(table),
        json => ReadConversions(json));

    public static readonly ValueConverter<RememberedShelfLives, string> ShelfLives = new(
        lives => WriteShelfLives(lives),
        json => ReadShelfLives(json));

    private static string WriteConversions(HouseholdConversionTable table) =>
        JsonSerializer.Serialize(table.Items.Select(item => new ConversionRow(item.Unit.Code, item.UnitAmount, item.BaseAmount)), Options);

    private static HouseholdConversionTable ReadConversions(string json) =>
        HouseholdConversionTable.Restore((JsonSerializer.Deserialize<ConversionRow[]>(json, Options) ?? [])
            .Select(row => new HouseholdConversion(Unit.FromCode(row.Unit)!, row.UnitAmount, row.BaseAmount)));

    private static string WriteShelfLives(RememberedShelfLives lives) =>
        JsonSerializer.Serialize(lives.Items.Select(item => new ShelfLifeRow(ContractEnumNames.ToCode(item.Storage), item.Days)), Options);

    private static RememberedShelfLives ReadShelfLives(string json) =>
        RememberedShelfLives.Restore((JsonSerializer.Deserialize<ShelfLifeRow[]>(json, Options) ?? [])
            .Select(row => new RememberedShelfLife(ContractEnumNames.Parse<StorageType>(row.Storage), row.Days)));

    private sealed record ConversionRow(string Unit, decimal UnitAmount, decimal BaseAmount);

    private sealed record ShelfLifeRow(string Storage, int Days);
}
