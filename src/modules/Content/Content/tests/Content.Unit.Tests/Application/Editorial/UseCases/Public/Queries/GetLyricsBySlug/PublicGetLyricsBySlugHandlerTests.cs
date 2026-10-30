using _116.BuildingBlocks.Application.Exceptions;
using _116.Content.Application.Editorial.UseCases.Public.Queries.GetLyricsBySlug;
using _116.Content.Application.Shared.Repositories;
using _116.Content.Domain.Entities;
using _116.Content.Domain.Enums;
using _116.Content.TestData;
using _116.Content.TestData.Factories;
using _116.Content.TestData.Mocks.Repositories;
using _116.Content.TestData.Mocks.Services;
using _116.Identity.Contracts.Application.Services;
using _116.Identity.TestData.Mocks.Services;
using _116.Storage.Contracts.Application.Services;
using _116.Tests.TestData.Constants;
using _116.Tests.TestData.Helpers;
using AwesomeAssertions;
using Moq;
using Xunit;

namespace _116.Content.Unit.Tests.Application.Editorial.UseCases.Public.Queries.GetLyricsBySlug;

/// <summary>
/// Unit tests for <see cref="PublicGetLyricsBySlugHandler"/>.
/// </summary>
public class PublicGetLyricsBySlugHandlerTests : BaseContentHandlerTest
{
    private readonly Mock<ILyricsRepository> _lyricsRepositoryMock;
    private readonly Mock<IContentSlugRepository> _contentSlugRepositoryMock = MockContentSlugRepository.Create();
    private readonly Mock<IVideoRepository> _videoRepositoryMock;
    private readonly Mock<IArtistRepository> _artistRepositoryMock;
    private readonly Mock<IAlbumRepository> _albumRepositoryMock;
    private readonly Mock<IStreamingLinkRepository> _streamingLinkRepositoryMock;
    private readonly PublicGetLyricsBySlugHandler _handler;

    private static readonly Guid CategoryId = Guid.NewGuid();

    public PublicGetLyricsBySlugHandlerTests()
    {
        _lyricsRepositoryMock = MockLyricsRepository.Create();
        _videoRepositoryMock = MockVideoRepository.Create();
        _artistRepositoryMock = MockArtistRepository.Create();
        _albumRepositoryMock = MockAlbumRepository.Create();
        _streamingLinkRepositoryMock = MockStreamingLinkRepository.Create();
        Mock<IUserLookupService> userLookupMock = MockUserLookupService.Create();
        Mock<IFileStorageService> fileStorageMock = MockFileStorageService.Create();
        _handler = new PublicGetLyricsBySlugHandler(
            _lyricsRepositoryMock.Object,
            new PublicLyricsPageService(
                _videoRepositoryMock.Object,
                _artistRepositoryMock.Object,
                _albumRepositoryMock.Object,
                _streamingLinkRepositoryMock.Object,
                _lyricsRepositoryMock.Object
            ),
            CreateLyricsDtoService(fileStorageMock.Object, userLookupMock.Object),
            _contentSlugRepositoryMock.Object
        );
    }

    [Fact]
    public async Task Handle_WhenLyricsFoundBySlug_ShouldReturnLyrics()
    {
        // Arrange
        string slug = TestConstants.Lyrics.ValidSlug;
        LyricsEntity lyrics = LyricsFactory.CreateWithSlug(CategoryId, slug);
        lyrics.MarkPendingReview();
        lyrics.Approve();
        lyrics.Publish(TestConstants.Clock.Instant);
        var query = new PublicGetLyricsBySlugQuery(Slug: slug);

        _lyricsRepositoryMock.SetupGetBySlug(slug, lyrics);

        // Act
        PublicGetLyricsBySlugResult result = await _handler.Handle(query, CancellationToken.None);

        // Assert
        result.Lyrics.Slug.Should().Be(slug);
    }

