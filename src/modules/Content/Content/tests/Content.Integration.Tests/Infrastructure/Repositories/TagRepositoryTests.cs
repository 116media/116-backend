using _116.BuildingBlocks.Application.Exceptions;
using _116.Content.Application.Shared.Repositories;
using _116.Content.Domain.Enums;
using _116.Content.Infrastructure.Persistence;
using _116.Content.TestData.Factories;

namespace _116.Content.Integration.Tests.Infrastructure.Repositories;

/// <summary>
/// Integration tests for <see cref="ITagRepository"/> verifying persistence behavior against a real
/// PostgreSQL database.
/// </summary>
[Collection("Database")]
public class TagRepositoryTests : BaseRepositoryTest
{
    public TagRepositoryTests(PostgresFixture postgres)
        : base(postgres) { }

    [Fact]
    public async Task GetByIdOrThrowAsync_WhenNotFound_ThrowsNotFoundException()
    {
        var repo = Resolve<ITagRepository>();

        var act = () => repo.GetByIdOrThrowAsync(Guid.NewGuid());

        await act.Should().ThrowAsync<NotFoundException>();
    }

    [Fact]
    public async Task GetBySlugAsync_WhenExists_ReturnsEntity()
    {
        await using var seedContext = CreateDbContext<ContentDbContext>();
        var tag = TagFactory.Create("Afrobeats", "afrobeats");
        seedContext.Tags.Add(tag);
        await seedContext.SaveChangesAsync();

        var repo = Resolve<ITagRepository>();

        var result = await repo.GetBySlugAsync("afrobeats");

        result.Should().NotBeNull();
        result!.Slug.Value.Should().Be("afrobeats");
        result.Name.Should().Be("Afrobeats");
    }

    [Fact]
    public async Task GetBySlugAsync_WhenNotFound_ReturnsNull()
    {
        var repo = Resolve<ITagRepository>();

        var result = await repo.GetBySlugAsync("non-existent-slug");

        result.Should().BeNull();
    }

    [Fact]
    public async Task GetByNameAsync_WhenExists_ReturnsCaseInsensitiveMatch()
    {
        await using var seedContext = CreateDbContext<ContentDbContext>();
        var tag = TagFactory.Create("Kinshasa", "kinshasa");
        seedContext.Tags.Add(tag);
        await seedContext.SaveChangesAsync();

        var repo = Resolve<ITagRepository>();

        var result = await repo.GetByNameAsync("kinshasa");

        result.Should().NotBeNull();
        result!.Name.Should().Be("Kinshasa");
    }

    [Fact]
    public async Task GetPopularAsync_WithLimit_RespectsLimit()
    {
        await using var seedContext = CreateDbContext<ContentDbContext>();
        var tags = TagFactory.CreateMany(5);
        seedContext.Tags.AddRange(tags);
        await seedContext.SaveChangesAsync();

        var repo = Resolve<ITagRepository>();

        var result = await repo.GetPopularAsync(limit: 3);

        result.Should().HaveCountLessThanOrEqualTo(3);
    }

    [Fact]
    public async Task AddAsync_PersistsTagToDatabase()
    {
        var (repo, db) = CreateScopedRepository<ITagRepository, ContentDbContext>();
        var tag = TagFactory.Create("NewTag", "new-tag");

        await repo.AddAsync(tag);
        await db.SaveChangesAsync();

        await using var verifyContext = CreateDbContext<ContentDbContext>();
        var persisted = await verifyContext.Tags.FirstOrDefaultAsync(t => t.Id == tag.Id);

        persisted.Should().NotBeNull();
        persisted!.Name.Should().Be("NewTag");
        persisted.Slug.Value.Should().Be("new-tag");
    }

