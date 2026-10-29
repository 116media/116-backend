using _116.BuildingBlocks.Application.Exceptions;
using _116.Content.Application.Editorial.UseCases.Public.Queries.GetArticleBySlug;
using _116.Content.Application.Shared.Repositories;
using _116.Content.Domain.Entities;
using _116.Content.Domain.Enums;
using _116.Content.TestData;
using _116.Content.TestData.Factories;
using _116.Content.TestData.Mocks.Repositories;
using _116.Content.TestData.Mocks.Services;
using _116.Storage.Contracts.Application.DTOs;
using _116.Storage.Contracts.Application.Services;
using _116.Storage.TestData.Factories;
using _116.Tests.TestData.Constants;
using _116.Tests.TestData.Helpers;
using AwesomeAssertions;
using Moq;
using Xunit;

namespace _116.Content.Unit.Tests.Application.Editorial.UseCases.Public.Queries.GetArticleBySlug;

/// <summary>
/// Unit tests for <see cref="PublicGetArticleBySlugHandler"/>.
/// </summary>
public class PublicGetArticleBySlugHandlerTests : BaseContentHandlerTest
{
    private readonly Mock<IArticleRepository> _articleRepositoryMock;
    private readonly Mock<IContentSlugRepository> _contentSlugRepositoryMock = MockContentSlugRepository.Create();
    private readonly Mock<IArticleInteractionRepository> _articleInteractionRepositoryMock;
    private readonly Mock<IFileStorageService> _fileStorageMock;
    private readonly PublicGetArticleBySlugHandler _handler;

    private static readonly Guid CategoryId = Guid.NewGuid();

    public PublicGetArticleBySlugHandlerTests()
    {
        _articleRepositoryMock = MockArticleRepository.Create();
        _articleInteractionRepositoryMock = MockArticleInteractionRepository.Create();
        _fileStorageMock = MockFileStorageService.Create();
        FileReferenceDto coverFile = FileReferenceDtoFactory.CreateImage();
        _fileStorageMock.SetupResolve(coverFile);
        _handler = new PublicGetArticleBySlugHandler(
            _articleRepositoryMock.Object,
            _articleInteractionRepositoryMock.Object,
            CreateArticleDtoService(_fileStorageMock.Object),
            _contentSlugRepositoryMock.Object
        );
    }

    [Fact]
    public async Task Handle_WhenPublishedArticleExists_ShouldReturnArticleDetail()
    {
        // Arrange
        ArticleEntity article = ArticleFactory.CreatePublished(CategoryId);
        string slug = article.Slug;
        var query = new PublicGetArticleBySlugQuery(Slug: slug);

        _articleRepositoryMock.SetupGetBySlug(slug, article);

        // Act
        PublicGetArticleBySlugResult result = await _handler.Handle(query, CancellationToken.None);

        // Assert
        result.Article.Id.Should().Be(article.Id);
    }

    [Fact]
    public async Task Handle_WhenArticleNotFound_ShouldThrowNotFoundException()
    {
        // Arrange
        string slug = TestConstants.Article.ValidSlug;
        var query = new PublicGetArticleBySlugQuery(Slug: slug);

        _articleRepositoryMock.SetupGetBySlug(slug, null);

        // Act
        Func<Task> act = async () => await _handler.Handle(query, CancellationToken.None);

        // Assert
        await act.Should().ThrowAsync<NotFoundException>();
    }

    [Fact]
    public async Task Handle_WhenArticleExistsButNotPublished_ShouldThrowNotFoundException()
    {
        // Arrange
        ArticleEntity draftArticle = ArticleFactory.Create(CategoryId); // Draft status
        string slug = draftArticle.Slug;
        var query = new PublicGetArticleBySlugQuery(Slug: slug);

        _articleRepositoryMock.SetupGetBySlug(slug, draftArticle);

        // Act
        Func<Task> act = async () => await _handler.Handle(query, CancellationToken.None);

        // Assert
        await act.Should().ThrowAsync<NotFoundException>();
    }

    [Fact]
    public async Task Handle_WhenAnonymous_ShouldReturnFalseFlagsAndSkipExistenceChecks()
    {
        // Arrange
        ArticleEntity article = ArticleFactory.CreatePublished(CategoryId);
        var query = new PublicGetArticleBySlugQuery(Slug: article.Slug, CurrentUserId: null);

        _articleRepositoryMock.SetupGetBySlug(article.Slug, article);

        // Act
        PublicGetArticleBySlugResult result = await _handler.Handle(query, CancellationToken.None);

        // Assert
        result.Article.IsLiked.Should().BeFalse();
        result.Article.IsBookmarked.Should().BeFalse();
        _articleInteractionRepositoryMock.VerifyExistenceChecksNotCalled();
    }