    [Fact]
    public async Task Handle_WhenLyricsLinkedToExistingVideo_ShouldResolveVideoSlug()
    {
        // Arrange
        string slug = TestConstants.Lyrics.ValidSlug;
        Guid videoId = Guid.NewGuid();
        LyricsEntity lyrics = LyricsFactory.CreateForVideo(CategoryId, videoId);
        lyrics.MarkPendingReview();
        lyrics.Approve();
        lyrics.Publish(TestConstants.Clock.Instant);
        VideoEntity video = VideoFactory.CreateWithSlug(CategoryId, "linked-video-slug");
        var query = new PublicGetLyricsBySlugQuery(Slug: slug);

        _lyricsRepositoryMock.SetupGetBySlug(slug, lyrics);
        _videoRepositoryMock.SetupGetByIdAsync(videoId, video);

        // Act
        PublicGetLyricsBySlugResult result = await _handler.Handle(query, CancellationToken.None);

        // Assert
        result.VideoSlug.Should().Be("linked-video-slug");
    }

    [Fact]
    public async Task Handle_WhenLinkedVideoNoLongerExists_ShouldResolveNullVideoSlugWithoutThrowing()
    {
        // Arrange
        string slug = TestConstants.Lyrics.ValidSlug;
        Guid videoId = Guid.NewGuid();
        LyricsEntity lyrics = LyricsFactory.CreateForVideo(CategoryId, videoId);
        lyrics.MarkPendingReview();
        lyrics.Approve();
        lyrics.Publish(TestConstants.Clock.Instant);
        var query = new PublicGetLyricsBySlugQuery(Slug: slug);

        _lyricsRepositoryMock.SetupGetBySlug(slug, lyrics);
        _videoRepositoryMock.SetupGetByIdAsync(videoId, null);

        // Act
        PublicGetLyricsBySlugResult result = await _handler.Handle(query, CancellationToken.None);

        // Assert
        result.VideoSlug.Should().BeNull();
    }

    [Fact]
    public async Task Handle_WhenLyricsStandalone_ShouldResolveNullVideoSlug()
    {
        // Arrange
        string slug = TestConstants.Lyrics.ValidSlug;
        LyricsEntity lyrics = LyricsFactory.CreateWithSlug(CategoryId, slug);
        lyrics.MarkPendingReview();
        lyrics.Approve();
        lyrics.Publish(TestConstants.Clock.Instant);
        var query = new PublicGetLyricsBySlugQuery(Slug: slug);

        _lyricsRepositoryMock.SetupGetBySlug(slug, lyrics);

        // Act
        PublicGetLyricsBySlugResult result = await _handler.Handle(query, CancellationToken.None);

        // Assert
        result.VideoSlug.Should().BeNull();
    }

    [Fact]
    public async Task Handle_WhenLyricsLinkedToExistingArtist_ShouldResolveArtistSlug()
    {
        // Arrange
        string slug = TestConstants.Lyrics.ValidSlug;
        LyricsEntity lyrics = LyricsFactory.CreateWithSlug(CategoryId, slug);
        lyrics.MarkPendingReview();
        lyrics.Approve();
        lyrics.Publish(TestConstants.Clock.Instant);
        ArtistEntity artist = ArtistFactory.CreateWithSlug("linked-artist-slug");
        lyrics.LinkArtist(artist.Id);
        var query = new PublicGetLyricsBySlugQuery(Slug: slug);

        _lyricsRepositoryMock.SetupGetBySlug(slug, lyrics);
        _artistRepositoryMock.SetupGetByIdAsync(artist.Id, artist);

        // Act
        PublicGetLyricsBySlugResult result = await _handler.Handle(query, CancellationToken.None);

        // Assert
        result.ArtistSlug.Should().Be("linked-artist-slug");
    }

    [Fact]
    public async Task Handle_WhenLinkedArtistNoLongerExists_ShouldResolveNullArtistSlugWithoutThrowing()
    {
        // Arrange
        string slug = TestConstants.Lyrics.ValidSlug;
        LyricsEntity lyrics = LyricsFactory.CreateWithSlug(CategoryId, slug);
        lyrics.MarkPendingReview();
        lyrics.Approve();
        lyrics.Publish(TestConstants.Clock.Instant);
        Guid artistId = Guid.NewGuid();
        lyrics.LinkArtist(artistId);
        var query = new PublicGetLyricsBySlugQuery(Slug: slug);

        _lyricsRepositoryMock.SetupGetBySlug(slug, lyrics);
        _artistRepositoryMock.SetupGetByIdAsync(artistId, null);

        // Act
        PublicGetLyricsBySlugResult result = await _handler.Handle(query, CancellationToken.None);

        // Assert
        result.ArtistSlug.Should().BeNull();
    }

