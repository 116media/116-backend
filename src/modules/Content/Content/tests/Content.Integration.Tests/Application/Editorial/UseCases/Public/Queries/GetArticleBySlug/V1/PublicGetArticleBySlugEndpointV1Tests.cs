using _116.BuildingBlocks.Application.Exceptions;
using _116.BuildingBlocks.Application.Exceptions.Messages;
using _116.Content.Application.Editorial.UseCases.Public.Queries.GetArticleBySlug.V1;
using _116.Content.Domain.Entities;
using _116.Content.Domain.Enums;
using _116.Content.Infrastructure.Persistence;
using _116.Content.TestData.Factories;
using _116.Content.TestData.Factories.Helpers;
using _116.Identity.Application.Shared.Errors.Messages;

namespace _116.Content.Integration.Tests.Application.Editorial.UseCases.Public.Queries.GetArticleBySlug.V1;

/// <summary>
/// Integration tests for the PublicGetArticleBySlug endpoint.
/// </summary>
[Collection("Database")]
public class PublicGetArticleBySlugEndpointV1Tests(PostgresFixture db) : BaseApiTest(db)
{
    private async Task<Guid> SeedCategoryAsync() => await SeedAsync<ContentDbContext, Guid>(ContentSeeder.AddCategory);

    [Fact]
    public async Task GetArticleBySlug_WithPublishedArticle_ReturnsArticle()
    {
        Guid categoryId = await SeedCategoryAsync();
        ArticleEntity article = await SeedAsync<ContentDbContext, ArticleEntity>(ctx =>
        {
            ArticleEntity entity = ArticleFactory.CreatePublished(categoryId);
            ctx.Articles.Add(entity);
            return entity;
        });

        Client.ClearAuthentication();

        var response = await Client.GetAsync($"{ApiRoutes.Public.Articles}/{article.Slug}");

        response.StatusCode.Should().Be(HttpStatusCode.OK);

        PublicGetArticleBySlugResponse body = await response.ReadAsAsync<PublicGetArticleBySlugResponse>();
        body.Article.Id.Should().Be(article.Id);
        body.Article.Slug.Should().Be(article.Slug);
        body.Article.Title.Should().Be(article.Title);
    }

    [Fact]
    public async Task GetArticleBySlug_CarriesTheCategorySlug_SoTheBreadcrumbNeedsNoIdentifier()
    {
        (ArticleEntity article, CategoryEntity category) = await SeedAsync<
            ContentDbContext,
            (ArticleEntity, CategoryEntity)
        >(ctx =>
        {
            ContentTypeEntity contentType = ContentTypeFactory.Create();
            ctx.ContentTypes.Add(contentType);

            CategoryEntity seededCategory = CategoryFactory.Create(contentType.Id);
            ctx.Categories.Add(seededCategory);

            ArticleEntity entity = ArticleFactory.CreatePublished(seededCategory.Id);
            ctx.Articles.Add(entity);

            return (entity, seededCategory);
        });

        Client.ClearAuthentication();

        var response = await Client.GetAsync($"{ApiRoutes.Public.Articles}/{article.Slug}");

        response.StatusCode.Should().Be(HttpStatusCode.OK);

        PublicGetArticleBySlugResponse body = await response.ReadAsAsync<PublicGetArticleBySlugResponse>();
        body.Article.CategorySlug.Should().Be(category.Slug);
        body.Article.CategoryName.Should().Be(category.Name);
    }

    [Fact]
    public async Task GetArticleBySlug_WithDraftArticle_ReturnsNotFound()
    {
        Guid categoryId = await SeedCategoryAsync();
        ArticleEntity article = await SeedAsync<ContentDbContext, ArticleEntity>(ctx =>
        {
            ArticleEntity entity = ArticleFactory.Create(categoryId);
            ctx.Articles.Add(entity);
            return entity;
        });

        Client.ClearAuthentication();

        var response = await Client.GetAsync($"{ApiRoutes.Public.Articles}/{article.Slug}");

        await response.ShouldBeProblem<NotFoundException>(
            HttpStatusCode.NotFound,
            Localized<SharedExceptionMessage>(m => m.EntityNotFound("Article"))
        );
    }

