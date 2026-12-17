using Cooquoi.Context.Market.Domain.ProductAliases;
using Cooquoi.Context.Market.Domain.Products;
using Cooquoi.Context.Market.Tests.Support;
using Cooquoi.Testing;
using Microsoft.EntityFrameworkCore;

namespace Cooquoi.Context.Market.Tests.Features;

/// <summary>MK5: C1 and C2 learn the typed text as the household's alias, without touching a Product aggregate.</summary>
public sealed class AliasLearningTests(ApiFixture api)
{
    private async Task AddAsync(string subject, params object[] lines) =>
        await api.Host.Scenario(s =>
        {
            s.AsUser(subject).WithIdempotencyKey();
            s.Post.Json(new { lines }).ToUrl("/v1/products:add-to-stock");
            s.StatusCodeShouldBe(200);
        });

    private async Task<List<ProductAliasAggregate>> AliasesAsync(string text)
    {
        await using var db = api.CreateDbContext();
        return await db.ProductAliases.AsNoTracking().Where(alias => alias.Text == text).ToListAsync(TestContext.Current.CancellationToken);
    }

    private async Task<long> ProductVersionAsync(Guid id)
    {
        await using var db = api.CreateDbContext();
        return (await db.Products.AsNoTracking().SingleAsync(product => product.Id == new ProductId(id), TestContext.Current.CancellationToken)).Version;
    }

    [Fact]
    public async Task MK5_C1_stores_the_typed_text_as_an_alias_and_leaves_the_product_unchanged()
    {
        var subject = await api.NewUserAsync();
        var (product, text) = (Guid.NewGuid(), $"danette {Guid.NewGuid():N}");
        await api.SaveAsync(subject, 200, new { id = product, name = "Danette" });
        var version = await ProductVersionAsync(product);

        await AddAsync(subject, new { productId = product, text = $"{text} x4" });

        var alias = (await AliasesAsync(text)).ShouldHaveSingleItem();
        alias.ProductId.Value.ShouldBe(product);
        alias.Scope.HouseholdId.ShouldNotBeNull();
        (await ProductVersionAsync(product)).ShouldBe(version);
    }

    [Fact]
    public async Task MK5_C2_learns_the_text_of_a_new_and_of_an_edited_product()
    {
        var subject = await api.NewUserAsync();
        var (created, edited) = (Guid.NewGuid(), Guid.NewGuid());
        var (createdText, editedText) = ($"flan {Guid.NewGuid():N}", $"cake {Guid.NewGuid():N}");
        await api.SaveAsync(subject, 200, new { id = edited, name = "Cake" });

        await api.SaveAsync(subject, 200,
            new { id = created, name = "Flan", text = createdText },
            new { id = edited, name = "Cake", version = await ProductVersionAsync(edited), text = editedText });

        (await AliasesAsync(createdText)).ShouldHaveSingleItem().ProductId.Value.ShouldBe(created);
        (await AliasesAsync(editedText)).ShouldHaveSingleItem().ProductId.Value.ShouldBe(edited);
    }

    [Fact]
    public async Task MK5_the_same_text_for_another_product_repoints_the_alias_and_another_household_keeps_its_own()
    {
        var (subject, other) = (await api.NewUserAsync(), await api.NewUserAsync());
        var (first, second, foreign) = (Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        var text = $"yaourt {Guid.NewGuid():N}";
        await api.SaveAsync(subject, 200, new { id = first, name = "A" }, new { id = second, name = "B" });
        await api.SaveAsync(other, 200, new { id = foreign, name = "C", text });

        await AddAsync(subject, new { productId = first, text });
        await AddAsync(subject, new { productId = second, text });

        var aliases = await AliasesAsync(text);
        aliases.Count.ShouldBe(2);
        aliases.Select(alias => alias.ProductId.Value).ShouldBe([second, foreign], ignoreOrder: true);
    }

    [Fact]
    public async Task MK5_two_lines_with_one_normalized_text_store_one_alias_and_the_last_wins()
    {
        var subject = await api.NewUserAsync();
        var (first, second, name) = (Guid.NewGuid(), Guid.NewGuid(), $"danette {Guid.NewGuid():N}");
        await api.SaveAsync(subject, 200, new { id = first, name = "A" }, new { id = second, name = "B" });

        await AddAsync(subject, new { productId = first, text = $"{name} x4" }, new { productId = second, text = name.ToUpperInvariant() });

        (await AliasesAsync(name)).ShouldHaveSingleItem().ProductId.Value.ShouldBe(second);
    }
}
