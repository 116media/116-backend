using _116.BuildingBlocks.Application.Exceptions;
using _116.Content.Application.Shared.Errors.Messages;

namespace _116.Content.Application.Shared.Errors;

/// <summary>
/// Article domain error factory providing simple, readable exception creation.
/// Usage: ArticleErrors.NotFound(id) or ArticleErrors.SlugAlreadyExists(slug)
/// </summary>
public class ArticleErrors(ArticleErrorMessage i18n)
{
    /// <summary>
    /// Exposes the localized message provider for use in validator extensions.
    /// </summary>
    public ArticleErrorMessage Msg => i18n;

    /// <summary>
    /// Throws when an article is not found by its identifier.
    /// </summary>
    public static NotFoundException NotFound(Guid id)
    {
        return new NotFoundException("Article", "id", keyValue: id);
    }

    /// <summary>
    /// Thrown when the record existed under this slug and has since been withdrawn, so the
    /// response is 410 rather than a redirect into a 404.
    /// </summary>
    /// <param name="id">The identifier the retired slug resolved to.</param>
    /// <returns>The gone exception, for the caller to throw.</returns>
    public static GoneException Gone(Guid id)
    {
        return new GoneException("Article", id);
    }

    /// <summary>
    /// Throws when an article with the given slug already exists.
    /// </summary>
    public ConflictException SlugAlreadyExists(string slug)
    {
        return new ConflictException(i18n.SlugAlreadyExists(slug: slug));
    }

    /// <summary>
    /// Throws when an article is already pending payment.
    /// </summary>
    public ConflictException AlreadySubmitted()
    {
        return new ConflictException(i18n.AlreadySubmitted());
    }

    /// <summary>
    /// Throws when an article is already pending review.
    /// </summary>
    public ConflictException AlreadyPendingReview()
    {
        return new ConflictException(i18n.AlreadyPendingReview());
    }

    /// <summary>
    /// Throws when an article is already approved.
    /// </summary>
    public ConflictException AlreadyApproved()
    {
        return new ConflictException(i18n.AlreadyApproved());
    }

    /// <summary>
    /// Throws when an article is already published.
    /// </summary>
    public ConflictException AlreadyPublished()
    {
        return new ConflictException(i18n.AlreadyPublished());
    }

    /// <summary>
    /// Throws when an article is already rejected.
    /// </summary>
    public ConflictException AlreadyRejected()
    {
        return new ConflictException(i18n.AlreadyRejected());
    }

    /// <summary>
    /// Throws when an article is already archived.
    /// </summary>
    public ConflictException AlreadyArchived()
    {
        return new ConflictException(i18n.AlreadyArchived());
    }

    /// <summary>
    /// Throws when an invalid status transition is attempted.
    /// </summary>
    public BadRequestException InvalidStatusTransition(string from, string to)
    {
        return new BadRequestException(i18n.InvalidStatusTransition(from: from, to: to));
    }

    /// <summary>
    /// Throws when a hard delete is attempted on a published or approved article.
    /// </summary>
    public BadRequestException CannotDeletePublishedArticle()
    {
        return new BadRequestException(i18n.CannotDeletePublishedArticle());
    }
}
