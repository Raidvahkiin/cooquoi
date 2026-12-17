using System.Globalization;
using System.Text.RegularExpressions;
using Cooquoi.Context.Market.Domain.Products;
using Cooquoi.SharedKernel;

namespace Cooquoi.Context.Market.Domain.Resolving;

/// <summary>MK5: lower case, no accents, single spaces; takes out <c>x4</c>, <c>4x</c>, a leading count up to 99, <c>1l</c>, <c>500 g</c>, <c>6x1l</c>.</summary>
public static partial class TextNormalizer
{
    private const string Accented = "àáâãäåāăąçćčďèéêëēĕėęěìíîïīĭįıñńňòóôõöøōŏőùúûüūŭůűųýÿŕřśšťźżž";
    private const string Plain = "aaaaaaaaa" + "ccc" + "d" + "eeeeeeeee" + "iiiiiiii" + "nnn" + "ooooooooo" + "uuuuuuuuu" + "yy" + "rr" + "ss" + "t" + "zzz";
    private const string Number = @"\d+(?:[.,]\d+)?";

    private static readonly string Units = string.Join('|', Unit.All.Select(unit => unit.Code).OrderByDescending(code => code.Length));
    private static readonly Regex MultiPack = new($@"\b([1-9]\d*)\s*[x×]\s*({Number})\s*({Units})\b", RegexOptions.CultureInvariant);
    private static readonly Regex Pack = new($@"\b({Number})\s*({Units})\b", RegexOptions.CultureInvariant);

    public static NormalizedText Normalize(string text)
    {
        decimal? quantity = null;
        PackSize? hint = null;
        var normalized = Collapse(StripAccents(text.ToLowerInvariant()));

        normalized = MultiPack.Replace(normalized, match =>
        {
            if (hint is not null || ToPackSize(match.Groups[2].Value, match.Groups[3].Value) is not { } packSize)
            {
                return match.Value;
            }

            hint = packSize;
            quantity = decimal.Parse(match.Groups[1].Value, CultureInfo.InvariantCulture);
            return " ";
        });
        normalized = Pack.Replace(normalized, match =>
        {
            if (hint is not null || ToPackSize(match.Groups[1].Value, match.Groups[2].Value) is not { } packSize)
            {
                return match.Value;
            }

            hint = packSize;
            return " ";
        });
        normalized = Times().Replace(normalized, match =>
        {
            if (quantity is not null)
            {
                return match.Value;
            }

            quantity = decimal.Parse(match.Groups["n"].Value, CultureInfo.InvariantCulture);
            return " ";
        });
        normalized = Collapse(normalized);
        if (quantity is null && LeadingCount().Match(normalized) is { Success: true } leading)
        {
            quantity = decimal.Parse(leading.Groups[1].Value, CultureInfo.InvariantCulture);
            normalized = normalized[leading.Length..];
        }

        return new NormalizedText(Collapse(normalized), quantity, hint);
    }

    /// <summary>A zero amount (<c>0l</c>) is no pack size: the token stays in the text.</summary>
    private static PackSize? ToPackSize(string amount, string unit)
    {
        var value = decimal.Parse(amount.Replace(',', '.'), CultureInfo.InvariantCulture);
        return value > 0 ? new PackSize(value, Unit.FromCode(unit)!) : null;
    }

    /// <summary>
    /// shortcut: a fixed table of Latin accented lower-case letters, because <c>InvariantGlobalization</c> makes
    /// <c>string.Normalize(FormD)</c> leave non-ASCII text as is; switch to FormD if ICU is ever enabled.
    /// </summary>
    private static string StripAccents(string text) =>
        string.Create(text.Length, text, (span, source) =>
        {
            for (var i = 0; i < source.Length; i++)
            {
                var index = Accented.IndexOf(source[i], StringComparison.Ordinal);
                span[i] = index < 0 ? source[i] : Plain[index];
            }
        });

    private static string Collapse(string text) => Spaces().Replace(text, " ").Trim();

    [GeneratedRegex(@"\s+")]
    private static partial Regex Spaces();

    [GeneratedRegex(@"(?:\bx|×)\s*(?<n>[1-9]\d*)\b|\b(?<n>[1-9]\d*)\s*(?:x\b|×)", RegexOptions.CultureInvariant)]
    private static partial Regex Times();

    /// <summary>Only a plausible count: a bare 1664 is a brand (Kronenbourg 1664), not a quantity.</summary>
    [GeneratedRegex(@"^([1-9]\d?)\s", RegexOptions.CultureInvariant)]
    private static partial Regex LeadingCount();
}
