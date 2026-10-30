using _116.BuildingBlocks.Application.Exceptions;
using _116.Content.Application.Editorial.Services;
using _116.Content.Application.Editorial.UseCases.Public.Queries.GetVideoBySlug;
using _116.Content.Application.Shared.Errors;
using _116.Content.Application.Shared.Errors.Facade;
using _116.Content.Application.Shared.Repositories;
using _116.Content.Domain.Entities;
using _116.Content.Domain.Enums;
using _116.Content.TestData;
using _116.Content.TestData.Factories;
using _116.Content.TestData.Mocks.Repositories;
using _116.Content.TestData.Mocks.Services;
using _116.Storage.Contracts.Application.Services;
using _116.Tests.TestData.Constants;
using _116.Tests.TestData.Helpers;
using AwesomeAssertions;
using Moq;
using Xunit;

namespace _116.Content.Unit.Tests.Application.Editorial.UseCases.Public.Queries.GetVideoBySlug;

/// <summary>
/// Unit tests for <see cref="PublicGetVideoBySlugHandler"/>.
/// </summary>
public class PublicGetVideoBySlugHandlerTests : BaseContentHandlerTest
{
    private readonly Mock<IVideoRepository> _videoRepositoryMock;
    private readonly Mock<IContentSlugRepository> _contentSlugRepositoryMock = MockContentSlugRepository.Create();
    private readonly Mock<IFileStorageService> _fileStorageMock;
    private readonly Mock<IArtistRepository> _artistRepositoryMock;
    private readonly PublicGetVideoBySlugHandler _handler;

    private static readonly Guid CategoryId = Guid.NewGuid();

    public PublicGetVideoBySlugHandlerTests()
    {
        _videoRepositoryMock = MockVideoRepository.Create();
        _fileStorageMock = MockFileStorageService.Create();
        _artistRepositoryMock = MockArtistRepository.Create();
        _handler = new PublicGetVideoBySlugHandler(
            _videoRepositoryMock.Object,
            _artistRepositoryMock.Object,
            new VideoDtoService(
                Mapper,
                _fileStorageMock.Object,
                _videoRepositoryMock.Object,
                CreateContentLookupService()
            ),
            _contentSlugRepositoryMock.Object
        );
    }

    [Fact]
    public async Task Handle_WhenPublishedVideoExists_ShouldReturnVideoDetail()
    {
        // Arrange
        CategoryEntity category = CategoryFactory.Create(CategoryId);
        VideoEntity video = VideoFactory.CreateWithCategory(category);
        video.AttachYoutubeVideoUrl(TestConstants.Video.ValidYoutubeVideoUrl, TestConstants.Clock.Instant);
        video.MarkPendingReview();
        video.Approve();
        video.Publish(TestConstants.Clock.Instant);

        string slug = video.Slug;
        var query = new PublicGetVideoBySlugQuery(Slug: slug);

        _videoRepositoryMock.SetupGetBySlug(slug, video);

        // Act
        PublicGetVideoBySlugResult result = await _handler.Handle(query, CancellationToken.None);

        // Assert
        result.Video.Id.Should().Be(video.Id);
        result.Video.Slug.Should().Be(slug);
    }

    [Fact]
    public async Task Handle_WhenVideoHasNoLinkedArtist_ShouldReturnNullArtistSlug()
    {
        // Arrange
        CategoryEntity category = CategoryFactory.Create(CategoryId);
        VideoEntity video = VideoFactory.CreateWithCategory(category);
        video.AttachYoutubeVideoUrl(TestConstants.Video.ValidYoutubeVideoUrl, TestConstants.Clock.Instant);
        video.MarkPendingReview();
        video.Approve();
        video.Publish(TestConstants.Clock.Instant);

        _videoRepositoryMock.SetupGetBySlug(video.Slug, video);

        // Act
        PublicGetVideoBySlugResult result = await _handler.Handle(
            new PublicGetVideoBySlugQuery(Slug: video.Slug),
            CancellationToken.None
        );

        // Assert
        result.ArtistSlug.Should().BeNull();
    }

