using _116.Content.Domain.Entities;
using _116.Content.Domain.Enums;
using _116.Content.Domain.Exceptions;
using AwesomeAssertions;
using Xunit;

namespace _116.Content.Unit.Tests.Domain.Entities;

/// <summary>
/// Unit tests for <see cref="ContentSlugEntity" />: the creation guard and the one state
/// transition a slug makes when a newer one takes over.
/// </summary>
public class ContentSlugEntityTests
{
    [Fact]
    public void Create_ShouldStartAsTheCurrentSlug()
    {
        // Arrange
        var contentId = Guid.NewGuid();

        // Act
        ContentSlugEntity row = ContentSlugEntity.Create(EnumCoreContentType.Article, contentId, "a-slug");

        // Assert
        row.Id.Should().NotBeEmpty();
        row.ContentType.Should().Be(EnumCoreContentType.Article);
        row.ContentId.Should().Be(contentId);
        row.Slug.Value.Should().Be("a-slug");
        row.IsCurrent.Should().BeTrue();
    }

    [Fact]
    public void Create_WithoutAContentId_ShouldThrowTheInvalidSlugRule()
    {
        // Act
        Action act = () => ContentSlugEntity.Create(EnumCoreContentType.Article, Guid.Empty, "a-slug");

        // Assert
        act.Should().Throw<ContentRuleException>();
    }

    [Fact]
    public void Create_WithAMalformedSlug_ShouldThrowTheInvalidSlugRule()
    {
        // Act
        Action act = () => ContentSlugEntity.Create(EnumCoreContentType.Article, Guid.NewGuid(), "Not A Slug");

        // Assert
        act.Should().Throw<ContentRuleException>();
    }

    [Fact]
    public void ClearCurrent_WhenCurrent_ShouldStopServingWithoutDroppingTheRow()
    {
        // Arrange
        ContentSlugEntity row = ContentSlugEntity.Create(EnumCoreContentType.Article, Guid.NewGuid(), "a-slug");

        // Act
        bool changed = row.ClearCurrent();

        // Assert
        changed.Should().BeTrue();
        row.IsCurrent.Should().BeFalse();
        row.Slug.Value.Should().Be("a-slug");
    }

    [Fact]
    public void ClearCurrent_WhenAlreadyCleared_ShouldReportNoChange()
    {
        // Arrange
        ContentSlugEntity row = ContentSlugEntity.Create(EnumCoreContentType.Article, Guid.NewGuid(), "a-slug");
        row.ClearCurrent();

        // Act & Assert
        row.ClearCurrent().Should().BeFalse();
    }
}
