using _116.BuildingBlocks.Application.CQRS;
using _116.BuildingBlocks.Application.Exceptions;
using _116.Content.Application.Editorial.Services;
using _116.Content.Application.Editorial.Specifications;
using _116.Content.Application.Shared.DTOs;
using _116.Content.Application.Shared.Errors;
using _116.Content.Application.Shared.Repositories;
using _116.Content.Domain.Entities;
using _116.Content.Domain.Enums;

namespace _116.Content.Application.Editorial.UseCases.Public.Queries.GetPublicShortBySlug;

/// <summary>
/// Handles the <see cref="PublicGetPublicShortBySlugQuery" /> to serve an active short.
/// </summary>
/// <param name="shortVideoRepository">Repository resolving the short and the viewer's interaction state.</param>
/// <param name="shortVideoDtoService">Service assembling the public short DTO.</param>
public class PublicGetPublicShortBySlugHandler(
    IShortVideoRepository shortVideoRepository,
    IShortVideoDtoService shortVideoDtoService,
    IContentSlugRepository contentSlugRepository
) : IQueryHandler<PublicGetPublicShortBySlugQuery, PublicGetPublicShortBySlugResult>
{
    /// <inheritdoc />
    public async Task<PublicGetPublicShortBySlugResult> Handle(
        PublicGetPublicShortBySlugQuery query,
        CancellationToken cancellationToken = default
    )
    {
        ShortVideoEntity? shortVideo = await shortVideoRepository.GetBySlugAsync(
            slug: query.Slug,
            cancellationToken: cancellationToken
        );

        shortVideo ??= await ResolveRetiredSlugAsync(slug: query.Slug, cancellationToken: cancellationToken);

        if (shortVideo is null)
        {
            throw ShortVideoErrors.NotFound(Guid.Empty);
        }

        if (!new ActiveShortVideoSpecification().IsSatisfiedBy(shortVideo))
        {
            throw ShortVideoErrors.Gone(shortVideo.Id);
        }

        bool isLiked = false;
        bool isBookmarked = false;

        if (query.CurrentUserId is Guid userId)
        {
            isLiked = await shortVideoRepository.HasLikedAsync(userId, shortVideo.Id, cancellationToken);
            isBookmarked = await shortVideoRepository.HasBookmarkedAsync(userId, shortVideo.Id, cancellationToken);
        }

        PublicShortVideoDto dto = await shortVideoDtoService.CreatePublicAsync(
            shortVideo,
            isLiked,
            isBookmarked,
            cancellationToken
        );
        return new PublicGetPublicShortBySlugResult(ShortVideo: dto);
    }

    /// <summary>
    /// Looks a slug the live table no longer carries up in the slug history, so a URL shared
    /// before a rename still reaches its short. Only runs on the path that would 404 anyway.
    /// </summary>
    /// <param name="slug">The slug from the incoming URL.</param>
    /// <param name="cancellationToken">Token to observe for cancellation requests.</param>
    /// <returns>The short the retired slug belongs to, or null when the slug was never used.</returns>
    /// <exception cref="GoneException">Thrown when the slug is known but its short is deleted.</exception>
    private async Task<ShortVideoEntity?> ResolveRetiredSlugAsync(string slug, CancellationToken cancellationToken)
    {
        Guid? contentId = await contentSlugRepository.ResolveAsync(
            contentType: EnumCoreContentType.Short,
            slug: slug,
            cancellationToken: cancellationToken
        );

        if (contentId is not { } id)
        {
            return null;
        }

        ShortVideoEntity? record = await shortVideoRepository.GetByIdAsync(
            id: id,
            cancellationToken: cancellationToken
        );

        return record ?? throw ShortVideoErrors.Gone(id);
    }
}
