using _116.Content.Application.Editorial.UseCases.Admin.Commands.UpdateShortVideo.V1;
using _116.Content.Application.Shared.Errors.Messages;
using _116.Content.Domain.Constants;
using _116.Content.Domain.Entities;
using _116.Content.Infrastructure.Persistence;
using _116.Content.TestData.Factories;

namespace _116.Content.Integration.Tests.Application.Editorial.UseCases.Admin.Commands.UpdateShortVideo.V1;

/// <summary>
/// Integration tests for the AdminUpdateShortVideo endpoint.
/// Metadata is updated via JSON; the video file is replaced separately.
/// </summary>
[Collection("Database")]
public class AdminUpdateShortVideoEndpointV1Tests(PostgresFixture db) : BaseApiTest(db)
{
    private static object BuildRequest(string title, Guid? videoId = null) => new { Title = title, VideoId = videoId };

    [Fact]
    public async Task UpdateShortVideo_WithNoAuth_ReturnsUnauthorized()
    {
        Client.ClearAuthentication();
        Guid nonExistentId = Guid.NewGuid();

        var response = await Client.PutAsJsonAsync(
            $"{ApiRoutes.Admin.Shorts}/{nonExistentId}",
            BuildRequest("Updated Title")
        );

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task UpdateShortVideo_AsVisitor_ReturnsForbidden()
    {
        Client.AuthenticateAsVisitor();
        Guid nonExistentId = Guid.NewGuid();

        var response = await Client.PutAsJsonAsync(
            $"{ApiRoutes.Admin.Shorts}/{nonExistentId}",
            BuildRequest("Updated Title")
        );

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task UpdateShortVideo_AsAdmin_WhenNotFound_ReturnsNotFound()
    {
        Client.AuthenticateAsAdmin();
        Guid nonExistentId = Guid.NewGuid();

        var response = await Client.PutAsJsonAsync(
            $"{ApiRoutes.Admin.Shorts}/{nonExistentId}",
            BuildRequest("Updated Title")
        );

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task UpdateShortVideo_WithInvalidGuid_ShouldReturnBadRequest()
    {
        Client.AuthenticateAsSuperAdmin();

        var response = await Client.PutAsJsonAsync(
            $"{ApiRoutes.Admin.Shorts}/not-a-guid",
            BuildRequest("Updated Title")
        );

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task UpdateShortVideo_WithEmptyTitle_ShouldReturnBadRequest()
    {
        Client.AuthenticateAsSuperAdmin();
        Guid id = Guid.NewGuid();

        var response = await Client.PutAsJsonAsync($"{ApiRoutes.Admin.Shorts}/{id}", BuildRequest(string.Empty));

        await response.ShouldBeValidationProblem("Title", Localized<ShortVideoErrorMessage>(m => m.TitleRequired()));
    }

    [Fact]
    public async Task UpdateShortVideo_AsSuperAdmin_WithValidData_ReturnsOkAndPersists()
    {
        ShortVideoEntity shortVideo = await SeedAsync<ContentDbContext, ShortVideoEntity>(ctx =>
        {
            ShortVideoEntity entity = ShortVideoFactory.Create();
            ctx.ShortVideos.Add(entity);
            return entity;
        });

        Client.AuthenticateAsSuperAdmin();

        var response = await Client.PutAsJsonAsync(
            $"{ApiRoutes.Admin.Shorts}/{shortVideo.Id}",
            BuildRequest("Updated Short Video Title")
        );

        response.StatusCode.Should().Be(HttpStatusCode.OK);

        AdminUpdateShortVideoResponse body = await response.ReadAsAsync<AdminUpdateShortVideoResponse>();
        body.ShortVideo.Id.Should().Be(shortVideo.Id);
        body.ShortVideo.Title.Should().Be("Updated Short Video Title");

        await using ContentDbContext verifyContext = CreateDbContext<ContentDbContext>();
        ShortVideoEntity? persisted = await verifyContext.ShortVideos.FindAsync(shortVideo.Id);
        persisted!.Title.Should().Be("Updated Short Video Title");
    }

    [Fact]
    public async Task UpdateShortVideo_WithTitleTooLong_ReturnsBadRequest()
    {
        Client.AuthenticateAsSuperAdmin();
        Guid id = Guid.NewGuid();

        var response = await Client.PutAsJsonAsync(
            $"{ApiRoutes.Admin.Shorts}/{id}",
            BuildRequest(new string('T', 300))
        );

        await response.ShouldBeValidationProblem(
            "Title",
            Localized<ShortVideoErrorMessage>(m => m.TitleTooLong(ContentConstants.MaxShortVideoTitleLength))
        );
    }

    [Fact]
    public async Task UpdateShortVideo_WhenTheTitleBaseIsUnchanged_KeepsTheSlug()
    {
        // Arrange — the stored slug already matches the incoming title, so this is a save, not a rename
        ShortVideoEntity shortVideo = await SeedAsync<ContentDbContext, ShortVideoEntity>(ctx =>
        {
            ShortVideoEntity entity = ShortVideoFactory.CreateWithSlug("updated-title");
            ctx.ShortVideos.Add(entity);
            return entity;
        });

        Client.AuthenticateAsSuperAdmin();

        // Act
        var response = await Client.PutAsJsonAsync(
            $"{ApiRoutes.Admin.Shorts}/{shortVideo.Id}",
            BuildRequest("Updated Title")
        );

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        await using ContentDbContext ctx = CreateDbContext<ContentDbContext>();
        ShortVideoEntity? persisted = await ctx.ShortVideos.FindAsync(shortVideo.Id);
        persisted!.Slug.Value.Should().Be("updated-title");
    }
}
