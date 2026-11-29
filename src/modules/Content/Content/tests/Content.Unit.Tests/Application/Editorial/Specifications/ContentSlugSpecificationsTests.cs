using _116.Content.Application.Editorial.Specifications;
using _116.Content.Domain.Entities;
using _116.Content.Domain.Enums;
using AwesomeAssertions;
using Xunit;

namespace _116.Content.Unit.Tests.Application.Editorial.Specifications;

/// <summary>
/// Unit tests for the slug history specifications: the namespace claim check and the lookup
/// for the slug a record is served under today.
/// </summary>
public class ContentSlugSpecificationsTests
{
    private static readonly Guid ContentId = Guid.NewGuid();

    private static ContentSlugEntity Row(
        EnumCoreContentType contentType = EnumCoreContentType.Article,
        string slug = "a-slug",
        Guid? contentId = null,
        bool current = true
    )
    {
        ContentSlugEntity row = ContentSlugEntity.Create(contentType, contentId ?? ContentId, slug);

        if (!current)
        {
            row.ClearCurrent();
        }

        return row;
    }

    [Fact]
    public void ByNamespace_ShouldMatchTheSlugInItsOwnNamespace()
    {
        // Arrange
        var specification = new ContentSlugByNamespaceSpecification(EnumCoreContentType.Article, "a-slug");

        // Act & Assert
        specification.IsSatisfiedBy(Row()).Should().BeTrue();
    }

    [Fact]
    public void ByNamespace_ShouldMatchARetiredSlugToo()
    {
        // Arrange
        var specification = new ContentSlugByNamespaceSpecification(EnumCoreContentType.Article, "a-slug");

        // Act & Assert
        specification.IsSatisfiedBy(Row(current: false)).Should().BeTrue();
    }

    [Fact]
    public void ByNamespace_ShouldNotMatchTheSameSlugInAnotherNamespace()
    {
        // Arrange
        var specification = new ContentSlugByNamespaceSpecification(EnumCoreContentType.Video, "a-slug");

        // Act & Assert
        specification.IsSatisfiedBy(Row(EnumCoreContentType.Article)).Should().BeFalse();
    }

    [Fact]
    public void ByNamespace_ShouldNotMatchADifferentSlug()
    {
        // Arrange
        var specification = new ContentSlugByNamespaceSpecification(EnumCoreContentType.Article, "another-slug");

        // Act & Assert
        specification.IsSatisfiedBy(Row()).Should().BeFalse();
    }

    [Fact]
    public void Current_ShouldMatchOnlyTheSlugServedToday()
    {
        // Arrange
        var specification = new CurrentContentSlugSpecification(EnumCoreContentType.Article, ContentId);

        // Act & Assert
        specification.IsSatisfiedBy(Row()).Should().BeTrue();
        specification.IsSatisfiedBy(Row(current: false)).Should().BeFalse();
    }

    [Fact]
    public void Current_ShouldNotMatchAnotherRecord()
    {
        // Arrange
        var specification = new CurrentContentSlugSpecification(EnumCoreContentType.Article, Guid.NewGuid());

        // Act & Assert
        specification.IsSatisfiedBy(Row()).Should().BeFalse();
    }
}
