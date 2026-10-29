using System.Text.RegularExpressions;
using _116.Content.Application.Editorial.UseCases.Admin.Commands.UpdateArticle.Contracts;
using _116.Content.Application.Shared.Helpers;
using _116.Content.Application.Shared.Repositories;
using _116.Content.Domain.Entities;
using _116.Content.Domain.Enums;

namespace _116.Content.Application.Editorial.UseCases.Admin.Commands.UpdateArticle;

/// <summary>
/// Resolves and applies an article update for the admin update-article use case.
/// </summary>
/// <param name="categoryRepository">Repository validating the category.</param>
/// <param name="articleRepository">Repository loading the article and checking the slug.</param>
public partial class AdminUpdateArticleService(
    ICategoryRepository categoryRepository,
    IArticleRepository articleRepository,
    IContentSlugRepository contentSlugRepository
) : IAdminUpdateArticleService
{
    private static readonly Regex CloudinaryUrlRegex = MyRegex();

    /// <inheritdoc />
    public async Task<ArticleEntity> UpdateAsync(AdminUpdateArticleCommand command, CancellationToken cancellationToken)
    {
        Guid id = Guid.Parse(command.Id);
        ArticleEntity article = await articleRepository.GetByIdOrThrowAsync(
            id: id,
            cancellationToken: cancellationToken
        );
        await categoryRepository.GetByIdOrThrowAsync(id: command.CategoryId, cancellationToken: cancellationToken);

        HashSet<string> newBodyUrls = CloudinaryUrlRegex
            .Matches(command.Body)
            .Select(m => m.Value)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        List<string> orphanedStorageKeys = article
            .Images.Where(img => img.ImageType == EnumArticleImageType.Body && !newBodyUrls.Contains(img.Url))
            .Select(img => img.StorageKey)
            .ToList();

        article.ReviseCategory(categoryId: command.CategoryId);
        article.ReviseTitle(title: command.Title);
        await ApplyRenamedSlugAsync(article: article, title: command.Title, cancellationToken: cancellationToken);

        article.ReviseBody(
            headline: command.Headline,
            body: command.Body,
            orphanedBodyImageStorageKeys: orphanedStorageKeys
        );
        article.AssignCommission(
            customerId: command.CustomerId,
            orderItemId: command.OrderItemId,
            socialBoost: command.SocialBoost
        );
        article.ReviseSeo(metaTitle: command.MetaTitle, metaDescription: command.MetaDescription);

        return article;
    }

    [GeneratedRegex(
        @"https?://res\.cloudinary\.com/[^\s""'<>]+",
        RegexOptions.IgnoreCase | RegexOptions.Compiled,
        "en-RW"
    )]
    private static partial Regex MyRegex();

    /// <summary>
    /// Moves the article to a slug built from its new title, keeping the old one resolving. Compares
    /// the base rather than the whole slug, so a save that does not change the title is not a rename.
    /// </summary>
    /// <param name="article">The article being updated.</param>
    /// <param name="title">The title the slug should follow.</param>
    /// <param name="cancellationToken">Token to observe for cancellation requests.</param>
    private async Task ApplyRenamedSlugAsync(ArticleEntity article, string title, CancellationToken cancellationToken)
    {
        if (SlugHelper.BaseOf(article.Slug.Value) == SlugHelper.ToSlug(title))
        {
            return;
        }

        string slug = await SlugHelper.ToAvailableSlugAsync(
            name: title,
            isTakenAsync: (candidate, ct) =>
                contentSlugRepository.IsTakenAsync(
                    contentType: EnumCoreContentType.Article,
                    slug: candidate,
                    cancellationToken: ct
                ),
            unique: true,
            cancellationToken: cancellationToken
        );

        article.ReviseSlug(slug: slug);

        await contentSlugRepository.RecordAsync(
            contentType: EnumCoreContentType.Article,
            contentId: article.Id,
            slug: slug,
            cancellationToken: cancellationToken
        );
    }
}
