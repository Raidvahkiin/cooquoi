using Alba;
using Cooquoi.Context.Foodventory.Domain.IngredientStocks;
using Cooquoi.Context.Foodventory.Persistence;
using Cooquoi.Context.Market.Domain.Products;
using Cooquoi.Context.Market.Domain.StockAdditions;
using Cooquoi.Context.Market.Tests.Support;
using Cooquoi.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Cooquoi.Context.Market.Tests.Features.AddToStock;

public sealed class AddToStockEndpointTests(ApiFixture api)
{
    private async Task<IScenarioResult> AddAsync(string subject, int status, object body, Guid? key = null) =>
        await api.Host.Scenario(s =>
        {
            s.AsUser(subject).WithIdempotencyKey(key);
            s.Post.Json(body).ToUrl("/v1/products:add-to-stock");
            s.StatusCodeShouldBe(status);
        });

    /// <summary>A product of 500 g of a fresh ingredient, and one with no ingredient.</summary>
    private async Task<(Guid Ingredient, Guid Butter, Guid Salt)> ProductsAsync(string subject)
    {
        var (ingredient, butter, salt) = (await api.NewIngredientAsync(), Guid.NewGuid(), Guid.NewGuid());
        await api.SaveAsync(subject, 200,
            new { id = butter, name = "Beurre", ingredientId = ingredient, packSize = new { amount = 500, unit = "g" } },
            new { id = salt, name = "Sel" });
        return (ingredient, butter, salt);
    }

    private async Task<IReadOnlyList<StockItemEntity>> StockItemsAsync(Guid ingredientId)
    {
        await using var scope = api.Host.Services.CreateAsyncScope();
        var stock = await scope.ServiceProvider.GetRequiredService<FoodventoryDbContext>().IngredientStocks.AsNoTracking()
            .SingleOrDefaultAsync(s => s.IngredientId == ingredientId, TestContext.Current.CancellationToken);
        return stock?.Items ?? [];
    }

    private async Task<bool> AdditionExistsAsync(Guid id)
    {
        await using var db = api.CreateDbContext();
        return await db.StockAdditions.AnyAsync(a => a.Id == new StockAdditionId(id), TestContext.Current.CancellationToken);
    }

    [Fact]
    public async Task MK8_the_ingredient_lines_restock_Foodventory_with_no_pantry_and_the_response_carries_the_stock()
    {
        var subject = await api.NewUserAsync();
        var (ingredient, butter, salt) = await ProductsAsync(subject);
        var id = Guid.NewGuid();

        var result = await (await AddAsync(subject, 200, new { id, lines = new object[] { new { productId = butter, quantity = 2 }, new { productId = salt } } }))
            .JsonAsync();

        var lines = result.GetProperty("lines");
        lines[0].GetProperty("ingredientLine").GetProperty("amount").GetDecimal().ShouldBe(1000m);
        lines[0].GetProperty("ingredientLine").GetProperty("unit").GetString().ShouldBe("g");
        lines[1].GetProperty("notStocked").GetString().ShouldBe("noIngredient");
        var stock = result.GetProperty("stock");
        stock.GetArrayLength().ShouldBe(1);
        var item = stock[0].GetProperty("items")[0];
        item.GetProperty("ingredientId").GetGuid().ShouldBe(ingredient);
        item.GetProperty("entered").GetProperty("amount").GetDecimal().ShouldBe(1000m);

        var stocked = (await StockItemsAsync(ingredient)).ShouldHaveSingleItem();
        stocked.Source.ShouldBe(StockSourceType.Market);
        stocked.PantryId.ShouldBeNull();
        (await AdditionExistsAsync(id)).ShouldBeTrue();
        await using var db = api.CreateDbContext();
        (await db.ProductHistories.CountAsync(h => h.ProductId == new ProductId(butter), TestContext.Current.CancellationToken)).ShouldBe(1);
    }

    [Fact]
    public async Task MK9_an_addition_with_no_ingredient_line_is_recorded_without_a_restock()
    {
        var subject = await api.NewUserAsync();
        var (_, _, salt) = await ProductsAsync(subject);
        var id = Guid.NewGuid();

        var result = await (await AddAsync(subject, 200, new { id, lines = new[] { new { productId = salt } } })).JsonAsync();

        result.GetProperty("lines")[0].GetProperty("notStocked").GetString().ShouldBe("noIngredient");
        result.GetProperty("stock").GetArrayLength().ShouldBe(0);
        (await AdditionExistsAsync(id)).ShouldBeTrue();
    }