    [Fact]
    public async Task Handle_WhenLyricsHasNoLinkedArtist_ShouldResolveNullArtistSlug()
    {
        // Arrange
        string slug = TestConstants.Lyrics.ValidSlug;
        LyricsEntity lyrics = LyricsFactory.CreateWithSlug(CategoryId, slug);
        lyrics.MarkPendingReview();
        lyrics.Approve();
        lyrics.Publish(TestConstants.Clock.Instant);
        var query = new PublicGetLyricsBySlugQuery(Slug: slug);

        _lyricsRepositoryMock.SetupGetBySlug(slug, lyrics);

        // Act
        PublicGetLyricsBySlugResult result = await _handler.Handle(query, CancellationToken.None);

        // Assert
        result.ArtistSlug.Should().BeNull();
    }

    [Fact]
    public async Task Handle_WhenLyricsFoundBySlugButNotPublished_ShouldThrowNotFoundException()
    {
        // Arrange
        string slug = TestConstants.Lyrics.ValidSlug;
        LyricsEntity draftLyrics = LyricsFactory.CreateWithSlug(CategoryId, slug);
        var query = new PublicGetLyricsBySlugQuery(Slug: slug);

        _lyricsRepositoryMock.SetupGetBySlug(slug, draftLyrics);

        // Act
        Func<Task> act = async () => await _handler.Handle(query, CancellationToken.None);

        // Assert
        await act.Should().ThrowAsync<NotFoundException>();
    }

    [Fact]
    public async Task Handle_WhenNoLyricsMatchSlug_ShouldThrowNotFoundException()
    {
        // Arrange
        string slug = TestConstants.Lyrics.AnotherValidSlug;
        var query = new PublicGetLyricsBySlugQuery(Slug: slug);

        _lyricsRepositoryMock.SetupGetBySlug(slug, null);

        // Act
        Func<Task> act = async () => await _handler.Handle(query, CancellationToken.None);

        // Assert
        await act.Should().ThrowAsync<NotFoundException>();
    }

    [Fact]
    public async Task Handle_WhenLyricsLinkedToAlbum_ShouldReturnSiblingAlbumTracksExcludingSelf()
    {
        // Arrange
        string slug = TestConstants.Lyrics.ValidSlug;
        Guid albumId = Guid.NewGuid();
        LyricsEntity lyrics = LyricsFactory.CreateWithSlug(CategoryId, slug);
        lyrics.LinkAlbum(albumId);
        lyrics.MarkPendingReview();
        lyrics.Approve();
        lyrics.Publish(TestConstants.Clock.Instant);
        var query = new PublicGetLyricsBySlugQuery(Slug: slug);

        List<LyricsEntity> siblingTracks =
        [
            LyricsFactory.CreateWithSlug(CategoryId, "sibling-track-one"),
            LyricsFactory.CreateWithSlug(CategoryId, "sibling-track-two"),
        ];

        _lyricsRepositoryMock.SetupGetBySlug(slug, lyrics);
        _lyricsRepositoryMock.SetupGetPublishedByAlbumAsync(albumId, lyrics.Id, siblingTracks);

        // Act
        PublicGetLyricsBySlugResult result = await _handler.Handle(query, CancellationToken.None);

        // Assert
        result.AlbumTracks.Should().HaveCount(2);
        result.AlbumTracks.Should().NotContain(t => t.Slug == slug);
        result.AlbumTracks.Select(t => t.Slug).Should().Contain(["sibling-track-one", "sibling-track-two"]);
    }

    [Fact]
    public async Task Handle_WhenLyricsHasNoAlbum_ShouldReturnEmptyAlbumTracks()
    {
        // Arrange
        string slug = TestConstants.Lyrics.ValidSlug;
        LyricsEntity lyrics = LyricsFactory.CreateWithSlug(CategoryId, slug);
        lyrics.MarkPendingReview();
        lyrics.Approve();
        lyrics.Publish(TestConstants.Clock.Instant);
        var query = new PublicGetLyricsBySlugQuery(Slug: slug);

        _lyricsRepositoryMock.SetupGetBySlug(slug, lyrics);

        // Act
        PublicGetLyricsBySlugResult result = await _handler.Handle(query, CancellationToken.None);

        // Assert
        result.AlbumTracks.Should().BeEmpty();
    }

