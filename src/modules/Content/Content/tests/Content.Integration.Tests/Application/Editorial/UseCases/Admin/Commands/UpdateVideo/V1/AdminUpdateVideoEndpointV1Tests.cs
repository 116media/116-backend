using _116.BuildingBlocks.Application.Exceptions;
using _116.BuildingBlocks.Application.Exceptions.Messages;
using _116.Content.Application.Editorial.UseCases.Admin.Commands.UpdateVideo.V1;
using _116.Content.Application.Shared.Errors.Messages;
using _116.Content.Domain.Constants;
using _116.Content.Domain.Entities;
using _116.Content.Infrastructure.Persistence;
using _116.Content.TestData.Builders.Requests;
using _116.Content.TestData.Factories;

namespace _116.Content.Integration.Tests.Application.Editorial.UseCases.Admin.Commands.UpdateVideo.V1;

/// <summary>
/// Integration tests for the AdminUpdateVideo endpoint.
/// </summary>
[Collection("Database")]
public class AdminUpdateVideoEndpointV1Tests(PostgresFixture db) : BaseApiTest(db)
{
    private async Task<(CategoryEntity Category, VideoEntity Video)> SeedVideoAsync(Func<Guid, VideoEntity> create)
    {
        CategoryEntity? seededCategory = null;
        VideoEntity video = await SeedAsync<ContentDbContext, VideoEntity>(ctx =>
        {
            ContentTypeEntity contentType = ContentTypeFactory.Create();
            CategoryEntity category = CategoryFactory.Create(contentType.Id);
            seededCategory = category;
            VideoEntity v = create(category.Id);
            ctx.ContentTypes.Add(contentType);
            ctx.Categories.Add(category);
            ctx.Videos.Add(v);
            return v;
        });
        return (seededCategory!, video);
    }

