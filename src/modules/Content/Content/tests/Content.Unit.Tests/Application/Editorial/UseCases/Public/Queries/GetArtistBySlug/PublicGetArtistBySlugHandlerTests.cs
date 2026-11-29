using _116.BuildingBlocks.Application.Exceptions;
using _116.BuildingBlocks.Application.Pagination;
using _116.Content.Application.Editorial.Services;
using _116.Content.Application.Editorial.UseCases.Public.Queries.GetArtistBySlug;
using _116.Content.Application.Shared.Repositories;
using _116.Content.Domain.Entities;
using _116.Content.Domain.Enums;
using _116.Content.TestData;
using _116.Content.TestData.Factories;
using _116.Content.TestData.Mocks.Repositories;
using _116.Content.TestData.Mocks.Services;
using _116.Storage.Contracts.Application.Services;
using _116.Tests.TestData.Helpers;
using AwesomeAssertions;
using Moq;
using Xunit;

namespace _116.Content.Unit.Tests.Application.Editorial.UseCases.Public.Queries.GetArtistBySlug;

/// <summary>
/// Unit tests for <see cref="PublicGetArtistBySlugHandler"/>.
/// </summary>
public class PublicGetArtistBySlugHandlerTests : BaseContentHandlerTest
{
    private readonly Mock<IArtistRepository> _artistRepositoryMock;
    private readonly Mock<IContentSlugRepository> _contentSlugRepositoryMock = MockContentSlugRepository.Create();
    private readonly Mock<ILyricsRepository> _lyricsRepositoryMock;
    private readonly Mock<IVideoRepository> _videoRepositoryMock;
    private readonly PublicGetArtistBySlugHandler _handler;

    private static readonly Guid CategoryId = Guid.NewGuid();

    public PublicGetArtistBySlugHandlerTests()
    {
        _artistRepositoryMock = MockArtistRepository.Create();
        _lyricsRepositoryMock = MockLyricsRepository.Create();
        _videoRepositoryMock = MockVideoRepository.Create();
        Mock<IFileStorageService> fileStorageMock = MockFileStorageService.Create();
        _handler = new PublicGetArtistBySlugHandler(
            _artistRepositoryMock.Object,
            new ArtistDtoService(fileStorageMock.Object),
            new PublicArtistPageService(
                _lyricsRepositoryMock.Object,
                _videoRepositoryMock.Object,
                CreateLyricsDtoService(fileStorageMock.Object),
                new VideoDtoService(
                    Mapper,
                    fileStorageMock.Object,
                    _videoRepositoryMock.Object,
                    CreateContentLookupService()
                )
            ),
            _contentSlugRepositoryMock.Object
        );
    }

    [Fact]
    public async Task Handle_WhenArtistFoundBySlug_ShouldReturnArtistPage()
    {
        // Arrange
        ArtistEntity artist = ArtistFactory.CreateWithSlug("fally-ipupa");
        _artistRepositoryMock.SetupGetBySlug("fally-ipupa", artist);

        var query = new PublicGetArtistBySlugQuery(
            "fally-ipupa",
            new PaginatedRequest(0, 10),
            new PaginatedRequest(0, 10)
        );

        // Act
        PublicGetArtistBySlugResult result = await _handler.Handle(query, CancellationToken.None);

        // Assert
        result.Artist.Id.Should().Be(artist.Id);
        result.Artist.Slug.Should().Be("fally-ipupa");
    }

    [Fact]
    public async Task Handle_WhenArtistNotFound_ShouldThrowNotFoundException()
    {
        // Arrange
        _artistRepositoryMock.SetupGetBySlug("non-existent-slug", null);
        var query = new PublicGetArtistBySlugQuery(
            "non-existent-slug",
            new PaginatedRequest(0, 10),
            new PaginatedRequest(0, 10)
        );

        // Act
        Func<Task> act = async () => await _handler.Handle(query, CancellationToken.None);

        // Assert
        await act.Should().ThrowAsync<NotFoundException>();
    }

    [Fact]
    public async Task Handle_ShouldThreadPaginationToBothLyricsAndVideosCalls()
    {
        // Arrange
        ArtistEntity artist = ArtistFactory.CreateWithSlug("fally-ipupa");
        _artistRepositoryMock.SetupGetBySlug("fally-ipupa", artist);

        var query = new PublicGetArtistBySlugQuery(
            "fally-ipupa",
            new PaginatedRequest(2, 5),
            new PaginatedRequest(1, 20)
        );

        // Act
        await _handler.Handle(query, CancellationToken.None);

        // Assert
        _lyricsRepositoryMock.Verify(
            x => x.GetPublishedByArtistAsync(artist.Id, 3, 5, It.IsAny<CancellationToken>()),
            Times.Once
        );
        _videoRepositoryMock.Verify(
            x => x.GetPublishedByArtistAsync(artist.Id, 2, 20, It.IsAny<CancellationToken>()),
            Times.Once
        );
    }

