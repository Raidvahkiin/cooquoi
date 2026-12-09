using Raidvahkiin.Ddd;

namespace Cooquoi.Context.Market.Domain.Products;

/// <summary>MK1: a product name as printed, trimmed, 1 to 120 characters.</summary>
public sealed record ProductName
{
    public const int MaxLength = 120;

    public ProductName(string value)
    {
        var trimmed = value?.Trim() ?? "";
        // MK1: a shape rule the validator checks first, so the contract code is common.validation
        Ensure.That(trimmed.Length is >= 1 and <= MaxLength, CommonError.Validation, ("name", value ?? ""));
        Value = trimmed;
    }

    public string Value { get; }
}
