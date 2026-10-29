using _116.BuildingBlocks.Application.Exceptions;
using _116.Content.Application.Shared.Errors.Messages;

namespace _116.Content.Application.Shared.Errors;

/// <summary>
/// Video domain error factory providing simple, readable exception creation.
/// Usage: VideoErrors.NotFound(id) or VideoErrors.SlugAlreadyExists(slug)
/// </summary>
public class VideoErrors(VideoErrorMessage i18n)
{
    /// <summary>
    /// Exposes the localized message provider for use in validator extensions.
    /// </summary>
    public VideoErrorMessage Msg => i18n;

    /// <summary>
    /// Throws when a video is not found by its identifier.
    /// </summary>
    public static NotFoundException NotFound(Guid id)
    {
        return new NotFoundException("Video", "id", keyValue: id);
    }

    /// <summary>
    /// Thrown when the record existed under this slug and has since been withdrawn, so the
    /// response is 410 rather than a redirect into a 404.
    /// </summary>
    /// <param name="id">The identifier the retired slug resolved to.</param>
    /// <returns>The gone exception, for the caller to throw.</returns>
    public static GoneException Gone(Guid id)
    {
        return new GoneException("Video", id);
    }

    /// <summary>
    /// Throws when a video with the given slug already exists.
    /// </summary>
    public ConflictException SlugAlreadyExists(string slug)
    {
        return new ConflictException(i18n.SlugAlreadyExists(slug: slug));
    }

    /// <summary>
    /// Throws when a hard delete is attempted on a published or approved video.
    /// </summary>
    public BadRequestException CannotDeletePublishedVideo()
    {
        return new BadRequestException(i18n.CannotDeletePublishedVideo());
    }

    /// <summary>
    /// Throws when a video is already pending payment.
    /// </summary>
    public ConflictException AlreadySubmitted()
    {
        return new ConflictException(i18n.AlreadySubmitted());
    }

    /// <summary>
    /// Throws when a video is already pending review.
    /// </summary>
    public ConflictException AlreadyPendingReview()
    {
        return new ConflictException(i18n.AlreadyPendingReview());
    }

    /// <summary>
    /// Throws when a video is already approved.
    /// </summary>
    public ConflictException AlreadyApproved()
    {
        return new ConflictException(i18n.AlreadyApproved());
    }

    /// <summary>
    /// Throws when a video is already published.
    /// </summary>
    public ConflictException AlreadyPublished()
    {
        return new ConflictException(i18n.AlreadyPublished());
    }

    /// <summary>
    /// Throws when a video is already rejected.
    /// </summary>
    public ConflictException AlreadyRejected()
    {
        return new ConflictException(i18n.AlreadyRejected());
    }

    /// <summary>
    /// Throws when a video is already archived.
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
}
