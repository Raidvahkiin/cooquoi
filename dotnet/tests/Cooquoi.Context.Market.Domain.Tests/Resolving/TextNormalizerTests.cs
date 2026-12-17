using Cooquoi.Context.Market.Domain.Products;
using Cooquoi.Context.Market.Domain.Resolving;
using Cooquoi.SharedKernel;

namespace Cooquoi.Context.Market.Domain.Tests.Resolving;

public sealed class TextNormalizerTests
{
    [Fact]
    public void MK5_lower_cases_strips_accents_and_collapses_spaces() =>
        TextNormalizer.Normalize("  Crème   FRAÎCHE  épaisse ").ShouldBe(new NormalizedText("creme fraiche epaisse", null, null));

    [Fact]
    public void MK5_a_text_with_no_token_keeps_every_word() =>
        TextNormalizer.Normalize("Pain de mie").ShouldBe(new NormalizedText("pain de mie", null, null));

    [Theory]
    [InlineData("Danette x4")]
    [InlineData("Danette X 4")]
    [InlineData("Danette 4x")]
    [InlineData("4 x Danette")]
    [InlineData("4 Danette")]
    public void MK5_a_count_token_becomes_the_quantity(string text) =>
        TextNormalizer.Normalize(text).ShouldBe(new NormalizedText("danette", 4m, null));

    [Fact]
    public void MK5_a_leading_count_becomes_the_quantity() =>
        TextNormalizer.Normalize("3 tomates").ShouldBe(new NormalizedText("tomates", 3m, null));

    [Theory]
    [InlineData("lait entier Auchan 1L", 1, "l")]
    [InlineData("lait entier Auchan 1 L", 1, "l")]
    [InlineData("lait entier Auchan 1,5l", 1.5, "l")]
    [InlineData("lait entier 500g Auchan", 500, "g")]
    [InlineData("lait entier 500 g Auchan", 500, "g")]
    public void MK5_a_pack_size_token_becomes_the_hint(string text, decimal amount, string unit) =>
        TextNormalizer.Normalize(text).ShouldBe(new NormalizedText("lait entier auchan", null, new PackSize(amount, Unit.FromCode(unit)!)));

    [Fact]
    public void MK5_a_multipack_gives_the_quantity_and_the_hint() =>
        TextNormalizer.Normalize("Lait 6x1L").ShouldBe(new NormalizedText("lait", 6m, new PackSize(1m, Unit.Litre)));

    [Theory]
    [InlineData("7up 0l", "7up 0l")]
    [InlineData("100 grammes de farine", "grammes de farine")]
    [InlineData("1664 blonde", "blonde")]
    public void MK5_never_guesses_beyond_the_tokens(string text, string expected) =>
        TextNormalizer.Normalize(text).Text.ShouldBe(expected);
}
