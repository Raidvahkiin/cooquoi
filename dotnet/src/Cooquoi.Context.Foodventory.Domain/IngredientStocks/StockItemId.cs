namespace Cooquoi.Context.Foodventory.Domain.IngredientStocks;

public readonly record struct StockItemId(Guid Value)
{
    public static StockItemId New() => new(Guid.CreateVersion7());

    /// <summary>FV14: the id of line <paramref name="lineIndex"/> of the source <paramref name="sourceRef"/>, the same on every replay (name-based UUID, hash-based).</summary>
    public static StockItemId FromSource(Guid sourceRef, int lineIndex)
    {
        Span<byte> hash = stackalloc byte[32];
        System.Security.Cryptography.SHA256.HashData([.. sourceRef.ToByteArray(), .. BitConverter.GetBytes(lineIndex)], hash);
        Span<byte> bytes = hash[..16];
        bytes[7] = (byte)((bytes[7] & 0x0F) | 0x50);
        bytes[8] = (byte)((bytes[8] & 0x3F) | 0x80);
        return new(new Guid(bytes));
    }
}