    [Fact]
    public async Task Handle_WhenLyricsLinkedToAlbum_ShouldReturnFiveStreamingLinks()
    {
        // Arrange
        string slug = TestConstants.Lyrics.ValidSlug;
        Guid albumId = Guid.NewGuid();
        LyricsEntity lyrics = LyricsFactory.CreateWithSlug(CategoryId, slug);
        lyrics.LinkAlbum(albumId);
        lyrics.MarkPendingReview();
        lyrics.Approve();
        lyrics.Publish(TestConstants.Clock.Instant);
        var query = new PublicGetLyricsBySlugQuery(Slug: slug);

        _lyricsRepositoryMock.SetupGetBySlug(slug, lyrics);

        // Act
        PublicGetLyricsBySlugResult result = await _handler.Handle(query, CancellationToken.None);

        // Assert
        result.StreamingLinks.Should().HaveCount(5);
    }

    [Fact]
    public async Task Handle_WhenLyricsStandalone_ShouldReturnFiveStreamingLinks()
    {
        // Arrange
        string slug = TestConstants.Lyrics.ValidSlug;
        LyricsEntity lyrics = LyricsFactory.CreateWithSlug(CategoryId, slug);
        lyrics.MarkPendingReview();
        lyrics.Approve();
        lyrics.Publish(TestConstants.Clock.Instant);
        var query = new PublicGetLyricsBySlugQuery(Slug: slug);

        _lyricsRepositoryMock.SetupGetBySlug(slug, lyrics);

        // Act
        PublicGetLyricsBySlugResult result = await _handler.Handle(query, CancellationToken.None);

        // Assert
        result.StreamingLinks.Should().HaveCount(5);
    }

    [Fact]
    public async Task Handle_WhenCuratedStreamingLinkExistsForStandaloneSingle_ShouldPreferCuratedOverGenerated()
    {
        // Arrange
        string slug = TestConstants.Lyrics.ValidSlug;
        LyricsEntity lyrics = LyricsFactory.CreateWithSlug(CategoryId, slug);
        lyrics.MarkPendingReview();
        lyrics.Approve();
        lyrics.Publish(TestConstants.Clock.Instant);
        var query = new PublicGetLyricsBySlugQuery(Slug: slug);
        const string curatedUrl = "https://open.spotify.com/track/curated-abc123";

        _lyricsRepositoryMock.SetupGetBySlug(slug, lyrics);
        _streamingLinkRepositoryMock.SetupGetByLyricsAsync(
            lyrics.Id,
            new Dictionary<EnumStreamingPlatform, string> { [EnumStreamingPlatform.Spotify] = curatedUrl }
        );

        // Act
        PublicGetLyricsBySlugResult result = await _handler.Handle(query, CancellationToken.None);

        // Assert
        result.StreamingLinks.Single(l => l.Platform == "Spotify").Url.Should().Be(curatedUrl);
    }

    [Fact]
    public async Task Handle_WhenCurrentUserHasLiked_ShouldReturnIsLikedTrue()
    {
        // Arrange
        string slug = TestConstants.Lyrics.ValidSlug;
        LyricsEntity lyrics = LyricsFactory.CreateWithSlug(CategoryId, slug);
        lyrics.MarkPendingReview();
        lyrics.Approve();
        lyrics.Publish(TestConstants.Clock.Instant);
        Guid currentUserId = Guid.NewGuid();
        var query = new PublicGetLyricsBySlugQuery(Slug: slug, CurrentUserId: currentUserId);

        _lyricsRepositoryMock.SetupGetBySlug(slug, lyrics);
        _lyricsRepositoryMock.SetupHasLikedAsync(currentUserId, lyrics.Id, result: true);

        // Act
        PublicGetLyricsBySlugResult result = await _handler.Handle(query, CancellationToken.None);

        // Assert
        result.Lyrics.IsLiked.Should().BeTrue();
    }

