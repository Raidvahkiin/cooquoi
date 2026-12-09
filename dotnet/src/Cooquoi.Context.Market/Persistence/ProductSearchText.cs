namespace Cooquoi.Context.Market.Persistence;

/// <summary><c>unaccent</c> is only STABLE, so an IMMUTABLE wrapper (created by the migration) backs the generated search column and its trigram index.</summary>
public static class ProductSearchText
{
    public const string UnaccentFunction = "immutable_unaccent";

    public const string CreateUnaccentFunctionSql = $"""
        CREATE OR REPLACE FUNCTION {MarketDbContext.Schema}.{UnaccentFunction}(text) RETURNS text
        LANGUAGE sql IMMUTABLE PARALLEL SAFE STRICT
        AS $$ SELECT public.unaccent('public.unaccent'::regdictionary, $1) $$;
        """;
}
