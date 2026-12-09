using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Raidvahkiin.Ddd;
using Raidvahkiin.Ddd.AspNetCore;

namespace Cooquoi.Platform.Validation;

/// <summary>
/// Wolverine.HTTP answers an unreadable JSON body with its own generic 400 and exposes no hook, so the
/// response is rewritten into the contract's shape: <c>common.validation</c> with one <c>validation.invalid</c>
/// field error on <c>body</c>. shortcut: buffers responses of requests that carry a body, fine while
/// responses are small; upgrade if an endpoint streams a large body.
/// </summary>
internal sealed class MalformedJsonMiddleware(RequestDelegate next)
{
    private const string WolverineProblemType = "https://httpstatuses.com/400";

    public async Task InvokeAsync(HttpContext context, IProblemDetailsService problemDetails)
    {
        if (context.Request.ContentLength is not > 0 && !context.Request.Headers.ContainsKey("Transfer-Encoding"))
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
        await problemDetails.TryWriteAsync(context, new Problem(
            StatusCodes.Status400BadRequest,
            CommonError.Validation.Code,
            CommonError.Validation.MessageTemplate,
            Errors: [new FieldError("body", "validation.invalid")]));
    }

    private static bool IsWolverineJsonProblem(HttpContext context, MemoryStream body)
    {
        if (context.Response.StatusCode != StatusCodes.Status400BadRequest || body.Length == 0)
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
