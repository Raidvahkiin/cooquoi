using Cooquoi.Platform.OpenApi;
using Cooquoi.SharedKernel;

namespace Cooquoi.Context.Market.Features;

/// <summary>Pack size as the contract shows it (MK3).</summary>
public sealed record PackSizeView(decimal Amount, [property: ContractCodes(typeof(Unit), nameof(Unit.All))] string Unit);
