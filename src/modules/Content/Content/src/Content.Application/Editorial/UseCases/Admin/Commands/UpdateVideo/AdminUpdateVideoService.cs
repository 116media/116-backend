using _116.Content.Application.Editorial.UseCases.Admin.Commands.UpdateVideo.Contracts;
using _116.Content.Application.Shared.Helpers;
using _116.Content.Application.Shared.Repositories;
using _116.Content.Domain.Entities;
using _116.Content.Domain.Enums;

namespace _116.Content.Application.Editorial.UseCases.Admin.Commands.UpdateVideo;

/// <summary>
/// Resolves and applies a video update for the admin update-video use case.
/// </summary>
/// <param name="categoryRepository">Repository validating the category.</param>
/// <param name="videoRepository">Repository loading the video and checking the slug.</param>
public class AdminUpdateVideoService(
    ICategoryRepository categoryRepository,
    IVideoRepository videoRepository,
    IContentSlugRepository contentSlugRepository
) : IAdminUpdateVideoService
{
    /// <inheritdoc />
    public async Task<VideoEntity> UpdateAsync(AdminUpdateVideoCommand command, CancellationToken cancellationToken)
    {
        Guid id = Guid.Parse(command.Id);
        VideoEntity video = await videoRepository.GetByIdOrThrowAsync(id: id, cancellationToken: cancellationToken);
        await categoryRepository.GetByIdOrThrowAsync(id: command.CategoryId, cancellationToken: cancellationToken);

        video.ReviseCategory(categoryId: command.CategoryId);
        video.ReviseTitle(title: command.Title);

        await ApplyRenamedSlugAsync(video: video, title: command.Title, cancellationToken: cancellationToken);
        video.ReviseDescription(description: command.Description);
        video.AssignCommission(
            customerId: command.CustomerId,
            orderItemId: command.OrderItemId,
            socialBoost: command.SocialBoost
        );
        video.ReviseSeo(metaTitle: command.MetaTitle, metaDescription: command.MetaDescription);

        return video;
    }

    /// <summary>
    /// Moves the video to a slug built from its new title, keeping the old one resolving. Compares
    /// the base rather than the whole slug, so a save that does not change the title is not a rename.
    /// </summary>
    /// <param name="video">The video being updated.</param>
    /// <param name="title">The title the slug should follow.</param>
    /// <param name="cancellationToken">Token to observe for cancellation requests.</param>
    private async Task ApplyRenamedSlugAsync(VideoEntity video, string title, CancellationToken cancellationToken)
    {
        if (SlugHelper.BaseOf(video.Slug.Value) == SlugHelper.ToSlug(title))
        {
            return;
        }

        string slug = await SlugHelper.ToAvailableSlugAsync(
            name: title,
            isTakenAsync: (candidate, ct) =>
                contentSlugRepository.IsTakenAsync(
                    contentType: EnumCoreContentType.Video,
                    slug: candidate,
                    cancellationToken: ct
                ),
            unique: true,
            cancellationToken: cancellationToken
        );

        video.ReviseSlug(slug: slug);

        await contentSlugRepository.RecordAsync(
            contentType: EnumCoreContentType.Video,
            contentId: video.Id,
            slug: slug,
            cancellationToken: cancellationToken
        );
    }
}
