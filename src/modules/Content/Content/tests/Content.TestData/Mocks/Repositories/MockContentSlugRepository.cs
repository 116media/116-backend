using _116.Content.Application.Shared.Repositories;
using _116.Content.Domain.Enums;
using Moq;

namespace _116.Content.TestData.Mocks.Repositories;

/// <summary>
/// Provides mock setup helpers for <see cref="IContentSlugRepository"/>.
/// </summary>
public static class MockContentSlugRepository
{
    /// <summary>
    /// Creates a new mock instance of IContentSlugRepository with default setups: every slug is
    /// free and no retired slug resolves, which is the state a freshly created record expects.
    /// </summary>
    public static Mock<IContentSlugRepository> Create()
    {
        Mock<IContentSlugRepository> mock = new();
        SetupDefaults(mock);
        return mock;
    }

    /// <summary>
    /// Arranges a retired slug to resolve to the supplied content.
    /// </summary>
    /// <param name="mock">The mock to arrange.</param>
    /// <param name="contentType">The namespace the slug lives in.</param>
    /// <param name="slug">The retired slug.</param>
    /// <param name="contentId">The content the slug resolves to.</param>
    /// <returns>The same mock, for chaining.</returns>
    public static Mock<IContentSlugRepository> SetupResolves(
        this Mock<IContentSlugRepository> mock,
        EnumCoreContentType contentType,
        string slug,
        Guid contentId
    )
    {
        mock.Setup(x => x.ResolveAsync(contentType, slug, It.IsAny<CancellationToken>())).ReturnsAsync(contentId);
        return mock;
    }

    /// <summary>
    /// Arranges a slug to report as already claimed in its namespace.
    /// </summary>
    /// <param name="mock">The mock to arrange.</param>
    /// <param name="contentType">The namespace the slug lives in.</param>
    /// <param name="slug">The slug to report as taken.</param>
    /// <returns>The same mock, for chaining.</returns>
    public static Mock<IContentSlugRepository> SetupTaken(
        this Mock<IContentSlugRepository> mock,
        EnumCoreContentType contentType,
        string slug
    )
    {
        mock.Setup(x => x.IsTakenAsync(contentType, slug, It.IsAny<CancellationToken>())).ReturnsAsync(true);
        return mock;
    }

    private static void SetupDefaults(Mock<IContentSlugRepository> mock)
    {
        mock.Setup(x =>
                x.ResolveAsync(It.IsAny<EnumCoreContentType>(), It.IsAny<string>(), It.IsAny<CancellationToken>())
            )
            .ReturnsAsync((Guid?)null);

        mock.Setup(x =>
                x.IsTakenAsync(It.IsAny<EnumCoreContentType>(), It.IsAny<string>(), It.IsAny<CancellationToken>())
            )
            .ReturnsAsync(false);

        mock.Setup(x =>
                x.RecordAsync(
                    It.IsAny<EnumCoreContentType>(),
                    It.IsAny<Guid>(),
                    It.IsAny<string>(),
                    It.IsAny<CancellationToken>()
                )
            )
            .Returns(Task.CompletedTask);
    }
}
