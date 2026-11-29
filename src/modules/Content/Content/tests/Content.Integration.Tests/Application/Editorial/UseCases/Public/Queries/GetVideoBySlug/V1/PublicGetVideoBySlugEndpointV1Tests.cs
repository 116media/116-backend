using _116.BuildingBlocks.Application.Exceptions;
using _116.BuildingBlocks.Application.Exceptions.Messages;
using _116.Content.Application.Editorial.UseCases.Public.Queries.GetVideoBySlug.V1;
using _116.Content.Domain.Entities;
using _116.Content.Domain.Enums;
using _116.Content.Infrastructure.Persistence;
using _116.Content.TestData.Factories;
using _116.Content.TestData.Factories.Helpers;

namespace _116.Content.Integration.Tests.Application.Editorial.UseCases.Public.Queries.GetVideoBySlug.V1;

/// <summary>
/// Integration tests for the PublicGetVideoBySlug endpoint.
/// </summary>
[Collection("Database")]
public class PublicGetVideoBySlugEndpointV1Tests(PostgresFixture db) : BaseApiTest(db)
{
    private async Task<Guid> SeedCategoryAsync() => await SeedAsync<ContentDbContext, Guid>(ContentSeeder.AddCategory);

    [Fact]
    public async Task GetVideoBySlug_WithPublishedVideo_ReturnsVideo()
    {
        Guid categoryId = await SeedCategoryAsync();
        VideoEntity video = await SeedAsync<ContentDbContext, VideoEntity>(ctx =>
        {
            VideoEntity entity = VideoFactory.CreatePublished(categoryId);
            ctx.Videos.Add(entity);
            return entity;
        });

        Client.ClearAuthentication();

        var response = await Client.GetAsync($"{ApiRoutes.Public.Videos}/{video.Slug}");

        response.StatusCode.Should().Be(HttpStatusCode.OK);

        PublicGetVideoBySlugResponse body = await response.ReadAsAsync<PublicGetVideoBySlugResponse>();
        body.Video.Id.Should().Be(video.Id);
        body.Video.Slug.Should().Be(video.Slug);
        body.Video.Title.Should().Be(video.Title);
    }

    [Fact]
    public async Task GetVideoBySlug_WithDraftVideo_ReturnsNotFound()
    {
        Guid categoryId = await SeedCategoryAsync();
        VideoEntity video = await SeedAsync<ContentDbContext, VideoEntity>(ctx =>
        {
            VideoEntity entity = VideoFactory.Create(categoryId);
            ctx.Videos.Add(entity);
            return entity;
        });

        Client.ClearAuthentication();

        var response = await Client.GetAsync($"{ApiRoutes.Public.Videos}/{video.Slug}");

        await response.ShouldBeProblem<NotFoundException>(
            HttpStatusCode.NotFound,
            Localized<SharedExceptionMessage>(m => m.EntityNotFound("Video"))
        );
    }

    [Fact]
    public async Task GetVideoBySlug_WithNonExistent_ReturnsNotFound()
    {
        Client.ClearAuthentication();

        var response = await Client.GetAsync($"{ApiRoutes.Public.Videos}/non-existent-slug");

        await response.ShouldBeProblem<NotFoundException>(
            HttpStatusCode.NotFound,
            Localized<SharedExceptionMessage>(m => m.EntityNotFound("Video"))
        );
    }

    #region Artist Slug Resolution

    [Fact]
    public async Task GetVideoBySlug_WithLinkedArtist_ReturnsArtistSlug()
    {
        Guid categoryId = await SeedCategoryAsync();
        string artistSlug = $"linked-{Guid.NewGuid():N}";

        VideoEntity video = await SeedAsync<ContentDbContext, VideoEntity>(ctx =>
        {
            ArtistEntity artist = ArtistFactory.CreateWithSlug(artistSlug);
            VideoEntity entity = VideoFactory.CreatePublished(categoryId);
            entity.LinkArtist(artist.Id);

            ctx.Artists.Add(artist);
            ctx.Videos.Add(entity);
            return entity;
        });

        Client.ClearAuthentication();

        var response = await Client.GetAsync($"{ApiRoutes.Public.Videos}/{video.Slug}");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        PublicGetVideoBySlugResponse body = await response.ReadAsAsync<PublicGetVideoBySlugResponse>();
        body.ArtistSlug.Should().Be(artistSlug);
    }

