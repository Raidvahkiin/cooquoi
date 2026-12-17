namespace Cooquoi.Context.Market.Domain.Resolving;

public enum CandidateKind
{
    /// <summary>An existing product named by an alias of the exact text.</summary>
    Alias,

    /// <summary>An existing product with a similar name or alias.</summary>
    Product,

    /// <summary>A new household product for a candidate ingredient.</summary>
    NewProduct,
}
