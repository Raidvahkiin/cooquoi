using Cooquoi.Context.Market.Domain.Products;

namespace Cooquoi.Context.Market.Domain.StockAdditions;

/// <summary>One line the user confirmed: an existing product (MK7), how many (default 1), and an optional expiry.</summary>
public sealed record AdditionInput(ProductId ProductId, decimal? Quantity = null, DateOnly? Expiry = null);
