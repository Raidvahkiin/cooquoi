using Cooquoi.Platform.Tests.Support;
using Cooquoi.Testing;

namespace Cooquoi.Platform.Tests.Validation;

public sealed class MalformedJsonTests(ApiFixture api)
{
    [Fact]
    public async Task A_body_that_is_not_readable_JSON_is_a_coded_validation_problem_on_body()
    {
        var result = await api.Host.Scenario(s =>
        {
            s.AsUser();
            s.WithIdempotencyKey();
            s.Post.Text("""{"lines": [""").ContentType("application/json").ToUrl("/v1/stock:restock");
            s.IgnoreStatusCode();
        });

        var problem = await result.ShouldBeProblemAsync(400, "common.validation");
        var error = problem.GetProperty("errors").EnumerateArray().ShouldHaveSingleItem();
        error.GetProperty("field").GetString().ShouldBe("body");
        error.GetProperty("code").GetString().ShouldBe("validation.invalid");
    }
}
