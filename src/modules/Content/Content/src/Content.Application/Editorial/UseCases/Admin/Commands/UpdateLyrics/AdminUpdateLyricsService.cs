using _116.Content.Application.Editorial.UseCases.Admin.Commands.UpdateLyrics.Contracts;
using _116.Content.Application.Shared.Helpers;
using _116.Content.Application.Shared.Repositories;
using _116.Content.Domain.Entities;
using _116.Content.Domain.Enums;

namespace _116.Content.Application.Editorial.UseCases.Admin.Commands.UpdateLyrics;

/// <summary>
/// Resolves and applies a lyrics update for the admin update-lyrics use case.
/// </summary>
/// <param name="categoryRepository">Repository validating the category.</param>
/// <param name="lyricsRepository">Repository loading the lyrics and checking the slug.</param>
/// <param name="videoRepository">Repository validating the linked video.</param>
public class AdminUpdateLyricsService(
    ICategoryRepository categoryRepository,
    ILyricsRepository lyricsRepository,
    IVideoRepository videoRepository,
    IContentSlugRepository contentSlugRepository
) : IAdminUpdateLyricsService
{
    /// <inheritdoc />
    public async Task<LyricsEntity> UpdateAsync(AdminUpdateLyricsCommand command, CancellationToken cancellationToken)
    {
        Guid id = Guid.Parse(command.Id);
        LyricsEntity lyrics = await lyricsRepository.GetByIdOrThrowAsync(id: id, cancellationToken: cancellationToken);
        await categoryRepository.GetByIdOrThrowAsync(id: command.CategoryId, cancellationToken: cancellationToken);

        lyrics.ReviseCategory(categoryId: command.CategoryId);
        lyrics.ReviseTitle(songTitle: command.SongTitle, artistName: command.ArtistName);

        await ApplyRenamedSlugAsync(lyrics: lyrics, title: command.SongTitle, cancellationToken: cancellationToken);
        lyrics.ReviseText(lyricsText: command.LyricsText, language: command.Language);
        lyrics.ReviseVideoLink(videoId: command.VideoId);
        lyrics.AssignCommission(customerId: command.CustomerId, orderItemId: command.OrderItemId);

        if (command.VideoId is { } videoId)
        {
            await videoRepository.ExistsOrThrowAsync(videoId: videoId, cancellationToken: cancellationToken);
        }

        return lyrics;
    }

    /// <summary>
    /// Moves the lyrics to a slug built from its new title, keeping the old one resolving. Compares
    /// the base rather than the whole slug, so a save that does not change the title is not a rename.
    /// </summary>
    /// <param name="lyrics">The lyrics being updated.</param>
    /// <param name="title">The title the slug should follow.</param>
    /// <param name="cancellationToken">Token to observe for cancellation requests.</param>
    private async Task ApplyRenamedSlugAsync(LyricsEntity lyrics, string title, CancellationToken cancellationToken)
    {
        if (SlugHelper.BaseOf(lyrics.Slug.Value) == SlugHelper.ToSlug(title))
        {
            return;
        }

        string slug = await SlugHelper.ToAvailableSlugAsync(
            name: title,
            isTakenAsync: (candidate, ct) =>
                contentSlugRepository.IsTakenAsync(
                    contentType: EnumCoreContentType.Lyrics,
                    slug: candidate,
                    cancellationToken: ct
                ),
            unique: false,
            cancellationToken: cancellationToken
        );

        lyrics.ReviseSlug(slug: slug);

        await contentSlugRepository.RecordAsync(
            contentType: EnumCoreContentType.Lyrics,
            contentId: lyrics.Id,
            slug: slug,
            cancellationToken: cancellationToken
        );
    }
}
