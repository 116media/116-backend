using _116.Content.Domain.Constants;
using _116.Content.Domain.Entities;
using _116.Content.Domain.ValueObjects;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace _116.Content.Infrastructure.Persistence.Configurations;

/// <summary>
/// Entity Framework Core configuration for the <see cref="ContentSlugEntity" />.
/// Defines the slug history table, its uniqueness guarantee and its lookup indexes.
/// </summary>
public class ContentSlugConfiguration : IEntityTypeConfiguration<ContentSlugEntity>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<ContentSlugEntity> builder)
    {
        builder.HasKey(x => x.Id);

        builder.Property(x => x.ContentType).HasConversion<string>().IsRequired();

        builder.Property(x => x.ContentId).IsRequired();

        builder
            .Property(x => x.Slug)
            .HasConversion(slug => slug.Value, value => new Slug(value))
            .HasMaxLength(ContentConstants.MaxSlugLength)
            .IsRequired();

        builder.Property(x => x.IsCurrent).IsRequired();

        // The rule the whole feature rests on: a slug is claimed for its namespace forever, so a
        // new record can never take a retired slug and hijack the traffic still arriving on it.
        builder.HasIndex(x => new { x.ContentType, x.Slug }).IsUnique();

        builder.HasIndex(x => new { x.ContentType, x.ContentId });
    }
}