    [Fact]
    public async Task Handle_WhenVideoHasLinkedArtist_ShouldResolveArtistSlug()
    {
        // Arrange
        CategoryEntity category = CategoryFactory.Create(CategoryId);
        VideoEntity video = VideoFactory.CreateWithCategory(category);
        video.AttachYoutubeVideoUrl(TestConstants.Video.ValidYoutubeVideoUrl, TestConstants.Clock.Instant);
        video.MarkPendingReview();
        video.Approve();
        video.Publish(TestConstants.Clock.Instant);

        ArtistEntity artist = ArtistFactory.CreateWithSlug($"linked-{Guid.NewGuid():N}");
        video.LinkArtist(artist.Id);

        _videoRepositoryMock.SetupGetBySlug(video.Slug, video);
        _artistRepositoryMock.SetupGetByIdAsync(artist.Id, artist);

        // Act
        PublicGetVideoBySlugResult result = await _handler.Handle(
            new PublicGetVideoBySlugQuery(Slug: video.Slug),
            CancellationToken.None
        );

        // Assert
        result.ArtistSlug.Should().Be(artist.Slug);
    }

    [Fact]
    public async Task Handle_WhenVideoNotFound_ShouldThrowNotFoundException()
    {
        // Arrange
        string slug = TestConstants.Video.ValidSlug;
        var query = new PublicGetVideoBySlugQuery(Slug: slug);

        _videoRepositoryMock.SetupGetBySlug(slug, null);

        // Act
        Func<Task> act = async () => await _handler.Handle(query, CancellationToken.None);

        // Assert
        await act.Should().ThrowAsync<NotFoundException>();
    }

    [Fact]
    public async Task Handle_WhenVideoExistsButNotPublished_ShouldThrowNotFoundException()
    {
        // Arrange
        VideoEntity draftVideo = VideoFactory.Create(CategoryId);
        string slug = draftVideo.Slug;
        var query = new PublicGetVideoBySlugQuery(Slug: slug);

        _videoRepositoryMock.SetupGetBySlug(slug, draftVideo);

        // Act
        Func<Task> act = async () => await _handler.Handle(query, CancellationToken.None);

        // Assert
        await act.Should().ThrowAsync<NotFoundException>();
    }

    [Fact]
    public async Task Handle_WhenSlugWasRetired_ShouldResolveItThroughSlugHistory()
    {
        // Arrange
        VideoEntity video = VideoFactory.CreatePublished(CategoryId);
        const string retiredSlug = "the-old-slug";
        var query = new PublicGetVideoBySlugQuery(Slug: retiredSlug);

        _videoRepositoryMock.SetupGetBySlug(retiredSlug, null);
        _videoRepositoryMock.SetupGetByIdAsync(video.Id, video);
        _contentSlugRepositoryMock.SetupResolves(EnumCoreContentType.Video, retiredSlug, video.Id);

        // Act
        Func<Task> act = async () => await _handler.Handle(query, CancellationToken.None);

        // Assert
        await act.Should().NotThrowAsync();
    }

    [Fact]
    public async Task Handle_WhenSlugIsKnownButTheRecordIsDeleted_ShouldThrowGoneException()
    {
        // Arrange
        var deletedId = Guid.NewGuid();
        const string retiredSlug = "a-deleted-record";
        var query = new PublicGetVideoBySlugQuery(Slug: retiredSlug);

        _videoRepositoryMock.SetupGetBySlug(retiredSlug, null);
        _videoRepositoryMock.SetupGetByIdAsync(deletedId, null);
        _contentSlugRepositoryMock.SetupResolves(EnumCoreContentType.Video, retiredSlug, deletedId);

        // Act
        Func<Task> act = async () => await _handler.Handle(query, CancellationToken.None);

        // Assert
        await act.Should().ThrowAsync<GoneException>();
    }

    [Fact]
    public async Task Handle_WhenTheRecordIsArchived_ShouldThrowGoneException()
    {
        // Arrange
        VideoEntity video = VideoFactory.CreateArchived(CategoryId);
        string slug = video.Slug;
        var query = new PublicGetVideoBySlugQuery(Slug: slug);

        _videoRepositoryMock.SetupGetBySlug(slug, video);

        // Act
        Func<Task> act = async () => await _handler.Handle(query, CancellationToken.None);

        // Assert
        await act.Should().ThrowAsync<GoneException>();
    }
}