    [Fact]
    public async Task UpdateVideo_WithNoAuth_ReturnsUnauthorized()
    {
        Client.ClearAuthentication();
        Guid nonExistentId = Guid.NewGuid();

        var response = await Client.PutAsJsonAsync($"{ApiRoutes.Admin.Videos}/{nonExistentId}", new { });

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task UpdateVideo_AsVisitor_ReturnsForbidden()
    {
        Client.AuthenticateAsVisitor();
        Guid nonExistentId = Guid.NewGuid();

        var response = await Client.PutAsJsonAsync($"{ApiRoutes.Admin.Videos}/{nonExistentId}", new { });

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task UpdateVideo_AsAdmin_IsAllowed()
    {
        Client.AuthenticateAsAdmin();
        Guid nonExistentId = Guid.NewGuid();
        AdminUpdateVideoRequest request = new AdminUpdateVideoRequestBuilder().Build();

        var response = await Client.PutAsJsonAsync($"{ApiRoutes.Admin.Videos}/{nonExistentId}", request);

        await response.ShouldBeProblem<NotFoundException>(
            HttpStatusCode.NotFound,
            Localized<SharedExceptionMessage>(m => m.EntityNotFound("Video"))
        );
    }

    [Fact]
    public async Task UpdateVideo_AsSuperAdmin_WithValidData_ReturnsOkAndPersists()
    {
        (CategoryEntity category, VideoEntity video) = await SeedVideoAsync(categoryId =>
            VideoFactory.Create(categoryId)
        );
        Client.AuthenticateAsSuperAdmin();
        string slug = $"updated-video-{Guid.NewGuid():N}"[..20];
        AdminUpdateVideoRequest request = new AdminUpdateVideoRequestBuilder()
            .WithCategoryId(category.Id)
            .WithTitle("Updated Video Title")
            .WithDescription("An updated video description for integration testing.")
            .WithSocialBoost(true)
            .WithMetaTitle("Updated meta title")
            .WithMetaDescription("An updated meta description that comfortably exceeds the minimum length requirement.")
            .Build();

        var response = await Client.PutAsJsonAsync($"{ApiRoutes.Admin.Videos}/{video.Id}", request);

        response.StatusCode.Should().Be(HttpStatusCode.OK);

        AdminUpdateVideoResponse body = await response.ReadAsAsync<AdminUpdateVideoResponse>();
        body.Video.Id.Should().Be(video.Id);
        body.Video.Title.Should().Be(request.Title);
        // the slug now follows the title; the old one keeps resolving through slug history
        body.Video.Slug.Should().NotBe(video.Slug.Value);
        body.Video.SocialBoost.Should().BeTrue();

        await using ContentDbContext verifyContext = CreateDbContext<ContentDbContext>();
        VideoEntity? persisted = await verifyContext.Videos.FindAsync(video.Id);
        persisted!.Title.Should().Be(request.Title);
        persisted.Slug.Value.Should().Be(body.Video.Slug);
        persisted.Description.Should().Be(request.Description);
        persisted.SocialBoost.Should().BeTrue();
    }

    [Fact]
    public async Task UpdateVideo_WithTitleTooLong_ReturnsBadRequest()
    {
        Client.AuthenticateAsSuperAdmin();
        Guid id = Guid.NewGuid();
        AdminUpdateVideoRequest request = new AdminUpdateVideoRequestBuilder().WithTitle(new string('V', 200)).Build();

        var response = await Client.PutAsJsonAsync($"{ApiRoutes.Admin.Videos}/{id}", request);

        await response.ShouldBeValidationProblem(
            "Title",
            Localized<VideoErrorMessage>(m => m.TitleTooLong(ContentConstants.MaxTitleLength))
        );
    }

    [Fact]
    public async Task UpdateVideo_WithEmptyDescription_ReturnsBadRequest()
    {
        Client.AuthenticateAsSuperAdmin();
        Guid id = Guid.NewGuid();
        AdminUpdateVideoRequest request = new AdminUpdateVideoRequestBuilder().WithDescription(string.Empty).Build();

        var response = await Client.PutAsJsonAsync($"{ApiRoutes.Admin.Videos}/{id}", request);

        await response.ShouldBeValidationProblem(
            "Description",
            Localized<VideoErrorMessage>(m => m.DescriptionRequired())
        );
    }

    [Fact]
    public async Task UpdateVideo_WithMetaTitleTooShort_ReturnsBadRequest()
    {
        Client.AuthenticateAsSuperAdmin();
        Guid id = Guid.NewGuid();
        AdminUpdateVideoRequest request = new AdminUpdateVideoRequestBuilder().WithMetaTitle("Short").Build();

        var response = await Client.PutAsJsonAsync($"{ApiRoutes.Admin.Videos}/{id}", request);

        await response.ShouldBeValidationProblem(
            "MetaTitle",
            Localized<ArticleErrorMessage>(m => m.MetaTitleTooShort(ContentConstants.MinMetaTitleLength))
        );
    }

    [Fact]
    public async Task UpdateVideo_WithMetaDescriptionTooShort_ReturnsBadRequest()
    {
        Client.AuthenticateAsSuperAdmin();
        Guid id = Guid.NewGuid();
        AdminUpdateVideoRequest request = new AdminUpdateVideoRequestBuilder().WithMetaDescription("Too short").Build();

        var response = await Client.PutAsJsonAsync($"{ApiRoutes.Admin.Videos}/{id}", request);

        await response.ShouldBeValidationProblem(
            "MetaDescription",
            Localized<ArticleErrorMessage>(m => m.MetaDescriptionTooShort(ContentConstants.MinMetaDescriptionLength))
        );
    }

    [Fact]
    public async Task UpdateVideo_WhenTheTitleBaseIsUnchanged_KeepsTheSlug()
    {
        // Arrange — the stored slug already matches the incoming title, so this is a save, not a rename
        (CategoryEntity category, VideoEntity video) = await SeedVideoAsync(categoryId =>
            VideoFactory.CreateWithSlug(categoryId, "updated-video-title")
        );
        Client.AuthenticateAsSuperAdmin();
        AdminUpdateVideoRequest request = new AdminUpdateVideoRequestBuilder()
            .WithCategoryId(category.Id)
            .WithTitle("Updated Video Title")
            .WithDescription("An updated video description for integration testing.")
            .WithMetaTitle("Updated meta title")
            .WithMetaDescription("An updated meta description that comfortably exceeds the minimum length requirement.")
            .Build();

        // Act
        var response = await Client.PutAsJsonAsync($"{ApiRoutes.Admin.Videos}/{video.Id}", request);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        AdminUpdateVideoResponse body = await response.ReadAsAsync<AdminUpdateVideoResponse>();
        body.Video.Slug.Should().Be("updated-video-title");
    }
}