    [Fact]
    public async Task GetAllAsync_WithArticleContentType_ReturnsOnlyArticleAssociatedTags()
    {
        await using var seedContext = CreateDbContext<ContentDbContext>();
        var contentType = ContentTypeFactory.Create();
        var category = CategoryFactory.Create(contentType.Id);
        var article = ArticleFactory.Create(category.Id);
        var video = VideoFactory.Create(category.Id);
        var articleTag = TagFactory.Create("AllTagsArticleTag", "all-tags-article-tag");
        var videoTag = TagFactory.Create("AllTagsVideoTag", "all-tags-video-tag");
        seedContext.ContentTypes.Add(contentType);
        seedContext.Categories.Add(category);
        seedContext.Articles.Add(article);
        seedContext.Videos.Add(video);
        seedContext.Tags.AddRange(articleTag, videoTag);
        article.ReplaceTags([.. article.Tags.Select(t => t.TagId), articleTag.Id]);
        video.ReplaceTags([.. video.Tags.Select(t => t.TagId), videoTag.Id]);
        await seedContext.SaveChangesAsync();

        var repo = Resolve<ITagRepository>();

        var result = await repo.GetAllAsync(search: null, contentType: EnumCoreContentType.Article);

        result.Should().Contain(r => r.Tag.Id == articleTag.Id);
        result.Should().NotContain(r => r.Tag.Id == videoTag.Id);
    }

    [Fact]
    public async Task GetAllAsync_WithVideoContentType_ReturnsOnlyVideoAssociatedTags()
    {
        await using var seedContext = CreateDbContext<ContentDbContext>();
        var contentType = ContentTypeFactory.Create();
        var category = CategoryFactory.Create(contentType.Id);
        var article = ArticleFactory.Create(category.Id);
        var video = VideoFactory.Create(category.Id);
        var articleTag = TagFactory.Create("AllTagsArticleOnly", "all-tags-article-only");
        var videoTag = TagFactory.Create("AllTagsVideoOnly", "all-tags-video-only");
        seedContext.ContentTypes.Add(contentType);
        seedContext.Categories.Add(category);
        seedContext.Articles.Add(article);
        seedContext.Videos.Add(video);
        seedContext.Tags.AddRange(articleTag, videoTag);
        article.ReplaceTags([.. article.Tags.Select(t => t.TagId), articleTag.Id]);
        video.ReplaceTags([.. video.Tags.Select(t => t.TagId), videoTag.Id]);
        await seedContext.SaveChangesAsync();

        var repo = Resolve<ITagRepository>();

        var result = await repo.GetAllAsync(search: null, contentType: EnumCoreContentType.Video);

        result.Should().Contain(r => r.Tag.Id == videoTag.Id);
        result.Should().NotContain(r => r.Tag.Id == articleTag.Id);
    }

    [Fact]
    public async Task GetAllAsync_WithLyricsContentType_ReturnsOnlyLyricsAssociatedTags()
    {
        await using var seedContext = CreateDbContext<ContentDbContext>();
        var contentType = ContentTypeFactory.Create();
        var category = CategoryFactory.Create(contentType.Id);
        var article = ArticleFactory.Create(category.Id);
        var lyrics = LyricsFactory.Create(category.Id);
        var articleTag = TagFactory.Create("AllTagsArticleSide", "all-tags-article-side");
        var lyricsTag = TagFactory.Create("AllTagsLyricsOnly", "all-tags-lyrics-only");
        seedContext.ContentTypes.Add(contentType);
        seedContext.Categories.Add(category);
        seedContext.Articles.Add(article);
        seedContext.Lyrics.Add(lyrics);
        seedContext.Tags.AddRange(articleTag, lyricsTag);
        article.ReplaceTags([.. article.Tags.Select(t => t.TagId), articleTag.Id]);
        lyrics.ReplaceTags([.. lyrics.Tags.Select(t => t.TagId), lyricsTag.Id]);
        await seedContext.SaveChangesAsync();

        var repo = Resolve<ITagRepository>();

        var result = await repo.GetAllAsync(search: null, contentType: EnumCoreContentType.Lyrics);

        result.Should().Contain(r => r.Tag.Id == lyricsTag.Id);
        result.Should().NotContain(r => r.Tag.Id == articleTag.Id);
    }

