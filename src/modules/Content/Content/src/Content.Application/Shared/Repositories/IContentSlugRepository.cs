using _116.Content.Domain.Entities;
using _116.Content.Domain.Enums;

namespace _116.Content.Application.Shared.Repositories;

/// <summary>
/// Reads and writes the slug history every piece of content accumulates, so a retired URL keeps
/// resolving and a retired slug can never be claimed by something else.
/// </summary>
public interface IContentSlugRepository
{
    /// <summary>
    /// Resolves any slug, current or retired, to the content that owns it.
    /// </summary>
    /// <param name="contentType">The namespace to look in.</param>
    /// <param name="slug">The slug from the incoming URL.</param>
    /// <param name="cancellationToken">Token to observe for cancellation requests.</param>
    /// <returns>The owning content id, or null when the slug was never used.</returns>
    Task<Guid?> ResolveAsync(
        EnumCoreContentType contentType,
        string slug,
        CancellationToken cancellationToken = default
    );

    /// <summary>
    /// Reports whether a slug is already claimed in its namespace, retired rows included. This is
    /// the probe <c>SlugHelper</c> must use once slugs can change.
    /// </summary>
    /// <param name="contentType">The namespace to look in.</param>
    /// <param name="slug">The candidate slug.</param>
    /// <param name="cancellationToken">Token to observe for cancellation requests.</param>
    /// <returns><c>true</c> when the slug is taken.</returns>
    Task<bool> IsTakenAsync(
        EnumCoreContentType contentType,
        string slug,
        CancellationToken cancellationToken = default
    );

    /// <summary>
    /// The slug the content is served under today.
    /// </summary>
    /// <param name="contentType">The namespace to look in.</param>
    /// <param name="contentId">The content to read.</param>
    /// <param name="cancellationToken">Token to observe for cancellation requests.</param>
    /// <returns>The current history row, or null when the content predates its history.</returns>
    Task<ContentSlugEntity?> GetCurrentAsync(
        EnumCoreContentType contentType,
        Guid contentId,
        CancellationToken cancellationToken = default
    );

    /// <summary>
    /// Stages a slug as current, retiring whichever row held that position. Callers commit this
    /// in the same transaction as the rename, so history and content can never disagree.
    /// </summary>
    /// <param name="contentType">The namespace to write in.</param>
    /// <param name="contentId">The content being published under the slug.</param>
    /// <param name="slug">The slug now in use.</param>
    /// <param name="cancellationToken">Token to observe for cancellation requests.</param>
    Task RecordAsync(
        EnumCoreContentType contentType,
        Guid contentId,
        string slug,
        CancellationToken cancellationToken = default
    );
}
