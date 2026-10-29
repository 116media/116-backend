using _116.BuildingBlocks.Application.Exceptions;
using _116.Content.Application.Editorial.Services;
using _116.Content.Application.Editorial.UseCases.Admin.Commands.CreateArtist;
using _116.Content.Application.Shared.Helpers;
using _116.Content.Application.Shared.Persistence;
using _116.Content.Application.Shared.Repositories;
using _116.Content.Domain.Entities;
using _116.Content.TestData;
using _116.Content.TestData.Factories;
using _116.Content.TestData.Mocks.Infrastructure;
using _116.Content.TestData.Mocks.Repositories;
using _116.Content.TestData.Mocks.Services;
using _116.Identity.TestData.Mocks.Infrastructure;
using _116.Identity.TestData.Mocks.Repositories;
using _116.Storage.Contracts.Application.Services;
using _116.Storage.TestData.Mocks.Infrastructure;
using _116.Tests.TestData.Constants;
using _116.Tests.TestData.Helpers;
using AwesomeAssertions;
using Moq;
using Xunit;

namespace _116.Content.Unit.Tests.Application.Editorial.UseCases.Admin.Commands.CreateArtist;

/// <summary>
/// Unit tests for <see cref="AdminCreateArtistHandler"/>.
/// </summary>
public class AdminCreateArtistHandlerTests : BaseContentHandlerTest
{
    private readonly Mock<IArtistRepository> _artistRepositoryMock;
    private readonly Mock<IContentUnitOfWork> _unitOfWorkMock;
    private readonly AdminCreateArtistHandler _handler;

    public AdminCreateArtistHandlerTests()
    {
        _artistRepositoryMock = MockArtistRepository.Create();
        _unitOfWorkMock = MockContentUnitOfWork.Create();
        Mock<IFileStorageService> fileStorageMock = MockFileStorageService.Create();
        _handler = new AdminCreateArtistHandler(
            new AdminCreateArtistService(
                _artistRepositoryMock.Object,
                TimeProvider.System,
                MockContentSlugRepository.Create().Object
            ),
            _unitOfWorkMock.Object,
            new ArtistDtoService(fileStorageMock.Object)
        );
    }

    #region Success Cases

    [Fact]
    public async Task Handle_WhenValidCommand_ShouldCreateAndReturnArtist()
    {
        // Arrange
        var command = new AdminCreateArtistCommand(
            TestConstants.Artist.ValidName,
            TestConstants.Artist.ValidBio,
            null,
            null,
            null,
            null
        );
        _artistRepositoryMock.SetupGetBySlug(It.IsAny<string>(), null);

        // Act
        AdminCreateArtistResult result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        result.Artist.Name.Should().Be(command.Name);
        result.Artist.Slug.Should().Be(SlugHelper.ToSlug(command.Name));
        result.Artist.Bio.Should().Be(command.Bio);

        _artistRepositoryMock.VerifyAddCalled();
        _unitOfWorkMock.VerifyCommitCalled();
    }

    #endregion

    #region Failure Cases
    #endregion
}
