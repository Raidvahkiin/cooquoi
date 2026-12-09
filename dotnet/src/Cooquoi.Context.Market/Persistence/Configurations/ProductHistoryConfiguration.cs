using Cooquoi.Context.Market.Domain.ProductHistories;
using Cooquoi.Context.Market.Domain.Products;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Cooquoi.Context.Market.Persistence.Configurations;

internal sealed class ProductHistoryConfiguration : IEntityTypeConfiguration<ProductHistoryAggregate>
{
    /// <summary>One history per household and product; a race of two first adds fails here and the retry finds the winner's row.</summary>
    public const string UniqueHouseholdProductIndex = "ux_product_histories_household_product";

    public void Configure(EntityTypeBuilder<ProductHistoryAggregate> builder)
    {
        builder.ToTable("product_histories");
        builder.HasKey(history => history.Id);
        builder.Property(history => history.Id).HasConversion(id => id.Value, value => new ProductHistoryId(value));
        builder.Property(history => history.ProductId).HasConversion(id => id.Value, value => new ProductId(value));
        builder.Property(history => history.Version).IsConcurrencyToken();
        builder.Ignore(history => history.DomainEvents);
        builder.HasIndex(history => new { history.HouseholdId, history.ProductId }).IsUnique().HasDatabaseName(UniqueHouseholdProductIndex);
    }
}