    [Fact]
    public async Task GetArticleBySlug_WithNonExistent_ReturnsNotFound()
    {
        Client.ClearAuthentication();

        var response = await Client.GetAsync($"{ApiRoutes.Public.Articles}/non-existent-slug");

        await response.ShouldBeProblem<NotFoundException>(
            HttpStatusCode.NotFound,
            Localized<SharedExceptionMessage>(m => m.EntityNotFound("Article"))
        );
    }

    [Fact]
    public async Task GetArticleBySlug_WhenUserLikedAndBookmarked_ReturnsTrueFlags()
    {
        Guid categoryId = await SeedCategoryAsync();
        Guid userId = await SeedAuthenticatedUserAsync();
        ArticleEntity article = await SeedAsync<ContentDbContext, ArticleEntity>(ctx =>
        {
            ArticleEntity entity = ArticleFactory.CreatePublished(categoryId);
            ctx.Articles.Add(entity);
            ctx.ArticleLikes.Add(ArticleLikeFactory.Create(userId, entity.Id));
            ctx.ArticleBookmarks.Add(ArticleBookmarkFactory.Create(userId, entity.Id));
            return entity;
        });

        Client.AuthenticateAs(userId, "Visitor");

        var response = await Client.GetAsync($"{ApiRoutes.Public.Articles}/{article.Slug}");

        response.StatusCode.Should().Be(HttpStatusCode.OK);

        PublicGetArticleBySlugResponse body = await response.ReadAsAsync<PublicGetArticleBySlugResponse>();
        body.Article.IsLiked.Should().BeTrue();
        body.Article.IsBookmarked.Should().BeTrue();
    }

    [Fact]
    public async Task GetArticleBySlug_WhenAnonymous_ReturnsFalseFlags()
    {
        Guid categoryId = await SeedCategoryAsync();
        ArticleEntity article = await SeedAsync<ContentDbContext, ArticleEntity>(ctx =>
        {
            ArticleEntity entity = ArticleFactory.CreatePublished(categoryId);
            ctx.Articles.Add(entity);
            ctx.ArticleLikes.Add(ArticleLikeFactory.Create(Guid.NewGuid(), entity.Id));
            return entity;
        });

        Client.ClearAuthentication();

        var response = await Client.GetAsync($"{ApiRoutes.Public.Articles}/{article.Slug}");

        response.StatusCode.Should().Be(HttpStatusCode.OK);

        PublicGetArticleBySlugResponse body = await response.ReadAsAsync<PublicGetArticleBySlugResponse>();
        body.Article.IsLiked.Should().BeFalse();
        body.Article.IsBookmarked.Should().BeFalse();
    }

    [Fact]
    public async Task GetArticleBySlug_WhenDifferentUser_DoesNotLeakAnotherUsersState()
    {
        Guid categoryId = await SeedCategoryAsync();
        Guid likingUserId = Guid.NewGuid();
        Guid otherUserId = await SeedAuthenticatedUserAsync();
        ArticleEntity article = await SeedAsync<ContentDbContext, ArticleEntity>(ctx =>
        {
            ArticleEntity entity = ArticleFactory.CreatePublished(categoryId);
            ctx.Articles.Add(entity);
            ctx.ArticleLikes.Add(ArticleLikeFactory.Create(likingUserId, entity.Id));
            ctx.ArticleBookmarks.Add(ArticleBookmarkFactory.Create(likingUserId, entity.Id));
            return entity;
        });

        Client.AuthenticateAs(otherUserId, "Visitor");

        var response = await Client.GetAsync($"{ApiRoutes.Public.Articles}/{article.Slug}");

        response.StatusCode.Should().Be(HttpStatusCode.OK);

        PublicGetArticleBySlugResponse body = await response.ReadAsAsync<PublicGetArticleBySlugResponse>();
        body.Article.IsLiked.Should().BeFalse();
        body.Article.IsBookmarked.Should().BeFalse();
    }

