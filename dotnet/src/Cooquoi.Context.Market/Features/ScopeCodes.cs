namespace Cooquoi.Context.Market.Features;

/// <summary>The contract's <c>ProductScope</c> codes (MK6).</summary>
public static class ScopeCodes
{
    public static readonly string[] All = ["shared", "household"];

    public static string Of(bool isShared) => isShared ? All[0] : All[1];
}
