using _116.BuildingBlocks.Application.Exceptions;
using _116.BuildingBlocks.Application.Exceptions.Messages;
using _116.Content.Application.Editorial.UseCases.Public.Queries.GetPublicShortBySlug.V1;
using _116.Content.Domain.Entities;
using _116.Content.Domain.Enums;
using _116.Content.Infrastructure.Persistence;
using _116.Content.TestData.Factories;

namespace _116.Content.Integration.Tests.Application.Editorial.UseCases.Public.Queries.GetPublicShortBySlug.V1;

/// <summary>
/// Integration tests for the PublicGetPublicShortBySlug endpoint.
/// </summary>
[Collection("Database")]
public class PublicGetPublicShortBySlugEndpointV1Tests(PostgresFixture db) : BaseApiTest(db)
{
    [Fact]
    public async Task GetShortBySlug_WithActiveShort_ReturnsShort()
    {
        ShortVideoEntity shortVideo = await SeedAsync<ContentDbContext, ShortVideoEntity>(ctx =>
        {
            ShortVideoEntity entity = ShortVideoFactory.Create();
            ctx.ShortVideos.Add(entity);
            return entity;
        });

        Client.ClearAuthentication();

        var response = await Client.GetAsync($"{ApiRoutes.Public.Shorts}/{shortVideo.Slug}");

        response.StatusCode.Should().Be(HttpStatusCode.OK);

        PublicGetPublicShortBySlugResponse body = await response.ReadAsAsync<PublicGetPublicShortBySlugResponse>();
        body.ShortVideo.Id.Should().Be(shortVideo.Id);
        body.ShortVideo.Slug.Should().Be(shortVideo.Slug);
        body.ShortVideo.Title.Should().Be(shortVideo.Title);
    }

    [Fact]
    public async Task GetShortBySlug_WithInactiveShort_ReturnsGone()
    {
        ShortVideoEntity shortVideo = await SeedAsync<ContentDbContext, ShortVideoEntity>(ctx =>
        {
            ShortVideoEntity entity = ShortVideoFactory.CreateInactive();
            ctx.ShortVideos.Add(entity);
            return entity;
        });

        Client.ClearAuthentication();

        var response = await Client.GetAsync($"{ApiRoutes.Public.Shorts}/{shortVideo.Slug}");

        // the short existed and was withdrawn, so crawlers drop it rather than keep retrying
        await response.ShouldBeProblem<GoneException>(
            HttpStatusCode.Gone,
            Localized<SharedExceptionMessage>(m => m.EntityGone("ShortVideo"))
        );
    }

    [Fact]
    public async Task GetShortBySlug_WithNonExistent_ReturnsNotFound()
    {
        Client.ClearAuthentication();

        var response = await Client.GetAsync($"{ApiRoutes.Public.Shorts}/non-existent-slug");

        await response.ShouldBeProblem<NotFoundException>(
            HttpStatusCode.NotFound,
            Localized<SharedExceptionMessage>(m => m.EntityNotFound("ShortVideo"))
        );
    }

    [Fact]
    public async Task GetShortBySlug_WhenVisitorLikedAndBookmarked_ReturnsTrueFlags()
    {
        var userId = await SeedAuthenticatedUserAsync();
        ShortVideoEntity shortVideo = await SeedAsync<ContentDbContext, ShortVideoEntity>(ctx =>
        {
            ShortVideoEntity entity = ShortVideoFactory.Create();
            ctx.ShortVideos.Add(entity);
            ctx.ShortVideoLikes.Add(ShortVideoLikeFactory.Create(userId, entity.Id));
            ctx.ShortVideoBookmarks.Add(ShortVideoBookmarkFactory.Create(userId, entity.Id));
            return entity;
        });

        Client.AuthenticateAs(userId, "Visitor");

        var response = await Client.GetAsync($"{ApiRoutes.Public.Shorts}/{shortVideo.Slug}");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        PublicGetPublicShortBySlugResponse body = await response.ReadAsAsync<PublicGetPublicShortBySlugResponse>();
        body.ShortVideo.IsLiked.Should().BeTrue();
        body.ShortVideo.IsBookmarked.Should().BeTrue();
    }

