using _116.BuildingBlocks.Application.CQRS;
using _116.BuildingBlocks.Application.Exceptions;
using _116.Content.Application.Editorial.Services;
using _116.Content.Application.Shared.DTOs;
using _116.Content.Application.Shared.Errors;
using _116.Content.Application.Shared.Mappers;
using _116.Content.Application.Shared.Repositories;
using _116.Content.Domain.Entities;
using _116.Content.Domain.Enums;

namespace _116.Content.Application.Editorial.UseCases.Public.Queries.GetVideoBySlug;

/// <summary>
/// Handles the <see cref="PublicGetVideoBySlugQuery" /> to retrieve a single published video by its slug.
/// </summary>
/// <param name="videoRepository">Repository for video data access operations.</param>
/// <param name="artistRepository">Repository used to resolve the linked artist's slug.</param>
/// <param name="videoDtoService">Builds video projections with their thumbnails resolved.</param>
/// <param name="contentSlugRepository">Repository resolving slugs the record no longer uses.</param>
public class PublicGetVideoBySlugHandler(
    IVideoRepository videoRepository,
    IArtistRepository artistRepository,
    IVideoDtoService videoDtoService,
    IContentSlugRepository contentSlugRepository
) : IQueryHandler<PublicGetVideoBySlugQuery, PublicGetVideoBySlugResult>
{
    /// <inheritdoc />
    public async Task<PublicGetVideoBySlugResult> Handle(
        PublicGetVideoBySlugQuery query,
        CancellationToken cancellationToken = default
    )
    {
        VideoEntity? video = await videoRepository.GetBySlugAsync(
            slug: query.Slug,
            cancellationToken: cancellationToken
        );

        video ??= await ResolveRetiredSlugAsync(slug: query.Slug, cancellationToken: cancellationToken);

        if (video is null)
        {
            throw VideoErrors.NotFound(Guid.Empty);
        }

        if (video.Status == EnumContentStatus.Archived)
        {
            throw VideoErrors.Gone(video.Id);
        }

        if (video.Status != EnumContentStatus.Published)
        {
            throw VideoErrors.NotFound(Guid.Empty);
        }

        short? ratedStars = null;

        if (query.CurrentUserId is Guid userId)
        {
            VideoRatingEntity? rating = await videoRepository.GetRatingAsync(
                userId: userId,
                videoId: video.Id,
                cancellationToken: cancellationToken
            );
            ratedStars = rating?.Stars;
        }

        string? artistSlug = null;
        if (video.ArtistId is Guid artistId)
        {
            ArtistEntity? artist = await artistRepository.GetByIdAsync(
                id: artistId,
                cancellationToken: cancellationToken
            );
            artistSlug = artist?.Slug.Value;
        }

        PublicVideoDetailDto dto = await videoDtoService.CreatePublicDetailAsync(
            video,
            ratedStars: ratedStars,
            ct: cancellationToken
        );
        return new PublicGetVideoBySlugResult(Video: dto, ArtistSlug: artistSlug);
    }

    /// <summary>
    /// Looks a slug the live table no longer carries up in the slug history, so a URL shared
    /// before a rename still reaches its record. Only runs on the path that would 404 anyway.
    /// </summary>
    /// <param name="slug">The slug from the incoming URL.</param>
    /// <param name="cancellationToken">Token to observe for cancellation requests.</param>
    /// <returns>The record the retired slug belongs to, or null when the slug was never used.</returns>
    /// <exception cref="GoneException">Thrown when the slug is known but its record is deleted.</exception>
    private async Task<VideoEntity?> ResolveRetiredSlugAsync(string slug, CancellationToken cancellationToken)
    {
        Guid? contentId = await contentSlugRepository.ResolveAsync(
            contentType: EnumCoreContentType.Video,
            slug: slug,
            cancellationToken: cancellationToken
        );

        if (contentId is not { } id)
        {
            return null;
        }

        VideoEntity? record = await videoRepository.GetByIdAsync(id: id, cancellationToken: cancellationToken);

        return record ?? throw VideoErrors.Gone(id);
    }
}
