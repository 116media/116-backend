using _116.Content.Application.Editorial.UseCases.Admin.Commands.ApproveLyricsSubmission.Contracts;
using _116.Content.Application.Shared.Errors.Facade;
using _116.Content.Application.Shared.Helpers;
using _116.Content.Application.Shared.Repositories;
using _116.Content.Domain.Entities;
using _116.Content.Domain.Enums;

namespace _116.Content.Application.Editorial.UseCases.Admin.Commands.ApproveLyricsSubmission;

/// <summary>
/// Resolves the approval for the admin approve-submission use case.
/// </summary>
/// <param name="submissionRepository">Repository loading the submission.</param>
/// <param name="categoryRepository">Repository resolving the default lyrics category.</param>
/// <param name="contentSlugRepository">Repository claiming the slug the lyrics publish under.</param>
/// <param name="i18n">Single i18n entry point for the Content module.</param>
public class AdminApproveLyricsSubmissionService(
    ILyricsSubmissionRepository submissionRepository,
    ICategoryRepository categoryRepository,
    IContentSlugRepository contentSlugRepository,
    ContentI18n i18n
) : IAdminApproveLyricsSubmissionService
{
    /// <inheritdoc />
    public async Task<ApprovedSubmissionData> PrepareAsync(
        Guid submissionId,
        Guid reviewerId,
        CancellationToken cancellationToken
    )
    {
        LyricsSubmissionEntity submission = await submissionRepository.GetByIdOrThrowAsync(
            id: submissionId,
            cancellationToken: cancellationToken
        );

        if (submission.Status != EnumSubmissionStatus.Pending)
        {
            throw i18n.Submission.NotPending();
        }

        string slug = await SlugHelper.ToAvailableSlugAsync(
            name: submission.SongTitle,
            isTakenAsync: (candidate, ct) =>
                contentSlugRepository.IsTakenAsync(
                    contentType: EnumCoreContentType.Lyrics,
                    slug: candidate,
                    cancellationToken: ct
                ),
            cancellationToken: cancellationToken
        );

        CategoryEntity? category = await categoryRepository.GetDefaultLyricsCategoryAsync(
            cancellationToken: cancellationToken
        );

        if (category is not null)
        {
            LyricsEntity lyrics = LyricsEntity.CreateFree(
                id: Guid.NewGuid(),
                categoryId: category.Id,
                videoId: null,
                songTitle: submission.SongTitle,
                artistName: submission.ArtistName,
                lyricsText: submission.LyricsText,
                language: submission.Language,
                slug: slug,
                authorId: reviewerId
            );

            await contentSlugRepository.RecordAsync(
                contentType: EnumCoreContentType.Lyrics,
                contentId: lyrics.Id,
                slug: slug,
                cancellationToken: cancellationToken
            );

            return new ApprovedSubmissionData(Submission: submission, Lyrics: lyrics);
        }

        throw i18n.Category.DefaultLyricsCategoryNotConfigured();
    }
}
