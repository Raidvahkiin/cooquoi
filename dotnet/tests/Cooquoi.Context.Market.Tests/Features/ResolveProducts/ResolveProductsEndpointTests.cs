using System.Text.Json;
using Alba;
using Cooquoi.Context.Market.Domain.ProductAliases;
using Cooquoi.Context.Market.Domain.Products;
using Cooquoi.Context.Market.Domain.Resolving;
using Cooquoi.Context.Market.Tests.Support;
using Cooquoi.Testing;
using Microsoft.EntityFrameworkCore;

namespace Cooquoi.Context.Market.Tests.Features.ResolveProducts;

/// <summary>Q1 never sends an <c>Idempotency-Key</c>: every call here is made without one.</summary>
public sealed class ResolveProductsEndpointTests(ApiFixture api)
{
    private static string NewTag() => Guid.NewGuid().ToString("N")[..8];

    private async Task<IScenarioResult> CallAsync(string subject, int status, params object[] lines) =>
        await api.Host.Scenario(s =>
        {
            s.AsUser(subject);
            s.Post.Json(new { lines }).ToUrl("/v1/products:resolve");
            s.StatusCodeShouldBe(status);
        });

    private async Task<JsonElement> ResolveOneAsync(string subject, object line) =>
        (await (await CallAsync(subject, 200, line)).JsonAsync()).GetProperty("lines")[0];

    private static JsonElement[] Candidates(JsonElement line) => [.. line.GetProperty("candidates").EnumerateArray()];