    [Fact]
    public async Task GetArticleBySlug_WithAnUnparsableSubjectClaim_ReturnsUnauthorized()
    {
        Guid categoryId = await SeedCategoryAsync();
        ArticleEntity article = await SeedAsync<ContentDbContext, ArticleEntity>(ctx =>
        {
            ArticleEntity entity = ArticleFactory.CreatePublished(categoryId);
            ctx.Articles.Add(entity);
            return entity;
        });

        Client.AuthenticateWithMalformedUserId("Visitor");

        var response = await Client.GetAsync($"{ApiRoutes.Public.Articles}/{article.Slug}");

        await response.ShouldBeProblem<AuthenticationException>(
            HttpStatusCode.Unauthorized,
            Localized<AuthenticationErrorMessage>(m => m.InvalidUserAuthentication())
        );
    }

    [Fact]
    public async Task GetArticleBySlug_WithARetiredSlug_ReturnsTheArticleUnderItsCurrentSlug()
    {
        // Arrange
        Guid categoryId = await SeedCategoryAsync();
        ArticleEntity article = await SeedAsync<ContentDbContext, ArticleEntity>(ctx =>
        {
            ArticleEntity entity = ArticleFactory.CreatePublished(categoryId);
            ctx.Articles.Add(entity);
            ctx.ContentSlugs.Add(
                ContentSlugEntity.Create(EnumCoreContentType.Article, entity.Id, "a-slug-left-behind")
            );
            return entity;
        });

        Client.ClearAuthentication();

        // Act
        var response = await Client.GetAsync($"{ApiRoutes.Public.Articles}/a-slug-left-behind");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        PublicGetArticleBySlugResponse body = await response.ReadAsAsync<PublicGetArticleBySlugResponse>();
        body.Article.Id.Should().Be(article.Id);
        body.Article.Slug.Should().Be(article.Slug);
    }

    [Fact]
    public async Task GetArticleBySlug_WithAnArchivedArticle_ReturnsGone()
    {
        // Arrange
        Guid categoryId = await SeedCategoryAsync();
        ArticleEntity article = await SeedAsync<ContentDbContext, ArticleEntity>(ctx =>
        {
            ArticleEntity entity = ArticleFactory.CreateArchived(categoryId);
            ctx.Articles.Add(entity);
            return entity;
        });

        Client.ClearAuthentication();

        // Act
        var response = await Client.GetAsync($"{ApiRoutes.Public.Articles}/{article.Slug}");

        // Assert
        await response.ShouldBeProblem<GoneException>(
            HttpStatusCode.Gone,
            Localized<SharedExceptionMessage>(m => m.EntityGone("Article"))
        );
    }

    [Fact]
    public async Task GetArticleBySlug_WhenTheSlugIsKnownButTheArticleIsDeleted_ReturnsGone()
    {
        // Arrange
        var deletedId = Guid.NewGuid();
        await SeedAsync<ContentDbContext, ContentSlugEntity>(ctx =>
        {
            ContentSlugEntity row = ContentSlugEntity.Create(
                EnumCoreContentType.Article,
                deletedId,
                "an-article-that-is-gone"
            );
            ctx.ContentSlugs.Add(row);
            return row;
        });

        Client.ClearAuthentication();

        // Act
        var response = await Client.GetAsync($"{ApiRoutes.Public.Articles}/an-article-that-is-gone");

        // Assert
        await response.ShouldBeProblem<GoneException>(
            HttpStatusCode.Gone,
            Localized<SharedExceptionMessage>(m => m.EntityGone("Article"))
        );
    }
}
