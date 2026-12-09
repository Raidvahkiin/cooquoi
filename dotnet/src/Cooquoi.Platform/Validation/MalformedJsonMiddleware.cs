using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Raidvahkiin.Ddd;
using Raidvahkiin.Ddd.AspNetCore;

namespace Cooquoi.Platform.Validation;

/// <summary>
/// Wolverine.HTTP answers an unreadable JSON body with its own generic 400 and exposes no hook, so the
/// response is rewritten into the contract's shape: <c>common.validation</c> with one <c>validation.invalid</c>
/// field error on <c>body</c>. Wolverine catches the <c>JsonException</c> inside its generated code, so no
/// exception handler or policy sees it. shortcut: buffers the response of requests with a JSON body (small
/// responses only); upgrade if a JSON-bodied endpoint streams a large response.
/// </summary>
internal sealed class MalformedJsonMiddleware(RequestDelegate next)
{
    // Pinned to WolverineFx.Http 6.64.2: the type URL of its generic JSON-read failure; recheck on upgrade.
    private const string WolverineProblemType = "https://httpstatuses.com/400";

    public async Task InvokeAsync(HttpContext context, IProblemDetailsService problemDetails)
    {
        if (!context.Request.HasJsonContentType())
        {
            await next(context);
            return;
        }

        var original = context.Response.Body;
        using var buffer = new MemoryStream();
        context.Response.Body = buffer;
        try
        {
            await next(context);
        }
        finally
        {
            context.Response.Body = original;
        }

        if (!IsWolverineJsonProblem(context, buffer))
        {
            buffer.Position = 0;
            await buffer.CopyToAsync(original, context.RequestAborted);
            return;
        }

        context.Response.ContentLength = null;
        context.Response.Headers.Remove("Content-Type");
        context.Response.Headers.Remove("Content-Encoding");
        await problemDetails.TryWriteAsync(context, new Problem(
            StatusCodes.Status400BadRequest,
            CommonError.Validation.Code,
            CommonError.Validation.MessageTemplate,
            Errors: [new FieldError("body", "validation.invalid")]));
    }

    private static bool IsWolverineJsonProblem(HttpContext context, MemoryStream body)
    {
        if (context.Response.StatusCode != StatusCodes.Status400BadRequest || body.Length == 0
            || context.Response.ContentType?.StartsWith("application/problem+json", StringComparison.OrdinalIgnoreCase) != true)
        {
            return false;
        }

        try
        {
            using var json = JsonDocument.Parse(body.ToArray());
            return json.RootElement.TryGetProperty("type", out var type) && type.GetString() == WolverineProblemType
                && !json.RootElement.TryGetProperty("code", out _);
        }
        catch (JsonException)
        {
            return false;
        }
    }
}
