using _116.BuildingBlocks.Application.CQRS;
using _116.Content.Application.Editorial.Services;
using _116.Content.Application.Shared.Helpers;
using _116.Content.Application.Shared.Persistence;
using _116.Content.Application.Shared.Repositories;
using _116.Content.Domain.Entities;
using _116.Content.Domain.Enums;

namespace _116.Content.Application.Editorial.UseCases.Admin.Commands.UpdateShortVideo;

/// <summary>
/// Handles the <see cref="AdminUpdateShortVideoCommand" /> to retitle or relink a short.
/// </summary>
/// <param name="shortVideoRepository">Repository loading and reloading the short.</param>
/// <param name="shortVideoDtoService">Service assembling the short DTO.</param>
/// <param name="contentSlugRepository">Repository recording the slug the short moves to.</param>
/// <param name="unitOfWork">Unit of Work for managing database transactions.</param>
public class AdminUpdateShortVideoHandler(
    IShortVideoRepository shortVideoRepository,
    IShortVideoDtoService shortVideoDtoService,
    IContentSlugRepository contentSlugRepository,
    IContentUnitOfWork unitOfWork
) : ICommandHandler<AdminUpdateShortVideoCommand, AdminUpdateShortVideoResult>
{
    /// <inheritdoc />
    public async Task<AdminUpdateShortVideoResult> Handle(
        AdminUpdateShortVideoCommand command,
        CancellationToken cancellationToken = default
    )
    {
        Guid id = Guid.Parse(command.Id);
        ShortVideoEntity shortVideo = await shortVideoRepository.GetByIdOrThrowAsync(
            id: id,
            cancellationToken: cancellationToken
        );

        shortVideo.ReviseTitle(title: command.Title, videoId: command.VideoId);

        await ApplyRenamedSlugAsync(shortVideo: shortVideo, cancellationToken: cancellationToken);
        await unitOfWork.CommitAsync(cancellationToken: cancellationToken);

        ShortVideoEntity updated = await shortVideoRepository.GetByIdOrThrowAsync(
            id: id,
            cancellationToken: cancellationToken
        );
        var dto = await shortVideoDtoService.CreateAsync(updated, cancellationToken);
        return new AdminUpdateShortVideoResult(ShortVideo: dto);
    }

    /// <summary>
    /// Moves the short to a slug built from its new title, keeping the old one resolving. Compares
    /// the base rather than the whole slug, so a save that does not change the title is not a rename.
    /// </summary>
    /// <param name="shortVideo">The short being updated.</param>
    /// <param name="cancellationToken">Token to observe for cancellation requests.</param>
    private async Task ApplyRenamedSlugAsync(ShortVideoEntity shortVideo, CancellationToken cancellationToken)
    {
        if (SlugHelper.BaseOf(shortVideo.Slug.Value) == SlugHelper.ToSlug(shortVideo.Title))
        {
            return;
        }

        string slug = await SlugHelper.ToAvailableSlugAsync(
            name: shortVideo.Title,
            isTakenAsync: (candidate, ct) =>
                contentSlugRepository.IsTakenAsync(
                    contentType: EnumCoreContentType.Short,
                    slug: candidate,
                    cancellationToken: ct
                ),
            unique: true,
            cancellationToken: cancellationToken
        );

        shortVideo.ReviseSlug(slug: slug);

        await contentSlugRepository.RecordAsync(
            contentType: EnumCoreContentType.Short,
            contentId: shortVideo.Id,
            slug: slug,
            cancellationToken: cancellationToken
        );
    }
}
