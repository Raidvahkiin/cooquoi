using Cooquoi.Context.Market.Domain.Products;

namespace Cooquoi.Context.Market.Domain.StockAdditions;

/// <summary><paramref name="Products"/>: the loaded products the lines name; <paramref name="OccurredOn"/> defaults to <paramref name="Today"/>.</summary>
public sealed record NewStockAddition(
    StockAdditionId Id,
    Guid HouseholdId,
    IReadOnlyList<AdditionInput> Lines,
    IReadOnlyDictionary<ProductId, ProductAggregate> Products,
    DateOnly Today,
    DateOnly? OccurredOn = null);
