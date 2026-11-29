using _116.Content.Application.Shared.Repositories;
using _116.Content.Domain.Entities;
using _116.Content.Domain.Enums;
using _116.Content.Infrastructure.Persistence;

namespace _116.Content.Integration.Tests.Infrastructure.Repositories;

/// <summary>
/// Integration tests for <see cref="IContentSlugRepository"/> verifying that slug history is
/// written, resolved and retired against a real PostgreSQL database.
/// </summary>
[Collection("Database")]
public class ContentSlugRepositoryTests : BaseRepositoryTest
{
    public ContentSlugRepositoryTests(PostgresFixture postgres)
        : base(postgres) { }

    [Fact]
    public async Task RecordAsync_ShouldPersistTheSlugAsCurrent()
    {
        // Arrange
        (IContentSlugRepository repo, ContentDbContext context) = CreateScopedRepository<
            IContentSlugRepository,
            ContentDbContext
        >();
        var contentId = Guid.NewGuid();

        // Act
        await repo.RecordAsync(EnumCoreContentType.Article, contentId, "first-slug");
        await context.SaveChangesAsync();

        // Act
        Guid? resolved = await repo.ResolveAsync(EnumCoreContentType.Article, "first-slug");

        // Assert
        resolved.Should().Be(contentId);
    }

    [Fact]
    public async Task RecordAsync_WhenTheSlugChanges_ShouldKeepTheOldOneResolving()
    {
        // Arrange
        (IContentSlugRepository repo, ContentDbContext context) = CreateScopedRepository<
            IContentSlugRepository,
            ContentDbContext
        >();
        var contentId = Guid.NewGuid();

        await repo.RecordAsync(EnumCoreContentType.Article, contentId, "old-slug");
        await context.SaveChangesAsync();

        // Act
        await repo.RecordAsync(EnumCoreContentType.Article, contentId, "new-slug");
        await context.SaveChangesAsync();

        // Assert — the retired slug still points at the article, which keeps a shared link alive
        (await repo.ResolveAsync(EnumCoreContentType.Article, "old-slug"))
            .Should()
            .Be(contentId);
        (await repo.ResolveAsync(EnumCoreContentType.Article, "new-slug")).Should().Be(contentId);
        (await repo.GetCurrentAsync(EnumCoreContentType.Article, contentId))!.Slug.Value.Should().Be("new-slug");
    }

    [Fact]
    public async Task IsTakenAsync_ShouldCountRetiredSlugs()
    {
        // Arrange
        (IContentSlugRepository repo, ContentDbContext context) = CreateScopedRepository<
            IContentSlugRepository,
            ContentDbContext
        >();
        var contentId = Guid.NewGuid();

        // Act
        await repo.RecordAsync(EnumCoreContentType.Article, contentId, "taken-then-retired");
        await repo.RecordAsync(EnumCoreContentType.Article, contentId, "the-current-one");
        await context.SaveChangesAsync();

        // Assert — a new article must not claim a retired slug and hijack its traffic
        (await repo.IsTakenAsync(EnumCoreContentType.Article, "taken-then-retired"))
            .Should()
            .BeTrue();
    }

    [Fact]
    public async Task IsTakenAsync_ShouldScopeTheClaimToItsOwnNamespace()
    {
        // Arrange
        (IContentSlugRepository repo, ContentDbContext context) = CreateScopedRepository<
            IContentSlugRepository,
            ContentDbContext
        >();

        // Act
        await repo.RecordAsync(EnumCoreContentType.Article, Guid.NewGuid(), "shared-name");
        await context.SaveChangesAsync();

        // Assert
        (await repo.IsTakenAsync(EnumCoreContentType.Video, "shared-name"))
            .Should()
            .BeFalse();
    }

    [Fact]
    public async Task RecordAsync_WithTheSlugItAlreadyHas_ShouldNotWriteAnotherRow()
    {
        // Arrange
        (IContentSlugRepository repo, ContentDbContext context) = CreateScopedRepository<
            IContentSlugRepository,
            ContentDbContext
        >();
        var contentId = Guid.NewGuid();

        await repo.RecordAsync(EnumCoreContentType.Article, contentId, "a-steady-slug");
        await context.SaveChangesAsync();

        // Act
        await repo.RecordAsync(EnumCoreContentType.Article, contentId, "a-steady-slug");
        await context.SaveChangesAsync();

        // Assert
        ContentSlugEntity? current = await repo.GetCurrentAsync(EnumCoreContentType.Article, contentId);
        current!.Slug.Value.Should().Be("a-steady-slug");
        context.ContentSlugs.Count(row => row.ContentId == contentId).Should().Be(1);
    }
}
