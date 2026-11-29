using _116.BuildingBlocks.Application.Exceptions;
using _116.Content.Application.Shared.Errors.Messages;

namespace _116.Content.Application.Shared.Errors;

/// <summary>
/// ShortVideo domain error factory providing simple, readable exception creation.
/// Usage: ShortVideoErrors.NotFound(id) or ShortVideoErrors.AlreadyActive()
/// </summary>
public class ShortVideoErrors(ShortVideoErrorMessage i18n)
{
    /// <summary>
    /// Exposes the localized message provider for use in validator extensions.
    /// </summary>
    public ShortVideoErrorMessage Msg => i18n;

    /// <summary>
    /// Throws when a short video is not found by its identifier.
    /// </summary>
    public static NotFoundException NotFound(Guid id)
    {
        return new NotFoundException("ShortVideo", "id", keyValue: id);
    }

    /// <summary>
    /// Thrown when the record existed under this slug and has since been withdrawn, so the
    /// response is 410 rather than a redirect into a 404.
    /// </summary>
    /// <param name="id">The identifier the retired slug resolved to.</param>
    /// <returns>The gone exception, for the caller to throw.</returns>
    public static GoneException Gone(Guid id)
    {
        return new GoneException("ShortVideo", id);
    }

    /// <summary>
    /// Throws when a short video is already active.
    /// </summary>
    public ConflictException AlreadyActive()
    {
        return new ConflictException(i18n.AlreadyActive());
    }

    /// <summary>
    /// Throws when a short video is already inactive.
    /// </summary>
    public ConflictException AlreadyInactive()
    {
        return new ConflictException(i18n.AlreadyInactive());
    }

    /// <summary>
    /// Throws when a short video with the given slug already exists.
    /// </summary>
    public ConflictException SlugAlreadyExists(string slug)
    {
        return new ConflictException(i18n.SlugAlreadyExists(slug: slug));
    }
}
