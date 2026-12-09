namespace Cooquoi.Context.Market.Domain.StockAdditions;

public sealed record NewStockAddition(StockAdditionId Id, Guid HouseholdId, IReadOnlyList<AdditionInput> Lines, DateOnly Today, DateOnly OccurredOn);
