using _116.Content.Domain.Entities;
using _116.Content.Domain.Enums;
using _116.Content.Domain.Events;
using _116.Content.Domain.Exceptions;
using _116.Content.Domain.StateMachines;
using _116.Shared.Domain.Exceptions;
using _116.Tests.TestData.Constants;
using AwesomeAssertions;
using Xunit;

namespace _116.Content.Unit.Tests.Domain.Entities;

/// <summary>
/// Unit tests for <see cref="VideoEntity"/>.
/// </summary>
public class VideoEntityTests
{
    private static readonly Guid CategoryId = Guid.NewGuid();
    private static readonly Guid AuthorId = Guid.NewGuid();
    private const string Description = TestConstants.Video.ValidDescription;

    #region CreateFree Tests

    [Fact]
    public void CreateFree_WithValidParams_ShouldCreateDraftVideo()
    {
        // Arrange
        var id = Guid.NewGuid();
        const string title = TestConstants.Video.ValidTitle;
        const string slug = TestConstants.Video.ValidSlug;

        // Act
        VideoEntity video = VideoEntity.CreateFree(id, CategoryId, title, slug, AuthorId, Description);

        // Assert
        video.Id.Should().Be(id);
        video.CategoryId.Should().Be(CategoryId);
        video.Title.Should().Be(title);
        video.Slug.Value.Should().Be(slug);
        video.AuthorId.Should().Be(AuthorId);
        video.Status.Should().Be(EnumContentStatus.Draft);
        video.CustomerId.Should().BeNull();
        video.YoutubeVideoUrl.Should().BeNull();
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void CreateFree_WithEmptyTitle_ShouldThrowBadRequestException(string? invalidTitle)
    {
        // Act
        Action act = () =>
            VideoEntity.CreateFree(
                Guid.NewGuid(),
                CategoryId,
                invalidTitle!,
                TestConstants.Video.ValidSlug,
                AuthorId,
                Description
            );

        // Assert
        act.Should().Throw<ContentRuleException>().Which.Code.Should().Be(ContentRuleCodes.VideoTitleRequired);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void CreateFree_WithEmptySlug_ShouldThrowBadRequestException(string? invalidSlug)
    {
        // Act
        Action act = () =>
            VideoEntity.CreateFree(
                Guid.NewGuid(),
                CategoryId,
                TestConstants.Video.ValidTitle,
                invalidSlug!,
                AuthorId,
                Description
            );

        // Assert
        act.Should().Throw<ContentRuleException>().Which.Code.Should().Be(ContentRuleCodes.VideoSlugRequired);
    }

    #endregion

    #region CreatePaid Tests

    [Fact]
    public void CreatePaid_WithValidParams_ShouldSetCustomerAndOrderItem()
    {
        // Arrange
        var customerId = Guid.NewGuid();
        var orderItemId = Guid.NewGuid();

        // Act
        VideoEntity video = VideoEntity.CreatePaid(
            Guid.NewGuid(),
            customerId,
            orderItemId,
            CategoryId,
            TestConstants.Video.ValidTitle,
            TestConstants.Video.ValidSlug,
            AuthorId,
            Description
        );

        // Assert
        video.CustomerId.Should().Be(customerId);
        video.OrderItemId.Should().Be(orderItemId);
        video.Status.Should().Be(EnumContentStatus.Draft);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public void CreatePaid_WithEmptyTitle_ShouldThrowBadRequestException(string? invalidTitle)
    {
        // Act
        Action act = () =>
            VideoEntity.CreatePaid(
                Guid.NewGuid(),
                Guid.NewGuid(),
                Guid.NewGuid(),
                CategoryId,
                invalidTitle!,
                TestConstants.Video.ValidSlug,
                AuthorId,
                Description
            );

        // Assert
        act.Should().Throw<ContentRuleException>().Which.Code.Should().Be(ContentRuleCodes.VideoTitleRequired);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public void CreatePaid_WithEmptySlug_ShouldThrowBadRequestException(string? invalidSlug)
    {
        // Act
        Action act = () =>
            VideoEntity.CreatePaid(
                Guid.NewGuid(),
                Guid.NewGuid(),
                Guid.NewGuid(),
                CategoryId,
                TestConstants.Video.ValidTitle,
                invalidSlug!,
                AuthorId,
                Description
            );

        // Assert
        act.Should().Throw<ContentRuleException>().Which.Code.Should().Be(ContentRuleCodes.VideoSlugRequired);
    }

    #endregion

    #region Status Transition Tests

    [Fact]
    public void Submit_WhenDraft_ShouldTransitionToPendingPayment()
    {
        // Arrange
        VideoEntity video = VideoEntity.CreateFree(
            Guid.NewGuid(),
            CategoryId,
            TestConstants.Video.ValidTitle,
            TestConstants.Video.ValidSlug,
            AuthorId,
            Description
        );

        // Act
        bool result = video.Submit();

        // Assert
        result.Should().BeTrue();
        video.Status.Should().Be(EnumContentStatus.PendingPayment);
    }

    [Fact]
    public void Submit_WhenAlreadyPendingPayment_ShouldReturnFalse()
    {
        // Arrange
        VideoEntity video = VideoEntity.CreateFree(
            Guid.NewGuid(),
            CategoryId,
            TestConstants.Video.ValidTitle,
            TestConstants.Video.ValidSlug,
            AuthorId,
            Description
        );
        video.Submit();

        // Act
        bool result = video.Submit();

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public void Submit_WhenPublished_ShouldThrow()
    {
        // Arrange
        VideoEntity video = VideoEntity.CreateFree(
            Guid.NewGuid(),
            CategoryId,
            TestConstants.Video.ValidTitle,
            TestConstants.Video.ValidSlug,
            AuthorId,
            Description
        );
        video.AttachYoutubeVideoUrl(TestConstants.Video.ValidYoutubeVideoUrl, TestConstants.Clock.Instant);
        video.MarkPendingReview();
        video.Approve();
        video.Publish(TestConstants.Clock.Instant);

        // Act
        Action act = () => video.Submit();

        // Assert
        act.Should().Throw<DomainRuleException>().Which.Code.Should().Be(ContentRuleCodes.InvalidStatusTransition);
        video.Status.Should().Be(EnumContentStatus.Published);
    }

    [Fact]
    public void Approve_ShouldTransitionToApproved()
    {
        // Arrange
        VideoEntity video = VideoEntity.CreateFree(
            Guid.NewGuid(),
            CategoryId,
            TestConstants.Video.ValidTitle,
            TestConstants.Video.ValidSlug,
            AuthorId,
            Description
        );
        video.MarkPendingReview();

        // Act
        bool result = video.Approve();

        // Assert
        result.Should().BeTrue();
        video.Status.Should().Be(EnumContentStatus.Approved);
    }

    [Fact]
    public void Approve_WhenAlreadyApproved_ShouldReturnFalse()
    {
        // Arrange
        VideoEntity video = VideoEntity.CreateFree(
            Guid.NewGuid(),
            CategoryId,
            TestConstants.Video.ValidTitle,
            TestConstants.Video.ValidSlug,
            AuthorId,
            Description
        );
        video.MarkPendingReview();
        video.Approve();

        // Act
        bool result = video.Approve();

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public void Publish_WithYoutubeUrl_ShouldTransitionToPublished_AndSetPublishedAt()
    {
        // Arrange
        VideoEntity video = VideoEntity.CreateFree(
            Guid.NewGuid(),
            CategoryId,
            TestConstants.Video.ValidTitle,
            TestConstants.Video.ValidSlug,
            AuthorId,
            Description
        );
        video.AttachYoutubeVideoUrl(TestConstants.Video.ValidYoutubeVideoUrl, TestConstants.Clock.Instant);
        video.MarkPendingReview();
        video.Approve();

        // Act
        bool result = video.Publish(TestConstants.Clock.Instant);

        // Assert
        result.Should().BeTrue();
        video.Status.Should().Be(EnumContentStatus.Published);
        video.PublishedAt.Should().NotBeNull();
    }

    [Fact]
    public void Publish_WithYoutubeUrl_ShouldRaiseCommissionedContentPublishedEvent()
    {
        // Arrange
        VideoEntity video = VideoEntity.CreateFree(
            Guid.NewGuid(),
            CategoryId,
            TestConstants.Video.ValidTitle,
            TestConstants.Video.ValidSlug,
            AuthorId,
            Description
        );
        video.AttachYoutubeVideoUrl(TestConstants.Video.ValidYoutubeVideoUrl, TestConstants.Clock.Instant);
        video.MarkPendingReview();
        video.Approve();
        video.ClearDomainEvents();

        // Act
        video.Publish(TestConstants.Clock.Instant);

        // Assert
        video
            .DomainEvents.OfType<CommissionedContentPublishedEvent>()
            .Should()
            .ContainSingle()
            .Which.Should()
            .Be(
                new CommissionedContentPublishedEvent(
                    video.Id,
                    EnumCoreContentType.Video,
                    video.CustomerId,
                    video.Title,
                    video.Slug
                )
            );
    }

    [Fact]
    public void Publish_WithoutYoutubeUrl_ShouldThrow()
    {
        // Arrange
        VideoEntity video = VideoEntity.CreateFree(
            Guid.NewGuid(),
            CategoryId,
            TestConstants.Video.ValidTitle,
            TestConstants.Video.ValidSlug,
            AuthorId,
            Description
        );
        video.MarkPendingReview();
        video.Approve();

        // Act
        Action act = () => video.Publish(TestConstants.Clock.Instant);

        // Assert
        act.Should()
            .Throw<DomainRuleException>()
            .Which.Code.Should()
            .Be(ContentRuleCodes.PublicationRequiresYoutubeUrl);
    }

    [Fact]
    public void Publish_WhenAlreadyPublished_ShouldReturnFalse()
    {
        // Arrange
        VideoEntity video = VideoEntity.CreateFree(
            Guid.NewGuid(),
            CategoryId,
            TestConstants.Video.ValidTitle,
            TestConstants.Video.ValidSlug,
            AuthorId,
            Description
        );
        video.AttachYoutubeVideoUrl(TestConstants.Video.ValidYoutubeVideoUrl, TestConstants.Clock.Instant);
        video.MarkPendingReview();
        video.Approve();
        video.Publish(TestConstants.Clock.Instant);

        // Act
        bool result = video.Publish(TestConstants.Clock.Instant);

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public void Reject_ShouldSetRejectionReason()
    {
        // Arrange
        VideoEntity video = VideoEntity.CreateFree(
            Guid.NewGuid(),
            CategoryId,
            TestConstants.Video.ValidTitle,
            TestConstants.Video.ValidSlug,
            AuthorId,
            Description
        );
        const string reason = TestConstants.Video.ValidRejectionReason;
        video.MarkPendingReview();

        // Act
        bool result = video.Reject(reason);

        // Assert
        result.Should().BeTrue();
        video.Status.Should().Be(EnumContentStatus.Rejected);
        video.RejectionReason.Should().Be(reason);
    }

    [Fact]
    public void Reject_ShouldRaiseCommissionedContentRejectedEvent()
    {
        // Arrange
        VideoEntity video = VideoEntity.CreateFree(
            Guid.NewGuid(),
            CategoryId,
            TestConstants.Video.ValidTitle,
            TestConstants.Video.ValidSlug,
            AuthorId,
            Description
        );
        const string reason = TestConstants.Video.ValidRejectionReason;
        video.MarkPendingReview();

        // Act
        video.Reject(reason);

        // Assert
        video
            .DomainEvents.OfType<CommissionedContentRejectedEvent>()
            .Should()
            .ContainSingle()
            .Which.Should()
            .Be(
                new CommissionedContentRejectedEvent(
                    video.Id,
                    EnumCoreContentType.Video,
                    video.CustomerId,
                    video.Title,
                    reason
                )
            );
    }

    [Fact]
    public void Reject_WhenAlreadyRejected_ShouldReturnFalse()
    {
        // Arrange
        VideoEntity video = VideoEntity.CreateFree(
            Guid.NewGuid(),
            CategoryId,
            TestConstants.Video.ValidTitle,
            TestConstants.Video.ValidSlug,
            AuthorId,
            Description
        );
        video.MarkPendingReview();
        video.Reject(TestConstants.Video.ValidRejectionReason);

        // Act
        bool result = video.Reject(TestConstants.Video.ValidRejectionReason);

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public void Archive_ShouldTransitionToArchived()
    {
        // Arrange
        VideoEntity video = VideoEntity.CreateFree(
            Guid.NewGuid(),
            CategoryId,
            TestConstants.Video.ValidTitle,
            TestConstants.Video.ValidSlug,
            AuthorId,
            Description
        );
        video.AttachYoutubeVideoUrl(TestConstants.Video.ValidYoutubeVideoUrl, TestConstants.Clock.Instant);
        video.MarkPendingReview();
        video.Approve();
        video.Publish(TestConstants.Clock.Instant);

        // Act
        bool result = video.Archive();

        // Assert
        result.Should().BeTrue();
        video.Status.Should().Be(EnumContentStatus.Archived);
    }

    [Fact]
    public void Archive_WhenAlreadyArchived_ShouldReturnFalse()
    {
        // Arrange
        VideoEntity video = VideoEntity.CreateFree(
            Guid.NewGuid(),
            CategoryId,
            TestConstants.Video.ValidTitle,
            TestConstants.Video.ValidSlug,
            AuthorId,
            Description
        );
        video.AttachYoutubeVideoUrl(TestConstants.Video.ValidYoutubeVideoUrl, TestConstants.Clock.Instant);
        video.MarkPendingReview();
        video.Approve();
        video.Publish(TestConstants.Clock.Instant);
        video.Archive();

        // Act
        bool result = video.Archive();

        // Assert
        result.Should().BeFalse();
    }

    #endregion

    #region Domain Method Tests

    [Fact]
    public void AttachYoutubeUrl_WhenNoShootScheduled_ShouldSetYoutubeVideoUrl()
    {
        // Arrange
        VideoEntity video = VideoEntity.CreateFree(
            Guid.NewGuid(),
            CategoryId,
            TestConstants.Video.ValidTitle,
            TestConstants.Video.ValidSlug,
            AuthorId,
            Description
        );
        const string youtubeId = TestConstants.Video.ValidYoutubeVideoUrl;

        // Act
        video.AttachYoutubeVideoUrl(youtubeId, TestConstants.Clock.Instant);

        // Assert
        video.YoutubeVideoUrl.Should().Be(youtubeId);
    }

    [Fact]
    public void AttachYoutubeUrl_ShouldRaiseYoutubeUrlAttachedEventWithTheUrl()
    {
        // Arrange
        VideoEntity video = VideoEntity.CreateFree(
            Guid.NewGuid(),
            CategoryId,
            TestConstants.Video.ValidTitle,
            TestConstants.Video.ValidSlug,
            AuthorId,
            Description
        );
        const string youtubeUrl = TestConstants.Video.ValidYoutubeVideoUrl;
        video.ClearDomainEvents();

        // Act
        video.AttachYoutubeVideoUrl(youtubeUrl, TestConstants.Clock.Instant);

        // Assert
        video
            .DomainEvents.OfType<VideoYoutubeUrlAttachedEvent>()
            .Should()
            .ContainSingle()
            .Which.Should()
            .Be(new VideoYoutubeUrlAttachedEvent(video.Id, youtubeUrl));
    }

    [Fact]
    public void AttachYoutubeUrl_WhenShootIsInThePast_ShouldSetYoutubeVideoUrl()
    {
        // Arrange
        VideoEntity video = VideoEntity.CreateFree(
            Guid.NewGuid(),
            CategoryId,
            TestConstants.Video.ValidTitle,
            TestConstants.Video.ValidSlug,
            AuthorId,
            Description
        );
        video.ScheduleShoot(TestConstants.Clock.Instant.AddDays(-7));
        const string youtubeId = TestConstants.Video.ValidYoutubeVideoUrl;

        // Act
        video.AttachYoutubeVideoUrl(youtubeId, TestConstants.Clock.Instant);

        // Assert
        video.YoutubeVideoUrl.Should().Be(youtubeId);
    }

    [Fact]
    public void AttachYoutubeUrl_WhenShootIsInTheFuture_ShouldThrowBadRequestException()
    {
        // Arrange
        VideoEntity video = VideoEntity.CreateFree(
            Guid.NewGuid(),
            CategoryId,
            TestConstants.Video.ValidTitle,
            TestConstants.Video.ValidSlug,
            AuthorId,
            Description
        );
        DateTimeOffset futureShoot = DateTimeOffset.UtcNow.AddDays(30);
        video.ScheduleShoot(futureShoot);
        const string youtubeId = TestConstants.Video.ValidYoutubeVideoUrl;

        // Act
        Action act = () => video.AttachYoutubeVideoUrl(youtubeId, TestConstants.Clock.Instant);

        // Assert
        act.Should()
            .Throw<ContentRuleException>()
            .Which.Code.Should()
            .Be(ContentRuleCodes.CannotAttachYoutubeUrlBeforeShoot);
    }

    [Fact]
    public void SetThumbnailFileId_ShouldSetThumbnailFileId()
    {
        // Arrange
        VideoEntity video = VideoEntity.CreateFree(
            Guid.NewGuid(),
            CategoryId,
            TestConstants.Video.ValidTitle,
            TestConstants.Video.ValidSlug,
            AuthorId,
            Description
        );
        Guid fileId = Guid.NewGuid();

        // Act
        video.SetThumbnailFileId(fileId);

        // Assert
        video.ThumbnailFileId.Should().Be(fileId);
    }

    [Fact]
    public void ScheduleShoot_ShouldSetShootingScheduledAt()
    {
        // Arrange
        VideoEntity video = VideoEntity.CreateFree(
            Guid.NewGuid(),
            CategoryId,
            TestConstants.Video.ValidTitle,
            TestConstants.Video.ValidSlug,
            AuthorId,
            Description
        );
        DateTimeOffset scheduledAt = DateTimeOffset.UtcNow.AddDays(14);

        // Act
        video.ScheduleShoot(scheduledAt);

        // Assert
        video.ShootingScheduledAt.Should().Be(scheduledAt);
    }

    [Fact]
    public void ScheduleShoot_ShouldRaiseVideoShootScheduledEvent()
    {
        // Arrange
        VideoEntity video = VideoEntity.CreateFree(
            Guid.NewGuid(),
            CategoryId,
            TestConstants.Video.ValidTitle,
            TestConstants.Video.ValidSlug,
            AuthorId,
            Description
        );
        DateTimeOffset scheduledAt = DateTimeOffset.UtcNow.AddDays(14);

        // Act
        video.ScheduleShoot(scheduledAt);

        // Assert
        video
            .DomainEvents.OfType<VideoShootScheduledEvent>()
            .Should()
            .ContainSingle()
            .Which.Should()
            .Be(new VideoShootScheduledEvent(video.Id, video.CustomerId, video.Title, scheduledAt));
    }

    [Fact]
    public void StampPromotion_ShouldSetIsPromotedAndPromotedUntil()
    {
        // Arrange
        VideoEntity video = VideoEntity.CreateFree(
            Guid.NewGuid(),
            CategoryId,
            TestConstants.Video.ValidTitle,
            TestConstants.Video.ValidSlug,
            AuthorId,
            Description
        );
        DateTimeOffset until = DateTimeOffset.UtcNow.AddDays(7);

        // Act
        video.StampPromotion(Guid.NewGuid(), until);

        // Assert
        video.IsPromoted.Should().BeTrue();
        video.PromotedUntil.Should().Be(until);
    }

    [Fact]
    public void ForceUnpromote_WhenVideoIsPromoted_ShouldClearPromotionAndRecordAudit()
    {
        // Arrange
        const string superAdminId = "super-admin-uuid";
        const string reason = "government takedown request";

        VideoEntity video = VideoEntity.CreateFree(
            Guid.NewGuid(),
            CategoryId,
            TestConstants.Video.ValidTitle,
            TestConstants.Video.ValidSlug,
            AuthorId,
            Description
        );
        video.StampPromotion(Guid.NewGuid(), DateTimeOffset.UtcNow.AddDays(7));

        // Act
        video.ForceUnpromote(superAdminId, reason, TestConstants.Clock.Instant);

        // Assert
        video.IsPromoted.Should().BeFalse();
        video.PromotedUntil.Should().BeNull();
        video.PromotionLevelId.Should().BeNull();
        video.UnpromotedBy.Should().Be(superAdminId);
        video.UnpromotedReason.Should().Be(reason);
        video.UnpromotedAt.Should().NotBeNull();
        video.UnpromotedAt!.Value.Should().Be(TestConstants.Clock.Instant);
    }

    [Fact]
    public void ForceUnpromote_ShouldRaiseContentPromotionRemovedEvent()
    {
        // Arrange
        const string reason = "policy violation";
        VideoEntity video = VideoEntity.CreateFree(
            Guid.NewGuid(),
            CategoryId,
            TestConstants.Video.ValidTitle,
            TestConstants.Video.ValidSlug,
            AuthorId,
            Description
        );
        video.StampPromotion(Guid.NewGuid(), DateTimeOffset.UtcNow.AddDays(7));
        video.ClearDomainEvents();

        // Act
        video.ForceUnpromote("super-admin-uuid", reason, TestConstants.Clock.Instant);

        // Assert
        video
            .DomainEvents.OfType<ContentPromotionRemovedEvent>()
            .Should()
            .ContainSingle()
            .Which.Should()
            .Be(
                new ContentPromotionRemovedEvent(
                    video.Id,
                    EnumCoreContentType.Video,
                    video.CustomerId,
                    video.Title,
                    reason
                )
            );
    }

    [Fact]
    public void ForceUnpromote_WhenVideoIsNotPromoted_ShouldThrowBadRequestException()
    {
        // Arrange
        VideoEntity video = VideoEntity.CreateFree(
            Guid.NewGuid(),
            CategoryId,
            TestConstants.Video.ValidTitle,
            TestConstants.Video.ValidSlug,
            AuthorId,
            Description
        );

        // Act
        Action act = () => video.ForceUnpromote("super-admin-uuid", "reason", TestConstants.Clock.Instant);

        // Assert
        act.Should().Throw<ContentRuleException>().Which.Code.Should().Be(ContentRuleCodes.VideoNotPromoted);
    }

    [Fact]
    public void ForceUnpromote_ShouldNotAffectOtherFields()
    {
        // Arrange
        VideoEntity video = VideoEntity.CreateFree(
            Guid.NewGuid(),
            CategoryId,
            TestConstants.Video.ValidTitle,
            TestConstants.Video.ValidSlug,
            AuthorId,
            Description
        );
        video.AttachYoutubeVideoUrl(TestConstants.Video.ValidYoutubeVideoUrl, TestConstants.Clock.Instant);
        video.MarkPendingReview();
        video.Approve();
        video.Publish(TestConstants.Clock.Instant);
        video.StampSocialBoost();
        video.StampPromotion(Guid.NewGuid(), DateTimeOffset.UtcNow.AddDays(7));

        // Act
        video.ForceUnpromote("super-admin-uuid", "reason", TestConstants.Clock.Instant);

        // Assert
        video.Status.Should().Be(EnumContentStatus.Published);
        video.SocialBoost.Should().BeTrue();
        video.Title.Should().Be(TestConstants.Video.ValidTitle);
        video.Slug.Value.Should().Be(TestConstants.Video.ValidSlug);
    }

    [Fact]
    public void EditVerbs_ShouldEachSetTheirOwnFields()
    {
        // Arrange
        VideoEntity video = VideoEntity.CreateFree(
            Guid.NewGuid(),
            CategoryId,
            TestConstants.Video.ValidTitle,
            TestConstants.Video.ValidSlug,
            AuthorId,
            Description
        );
        Guid newCategoryId = Guid.NewGuid();
        Guid customerId = Guid.NewGuid();
        Guid orderItemId = Guid.NewGuid();

        // Act
        video.ReviseCategory(categoryId: newCategoryId);
        video.ReviseTitle(title: "Updated Title");
        video.ReviseDescription(description: "Updated description");
        video.AssignCommission(customerId: customerId, orderItemId: orderItemId, socialBoost: true);
        video.ReviseSeo(metaTitle: "Updated Meta", metaDescription: "Updated description");

        // Assert
        video.CategoryId.Should().Be(newCategoryId);
        video.Title.Should().Be("Updated Title");
        video.Slug.Value.Should().Be(TestConstants.Video.ValidSlug);
        video.Description.Should().Be("Updated description");
        video.CustomerId.Should().Be(customerId);
        video.OrderItemId.Should().Be(orderItemId);
        video.SocialBoost.Should().BeTrue();
        video.MetaTitle.Should().Be("Updated Meta");
        video.MetaDescription.Should().Be("Updated description");
    }

    [Fact]
    public void EditVerbs_WithUnchangedValues_ShouldEachReportFalse()
    {
        // Arrange
        VideoEntity video = VideoEntity.CreateFree(
            Guid.NewGuid(),
            CategoryId,
            TestConstants.Video.ValidTitle,
            TestConstants.Video.ValidSlug,
            AuthorId,
            Description
        );

        // Act & Assert
        video.ReviseCategory(categoryId: CategoryId).Should().BeFalse();
        video.ReviseTitle(title: video.Title).Should().BeFalse();
        video.ReviseDescription(description: Description).Should().BeFalse();
        video.AssignCommission(customerId: null, orderItemId: null, socialBoost: false).Should().BeFalse();
        video.ReviseSeo(metaTitle: null, metaDescription: null).Should().BeFalse();
    }

    [Fact]
    public void ReviseSeo_ShouldSetMetaFields()
    {
        // Arrange
        VideoEntity video = VideoEntity.CreateFree(
            Guid.NewGuid(),
            CategoryId,
            TestConstants.Video.ValidTitle,
            TestConstants.Video.ValidSlug,
            AuthorId,
            Description
        );

        // Act
        video.ReviseSeo("My SEO Title", "My SEO Description");

        // Assert
        video.MetaTitle.Should().Be("My SEO Title");
        video.MetaDescription.Should().Be("My SEO Description");
    }

    [Fact]
    public void StampSocialBoost_ShouldSetSocialBoostTrue()
    {
        // Arrange
        VideoEntity video = VideoEntity.CreateFree(
            Guid.NewGuid(),
            CategoryId,
            TestConstants.Video.ValidTitle,
            TestConstants.Video.ValidSlug,
            AuthorId,
            Description
        );

        // Act
        video.StampSocialBoost();

        // Assert
        video.SocialBoost.Should().BeTrue();
    }

    [Fact]
    public void MarkPendingReview_ShouldTransitionToPendingReview()
    {
        // Arrange
        VideoEntity video = VideoEntity.CreateFree(
            Guid.NewGuid(),
            CategoryId,
            TestConstants.Video.ValidTitle,
            TestConstants.Video.ValidSlug,
            AuthorId,
            Description
        );

        // Act
        bool result = video.MarkPendingReview();

        // Assert
        result.Should().BeTrue();
        video.Status.Should().Be(EnumContentStatus.PendingReview);
    }

    [Fact]
    public void MarkPendingReview_WhenAlreadyPendingReview_ShouldReturnFalse()
    {
        // Arrange
        VideoEntity video = VideoEntity.CreateFree(
            Guid.NewGuid(),
            CategoryId,
            TestConstants.Video.ValidTitle,
            TestConstants.Video.ValidSlug,
            AuthorId,
            Description
        );
        video.MarkPendingReview();

        // Act
        bool result = video.MarkPendingReview();

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public void MarkPendingReview_WhenAlreadyPublished_ShouldReturnFalseAndNotDisturbPublishedStatus()
    {
        // Arrange
        VideoEntity video = VideoEntity.CreateFree(
            Guid.NewGuid(),
            CategoryId,
            TestConstants.Video.ValidTitle,
            TestConstants.Video.ValidSlug,
            AuthorId,
            Description
        );
        video.AttachYoutubeVideoUrl(TestConstants.Video.ValidYoutubeVideoUrl, TestConstants.Clock.Instant);
        video.MarkPendingReview();
        video.Approve();
        video.Publish(TestConstants.Clock.Instant);

        // Act
        bool result = video.MarkPendingReview();

        // Assert
        result.Should().BeFalse();
        video.Status.Should().Be(EnumContentStatus.Published);
    }

    [Fact]
    public void MarkPendingReview_WhenAlreadyApproved_ShouldReturnFalseAndKeepApprovedStatus()
    {
        // Arrange
        // content back into the review queue.
        VideoEntity video = VideoEntity.CreateFree(
            Guid.NewGuid(),
            CategoryId,
            TestConstants.Video.ValidTitle,
            TestConstants.Video.ValidSlug,
            AuthorId,
            Description
        );
        video.MarkPendingReview();
        video.Approve();

        // Act
        bool result = video.MarkPendingReview();

        // Assert
        result.Should().BeFalse();
        video.Status.Should().Be(EnumContentStatus.Approved);
    }

    [Fact]
    public void MarkPendingReview_WhenRejected_ShouldReturnTrueSoTheContentCanBeResubmitted()
    {
        // Arrange
        VideoEntity video = VideoEntity.CreateFree(
            Guid.NewGuid(),
            CategoryId,
            TestConstants.Video.ValidTitle,
            TestConstants.Video.ValidSlug,
            AuthorId,
            Description
        );
        video.MarkPendingReview();
        video.Reject("needs a better cut");

        // Act
        bool result = video.MarkPendingReview();

        // Assert
        result.Should().BeTrue();
        video.Status.Should().Be(EnumContentStatus.PendingReview);
    }

    [Fact]
    public void LinkArtist_ShouldSetArtistId()
    {
        // Arrange
        VideoEntity video = VideoEntity.CreateFree(
            Guid.NewGuid(),
            CategoryId,
            TestConstants.Video.ValidTitle,
            TestConstants.Video.ValidSlug,
            AuthorId,
            Description
        );
        Guid artistId = Guid.NewGuid();

        // Act
        video.LinkArtist(artistId);

        // Assert
        video.ArtistId.Should().Be(artistId);
    }

    [Fact]
    public void UnlinkArtist_ShouldClearArtistId()
    {
        // Arrange
        VideoEntity video = VideoEntity.CreateFree(
            Guid.NewGuid(),
            CategoryId,
            TestConstants.Video.ValidTitle,
            TestConstants.Video.ValidSlug,
            AuthorId,
            Description
        );
        video.LinkArtist(Guid.NewGuid());

        // Act
        video.UnlinkArtist();

        // Assert
        video.ArtistId.Should().BeNull();
    }

    [Fact]
    public void UnlinkArtist_ShouldNotAffectOtherFields()
    {
        // Arrange
        VideoEntity video = VideoEntity.CreateFree(
            Guid.NewGuid(),
            CategoryId,
            TestConstants.Video.ValidTitle,
            TestConstants.Video.ValidSlug,
            AuthorId,
            Description
        );
        video.LinkArtist(Guid.NewGuid());

        // Act
        video.UnlinkArtist();

        // Assert
        video.Title.Should().Be(TestConstants.Video.ValidTitle);
        video.Slug.Value.Should().Be(TestConstants.Video.ValidSlug);
    }

    #endregion

    [Fact]
    public void Publish_ShouldRaiseVideoPublishedEvent()
    {
        // Arrange
        VideoEntity video = VideoEntity.CreateFree(
            Guid.NewGuid(),
            CategoryId,
            TestConstants.Video.ValidTitle,
            TestConstants.Video.ValidSlug,
            AuthorId,
            Description
        );
        video.AttachYoutubeVideoUrl(TestConstants.Video.ValidYoutubeVideoUrl, TestConstants.Clock.Instant);
        video.MarkPendingReview();
        video.Approve();
        video.ClearDomainEvents();

        // Act
        video.Publish(TestConstants.Clock.Instant);

        // Assert
        video
            .DomainEvents.OfType<VideoPublishedEvent>()
            .Should()
            .ContainSingle()
            .Which.Should()
            .Be(new VideoPublishedEvent(video.Id));
    }

    [Fact]
    public void Reject_WhenPublished_ShouldRaiseVideoUnpublishedEvent()
    {
        // Arrange
        VideoEntity video = VideoEntity.CreateFree(
            Guid.NewGuid(),
            CategoryId,
            TestConstants.Video.ValidTitle,
            TestConstants.Video.ValidSlug,
            AuthorId,
            Description
        );
        video.AttachYoutubeVideoUrl(TestConstants.Video.ValidYoutubeVideoUrl, TestConstants.Clock.Instant);
        video.MarkPendingReview();
        video.Approve();
        video.Publish(TestConstants.Clock.Instant);
        video.ClearDomainEvents();
        video.MarkPendingReview();

        // Act
        video.Reject("not suitable anymore");

        // Assert
        video
            .DomainEvents.OfType<VideoUnpublishedEvent>()
            .Should()
            .ContainSingle()
            .Which.Should()
            .Be(new VideoUnpublishedEvent(video.Id));
    }

    [Fact]
    public void Reject_WhenNotPublished_ShouldNotRaiseVideoUnpublishedEvent()
    {
        // Arrange
        VideoEntity video = VideoEntity.CreateFree(
            Guid.NewGuid(),
            CategoryId,
            TestConstants.Video.ValidTitle,
            TestConstants.Video.ValidSlug,
            AuthorId,
            Description
        );
        video.MarkPendingReview();
        video.ClearDomainEvents();
        video.MarkPendingReview();

        // Act
        video.Reject("not suitable");

        // Assert
        video.DomainEvents.OfType<VideoUnpublishedEvent>().Should().BeEmpty();
    }

    [Fact]
    public void Archive_WhenPublished_ShouldRaiseVideoUnpublishedEvent()
    {
        // Arrange
        VideoEntity video = VideoEntity.CreateFree(
            Guid.NewGuid(),
            CategoryId,
            TestConstants.Video.ValidTitle,
            TestConstants.Video.ValidSlug,
            AuthorId,
            Description
        );
        video.AttachYoutubeVideoUrl(TestConstants.Video.ValidYoutubeVideoUrl, TestConstants.Clock.Instant);
        video.MarkPendingReview();
        video.Approve();
        video.Publish(TestConstants.Clock.Instant);
        video.ClearDomainEvents();

        // Act
        video.Archive();

        // Assert
        video
            .DomainEvents.OfType<VideoUnpublishedEvent>()
            .Should()
            .ContainSingle()
            .Which.Should()
            .Be(new VideoUnpublishedEvent(video.Id));
    }

    [Fact]
    public void Archive_WhenNotPublished_ShouldNotRaiseVideoUnpublishedEvent()
    {
        // Arrange
        VideoEntity video = VideoEntity.CreateFree(
            Guid.NewGuid(),
            CategoryId,
            TestConstants.Video.ValidTitle,
            TestConstants.Video.ValidSlug,
            AuthorId,
            Description
        );
        video.ClearDomainEvents();
        video.MarkPendingReview();
        video.Approve();

        // Act
        video.Archive();

        // Assert
        video.DomainEvents.Should().BeEmpty();
    }

    [Fact]
    public void MarkDeleted_ShouldRaiseVideoDeletedEventWithCapturedThumbnail()
    {
        // Arrange
        var thumbnailFileId = Guid.NewGuid();
        VideoEntity video = VideoEntity.CreateFree(
            Guid.NewGuid(),
            CategoryId,
            TestConstants.Video.ValidTitle,
            TestConstants.Video.ValidSlug,
            AuthorId,
            Description
        );
        video.SetThumbnailFileId(thumbnailFileId);
        video.ClearDomainEvents();

        // Act
        video.MarkDeleted();

        // Assert
        video
            .DomainEvents.OfType<VideoDeletedEvent>()
            .Should()
            .ContainSingle()
            .Which.Should()
            .Be(new VideoDeletedEvent(video.Id, thumbnailFileId));
    }

    [Fact]
    public void ReviseSlug_WithANewSlug_ShouldMoveTheRecord()
    {
        // Arrange
        var video = VideoEntity.CreateFree(
            Guid.NewGuid(),
            CategoryId,
            TestConstants.Video.ValidTitle,
            "a-slug",
            AuthorId,
            Description
        );

        // Act
        bool changed = video.ReviseSlug("a-brand-new-slug");

        // Assert
        changed.Should().BeTrue();
        video.Slug.Value.Should().Be("a-brand-new-slug");
    }

    [Fact]
    public void ReviseSlug_WithTheSameSlug_ShouldReportNoChange()
    {
        // Arrange
        var video = VideoEntity.CreateFree(
            Guid.NewGuid(),
            CategoryId,
            TestConstants.Video.ValidTitle,
            "a-slug",
            AuthorId,
            Description
        );
        string current = video.Slug.Value;

        // Act
        bool changed = video.ReviseSlug(current);

        // Assert
        changed.Should().BeFalse();
        video.Slug.Value.Should().Be(current);
    }
}
