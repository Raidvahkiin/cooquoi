using Cooquoi.Context.Market.Domain.Products;

namespace Cooquoi.Context.Market.Domain.StockAdditions;

/// <summary>One line the user confirmed: a loaded existing product (MK7), how many, and an optional expiry.</summary>
public sealed record AdditionInput(ProductAggregate Product, decimal Quantity, DateOnly? Expiry);
