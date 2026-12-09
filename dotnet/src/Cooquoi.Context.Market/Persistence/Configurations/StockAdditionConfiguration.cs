using Cooquoi.Context.Market.Domain.StockAdditions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Cooquoi.Context.Market.Persistence.Configurations;

internal sealed class StockAdditionConfiguration : IEntityTypeConfiguration<StockAdditionAggregate>
{
    public void Configure(EntityTypeBuilder<StockAdditionAggregate> builder)
    {
        builder.ToTable("stock_additions");
        builder.HasKey(addition => addition.Id);
        builder.Property(addition => addition.Id).HasConversion(id => id.Value, value => new StockAdditionId(value));
        builder.Property(addition => addition.Version).IsConcurrencyToken();
        builder.Ignore(addition => addition.DomainEvents);

        // the lines live in the backing field: jsonb, always read whole
        builder.Ignore(addition => addition.Lines);
        builder.Ignore(addition => addition.IngredientLines);
        builder.Property<List<AdditionLine>>("_lines").HasColumnName("lines").HasColumnType("jsonb")
            .HasConversion(AdditionLinesJson.Converter, AdditionLinesJson.Comparer);
    }
}
