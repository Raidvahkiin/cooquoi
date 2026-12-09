using Cooquoi.Context.Foodpedia.Domain.Ingredients;
using Cooquoi.Context.Foodpedia.Domain.Tags;
using Cooquoi.Context.Foodpedia.Persistence;
using Cooquoi.Context.Foodpedia.PublicApi.Events;
using Cooquoi.Context.Foodventory.Tests.Support;
using Cooquoi.SharedKernel;
using Cooquoi.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using PediaExpiryKind = Cooquoi.Context.Foodpedia.Domain.Ingredients.ExpiryKind;

namespace Cooquoi.Context.Foodventory.Tests.Integration;

public sealed class FoodpediaIngredientHandlersTests(ApiFixture api)
{
    private static readonly CancellationToken Ct = TestContext.Current.CancellationToken;
    private static readonly Unit Pack = Unit.FromCode("pack")!;

    [Fact]
    public async Task A_defined_Foodpedia_conversion_normalizes_the_unnormalized_items_and_a_redelivery_changes_nothing()
    {
        var (ingredient, stock) = await StockOfNewIngredientAsync(PediaExpiryKind.Printed);
        StockOf(stock).Items.ShouldHaveSingleItem().Normalized.ShouldBeNull();
        await UpdateIngredientAsync(ingredient, i => i.DefineConversion(new Conversion(Pack, 1, 500)));
        var defined = new ConversionDefinedEvent(ingredient, "pack", 1, 500);

        await api.InvokeTracked(defined);
        var first = StockOf(stock);
        await api.InvokeTracked(defined);

        first.Items.ShouldHaveSingleItem().Normalized.ShouldBe(1000m);
        StockOf(stock).Version.ShouldBe(first.Version);
    }

    [Fact]
    public async Task A_Foodpedia_kind_change_is_copied_and_a_redelivery_changes_nothing()
    {
        var (ingredient, stock) = await StockOfNewIngredientAsync(PediaExpiryKind.Estimated);
        await UpdateIngredientAsync(ingredient, i => i.SetExpiryKind(PediaExpiryKind.Printed));
        var changed = new IngredientExpiryKindChangedEvent(ingredient, "printed");

        await api.InvokeTracked(changed);
        var first = StockOf(stock);
        await api.InvokeTracked(changed);

        first.ExpiryKind.ShouldBe(Cooquoi.Context.Foodventory.Domain.IngredientStocks.ExpiryKind.Printed);
        first.Items.ShouldHaveSingleItem();
        StockOf(stock).Version.ShouldBe(first.Version);
    }

    [Fact]
    public async Task A_retired_Foodpedia_ingredient_flags_the_stock_so_a_restock_is_unprocessable_and_a_redelivery_changes_nothing()
    {
        var (ingredient, stock) = await StockOfNewIngredientAsync(PediaExpiryKind.Printed);
        await UpdateIngredientAsync(ingredient, i => i.Retire());
        var retired = new IngredientRetiredEvent(ingredient);

        await api.PublishTracked(retired);
        var first = StockOf(stock);
        await api.PublishTracked(retired);

        first.IngredientRetired.ShouldBeTrue();
        first.Items.ShouldHaveSingleItem();
        StockOf(stock).Version.ShouldBe(first.Version);
        await (await api.Host.Scenario(s =>
        {
            s.AsUser(_subject).WithIdempotencyKey();
            s.Post.Json(new { lines = new[] { new { ingredientId = ingredient, amount = 1, unit = "pack" } } }).ToUrl("/v1/stock:restock");
            s.StatusCodeShouldBe(422);
        })).ShouldBeProblemAsync(422, "foodventory.ingredientRetired");
    }

    private string _subject = "";

    // a fresh ingredient per test: the seeded ones are shared by the other tests
    private async Task<(Guid Ingredient, Guid Stock)> StockOfNewIngredientAsync(PediaExpiryKind kind)
    {
        var ingredient = IngredientAggregate.Create(new NewIngredient(
            IngredientId.New(), IngredientCode.Create($"handler-{Guid.NewGuid():N}"),
            [new LocalizedName(Locale.English, $"Handler {Guid.NewGuid():N}", [])], Unit.Gram,
            [TagCode.Parse("category:fish-seafood")], [], kind, new ShelfLife(2, StorageType.Fridge)));
        await using (var scope = api.Host.Services.CreateAsyncScope())
        {
            var foodpedia = scope.ServiceProvider.GetRequiredService<FoodpediaDbContext>();
            foodpedia.Ingredients.Add(ingredient);
            await foodpedia.SaveChangesAsync(Ct);
        }

        _subject = await api.NewUserAsync();
        await api.RestockAsync(_subject, ingredient.Id.Value, 2, "pack");
        await using var db = api.CreateDbContext();
        return (ingredient.Id.Value, (await db.IngredientStocks.AsNoTracking().SingleAsync(s => s.IngredientId == ingredient.Id.Value, Ct)).Id.Value);
    }

    private async Task UpdateIngredientAsync(Guid id, Action<IngredientAggregate> change)
    {
        await using var scope = api.Host.Services.CreateAsyncScope();
        var foodpedia = scope.ServiceProvider.GetRequiredService<FoodpediaDbContext>();
        change(await foodpedia.Ingredients.SingleAsync(i => i.Id == new IngredientId(id), Ct));
        await foodpedia.SaveChangesAsync(Ct);
    }

    private Cooquoi.Context.Foodventory.Domain.IngredientStocks.IngredientStockAggregate StockOf(Guid id)
    {
        using var db = api.CreateDbContext();
        return db.IngredientStocks.AsNoTracking().Single(s => s.Id == new Cooquoi.Context.Foodventory.Domain.IngredientStocks.IngredientStockId(id));
    }
}
