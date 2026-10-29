using _116.BuildingBlocks.Application.CQRS;
using _116.BuildingBlocks.Application.Exceptions;
using _116.Content.Application.Editorial.Services;
using _116.Content.Application.Shared.Errors;
using _116.Content.Application.Shared.Repositories;
using _116.Content.Domain.Entities;
using _116.Content.Domain.Enums;

namespace _116.Content.Application.Editorial.UseCases.Public.Queries.GetArticleBySlug;

/// <summary>
/// Handles the <see cref="PublicGetArticleBySlugQuery" /> to serve a published article.
/// </summary>
/// <param name="articleRepository">Repository resolving the article.</param>
/// <param name="articleInteractionRepository">Repository resolving the reader's like and bookmark state.</param>
/// <param name="articleDtoService">Service assembling the public article detail.</param>
/// <param name="contentSlugRepository">Repository resolving slugs the article no longer uses.</param>
public class PublicGetArticleBySlugHandler(
    IArticleRepository articleRepository,
    IArticleInteractionRepository articleInteractionRepository,
    IArticleDtoService articleDtoService,
    IContentSlugRepository contentSlugRepository
) : IQueryHandler<PublicGetArticleBySlugQuery, PublicGetArticleBySlugResult>
{
    /// <inheritdoc />
    public async Task<PublicGetArticleBySlugResult> Handle(
        PublicGetArticleBySlugQuery query,
        CancellationToken cancellationToken = default
    )
    {
        ArticleEntity? article = await articleRepository.GetBySlugAsync(
            slug: query.Slug,
            cancellationToken: cancellationToken
        );

        article ??= await ResolveRetiredSlugAsync(slug: query.Slug, cancellationToken: cancellationToken);

        if (article is null)
        {
            throw ArticleErrors.NotFound(Guid.Empty);
        }

        if (article.Status == EnumContentStatus.Archived)
        {
            throw ArticleErrors.Gone(article.Id);
        }

        if (article.Status != EnumContentStatus.Published)
        {
            throw ArticleErrors.NotFound(Guid.Empty);
        }

        bool isLiked = false;
        bool isBookmarked = false;

        if (query.CurrentUserId is Guid userId)
        {
            isLiked = await articleInteractionRepository.HasLikedAsync(
                userId: userId,
                articleId: article.Id,
                cancellationToken: cancellationToken
            );
            isBookmarked = await articleInteractionRepository.HasBookmarkedAsync(
                userId: userId,
                articleId: article.Id,
                cancellationToken: cancellationToken
            );
        }

        var dto = await articleDtoService.CreatePublicDetailAsync(article, isLiked, isBookmarked, cancellationToken);
        return new PublicGetArticleBySlugResult(Article: dto);
    }

    /// <summary>
    /// Looks a slug the live table no longer carries up in the slug history, so a URL shared
    /// before a rename still reaches its article. Only runs on the path that would 404 anyway.
    /// </summary>
    /// <param name="slug">The slug from the incoming URL.</param>
    /// <param name="cancellationToken">Token to observe for cancellation requests.</param>
    /// <returns>The article the retired slug belongs to, or null when the slug was never used.</returns>
    /// <exception cref="GoneException">Thrown when the slug is known but its article is deleted.</exception>
    private async Task<ArticleEntity?> ResolveRetiredSlugAsync(string slug, CancellationToken cancellationToken)
    {
        Guid? contentId = await contentSlugRepository.ResolveAsync(
            contentType: EnumCoreContentType.Article,
            slug: slug,
            cancellationToken: cancellationToken
        );

        if (contentId is not { } id)
        {
            return null;
        }

        ArticleEntity? article = await articleRepository.GetByIdAsync(id: id, cancellationToken: cancellationToken);

        return article ?? throw ArticleErrors.Gone(id);
    }
}
