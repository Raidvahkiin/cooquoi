using Cooquoi.Context.Market.Domain.ProductAliases;
using Cooquoi.Context.Market.Domain.Products;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Cooquoi.Context.Market.Persistence.Configurations;

internal sealed class ProductAliasConfiguration : IEntityTypeConfiguration<ProductAliasAggregate>
{
    /// <summary>MK5: one alias per scope and normalized text (nulls not distinct: one shared scope); a race of two learns fails here and the retry repoints.</summary>
    public const string UniqueScopeTextIndex = "ux_product_aliases_scope_text";

    public void Configure(EntityTypeBuilder<ProductAliasAggregate> builder)
    {
        builder.ToTable("product_aliases");
        builder.HasKey(alias => alias.Id);
        builder.Property(alias => alias.Id).HasConversion(id => id.Value, value => new ProductAliasId(value));
        builder.Property(alias => alias.ProductId).HasConversion(id => id.Value, value => new ProductId(value));
        builder.Property(alias => alias.Version).IsConcurrencyToken();
        builder.Ignore(alias => alias.DomainEvents);

        // scope_household_id null = shared (MK6)
        builder.ComplexProperty(alias => alias.Scope, scope => scope.Property(value => value.HouseholdId).HasColumnName("scope_household_id"));
        builder.Property(alias => alias.Text).HasColumnName("normalized_text");
        // the unique (scope, text) index is raw SQL in the AddProductAliases migration: EF cannot index a complex property column
        builder.HasIndex(alias => alias.Text).HasMethod("gin").HasOperators("gin_trgm_ops").HasDatabaseName("ix_product_aliases_normalized_text");
    }
}
