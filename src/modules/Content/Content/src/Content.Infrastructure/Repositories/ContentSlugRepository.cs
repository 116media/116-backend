using _116.BuildingBlocks.Infrastructure.Extensions;
using _116.Content.Application.Editorial.Specifications;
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
        var specification = new ContentSlugByNamespaceSpecification(contentType: contentType, slug: slug);

        ContentSlugEntity? row = await context
            .ContentSlugs.AsNoTracking()
            .FirstOrDefaultBySpecificationAsync(specification: specification, cancellationToken: cancellationToken);

        return row?.ContentId;
    }

    /// <inheritdoc />
    public async Task<bool> IsTakenAsync(
        EnumCoreContentType contentType,
        string slug,
        CancellationToken cancellationToken = default
    )
    {
        var specification = new ContentSlugByNamespaceSpecification(contentType: contentType, slug: slug);

        return await context
            .ContentSlugs.AsNoTracking()
            .AnyBySpecificationAsync(specification: specification, cancellationToken: cancellationToken);
    }

    /// <inheritdoc />
    public async Task<ContentSlugEntity?> GetCurrentAsync(
        EnumCoreContentType contentType,
        Guid contentId,
        CancellationToken cancellationToken = default
    )
    {
        var specification = new CurrentContentSlugSpecification(contentType: contentType, contentId: contentId);

        return await context.ContentSlugs.FirstOrDefaultBySpecificationAsync(
            specification: specification,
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

        current?.ClearCurrent();

        await context.ContentSlugs.AddAsync(
            entity: ContentSlugEntity.Create(contentType: contentType, contentId: contentId, slug: slug),
            cancellationToken: cancellationToken
        );
    }
}