    [Theory]
    [InlineData(EnumCoreContentType.Short)]
    [InlineData(EnumCoreContentType.Custom)]
    public async Task GetAllAsync_WithUntaggableContentType_ReturnsNothing(EnumCoreContentType contentType)
    {
        await using var seedContext = CreateDbContext<ContentDbContext>();
        var type = ContentTypeFactory.Create();
        var category = CategoryFactory.Create(type.Id);
        var article = ArticleFactory.Create(category.Id);
        var tag = TagFactory.Create($"Untaggable{contentType}", $"untaggable-{contentType}".ToLowerInvariant());
        seedContext.ContentTypes.Add(type);
        seedContext.Categories.Add(category);
        seedContext.Articles.Add(article);
        seedContext.Tags.Add(tag);
        article.ReplaceTags([.. article.Tags.Select(t => t.TagId), tag.Id]);
        await seedContext.SaveChangesAsync();

        var repo = Resolve<ITagRepository>();

        var result = await repo.GetAllAsync(search: null, contentType: contentType);

        // These kinds carry no tag associations, so the vocabulary is empty rather than whole.
        result.Should().BeEmpty();
    }

    [Fact]
    public async Task GetPopularAsync_WithLyricsContentType_RanksOnLyricsCountsAlone()
    {
        await using var seedContext = CreateDbContext<ContentDbContext>();
        var contentType = ContentTypeFactory.Create();
        var category = CategoryFactory.Create(contentType.Id);
        var firstLyrics = LyricsFactory.Create(category.Id);
        var secondLyrics = LyricsFactory.Create(category.Id);
        var article = ArticleFactory.Create(category.Id);
        var lyricsHeavy = TagFactory.Create("PopularLyricsHeavy", "popular-lyrics-heavy");
        var articleHeavy = TagFactory.Create("PopularArticleHeavy", "popular-article-heavy");
        seedContext.ContentTypes.Add(contentType);
        seedContext.Categories.Add(category);
        seedContext.Lyrics.AddRange(firstLyrics, secondLyrics);
        seedContext.Articles.Add(article);
        seedContext.Tags.AddRange(lyricsHeavy, articleHeavy);
        firstLyrics.ReplaceTags([lyricsHeavy.Id]);
        secondLyrics.ReplaceTags([lyricsHeavy.Id]);
        article.ReplaceTags([.. article.Tags.Select(t => t.TagId), articleHeavy.Id]);
        await seedContext.SaveChangesAsync();

        var repo = Resolve<ITagRepository>();

        var result = await repo.GetPopularAsync(limit: null, contentType: EnumCoreContentType.Lyrics);

        // The article leader carries no lyrics association, so it must not surface first.
        result.Should().NotBeEmpty();
        result[0].Tag.Id.Should().Be(lyricsHeavy.Id);
    }

    [Fact]
    public async Task GetAllAsync_WithSearchAndContentType_ComposesBothFilters()
    {
        await using var seedContext = CreateDbContext<ContentDbContext>();
        var contentType = ContentTypeFactory.Create();
        var category = CategoryFactory.Create(contentType.Id);
        var article = ArticleFactory.Create(category.Id);
        var video = VideoFactory.Create(category.Id);
        var matching = TagFactory.Create("ComposeAfrobeats", "compose-afrobeats");
        var searchMismatch = TagFactory.Create("ComposeReggae", "compose-reggae");
        var associationMismatch = TagFactory.Create("ComposeAfropop", "compose-afropop");
        seedContext.ContentTypes.Add(contentType);
        seedContext.Categories.Add(category);
        seedContext.Articles.Add(article);
        seedContext.Videos.Add(video);
        seedContext.Tags.AddRange(matching, searchMismatch, associationMismatch);
        article.ReplaceTags([.. article.Tags.Select(t => t.TagId), matching.Id]);
        article.ReplaceTags([.. article.Tags.Select(t => t.TagId), searchMismatch.Id]);
        video.ReplaceTags([.. video.Tags.Select(t => t.TagId), associationMismatch.Id]);
        await seedContext.SaveChangesAsync();

        var repo = Resolve<ITagRepository>();

        var result = await repo.GetAllAsync(search: "Afro", contentType: EnumCoreContentType.Article);

        result.Should().Contain(r => r.Tag.Id == matching.Id);
        result.Should().NotContain(r => r.Tag.Id == searchMismatch.Id);
        result.Should().NotContain(r => r.Tag.Id == associationMismatch.Id);
    }
}