    private async Task LearnSharedAliasAsync(string text, Guid productId)
    {
        await using var db = api.CreateDbContext();
        db.ProductAliases.Add(ProductAliasAggregate.Learn(ProductAliasId.New(), ProductScope.Shared, new NormalizedText(text, null, null), new ProductId(productId)));
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);
    }

    private async Task<int> AliasCountAsync()
    {
        await using var db = api.CreateDbContext();
        return await db.ProductAliases.CountAsync(TestContext.Current.CancellationToken);
    }

    [Fact]
    public async Task An_exact_alias_settles_the_line_with_confidence_1_and_parses_the_quantity_without_writing()
    {
        var (subject, tag, product) = (await api.NewUserAsync(), NewTag(), Guid.NewGuid());
        await api.SaveAsync(subject, 200, new { id = product, name = $"Danette {tag}", text = $"danette {tag}" });
        var aliases = await AliasCountAsync();

        var line = await ResolveOneAsync(subject, new { text = $"Danette {tag} x4" });

        var candidate = Candidates(line).ShouldHaveSingleItem();
        candidate.GetProperty("productId").GetGuid().ShouldBe(product);
        candidate.GetProperty("matchedBy").GetString().ShouldBe("alias");
        candidate.GetProperty("confidence").GetDouble().ShouldBe(1);
        line.GetProperty("normalizedText").GetString().ShouldBe($"danette {tag}");
        line.GetProperty("quantity").GetDecimal().ShouldBe(4);
        line.GetProperty("questions").GetArrayLength().ShouldBe(0);
        (await AliasCountAsync()).ShouldBe(aliases);
    }

    [Fact]
    public async Task MK5_a_household_alias_ranks_before_a_shared_one()
    {
        var (subject, tag) = (await api.NewUserAsync(), NewTag());
        var (shared, own) = (Guid.NewGuid(), Guid.NewGuid());
        await api.SaveAsync(subject, 200, new { id = shared, name = $"Beurre A {tag}" }, new { id = own, name = $"Beurre B {tag}", text = $"beurre {tag}" });
        await api.MakeSharedAsync(shared);
        await LearnSharedAliasAsync($"beurre {tag}", shared);

        var candidates = Candidates(await ResolveOneAsync(subject, new { text = $"beurre {tag}" }));

        candidates.Select(candidate => candidate.GetProperty("productId").GetGuid()).ShouldBe([own, shared]);
    }

    [Fact]
    public async Task Similar_text_finds_an_accented_product_by_search()
    {
        var (subject, tag) = (await api.NewUserAsync(), NewTag());
        await api.SaveAsync(subject, 200, new { id = Guid.NewGuid(), name = $"Crème fraîche {tag}" });

        var first = Candidates(await ResolveOneAsync(subject, new { text = $"creme fraiche {tag}" }))[0];

        first.GetProperty("productName").GetString().ShouldBe($"Crème fraîche {tag}");
        first.GetProperty("matchedBy").GetString().ShouldBe("productSearch");
    }

    [Fact]
    public async Task An_unknown_product_text_proposes_a_new_product_for_the_matching_ingredient()
    {
        var subject = await api.NewUserAsync();
        var egg = await api.EggAsync();

        var line = await ResolveOneAsync(subject, new { text = "egg" });

        var proposal = Candidates(line).Single(candidate => candidate.GetProperty("ingredientId").GetGuid() == egg);
        proposal.GetProperty("kind").GetString().ShouldBe("newProduct");
        proposal.GetProperty("matchedBy").GetString().ShouldBe("ingredientSearch");
        proposal.TryGetProperty("productId", out _).ShouldBeFalse();
        proposal.GetProperty("ingredientName").GetString().ShouldNotBeNullOrEmpty();
    }

    [Fact]
    public async Task Gibberish_has_no_candidate_and_asks_for_the_ingredient_by_hand()
    {
        var line = await ResolveOneAsync(await api.NewUserAsync(), new { text = "qzxwvjkq" });

        Candidates(line).ShouldBeEmpty();
        var question = line.GetProperty("questions").EnumerateArray().Single(q => q.GetProperty("kind").GetString() == "ingredient");
        question.GetProperty("ingredientChoices").GetArrayLength().ShouldBe(0);
    }

    [Fact]
    public async Task The_quantity_and_the_pack_size_hint_are_parsed_from_the_text()
    {
        var line = await ResolveOneAsync(await api.NewUserAsync(), new { text = "Lait demi-écrémé 6x1L" });

        line.GetProperty("text").GetString().ShouldBe("Lait demi-écrémé 6x1L");
        line.GetProperty("normalizedText").GetString().ShouldBe("lait demi-ecreme");
        line.GetProperty("quantity").GetDecimal().ShouldBe(6);
        line.GetProperty("packSizeHint").GetProperty("amount").GetDecimal().ShouldBe(1);
        line.GetProperty("packSizeHint").GetProperty("unit").GetString().ShouldBe("l");
    }

    [Fact]
    public async Task An_ambiguous_text_asks_which_ingredient_with_the_candidate_ingredients()
    {
        var (subject, tag) = (await api.NewUserAsync(), NewTag());
        var (first, second) = (await api.NewIngredientAsync(), await api.NewIngredientAsync());
        await api.SaveAsync(subject, 200,
            new { id = Guid.NewGuid(), name = $"Tarte {tag} A", ingredientId = first },
            new { id = Guid.NewGuid(), name = $"Tarte {tag} B", ingredientId = second });

        var line = await ResolveOneAsync(subject, new { text = $"tarte {tag}" });

        var question = line.GetProperty("questions").EnumerateArray().Single(q => q.GetProperty("kind").GetString() == "ingredient");
        var choices = question.GetProperty("ingredientChoices").EnumerateArray().ToList();
        choices.Select(choice => choice.GetProperty("ingredientId").GetGuid()).ShouldBe([first, second], ignoreOrder: true);
        choices.ShouldAllBe(choice => choice.GetProperty("ingredientName").GetString()!.StartsWith("Market "));
    }

    [Fact]
    public async Task A_known_ingredient_without_a_size_asks_the_pack_size_household_sizes_first()
    {
        var (subject, tag) = (await api.NewUserAsync(), NewTag());
        var (ingredient, shared) = (await api.NewIngredientAsync(), Guid.NewGuid());
        await api.SaveAsync(subject, 200,
            new { id = shared, name = $"Farine {tag} S", ingredientId = ingredient, packSize = new { amount = 1, unit = "kg" } },
            new { id = Guid.NewGuid(), name = $"Farine {tag} H", ingredientId = ingredient, packSize = new { amount = 500, unit = "g" } });
        await api.MakeSharedAsync(shared);

        var line = await ResolveOneAsync(subject, new { text = $"farine {tag}" });

        var question = line.GetProperty("questions").EnumerateArray().Single(q => q.GetProperty("kind").GetString() == "packSize");
        question.GetProperty("packSizeChoices").EnumerateArray()
            .Select(choice => (choice.GetProperty("packSize").GetProperty("amount").GetDecimal(), choice.GetProperty("packSize").GetProperty("unit").GetString()))
            .ShouldBe([(500m, "g"), (1m, "kg")]);
        question.GetProperty("packSizeChoices")[0].GetProperty("productName").GetString().ShouldBe($"Farine {tag} H");
    }

    [Fact]
    public async Task An_ingredient_hint_pins_the_line_and_an_unknown_or_retired_one_is_refused()
    {
        var (subject, tag) = (await api.NewUserAsync(), NewTag());
        var (ingredient, retired) = (await api.NewIngredientAsync(), await api.NewIngredientAsync(retired: true));

        var pinned = Candidates(await ResolveOneAsync(subject, new { text = $"truc {tag} 2", ingredientId = ingredient }));
        var unknown = await CallAsync(subject, 404, new { text = "a", ingredientId = Guid.NewGuid() });
        var gone = await CallAsync(subject, 422, new { text = "a", ingredientId = retired });

        pinned.ShouldHaveSingleItem().GetProperty("ingredientId").GetGuid().ShouldBe(ingredient);
        await unknown.ShouldBeProblemAsync(404, "common.notFound");
        await gone.ShouldBeProblemAsync(422, "market.ingredientRetired");
    }

    [Fact]
    public async Task A_line_longer_than_200_characters_is_a_validation_error()
    {
        var result = await CallAsync(await api.NewUserAsync(), 400, new { text = new string('a', 201) });

        await result.ShouldBeProblemAsync(400, "common.validation");
    }

    [Fact]
    public async Task More_than_50_lines_are_a_validation_error()
    {
        var result = await CallAsync(await api.NewUserAsync(), 400, [.. Enumerable.Range(0, 51).Select(i => (object)new { text = $"tomate {i}" })]);

        await result.ShouldBeProblemAsync(400, "common.validation");
    }

    [Fact]
    public async Task Without_a_user_the_call_is_refused()
    {
        await api.Host.Scenario(s =>
        {
            s.Post.Json(new { lines = new[] { new { text = "lait" } } }).ToUrl("/v1/products:resolve");
            s.RemoveRequestHeader("Authorization");
            s.StatusCodeShouldBe(401);
        });
    }
}
