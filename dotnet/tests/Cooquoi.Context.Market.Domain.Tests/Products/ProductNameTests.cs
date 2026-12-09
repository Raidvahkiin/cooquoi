using Cooquoi.Context.Market.Domain.Products;
using Cooquoi.Context.Market.Domain.Tests.Support;
using Raidvahkiin.Ddd;

namespace Cooquoi.Context.Market.Domain.Tests.Products;

public sealed class ProductNameTests
{
    [Fact]
    public void MK1_a_name_is_trimmed() => new ProductName("  Lait entier ").Value.ShouldBe("Lait entier");

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void MK1_an_empty_name_is_invalid(string name) =>
        ((Action)(() => _ = new ProductName(name))).ShouldFailWith(CommonError.Validation);

    [Fact]
    public void MK1_a_name_of_121_characters_is_invalid() =>
        ((Action)(() => _ = new ProductName(new string('a', 121)))).ShouldFailWith(CommonError.Validation);

    [Fact]
    public void MK1_a_name_of_120_characters_is_valid() => new ProductName(new string('a', 120)).Value.Length.ShouldBe(120);
}
