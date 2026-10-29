using _116.Content.Application.Editorial.UseCases.Admin.Commands.CreateVideo.Contracts;
using _116.Content.Application.Shared.Helpers;
using _116.Content.Application.Shared.Repositories;
using _116.Content.Domain.Entities;
using _116.Content.Domain.Enums;

namespace _116.Content.Application.Editorial.UseCases.Admin.Commands.CreateVideo;

/// <summary>
/// Resolves and applies a video creation for the admin create-video use case.
/// </summary>
/// <param name="categoryRepository">Repository validating the category.</param>
/// <param name="videoRepository">Repository checking the slug and staging the video.</param>
public class AdminCreateVideoService(
    ICategoryRepository categoryRepository,
    IVideoRepository videoRepository,
    IContentSlugRepository contentSlugRepository
) : IAdminCreateVideoService
{
    /// <inheritdoc />
    public async Task<VideoEntity> CreateAsync(AdminCreateVideoCommand command, CancellationToken cancellationToken)
    {
        await categoryRepository.GetByIdOrThrowAsync(id: command.CategoryId, cancellationToken: cancellationToken);

        string slug = await SlugHelper.ToAvailableSlugAsync(
            name: command.Title,
            isTakenAsync: (candidate, ct) =>
                contentSlugRepository.IsTakenAsync(
                    contentType: EnumCoreContentType.Video,
                    slug: candidate,
                    cancellationToken: ct
                ),
            unique: true,
            cancellationToken: cancellationToken
        );

        VideoEntity video = command.CustomerId.HasValue
            ? VideoEntity.CreatePaid(
                id: Guid.NewGuid(),
                customerId: command.CustomerId.Value,
                orderItemId: command.OrderItemId!.Value,
                categoryId: command.CategoryId,
                title: command.Title,
                slug: slug,
                authorId: command.AuthorId,
                description: command.Description
            )
            : VideoEntity.CreateFree(
                id: Guid.NewGuid(),
                categoryId: command.CategoryId,
                title: command.Title,
                slug: slug,
                authorId: command.AuthorId,
                description: command.Description
            );

        if (command.ShootingScheduledAt is { } shootingScheduledAt)
        {
            video.ScheduleShoot(shootingScheduledAt);
        }

        await videoRepository.AddAsync(video: video, cancellationToken: cancellationToken);

        await contentSlugRepository.RecordAsync(
            contentType: EnumCoreContentType.Video,
            contentId: video.Id,
            slug: slug,
            cancellationToken: cancellationToken
        );

        return video;
    }
}