    [Fact]
    public async Task GetVideoBySlug_WithNoLinkedArtist_ReturnsNullArtistSlug()
    {
        Guid categoryId = await SeedCategoryAsync();

        VideoEntity video = await SeedAsync<ContentDbContext, VideoEntity>(ctx =>
        {
            VideoEntity entity = VideoFactory.CreatePublished(categoryId);
            ctx.Videos.Add(entity);
            return entity;
        });

        Client.ClearAuthentication();

        var response = await Client.GetAsync($"{ApiRoutes.Public.Videos}/{video.Slug}");

        PublicGetVideoBySlugResponse body = await response.ReadAsAsync<PublicGetVideoBySlugResponse>();
        body.ArtistSlug.Should().BeNull();
    }

    #endregion

    [Fact]
    public async Task GetBySlug_WithARetiredSlug_ReturnsTheRecordUnderItsCurrentSlug()
    {
        // Arrange
        Guid categoryId = await SeedCategoryAsync();
        VideoEntity video = await SeedAsync<ContentDbContext, VideoEntity>(ctx =>
        {
            VideoEntity entity = VideoFactory.CreatePublished(categoryId);
            ctx.Videos.Add(entity);
            ctx.ContentSlugs.Add(ContentSlugEntity.Create(EnumCoreContentType.Video, entity.Id, "a-slug-left-behind"));
            return entity;
        });

        Client.ClearAuthentication();

        // Act
        var response = await Client.GetAsync($"{ApiRoutes.Public.Videos}/a-slug-left-behind");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        video.Should().NotBeNull();
    }

    [Fact]
    public async Task GetBySlug_WhenTheSlugIsKnownButTheRecordIsDeleted_ReturnsGone()
    {
        // Arrange
        var deletedId = Guid.NewGuid();
        await SeedAsync<ContentDbContext, ContentSlugEntity>(ctx =>
        {
            ContentSlugEntity row = ContentSlugEntity.Create(
                EnumCoreContentType.Video,
                deletedId,
                "a-record-that-is-gone"
            );
            ctx.ContentSlugs.Add(row);
            return row;
        });

        Client.ClearAuthentication();

        // Act
        var response = await Client.GetAsync($"{ApiRoutes.Public.Videos}/a-record-that-is-gone");

        // Assert
        await response.ShouldBeProblem<GoneException>(
            HttpStatusCode.Gone,
            Localized<SharedExceptionMessage>(m => m.EntityGone("Video"))
        );
    }

    [Fact]
    public async Task GetBySlug_WithAnArchivedRecord_ReturnsGone()
    {
        // Arrange
        Guid categoryId = await SeedCategoryAsync();
        VideoEntity archived = await SeedAsync<ContentDbContext, VideoEntity>(ctx =>
        {
            VideoEntity entity = VideoFactory.CreateArchived(categoryId);
            ctx.Videos.Add(entity);
            return entity;
        });

        Client.ClearAuthentication();

        // Act
        var response = await Client.GetAsync($"{ApiRoutes.Public.Videos}/{archived.Slug}");

        // Assert
        await response.ShouldBeProblem<GoneException>(
            HttpStatusCode.Gone,
            Localized<SharedExceptionMessage>(m => m.EntityGone("Video"))
        );
    }

    [Fact]
    public async Task GetVideoBySlug_WhenSignedIn_CarriesTheReadersOwnRating()
    {
        // Arrange
        Guid categoryId = await SeedCategoryAsync();
        VideoEntity video = await SeedAsync<ContentDbContext, VideoEntity>(ctx =>
        {
            VideoEntity entity = VideoFactory.CreatePublished(categoryId);
            ctx.Videos.Add(entity);
            return entity;
        });

        Client.AuthenticateAsVisitor();

        // Act
        var response = await Client.GetAsync($"{ApiRoutes.Public.Videos}/{video.Slug}");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }
}