    [Fact]
    public async Task MK7_an_unknown_or_another_households_product_is_404_and_nothing_is_written()
    {
        var owner = await api.NewUserAsync();
        var (ingredient, butter, _) = await ProductsAsync(owner);
        var other = await api.NewUserAsync();
        var id = Guid.NewGuid();
        var unknown = Guid.NewGuid();

        await (await AddAsync(other, 404, new { id, lines = new[] { new { productId = butter } } })).ShouldBeProblemAsync(404, "common.notFound");
        var problem = await (await AddAsync(owner, 404, new { id, lines = new[] { new { productId = butter }, new { productId = unknown } } }))
            .ShouldBeProblemAsync(404, "common.notFound");

        problem.GetProperty("params").GetProperty("id").GetGuid().ShouldBe(unknown);
        (await AdditionExistsAsync(id)).ShouldBeFalse();
        (await StockItemsAsync(ingredient)).ShouldBeEmpty();
    }

    [Fact]
    public async Task MK7_lines_quantities_and_occurredOn_are_checked()
    {
        var subject = await api.NewUserAsync();
        var (ingredient, butter, _) = await ProductsAsync(subject);
        var today = DateOnly.FromDateTime(DateTime.UtcNow);

        await (await AddAsync(subject, 400, new { lines = Array.Empty<object>() })).ShouldBeProblemAsync(400, "common.validation");
        await (await AddAsync(subject, 400, new { lines = Enumerable.Repeat(new { productId = butter }, 51) })).ShouldBeProblemAsync(400, "common.validation");
        await (await AddAsync(subject, 400, new { lines = new[] { new { productId = butter, quantity = 0 } } })).ShouldBeProblemAsync(400, "common.validation");
        await (await AddAsync(subject, 422, new { occurredOn = today.AddDays(-8), lines = new[] { new { productId = butter } } }))
            .ShouldBeProblemAsync(422, "market.occurredOnOutOfRange");

        (await StockItemsAsync(ingredient)).ShouldBeEmpty();
    }

    [Fact]
    public async Task MK9_a_replayed_id_after_success_is_409_and_restocks_once()
    {
        var subject = await api.NewUserAsync();
        var (ingredient, butter, _) = await ProductsAsync(subject);
        var body = new { id = Guid.NewGuid(), lines = new[] { new { productId = butter } } };
        await AddAsync(subject, 200, body);

        await (await AddAsync(subject, 409, body)).ShouldBeProblemAsync(409, "common.alreadyExists");

        (await StockItemsAsync(ingredient)).ShouldHaveSingleItem();
    }

    [Fact]
    public async Task MK9_a_retry_with_the_same_key_after_a_failed_Market_save_restocks_once_and_records_the_addition()
    {
        var subject = await api.NewUserAsync();
        var (ingredient, butter, _) = await ProductsAsync(subject);
        var id = Guid.NewGuid();
        // another household's addition holds the id, so Market's save fails after Foodventory restocked
        var other = await api.NewUserAsync();
        var (_, _, otherSalt) = await ProductsAsync(other);
        await AddAsync(other, 200, new { id, lines = new[] { new { productId = otherSalt } } });
        var body = new { id, lines = new[] { new { productId = butter } } };
        var key = Guid.NewGuid();
        await (await AddAsync(subject, 409, body, key)).ShouldBeProblemAsync(409, "common.alreadyExists");
        (await StockItemsAsync(ingredient)).ShouldHaveSingleItem();
        await using (var db = api.CreateDbContext())
        {
            await db.Database.ExecuteSqlInterpolatedAsync($"DELETE FROM market.stock_additions WHERE id = {id}", TestContext.Current.CancellationToken);
        }

        var result = await (await AddAsync(subject, 200, body, key)).JsonAsync();

        result.GetProperty("stock")[0].GetProperty("items").GetArrayLength().ShouldBe(1);
        (await StockItemsAsync(ingredient)).ShouldHaveSingleItem();
        (await AdditionExistsAsync(id)).ShouldBeTrue();
    }
}