    [Fact]
    public async Task Handle_WhenUserLikedAndBookmarked_ShouldReturnTrueFlags()
    {
        // Arrange
        ArticleEntity article = ArticleFactory.CreatePublished(CategoryId);
        var userId = Guid.NewGuid();
        var query = new PublicGetArticleBySlugQuery(Slug: article.Slug, CurrentUserId: userId);

        _articleRepositoryMock.SetupGetBySlug(article.Slug, article);
        _articleInteractionRepositoryMock.SetupHasLikedAsync(userId, article.Id, result: true);
        _articleInteractionRepositoryMock.SetupHasBookmarkedAsync(userId, article.Id, result: true);

        // Act
        PublicGetArticleBySlugResult result = await _handler.Handle(query, CancellationToken.None);

        // Assert
        result.Article.IsLiked.Should().BeTrue();
        result.Article.IsBookmarked.Should().BeTrue();
    }

    [Fact]
    public async Task Handle_WhenUserLikedButNotBookmarked_ShouldReflectEachFlagIndependently()
    {
        // Arrange
        ArticleEntity article = ArticleFactory.CreatePublished(CategoryId);
        var userId = Guid.NewGuid();
        var query = new PublicGetArticleBySlugQuery(Slug: article.Slug, CurrentUserId: userId);

        _articleRepositoryMock.SetupGetBySlug(article.Slug, article);
        _articleInteractionRepositoryMock.SetupHasLikedAsync(userId, article.Id, result: true);
        _articleInteractionRepositoryMock.SetupHasBookmarkedAsync(userId, article.Id, result: false);

        // Act
        PublicGetArticleBySlugResult result = await _handler.Handle(query, CancellationToken.None);

        // Assert
        result.Article.IsLiked.Should().BeTrue();
        result.Article.IsBookmarked.Should().BeFalse();
    }

    [Fact]
    public async Task Handle_WhenSlugWasRetired_ShouldResolveItThroughSlugHistory()
    {
        // Arrange — the URL a reader shared before the article was renamed
        ArticleEntity article = ArticleFactory.CreatePublished(CategoryId);
        const string retiredSlug = "the-old-slug";
        var query = new PublicGetArticleBySlugQuery(Slug: retiredSlug);

        _articleRepositoryMock.SetupGetBySlug(retiredSlug, null);
        _articleRepositoryMock.SetupGetByIdAsync(article.Id, article);
        _contentSlugRepositoryMock.SetupResolves(EnumCoreContentType.Article, retiredSlug, article.Id);

        // Act
        PublicGetArticleBySlugResult result = await _handler.Handle(query, CancellationToken.None);

        // Assert — the caller gets the article back carrying its current slug, which is what the
        // public route compares against to decide whether to redirect
        result.Article.Slug.Should().Be(article.Slug.Value);
    }

    [Fact]
    public async Task Handle_WhenArticleIsArchived_ShouldThrowGoneException()
    {
        // Arrange
        ArticleEntity article = ArticleFactory.CreateArchived(CategoryId);
        string slug = article.Slug;
        var query = new PublicGetArticleBySlugQuery(Slug: slug);

        _articleRepositoryMock.SetupGetBySlug(slug, article);

        // Act
        Func<Task> act = async () => await _handler.Handle(query, CancellationToken.None);

        // Assert — withdrawn content answers 410 so crawlers drop it rather than keep retrying
        await act.Should().ThrowAsync<GoneException>();
    }

    [Fact]
    public async Task Handle_WhenSlugIsKnownButTheArticleIsDeleted_ShouldThrowGoneException()
    {
        // Arrange
        var deletedId = Guid.NewGuid();
        const string retiredSlug = "a-deleted-article";
        var query = new PublicGetArticleBySlugQuery(Slug: retiredSlug);

        _articleRepositoryMock.SetupGetBySlug(retiredSlug, null);
        _articleRepositoryMock.SetupGetByIdAsync(deletedId, null);
        _contentSlugRepositoryMock.SetupResolves(EnumCoreContentType.Article, retiredSlug, deletedId);

        // Act
        Func<Task> act = async () => await _handler.Handle(query, CancellationToken.None);

        // Assert — history outlives the row, so a deleted article is told apart from a typo
        await act.Should().ThrowAsync<GoneException>();
    }

    [Fact]
    public async Task Handle_WhenSlugWasNeverUsed_ShouldThrowNotFoundException()
    {
        // Arrange
        const string unknownSlug = "never-existed";
        var query = new PublicGetArticleBySlugQuery(Slug: unknownSlug);

        _articleRepositoryMock.SetupGetBySlug(unknownSlug, null);

        // Act
        Func<Task> act = async () => await _handler.Handle(query, CancellationToken.None);

        // Assert
        await act.Should().ThrowAsync<NotFoundException>();
    }
}