    [Fact]
    public async Task Handle_WhenCurrentUserHasNotLiked_ShouldReturnIsLikedFalse()
    {
        // Arrange
        string slug = TestConstants.Lyrics.ValidSlug;
        LyricsEntity lyrics = LyricsFactory.CreateWithSlug(CategoryId, slug);
        lyrics.MarkPendingReview();
        lyrics.Approve();
        lyrics.Publish(TestConstants.Clock.Instant);
        Guid currentUserId = Guid.NewGuid();
        var query = new PublicGetLyricsBySlugQuery(Slug: slug, CurrentUserId: currentUserId);

        _lyricsRepositoryMock.SetupGetBySlug(slug, lyrics);
        _lyricsRepositoryMock.SetupHasLikedAsync(currentUserId, lyrics.Id, result: false);

        // Act
        PublicGetLyricsBySlugResult result = await _handler.Handle(query, CancellationToken.None);

        // Assert
        result.Lyrics.IsLiked.Should().BeFalse();
    }

    [Fact]
    public async Task Handle_WhenAnonymous_ShouldReturnIsLikedFalse()
    {
        // Arrange
        string slug = TestConstants.Lyrics.ValidSlug;
        LyricsEntity lyrics = LyricsFactory.CreateWithSlug(CategoryId, slug);
        lyrics.MarkPendingReview();
        lyrics.Approve();
        lyrics.Publish(TestConstants.Clock.Instant);
        var query = new PublicGetLyricsBySlugQuery(Slug: slug, CurrentUserId: null);

        _lyricsRepositoryMock.SetupGetBySlug(slug, lyrics);

        // Act
        PublicGetLyricsBySlugResult result = await _handler.Handle(query, CancellationToken.None);

        // Assert
        result.Lyrics.IsLiked.Should().BeFalse();
        _lyricsRepositoryMock.VerifyHasLikedNotCalled();
    }

    [Fact]
    public async Task Handle_ShouldPassThroughViewLikeAndShareCounts()
    {
        // Arrange
        string slug = TestConstants.Lyrics.ValidSlug;
        LyricsEntity lyrics = LyricsFactory.CreateWithSlug(CategoryId, slug);
        lyrics.MarkPendingReview();
        lyrics.Approve();
        lyrics.Publish(TestConstants.Clock.Instant);
        lyrics.WithViewCount(2);
        lyrics.WithLikeCount(1);
        lyrics.WithShareCount(3);
        var query = new PublicGetLyricsBySlugQuery(Slug: slug);

        _lyricsRepositoryMock.SetupGetBySlug(slug, lyrics);

        // Act
        PublicGetLyricsBySlugResult result = await _handler.Handle(query, CancellationToken.None);

        // Assert
        result.Lyrics.ViewCount.Should().Be(2);
        result.Lyrics.LikeCount.Should().Be(1);
        result.Lyrics.ShareCount.Should().Be(3);
    }

    [Fact]
    public async Task Handle_WhenSlugWasRetired_ShouldResolveItThroughSlugHistory()
    {
        // Arrange
        LyricsEntity lyrics = LyricsFactory.CreatePublished(CategoryId);
        const string retiredSlug = "the-old-slug";
        var query = new PublicGetLyricsBySlugQuery(Slug: retiredSlug);

        _lyricsRepositoryMock.SetupGetBySlug(retiredSlug, null);
        _lyricsRepositoryMock.SetupGetByIdAsync(lyrics.Id, lyrics);
        _contentSlugRepositoryMock.SetupResolves(EnumCoreContentType.Lyrics, retiredSlug, lyrics.Id);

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
        var query = new PublicGetLyricsBySlugQuery(Slug: retiredSlug);

        _lyricsRepositoryMock.SetupGetBySlug(retiredSlug, null);
        _lyricsRepositoryMock.SetupGetByIdAsync(deletedId, null);
        _contentSlugRepositoryMock.SetupResolves(EnumCoreContentType.Lyrics, retiredSlug, deletedId);

        // Act
        Func<Task> act = async () => await _handler.Handle(query, CancellationToken.None);

        // Assert
        await act.Should().ThrowAsync<GoneException>();
    }

    [Fact]
    public async Task Handle_WhenTheRecordIsArchived_ShouldThrowGoneException()
    {
        // Arrange
        LyricsEntity lyrics = LyricsFactory.CreateArchived(CategoryId);
        string slug = lyrics.Slug;
        var query = new PublicGetLyricsBySlugQuery(Slug: slug);

        _lyricsRepositoryMock.SetupGetBySlug(slug, lyrics);

        // Act
        Func<Task> act = async () => await _handler.Handle(query, CancellationToken.None);

        // Assert
        await act.Should().ThrowAsync<GoneException>();
    }
}
