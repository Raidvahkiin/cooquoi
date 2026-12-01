using Cooquoi.Context.Foodventory.Domain.Common.ValueObjects;
using Cooquoi.Context.Foodventory.Domain.IngredientStocks;

namespace Cooquoi.Context.Foodventory.Domain.Tests.IngredientStocks;

public sealed class RememberedShelfLivesTests
{
    private static readonly DateOnly Added = new(2026, 12, 1);

    [Fact]
    public void FV15_an_estimated_date_typed_for_a_storage_is_remembered_in_days()
    {
        var learned = RememberedShelfLives.Empty.TryLearn(ExpiryKind.Estimated, Added.AddDays(5), StorageType.Fridge, Added, out var lives, out var shelfLife);

        learned.ShouldBeTrue();
        shelfLife.ShouldBe(new RememberedShelfLife(StorageType.Fridge, 5));
        lives.DaysFor(StorageType.Fridge).ShouldBe(5);
        lives.DaysFor(StorageType.Freezer).ShouldBeNull();
    }

    [Fact]
    public void FV15_a_printed_kind_or_an_unchanged_or_past_date_learns_nothing()
    {
        RememberedShelfLives.Empty.TryLearn(ExpiryKind.Printed, Added.AddDays(5), StorageType.Fridge, Added, out _, out _).ShouldBeFalse();
        RememberedShelfLives.Empty.TryLearn(ExpiryKind.Estimated, Added.AddDays(-1), StorageType.Fridge, Added, out _, out _).ShouldBeFalse();
        RememberedShelfLives.Empty.TryLearn(ExpiryKind.Estimated, Added.AddDays(5), StorageType.Fridge, Added, out var lives, out _);
        lives.TryLearn(ExpiryKind.Estimated, Added.AddDays(5), StorageType.Fridge, Added, out _, out _).ShouldBeFalse();
    }
}