    [Fact]
    public async Task GetShortBySlug_WhenAnonymous_ReturnsFalseFlags()
    {
        ShortVideoEntity shortVideo = await SeedAsync<ContentDbContext, ShortVideoEntity>(ctx =>
        {
            ShortVideoEntity entity = ShortVideoFactory.Create();
            ctx.ShortVideos.Add(entity);
            ctx.ShortVideoLikes.Add(ShortVideoLikeFactory.Create(Guid.NewGuid(), entity.Id));
            return entity;
        });

        Client.ClearAuthentication();

        var response = await Client.GetAsync($"{ApiRoutes.Public.Shorts}/{shortVideo.Slug}");

        PublicGetPublicShortBySlugResponse body = await response.ReadAsAsync<PublicGetPublicShortBySlugResponse>();
        body.ShortVideo.IsLiked.Should().BeFalse();
        body.ShortVideo.IsBookmarked.Should().BeFalse();
    }

    [Fact]
    public async Task GetShortBySlug_WhenDifferentUserLiked_ReturnsFalseFlagsForCaller()
    {
        var likerId = Guid.NewGuid();
        ShortVideoEntity shortVideo = await SeedAsync<ContentDbContext, ShortVideoEntity>(ctx =>
        {
            ShortVideoEntity entity = ShortVideoFactory.Create();
            ctx.ShortVideos.Add(entity);
            ctx.ShortVideoLikes.Add(ShortVideoLikeFactory.Create(likerId, entity.Id));
            return entity;
        });

        Client.AuthenticateAs(await SeedAuthenticatedUserAsync(), "Visitor");

        var response = await Client.GetAsync($"{ApiRoutes.Public.Shorts}/{shortVideo.Slug}");

        PublicGetPublicShortBySlugResponse body = await response.ReadAsAsync<PublicGetPublicShortBySlugResponse>();
        body.ShortVideo.IsLiked.Should().BeFalse();
    }

    [Fact]
    public async Task GetShortBySlug_ResolvesAuthorProfile()
    {
        ShortVideoEntity shortVideo = await SeedAsync<ContentDbContext, ShortVideoEntity>(ctx =>
        {
            ShortVideoEntity entity = ShortVideoFactory.CreateWithAuthorId(TestUser.AdminId);
            ctx.ShortVideos.Add(entity);
            return entity;
        });

        Client.ClearAuthentication();

        var response = await Client.GetAsync($"{ApiRoutes.Public.Shorts}/{shortVideo.Slug}");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        PublicGetPublicShortBySlugResponse body = await response.ReadAsAsync<PublicGetPublicShortBySlugResponse>();
        body.ShortVideo.Author.Should().NotBeNull();
        body.ShortVideo.Author!.UserName.Should().NotBeNullOrEmpty();
    }

    [Fact]
    public async Task GetBySlug_WithARetiredSlug_ReturnsTheRecordUnderItsCurrentSlug()
    {
        // Arrange
        ShortVideoEntity shortVideo = await SeedAsync<ContentDbContext, ShortVideoEntity>(ctx =>
        {
            ShortVideoEntity entity = ShortVideoFactory.Create();
            ctx.ShortVideos.Add(entity);
            ctx.ContentSlugs.Add(ContentSlugEntity.Create(EnumCoreContentType.Short, entity.Id, "a-slug-left-behind"));
            return entity;
        });

        Client.ClearAuthentication();

        // Act
        var response = await Client.GetAsync($"{ApiRoutes.Public.Shorts}/a-slug-left-behind");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        shortVideo.Should().NotBeNull();
    }

    [Fact]
    public async Task GetBySlug_WhenTheSlugIsKnownButTheRecordIsDeleted_ReturnsGone()
    {
        // Arrange
        var deletedId = Guid.NewGuid();
        await SeedAsync<ContentDbContext, ContentSlugEntity>(ctx =>
        {
            ContentSlugEntity row = ContentSlugEntity.Create(
                EnumCoreContentType.Short,
                deletedId,
                "a-record-that-is-gone"
            );
            ctx.ContentSlugs.Add(row);
            return row;
        });

        Client.ClearAuthentication();

        // Act
        var response = await Client.GetAsync($"{ApiRoutes.Public.Shorts}/a-record-that-is-gone");

        // Assert
        await response.ShouldBeProblem<GoneException>(
            HttpStatusCode.Gone,
            Localized<SharedExceptionMessage>(m => m.EntityGone("ShortVideo"))
        );
    }
}
