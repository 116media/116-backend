using _116.BuildingBlocks.Application.Exceptions;
using _116.Content.Application.Editorial.Services;
using _116.Content.Application.Editorial.UseCases.Admin.Commands.UpdateVideo;
using _116.Content.Application.Shared.Helpers;
using _116.Content.Application.Shared.Persistence;
using _116.Content.Application.Shared.Repositories;
using _116.Content.Domain.Entities;
using _116.Content.Domain.Enums;
using _116.Content.TestData;
using _116.Content.TestData.Factories;
using _116.Content.TestData.Mocks.Infrastructure;
using _116.Content.TestData.Mocks.Repositories;
using _116.Content.TestData.Mocks.Services;
using _116.Identity.TestData.Mocks.Infrastructure;
using _116.Identity.TestData.Mocks.Repositories;
using _116.Shared.Domain.Exceptions;
using _116.Storage.Contracts.Application.Services;
using _116.Storage.TestData.Mocks.Infrastructure;
using _116.Tests.TestData.Constants;
using _116.Tests.TestData.Helpers;
using AwesomeAssertions;
using Moq;
using Xunit;

namespace _116.Content.Unit.Tests.Application.Editorial.UseCases.Admin.Commands.UpdateVideo;

/// <summary>
/// Unit tests for <see cref="AdminUpdateVideoHandler"/>.
/// </summary>
public class AdminUpdateVideoHandlerTests : BaseContentHandlerTest
{
    private readonly Mock<ICategoryRepository> _categoryRepositoryMock;
    private readonly Mock<IVideoRepository> _videoRepositoryMock;
    private readonly Mock<IContentUnitOfWork> _unitOfWorkMock;
    private readonly Mock<IFileStorageService> _fileStorageMock;
    private readonly AdminUpdateVideoHandler _handler;

    private static readonly Guid CategoryId = Guid.NewGuid();

    public AdminUpdateVideoHandlerTests()
    {
        _categoryRepositoryMock = MockCategoryRepository.Create();
        _videoRepositoryMock = MockVideoRepository.Create();
        _unitOfWorkMock = MockContentUnitOfWork.Create();
        _fileStorageMock = MockFileStorageService.Create();
        _handler = new AdminUpdateVideoHandler(
            new AdminUpdateVideoService(
                _categoryRepositoryMock.Object,
                _videoRepositoryMock.Object,
                MockContentSlugRepository.Create().Object
            ),
            _videoRepositoryMock.Object,
            _unitOfWorkMock.Object,
            new VideoDtoService(
                Mapper,
                _fileStorageMock.Object,
                _videoRepositoryMock.Object,
                CreateContentLookupService()
            )
        );
    }

    private static AdminUpdateVideoCommand BuildCommand(VideoEntity video, Guid categoryId) =>
        new(
            Id: video.Id.ToString(),
            CategoryId: categoryId,
            Title: TestConstants.Video.ValidTitle,
            Description: TestConstants.Video.ValidDescription,
            CustomerId: null,
            OrderItemId: null,
            SocialBoost: false,
            MetaTitle: null,
            MetaDescription: null
        );

    #region Success Cases

    [Fact]
    public async Task Handle_WhenDraftVideo_ShouldUpdateAndReturnVideo()
    {
        // Arrange
        CategoryEntity category = CategoryFactory.Create(CategoryId);
        VideoEntity video = VideoFactory.CreateWithCategory(category);
        AdminUpdateVideoCommand command = BuildCommand(video, category.Id);

        _videoRepositoryMock.SetupGetByIdOrThrow(video);
        _categoryRepositoryMock.SetupGetByIdOrThrow(category);

        string slugBeforeUpdate = video.Slug.Value;

        // Act
        AdminUpdateVideoResult result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        video.CategoryId.Should().Be(command.CategoryId);
        video.Title.Should().Be(command.Title);
        // the slug follows the new title, and the old one stays resolvable through slug history
        video.Slug.Value.Should().NotBe(slugBeforeUpdate);
        video.Description.Should().Be(command.Description);
        video.CustomerId.Should().BeNull();
        video.OrderItemId.Should().BeNull();
        video.SocialBoost.Should().BeFalse();
        video.MetaTitle.Should().BeNull();
        video.MetaDescription.Should().BeNull();
        result.Video.Id.Should().Be(video.Id);
        result.Video.Title.Should().Be(command.Title);
        result.Video.Slug.Should().Be(video.Slug.Value);
        _unitOfWorkMock.VerifyCommitCalled();
    }

    #endregion

    #region Failure Cases

    [Fact]
    public async Task Handle_WhenVideoNotFound_ShouldThrowNotFoundException()
    {
        // Arrange
        Guid nonExistentId = Guid.NewGuid();
        VideoEntity dummy = VideoFactory.Create(CategoryId);
        AdminUpdateVideoCommand command = BuildCommand(dummy, CategoryId) with { Id = nonExistentId.ToString() };
        _videoRepositoryMock.SetupGetByIdOrThrowNotFound(nonExistentId);

        // Act
        Func<Task> act = async () => await _handler.Handle(command, CancellationToken.None);

        // Assert
        await act.Should().ThrowAsync<NotFoundException>();
        _unitOfWorkMock.VerifyCommitNotCalled();
    }

    [Fact]
    public async Task Handle_WhenVideoIsApproved_ShouldThrowDomainRuleException()
    {
        // Arrange
        VideoEntity video = VideoFactory.CreateApproved(CategoryId);
        string originalTitle = video.Title;
        string originalSlug = video.Slug;
        AdminUpdateVideoCommand command = BuildCommand(video, CategoryId);
        _videoRepositoryMock.SetupGetByIdOrThrow(video);

        // Act
        Func<Task> act = async () => await _handler.Handle(command, CancellationToken.None);

        // Assert
        await act.Should().ThrowAsync<DomainRuleException>();
        video.Status.Should().Be(EnumContentStatus.Approved);
        video.Title.Should().Be(originalTitle);
        video.Slug.Value.Should().Be(originalSlug);
        _unitOfWorkMock.VerifyCommitNotCalled();
    }
    #endregion
}
