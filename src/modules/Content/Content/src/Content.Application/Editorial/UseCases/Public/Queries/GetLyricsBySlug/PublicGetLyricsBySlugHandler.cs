using _116.BuildingBlocks.Application.CQRS;
using _116.BuildingBlocks.Application.Exceptions;
using _116.Content.Application.Editorial.Services;
using _116.Content.Application.Editorial.UseCases.Public.Queries.GetLyricsBySlug.Contracts;
using _116.Content.Application.Shared.Errors;
using _116.Content.Application.Shared.Repositories;
using _116.Content.Domain.Entities;
using _116.Content.Domain.Enums;

namespace _116.Content.Application.Editorial.UseCases.Public.Queries.GetLyricsBySlug;

/// <summary>
/// Handles the <see cref="PublicGetLyricsBySlugQuery" /> to serve a published lyrics page with
/// its navigation shell.
/// </summary>
/// <param name="lyricsRepository">Repository resolving the lyrics and the like state.</param>
/// <param name="pageService">Service assembling the page links.</param>
/// <param name="lyricsDtoService">Service assembling the public lyrics detail.</param>
/// <param name="contentSlugRepository">Repository resolving slugs the record no longer uses.</param>
public class PublicGetLyricsBySlugHandler(
    ILyricsRepository lyricsRepository,
    IPublicLyricsPageService pageService,
    ILyricsDtoService lyricsDtoService,
    IContentSlugRepository contentSlugRepository
) : IQueryHandler<PublicGetLyricsBySlugQuery, PublicGetLyricsBySlugResult>
{
    /// <inheritdoc />
    public async Task<PublicGetLyricsBySlugResult> Handle(
        PublicGetLyricsBySlugQuery query,
        CancellationToken cancellationToken = default
    )
    {
        LyricsEntity? lyrics = await lyricsRepository.GetBySlugAsync(
            slug: query.Slug,
            cancellationToken: cancellationToken
        );

        lyrics ??= await ResolveRetiredSlugAsync(slug: query.Slug, cancellationToken: cancellationToken);

        if (lyrics is null)
        {
            throw LyricsErrors.NotFound(id: Guid.Empty);
        }

        if (lyrics.Status == EnumContentStatus.Archived)
        {
            throw LyricsErrors.Gone(lyrics.Id);
        }

        if (lyrics.Status != EnumContentStatus.Published)
        {
            throw LyricsErrors.NotFound(id: Guid.Empty);
        }

        LyricsPageLinks links = await pageService.ResolveLinksAsync(
            lyrics: lyrics,
            cancellationToken: cancellationToken
        );

        bool isLiked =
            query.CurrentUserId is Guid currentUserId
            && await lyricsRepository.HasLikedAsync(
                userId: currentUserId,
                lyricsId: lyrics.Id,
                cancellationToken: cancellationToken
            );

        var dto = await lyricsDtoService.CreatePublicDetailAsync(lyrics, isLiked, cancellationToken);
        return new PublicGetLyricsBySlugResult(
            Lyrics: dto,
            VideoSlug: links.VideoSlug,
            ArtistSlug: links.ArtistSlug,
            AlbumTracks: links.AlbumTracks,
            StreamingLinks: links.StreamingLinks
        );
    }

    /// <summary>
    /// Looks a slug the live table no longer carries up in the slug history, so a URL shared
    /// before a rename still reaches its record. Only runs on the path that would 404 anyway.
    /// </summary>
    /// <param name="slug">The slug from the incoming URL.</param>
    /// <param name="cancellationToken">Token to observe for cancellation requests.</param>
    /// <returns>The record the retired slug belongs to, or null when the slug was never used.</returns>
    /// <exception cref="GoneException">Thrown when the slug is known but its record is deleted.</exception>
    private async Task<LyricsEntity?> ResolveRetiredSlugAsync(string slug, CancellationToken cancellationToken)
    {
        Guid? contentId = await contentSlugRepository.ResolveAsync(
            contentType: EnumCoreContentType.Lyrics,
            slug: slug,
            cancellationToken: cancellationToken
        );

        if (contentId is not { } id)
        {
            return null;
        }

        LyricsEntity? record = await lyricsRepository.GetByIdAsync(id: id, cancellationToken: cancellationToken);

        return record ?? throw LyricsErrors.Gone(id);
    }
}