    [Fact]
    public async Task Handle_ShouldReturnPaginatedLyricsAndVideos()
    {
        // Arrange
        ArtistEntity artist = ArtistFactory.CreateWithSlug("fally-ipupa");
        _artistRepositoryMock.SetupGetBySlug("fally-ipupa", artist);

        List<LyricsEntity> lyrics = LyricsFactory.CreateManyPublished(CategoryId, 2);
        List<VideoEntity> videos = VideoFactory.CreateManyPublished(CategoryId, 3);

        _lyricsRepositoryMock
            .Setup(x =>
                x.GetPublishedByArtistAsync(artist.Id, It.IsAny<int>(), It.IsAny<int>(), It.IsAny<CancellationToken>())
            )
            .ReturnsAsync((lyrics, 2));
        _videoRepositoryMock
            .Setup(x =>
                x.GetPublishedByArtistAsync(artist.Id, It.IsAny<int>(), It.IsAny<int>(), It.IsAny<CancellationToken>())
            )
            .ReturnsAsync((videos, 3));

        var query = new PublicGetArtistBySlugQuery(
            "fally-ipupa",
            new PaginatedRequest(0, 10),
            new PaginatedRequest(0, 10)
        );

        // Act
        PublicGetArtistBySlugResult result = await _handler.Handle(query, CancellationToken.None);

        // Assert
        result.Lyrics.Items.Should().HaveCount(2);
        result.Lyrics.Count.Should().Be(2);
        result.Videos.Items.Should().HaveCount(3);
        result.Videos.Count.Should().Be(3);
    }

    #region Zero-Content 404 Rule

    [Fact]
    public async Task Handle_WhenEveryTotalIsZero_ShouldThrowNotFound()
    {
        // Arrange
        ArtistEntity artist = ArtistFactory.CreateWithSlug("empty-artist");
        _artistRepositoryMock.SetupGetBySlug("empty-artist", artist);
        _artistRepositoryMock.SetupGetTotals(new ArtistTotals(0, 0, 0, 0, 0));

        var query = new PublicGetArtistBySlugQuery(
            "empty-artist",
            new PaginatedRequest(0, 10),
            new PaginatedRequest(0, 10)
        );

        // Act
        Func<Task> act = () => _handler.Handle(query, CancellationToken.None);

        // Assert
        await act.Should().ThrowAsync<NotFoundException>();
    }

    [Theory]
    [InlineData(1, 0, 0, 0, 0)]
    [InlineData(0, 1, 0, 0, 0)]
    [InlineData(0, 0, 1, 0, 0)]
    [InlineData(0, 0, 0, 1, 0)]
    [InlineData(0, 0, 0, 0, 1)]
    public async Task Handle_WhenAnySingleSurfaceHasContent_ShouldReturnProfile(
        int songs,
        int videos,
        int albums,
        int mixtapes,
        int news
    )
    {
        // Arrange
        ArtistEntity artist = ArtistFactory.CreateWithSlug("one-surface");
        _artistRepositoryMock.SetupGetBySlug("one-surface", artist);
        _artistRepositoryMock.SetupGetTotals(new ArtistTotals(songs, videos, albums, mixtapes, news));

        var query = new PublicGetArtistBySlugQuery(
            "one-surface",
            new PaginatedRequest(0, 10),
            new PaginatedRequest(0, 10)
        );

        // Act
        PublicGetArtistBySlugResult result = await _handler.Handle(query, CancellationToken.None);

        // Assert
        result.Totals.Should().Be(new ArtistTotalsDto(songs, videos, albums, mixtapes, news));
    }

    [Fact]
    public async Task Handle_ShouldExposeVerificationWithoutTheClaimingUser()
    {
        // Arrange
        ArtistEntity artist = ArtistFactory.CreateClaimed(Guid.NewGuid());
        _artistRepositoryMock.SetupGetBySlug(artist.Slug, artist);

        var query = new PublicGetArtistBySlugQuery(
            artist.Slug,
            new PaginatedRequest(0, 10),
            new PaginatedRequest(0, 10)
        );

        // Act
        PublicGetArtistBySlugResult result = await _handler.Handle(query, CancellationToken.None);

        // Assert — the derived flag ships; the claiming user's identity never does.
        result.Artist.IsVerified.Should().BeTrue();
        result.Artist.GetType().GetProperty(nameof(ArtistEntity.UserId)).Should().BeNull();
    }

    #endregion

    [Fact]
    public async Task Handle_WhenSlugIsKnownButTheProfileIsDeleted_ShouldThrowGoneException()
    {
        // Arrange
        var deletedId = Guid.NewGuid();
        const string retiredSlug = "a-deleted-profile";
        var query = new PublicGetArtistBySlugQuery(
            retiredSlug,
            new PaginatedRequest(0, 10),
            new PaginatedRequest(0, 10)
        );

        _artistRepositoryMock.SetupGetBySlug(retiredSlug, null);
        _artistRepositoryMock.SetupGetByIdAsync(deletedId, null);
        _contentSlugRepositoryMock.SetupResolves(EnumCoreContentType.Artist, retiredSlug, deletedId);

        // Act
        Func<Task> act = async () => await _handler.Handle(query, CancellationToken.None);

        // Assert
        await act.Should().ThrowAsync<GoneException>();
    }
}
