using _116.Content.Application.Editorial.UseCases.Admin.Commands.CreateArticle.Contracts;
using _116.Content.Application.Shared.Helpers;
using _116.Content.Application.Shared.Repositories;
using _116.Content.Domain.Entities;
using _116.Content.Domain.Enums;

namespace _116.Content.Application.Editorial.UseCases.Admin.Commands.CreateArticle;

/// <summary>
/// Resolves and applies an article creation for the admin create-article use case.
/// </summary>
/// <param name="categoryRepository">Repository validating the category.</param>
/// <param name="articleRepository">Repository checking the slug and staging the article.</param>
public class AdminCreateArticleService(
    ICategoryRepository categoryRepository,
    IArticleRepository articleRepository,
    IContentSlugRepository contentSlugRepository
) : IAdminCreateArticleService
{
    /// <inheritdoc />
    public async Task<ArticleEntity> CreateAsync(AdminCreateArticleCommand command, CancellationToken cancellationToken)
    {
        await categoryRepository.GetByIdOrThrowAsync(id: command.CategoryId, cancellationToken: cancellationToken);

        string slug = await SlugHelper.ToAvailableSlugAsync(
            name: command.Title,
            isTakenAsync: (candidate, ct) =>
                contentSlugRepository.IsTakenAsync(
                    contentType: EnumCoreContentType.Article,
                    slug: candidate,
                    cancellationToken: ct
                ),
            unique: true,
            cancellationToken: cancellationToken
        );

        ArticleEntity article = command.CustomerId.HasValue
            ? ArticleEntity.CreatePaid(
                id: Guid.NewGuid(),
                customerId: command.CustomerId.Value,
                orderItemId: command.OrderItemId!.Value,
                categoryId: command.CategoryId,
                title: command.Title,
                slug: slug,
                authorId: command.AuthorId
            )
            : ArticleEntity.CreateFree(
                id: Guid.NewGuid(),
                categoryId: command.CategoryId,
                title: command.Title,
                slug: slug,
                authorId: command.AuthorId
            );

        await articleRepository.AddAsync(article: article, cancellationToken: cancellationToken);

        await contentSlugRepository.RecordAsync(
            contentType: EnumCoreContentType.Article,
            contentId: article.Id,
            slug: slug,
            cancellationToken: cancellationToken
        );

        return article;
    }
}
