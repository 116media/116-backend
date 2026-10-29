using _116.Content.Application.Shared.Repositories;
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
        (IContentSlugRepository repo, ContentDbContext context) = CreateScopedRepository<
            IContentSlugRepository,
            ContentDbContext
        >();
        var contentId = Guid.NewGuid();

        await repo.RecordAsync(EnumCoreContentType.Article, contentId, "first-slug");
        await context.SaveChangesAsync();

        Guid? resolved = await repo.ResolveAsync(EnumCoreContentType.Article, "first-slug");

        resolved.Should().Be(contentId);
    }

    [Fact]
    public async Task RecordAsync_WhenTheSlugChanges_ShouldKeepTheOldOneResolving()
    {
        (IContentSlugRepository repo, ContentDbContext context) = CreateScopedRepository<
            IContentSlugRepository,
            ContentDbContext
        >();
        var contentId = Guid.NewGuid();

        await repo.RecordAsync(EnumCoreContentType.Article, contentId, "old-slug");
        await context.SaveChangesAsync();

        await repo.RecordAsync(EnumCoreContentType.Article, contentId, "new-slug");
        await context.SaveChangesAsync();

        // the retired slug still points at the article, which is what keeps a shared link alive
        (await repo.ResolveAsync(EnumCoreContentType.Article, "old-slug"))
            .Should()
            .Be(contentId);
        (await repo.ResolveAsync(EnumCoreContentType.Article, "new-slug")).Should().Be(contentId);
        (await repo.GetCurrentAsync(EnumCoreContentType.Article, contentId))!.Slug.Value.Should().Be("new-slug");
    }

    [Fact]
    public async Task IsTakenAsync_ShouldCountRetiredSlugs()
    {
        (IContentSlugRepository repo, ContentDbContext context) = CreateScopedRepository<
            IContentSlugRepository,
            ContentDbContext
        >();
        var contentId = Guid.NewGuid();

        await repo.RecordAsync(EnumCoreContentType.Article, contentId, "taken-then-retired");
        await repo.RecordAsync(EnumCoreContentType.Article, contentId, "the-current-one");
        await context.SaveChangesAsync();

        // a new article must not be able to claim a retired slug and hijack its traffic
        (await repo.IsTakenAsync(EnumCoreContentType.Article, "taken-then-retired"))
            .Should()
            .BeTrue();
    }

    [Fact]
    public async Task IsTakenAsync_ShouldScopeTheClaimToItsOwnNamespace()
    {
        (IContentSlugRepository repo, ContentDbContext context) = CreateScopedRepository<
            IContentSlugRepository,
            ContentDbContext
        >();

        await repo.RecordAsync(EnumCoreContentType.Article, Guid.NewGuid(), "shared-name");
        await context.SaveChangesAsync();

        (await repo.IsTakenAsync(EnumCoreContentType.Video, "shared-name")).Should().BeFalse();
    }
}
