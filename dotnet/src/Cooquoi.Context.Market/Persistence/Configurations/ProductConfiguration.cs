using Cooquoi.Context.Market.Domain.Products;
using Cooquoi.Platform.Persistence;
using Cooquoi.SharedKernel;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Cooquoi.Context.Market.Persistence.Configurations;

internal sealed class ProductConfiguration : IEntityTypeConfiguration<ProductAggregate>
{
    /// <summary>MK2: a barcode is unique among shared products (no command sets one before the scan epic).</summary>
    public const string UniqueSharedBarcodeIndex = "ux_products_barcode_shared";

    private const string BarcodeProperty = "Barcode";
    private const string SearchTextProperty = "SearchText";

    /// <summary>GTIN-14 at most.</summary>
    private const int BarcodeMaxLength = 14;

    public void Configure(EntityTypeBuilder<ProductAggregate> builder)
    {
        builder.ToTable("products");
        builder.HasKey(product => product.Id);
        builder.Property(product => product.Id).HasConversion(id => id.Value, value => new ProductId(value));
        builder.Property(product => product.Version).IsConcurrencyToken();
        builder.Ignore(product => product.DomainEvents);

        // household_id null = shared (MK6)
        builder.ComplexProperty(product => product.Scope, scope => scope.Property(value => value.HouseholdId).HasColumnName("household_id"));
        builder.Property(product => product.Name)
            .HasConversion(name => name.Value, value => new ProductName(value))
            .HasMaxLength(ProductName.MaxLength);
        builder.Property(product => product.Brand).HasMaxLength(ProductAggregate.BrandMaxLength);
        builder.Property(product => product.Source).HasMaxLength(ColumnLengths.Code);
        builder.OwnsOne(product => product.PackSize, packSize =>
        {
            packSize.Property(value => value.Amount).HasColumnName("pack_amount").HasPrecision(18, 3);
            packSize.Property(value => value.Unit).HasColumnName("pack_unit")
                .HasConversion(unit => unit.Code, code => Unit.FromCode(code)!)
                .HasMaxLength(ColumnLengths.Code);
        });
        builder.HasIndex(product => product.IngredientId);

        builder.Property<string?>(BarcodeProperty).HasMaxLength(BarcodeMaxLength);
        builder.HasIndex(BarcodeProperty).IsUnique().HasFilter("household_id IS NULL").HasDatabaseName(UniqueSharedBarcodeIndex);

        builder.Property<string>(SearchTextProperty)
            .HasComputedColumnSql($"{MarketDbContext.Schema}.{ProductSearchText.UnaccentFunction}(lower(name || ' ' || coalesce(brand, '')))", stored: true);
        builder.HasIndex(SearchTextProperty).HasMethod("gin").HasOperators("gin_trgm_ops").HasDatabaseName("ix_products_search_text");
    }
}
