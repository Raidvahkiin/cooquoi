using Cooquoi.Context.Market.Domain.Products;
using Cooquoi.Context.Market.Domain.Tests.Support;
using Cooquoi.SharedKernel;
using Raidvahkiin.Ddd;

namespace Cooquoi.Context.Market.Domain.Tests.Products;

public sealed class PackSizeTests
{
    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void MK3_an_amount_of_0_or_less_is_invalid(decimal amount) =>
        ((Action)(() => _ = new PackSize(amount, Unit.Litre))).ShouldFailWith(CommonError.Validation);

    [Fact]
    public void MK3_a_positive_amount_is_valid() => new PackSize(0.5m, Unit.Litre).Amount.ShouldBe(0.5m);
}
