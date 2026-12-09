using Cooquoi.SharedKernel;
using Raidvahkiin.Ddd;

namespace Cooquoi.Context.Market.Domain.Products;

/// <summary>MK3: the amount of the ingredient in one product unit (<c>1 l</c>, <c>500 g</c>, <c>6 piece</c>).</summary>
public sealed record PackSize
{
    public PackSize(decimal amount, Unit unit)
    {
        // MK3: amount > 0, a shape rule the validator checks first
        Ensure.That(amount > 0, CommonError.Validation, ("amount", amount));
        Amount = amount;
        Unit = unit;
    }

    public decimal Amount { get; }
    public Unit Unit { get; }
}
