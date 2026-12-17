using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using Cooquoi.Platform.OpenApi;
using FluentValidation;

namespace Cooquoi.Context.Market.Features.ResolveProducts;

/// <summary>Q1: body of <c>POST /v1/products:resolve</c>, 1-50 typed lines.</summary>
public sealed record ResolveProducts([property: MinLength(1), MaxLength(ResolveProducts.MaxLines)] IReadOnlyList<ResolveLine> Lines)
{
    public const int MaxLines = 50;
    public const int TextMaxLength = 200;
}

/// <summary><c>IngredientId</c> pins the line to that ingredient (the user picked it in a follow-up question).</summary>
public sealed record ResolveLine(
    [property: MinLength(1), MaxLength(ResolveProducts.TextMaxLength)] string Text,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] Guid? IngredientId = null);

public sealed class ResolveProductsValidator : AbstractValidator<ResolveProducts>
{
    public ResolveProductsValidator()
    {
        RuleFor(request => request.Lines).NotEmpty().Must(lines => lines.Count <= ResolveProducts.MaxLines).WithErrorCode("validation.max");
        RuleForEach(request => request.Lines).ChildRules(line =>
            line.RuleFor(item => item.Text).NotEmpty().MaximumLength(ResolveProducts.TextMaxLength));
    }
}

public static class ResolveCodes
{
    public static readonly string[] CandidateKinds = ["product", "newProduct"];
    public static readonly string[] MatchedBy = ["alias", "productSearch", "ingredientSearch", "ai"];
    public static readonly string[] QuestionKinds = ["ingredient", "packSize", "quantity"];
}

/// <summary>The resolved lines in request order.</summary>
public sealed record ResolveProductsResult(IReadOnlyList<ResolvedLine> Lines);

/// <summary>One resolved line; empty <c>Questions</c> when settled.</summary>
public sealed record ResolvedLine(
    string Text,
    string NormalizedText,
    IReadOnlyList<Candidate> Candidates,
    IReadOnlyList<Question> Questions,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] decimal? Quantity = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] PackSizeView? PackSizeHint = null);

/// <summary>One ranked guess: an existing product, or a new product for an ingredient.</summary>
public sealed record Candidate(
    [property: ContractCodes(typeof(ResolveCodes), nameof(ResolveCodes.CandidateKinds))] string Kind,
    [property: Range(0d, 1d)] double Confidence,
    [property: ContractCodes(typeof(ResolveCodes), nameof(ResolveCodes.MatchedBy))] string MatchedBy,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] Guid? ProductId = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? ProductName = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] Guid? IngredientId = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? IngredientName = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] PackSizeView? PackSize = null);

/// <summary>A missing answer of a line; only the choices of its kind are filled.</summary>
public sealed record Question(
    [property: ContractCodes(typeof(ResolveCodes), nameof(ResolveCodes.QuestionKinds))] string Kind,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] IReadOnlyList<IngredientChoice>? IngredientChoices = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] IReadOnlyList<PackSizeChoice>? PackSizeChoices = null);

public sealed record IngredientChoice(Guid IngredientId, string IngredientName);

public sealed record PackSizeChoice(
    PackSizeView PackSize,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] Guid? ProductId = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? ProductName = null);
