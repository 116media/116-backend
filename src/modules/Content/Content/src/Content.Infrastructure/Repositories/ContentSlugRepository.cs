using _116.Content.Application.Shared.Repositories;
using _116.Content.Domain.Entities;
using _116.Content.Domain.Enums;
using _116.Content.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace _116.Content.Infrastructure.Repositories;

/// <summary>
/// Implementation of <see cref="IContentSlugRepository" /> over the slug history table.
/// </summary>
/// <param name="context">The Content module database context.</param>
public class ContentSlugRepository(ContentDbContext context) : IContentSlugRepository
{
    /// <inheritdoc />
    public async Task<Guid?> ResolveAsync(
        EnumCoreContentType contentType,
        string slug,
        CancellationToken cancellationToken = default
    )
    {
        return await context
            .ContentSlugs.AsNoTracking()
            .Where(row => row.ContentType == contentType && row.Slug == slug)
            .Select(row => (Guid?)row.ContentId)
            .FirstOrDefaultAsync(cancellationToken: cancellationToken);
    }

    /// <inheritdoc />
    public async Task<bool> IsTakenAsync(
        EnumCoreContentType contentType,
        string slug,
        CancellationToken cancellationToken = default
    )
    {
        return await context
            .ContentSlugs.AsNoTracking()
            .AnyAsync(row => row.ContentType == contentType && row.Slug == slug, cancellationToken: cancellationToken);
    }

    /// <inheritdoc />
    public async Task<ContentSlugEntity?> GetCurrentAsync(
        EnumCoreContentType contentType,
        Guid contentId,
        CancellationToken cancellationToken = default
    )
    {
        return await context.ContentSlugs.FirstOrDefaultAsync(
            row => row.ContentType == contentType && row.ContentId == contentId && row.IsCurrent,
            cancellationToken: cancellationToken
        );
    }

    /// <inheritdoc />
    public async Task RecordAsync(
        EnumCoreContentType contentType,
        Guid contentId,
        string slug,
        CancellationToken cancellationToken = default
    )
    {
        ContentSlugEntity? current = await GetCurrentAsync(
            contentType: contentType,
            contentId: contentId,
            cancellationToken: cancellationToken
        );

        if (current is not null && current.Slug.Value == slug)
        {
            return;
        }

        current?.Retire();

        await context.ContentSlugs.AddAsync(
            entity: ContentSlugEntity.Create(contentType: contentType, contentId: contentId, slug: slug),
            cancellationToken: cancellationToken
        );
    }
}
