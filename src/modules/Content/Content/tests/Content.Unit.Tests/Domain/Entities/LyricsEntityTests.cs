using _116.Content.Domain.Entities;
using _116.Content.Domain.Enums;
using _116.Content.Domain.Events;
using _116.Content.Domain.Exceptions;
using _116.Content.Domain.StateMachines;
using _116.Tests.TestData.Constants;
using AwesomeAssertions;
using Xunit;

namespace _116.Content.Unit.Tests.Domain.Entities;

/// <summary>
/// Unit tests for <see cref="LyricsEntity"/>.
/// </summary>
public class LyricsEntityTests
{
    private static readonly Guid CategoryId = Guid.NewGuid();
    private static readonly Guid AuthorId = Guid.NewGuid();

    #region CreateFree Tests

    [Fact]
    public void CreateFree_WithValidParams_ShouldCreateDraftLyrics()
    {
        // Arrange
        var id = Guid.NewGuid();
        const string songTitle = TestConstants.Lyrics.ValidSongTitle;
        const string artistName = TestConstants.Lyrics.ValidArtistName;
        const string lyricsText = TestConstants.Lyrics.ValidLyricsText;
        const string language = TestConstants.Lyrics.ValidLanguage;
        const string slug = TestConstants.Lyrics.ValidSlug;

        // Act
        LyricsEntity lyrics = LyricsEntity.CreateFree(
            id,
            CategoryId,
            null,
            songTitle,
            artistName,
            lyricsText,
            language,
            slug,
            AuthorId
        );

        // Assert
        lyrics.Id.Should().Be(id);
        lyrics.CategoryId.Should().Be(CategoryId);
        lyrics.VideoId.Should().BeNull();
        lyrics.SongTitle.Should().Be(songTitle);
        lyrics.ArtistName.Should().Be(artistName);
        lyrics.LyricsText.Should().Be(lyricsText);
        lyrics.Language.Should().Be(language);
        lyrics.Slug.Value.Should().Be(slug);
        lyrics.AuthorId.Should().Be(AuthorId);
        lyrics.Status.Should().Be(EnumContentStatus.Draft);
        lyrics.CustomerId.Should().BeNull();
        lyrics.OrderItemId.Should().BeNull();
    }

    [Fact]
    public void CreateFree_WithVideoId_ShouldLinkVideo()
    {
        // Arrange
        var videoId = Guid.NewGuid();

        // Act
        LyricsEntity lyrics = LyricsEntity.CreateFree(
            Guid.NewGuid(),
            CategoryId,
            videoId,
            TestConstants.Lyrics.ValidSongTitle,
            TestConstants.Lyrics.ValidArtistName,
            TestConstants.Lyrics.ValidLyricsText,
            TestConstants.Lyrics.ValidLanguage,
            TestConstants.Lyrics.ValidSlug,
            AuthorId
        );

        // Assert
        lyrics.VideoId.Should().Be(videoId);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void CreateFree_WithEmptySongTitle_ShouldThrowBadRequestException(string? invalidSongTitle)
    {
        // Act
        Action act = () =>
            LyricsEntity.CreateFree(
                Guid.NewGuid(),
                CategoryId,
                null,
                invalidSongTitle!,
                TestConstants.Lyrics.ValidArtistName,
                TestConstants.Lyrics.ValidLyricsText,
                TestConstants.Lyrics.ValidLanguage,
                TestConstants.Lyrics.ValidSlug,
                AuthorId
            );

        // Assert
        act.Should().Throw<ContentRuleException>().Which.Code.Should().Be(ContentRuleCodes.SongTitleRequired);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void CreateFree_WithEmptyArtistName_ShouldThrowBadRequestException(string? invalidArtistName)
    {
        // Act
        Action act = () =>
            LyricsEntity.CreateFree(
                Guid.NewGuid(),
                CategoryId,
                null,
                TestConstants.Lyrics.ValidSongTitle,
                invalidArtistName!,
                TestConstants.Lyrics.ValidLyricsText,
                TestConstants.Lyrics.ValidLanguage,
                TestConstants.Lyrics.ValidSlug,
                AuthorId
            );

        // Assert
        act.Should().Throw<ContentRuleException>().Which.Code.Should().Be(ContentRuleCodes.LyricsArtistNameRequired);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void CreateFree_WithEmptyLyricsText_ShouldThrowBadRequestException(string? invalidLyricsText)
    {
        // Act
        Action act = () =>
            LyricsEntity.CreateFree(
                Guid.NewGuid(),
                CategoryId,
                null,
                TestConstants.Lyrics.ValidSongTitle,
                TestConstants.Lyrics.ValidArtistName,
                invalidLyricsText!,
                TestConstants.Lyrics.ValidLanguage,
                TestConstants.Lyrics.ValidSlug,
                AuthorId
            );

        // Assert
        act.Should().Throw<ContentRuleException>().Which.Code.Should().Be(ContentRuleCodes.LyricsTextRequired);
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
        LyricsEntity lyrics = LyricsEntity.CreatePaid(
            Guid.NewGuid(),
            customerId,
            orderItemId,
            CategoryId,
            null,
            TestConstants.Lyrics.ValidSongTitle,
            TestConstants.Lyrics.ValidArtistName,
            TestConstants.Lyrics.ValidLyricsText,
            TestConstants.Lyrics.ValidLanguage,
            TestConstants.Lyrics.ValidSlug,
            AuthorId
        );

        // Assert
        lyrics.CustomerId.Should().Be(customerId);
        lyrics.OrderItemId.Should().Be(orderItemId);
        lyrics.Status.Should().Be(EnumContentStatus.Draft);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public void CreatePaid_WithEmptySongTitle_ShouldThrowBadRequestException(string? invalidSongTitle)
    {
        // Act
        Action act = () =>
            LyricsEntity.CreatePaid(
                Guid.NewGuid(),
                Guid.NewGuid(),
                Guid.NewGuid(),
                CategoryId,
                null,
                invalidSongTitle!,
                TestConstants.Lyrics.ValidArtistName,
                TestConstants.Lyrics.ValidLyricsText,
                TestConstants.Lyrics.ValidLanguage,
                TestConstants.Lyrics.ValidSlug,
                AuthorId
            );

        // Assert
        act.Should().Throw<ContentRuleException>().Which.Code.Should().Be(ContentRuleCodes.SongTitleRequired);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public void CreatePaid_WithEmptyArtistName_ShouldThrowBadRequestException(string? invalidArtistName)
    {
        // Act
        Action act = () =>
            LyricsEntity.CreatePaid(
                Guid.NewGuid(),
                Guid.NewGuid(),
                Guid.NewGuid(),
                CategoryId,
                null,
                TestConstants.Lyrics.ValidSongTitle,
                invalidArtistName!,
                TestConstants.Lyrics.ValidLyricsText,
                TestConstants.Lyrics.ValidLanguage,
                TestConstants.Lyrics.ValidSlug,
                AuthorId
            );

        // Assert
        act.Should().Throw<ContentRuleException>().Which.Code.Should().Be(ContentRuleCodes.LyricsArtistNameRequired);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public void CreatePaid_WithEmptyLyricsText_ShouldThrowBadRequestException(string? invalidLyricsText)
    {
        // Act
        Action act = () =>
            LyricsEntity.CreatePaid(
                Guid.NewGuid(),
                Guid.NewGuid(),
                Guid.NewGuid(),
                CategoryId,
                null,
                TestConstants.Lyrics.ValidSongTitle,
                TestConstants.Lyrics.ValidArtistName,
                invalidLyricsText!,
                TestConstants.Lyrics.ValidLanguage,
                TestConstants.Lyrics.ValidSlug,
                AuthorId
            );

        // Assert
        act.Should().Throw<ContentRuleException>().Which.Code.Should().Be(ContentRuleCodes.LyricsTextRequired);
    }
    #endregion

    #region Status Transition Tests

    [Fact]
    public void Submit_WhenDraft_ShouldTransitionToPendingPayment()
    {
        // Arrange
        LyricsEntity lyrics = CreateFreeLyrics();

        // Act
        bool result = lyrics.Submit();

        // Assert
        result.Should().BeTrue();
        lyrics.Status.Should().Be(EnumContentStatus.PendingPayment);
    }

    [Fact]
    public void Submit_WhenAlreadyPendingPayment_ShouldReturnFalse()
    {
        // Arrange
        LyricsEntity lyrics = CreateFreeLyrics();
        lyrics.Submit();

        // Act
        bool result = lyrics.Submit();

        // Assert
        result.Should().BeFalse();
        lyrics.Status.Should().Be(EnumContentStatus.PendingPayment);
    }

    [Fact]
    public void MarkPendingReview_ShouldTransitionToPendingReview()
    {
        // Arrange
        LyricsEntity lyrics = CreateFreeLyrics();

        // Act
        bool result = lyrics.MarkPendingReview();

        // Assert
        result.Should().BeTrue();
        lyrics.Status.Should().Be(EnumContentStatus.PendingReview);
    }

    [Fact]
    public void MarkPendingReview_WhenAlreadyPendingReview_ShouldReturnFalse()
    {
        // Arrange
        LyricsEntity lyrics = CreateFreeLyrics();
        lyrics.MarkPendingReview();

        // Act
        bool result = lyrics.MarkPendingReview();

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public void MarkPendingReview_WhenAlreadyApproved_ShouldReturnFalseAndKeepApprovedStatus()
    {
        // Arrange
        // content back into the review queue.
        LyricsEntity lyrics = CreateFreeLyrics();
        lyrics.MarkPendingReview();
        lyrics.Approve();

        // Act
        bool result = lyrics.MarkPendingReview();

        // Assert
        result.Should().BeFalse();
        lyrics.Status.Should().Be(EnumContentStatus.Approved);
    }

    [Fact]
    public void MarkPendingReview_WhenRejected_ShouldReturnTrueSoTheContentCanBeResubmitted()
    {
        // Arrange
        LyricsEntity lyrics = CreateFreeLyrics();
        lyrics.MarkPendingReview();
        lyrics.Reject("lyrics do not match the recording");

        // Act
        bool result = lyrics.MarkPendingReview();

        // Assert
        result.Should().BeTrue();
        lyrics.Status.Should().Be(EnumContentStatus.PendingReview);
    }

    [Fact]
    public void Approve_ShouldTransitionToApproved()
    {
        // Arrange
        LyricsEntity lyrics = CreateFreeLyrics();
        lyrics.MarkPendingReview();

        // Act
        bool result = lyrics.Approve();

        // Assert
        result.Should().BeTrue();
        lyrics.Status.Should().Be(EnumContentStatus.Approved);
    }

    [Fact]
    public void Approve_WhenAlreadyApproved_ShouldReturnFalse()
    {
        // Arrange
        LyricsEntity lyrics = CreateFreeLyrics();
        lyrics.MarkPendingReview();
        lyrics.Approve();

        // Act
        bool result = lyrics.Approve();

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public void Publish_ShouldTransitionToPublished_AndSetPublishedAt()
    {
        // Arrange
        LyricsEntity lyrics = CreateFreeLyrics();
        lyrics.MarkPendingReview();
        lyrics.Approve();

        // Act
        bool result = lyrics.Publish(TestConstants.Clock.Instant);

        // Assert
        result.Should().BeTrue();
        lyrics.Status.Should().Be(EnumContentStatus.Published);
        lyrics.PublishedAt.Should().NotBeNull();
    }

    [Fact]
    public void Publish_WhenAlreadyPublished_ShouldReturnFalse()
    {
        // Arrange
        LyricsEntity lyrics = CreateFreeLyrics();
        lyrics.MarkPendingReview();
        lyrics.Approve();
        lyrics.Publish(TestConstants.Clock.Instant);

        // Act
        bool result = lyrics.Publish(TestConstants.Clock.Instant);

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public void Publish_ShouldRaiseCommissionedContentPublishedEvent()
    {
        // Arrange
        LyricsEntity lyrics = CreateFreeLyrics();
        lyrics.MarkPendingReview();
        lyrics.Approve();
        lyrics.ClearDomainEvents();

        // Act
        lyrics.Publish(TestConstants.Clock.Instant);

        // Assert
        lyrics
            .DomainEvents.OfType<CommissionedContentPublishedEvent>()
            .Should()
            .ContainSingle()
            .Which.Should()
            .Be(
                new CommissionedContentPublishedEvent(
                    lyrics.Id,
                    EnumCoreContentType.Lyrics,
                    lyrics.CustomerId,
                    lyrics.SongTitle,
                    lyrics.Slug
                )
            );
    }

    [Fact]
    public void Reject_ShouldSetRejectionReason_AndTransitionToRejected()
    {
        // Arrange
        LyricsEntity lyrics = CreateFreeLyrics();
        const string reason = TestConstants.Lyrics.ValidRejectionReason;
        lyrics.MarkPendingReview();

        // Act
        bool result = lyrics.Reject(reason);

        // Assert
        result.Should().BeTrue();
        lyrics.Status.Should().Be(EnumContentStatus.Rejected);
        lyrics.RejectionReason.Should().Be(reason);
    }

    [Fact]
    public void Reject_ShouldRaiseCommissionedContentRejectedEvent()
    {
        // Arrange
        LyricsEntity lyrics = CreateFreeLyrics();
        const string reason = TestConstants.Lyrics.ValidRejectionReason;
        lyrics.MarkPendingReview();

        // Act
        lyrics.Reject(reason);

        // Assert
        lyrics
            .DomainEvents.OfType<CommissionedContentRejectedEvent>()
            .Should()
            .ContainSingle()
            .Which.Should()
            .Be(
                new CommissionedContentRejectedEvent(
                    lyrics.Id,
                    EnumCoreContentType.Lyrics,
                    lyrics.CustomerId,
                    lyrics.SongTitle,
                    reason
                )
            );
    }

    [Fact]
    public void Reject_WhenAlreadyRejected_ShouldReturnFalse()
    {
        // Arrange
        LyricsEntity lyrics = CreateFreeLyrics();
        lyrics.MarkPendingReview();
        lyrics.Reject(TestConstants.Lyrics.ValidRejectionReason);

        // Act
        bool result = lyrics.Reject(TestConstants.Lyrics.ValidRejectionReason);

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public void Archive_ShouldTransitionToArchived()
    {
        // Arrange
        LyricsEntity lyrics = CreateFreeLyrics();
        lyrics.MarkPendingReview();
        lyrics.Approve();
        lyrics.Publish(TestConstants.Clock.Instant);

        // Act
        bool result = lyrics.Archive();

        // Assert
        result.Should().BeTrue();
        lyrics.Status.Should().Be(EnumContentStatus.Archived);
    }

    [Fact]
    public void Archive_WhenAlreadyArchived_ShouldReturnFalse()
    {
        // Arrange
        LyricsEntity lyrics = CreateFreeLyrics();
        lyrics.MarkPendingReview();
        lyrics.Approve();
        lyrics.Publish(TestConstants.Clock.Instant);
        lyrics.Archive();

        // Act
        bool result = lyrics.Archive();

        // Assert
        result.Should().BeFalse();
    }

    #endregion

    #region Edit Verb Tests

    [Fact]
    public void ReviseSeo_ShouldSetMetaFieldsAndStructuredData()
    {
        // Arrange
        LyricsEntity lyrics = CreateFreeLyrics();

        // Act
        lyrics.ReviseSeo("My SEO Title", "My SEO Description", "{\"@type\":\"MusicRecording\"}");

        // Assert
        lyrics.MetaTitle.Should().Be("My SEO Title");
        lyrics.MetaDescription.Should().Be("My SEO Description");
        lyrics.StructuredData.Should().Be("{\"@type\":\"MusicRecording\"}");
    }

    [Fact]
    public void EditVerbs_ShouldEachSetTheirOwnFields()
    {
        // Arrange
        LyricsEntity lyrics = CreateFreeLyrics();
        Guid newCategoryId = Guid.NewGuid();
        Guid newVideoId = Guid.NewGuid();
        Guid customerId = Guid.NewGuid();
        Guid orderItemId = Guid.NewGuid();

        // Act
        lyrics.ReviseCategory(categoryId: newCategoryId);
        lyrics.ReviseTitle(songTitle: "Updated Song Title", artistName: "Updated Artist");
        lyrics.ReviseText(lyricsText: "Updated lyrics text", language: "en");
        lyrics.ReviseVideoLink(videoId: newVideoId);
        lyrics.AssignCommission(customerId: customerId, orderItemId: orderItemId);

        // Assert
        lyrics.CategoryId.Should().Be(newCategoryId);
        lyrics.SongTitle.Should().Be("Updated Song Title");
        lyrics.ArtistName.Should().Be("Updated Artist");
        lyrics.Slug.Value.Should().Be(TestConstants.Lyrics.ValidSlug);
        lyrics.LyricsText.Should().Be("Updated lyrics text");
        lyrics.Language.Should().Be("en");
        lyrics.VideoId.Should().Be(newVideoId);
        lyrics.CustomerId.Should().Be(customerId);
        lyrics.OrderItemId.Should().Be(orderItemId);
    }

    [Fact]
    public void EditVerbs_WithUnchangedValues_ShouldEachReportFalse()
    {
        // Arrange
        LyricsEntity lyrics = CreateFreeLyrics();

        // Act & Assert
        lyrics.ReviseCategory(categoryId: lyrics.CategoryId).Should().BeFalse();
        lyrics.ReviseTitle(songTitle: lyrics.SongTitle, artistName: lyrics.ArtistName).Should().BeFalse();
        lyrics.ReviseText(lyricsText: lyrics.LyricsText, language: lyrics.Language).Should().BeFalse();
        lyrics.ReviseVideoLink(videoId: lyrics.VideoId).Should().BeFalse();
        lyrics.AssignCommission(customerId: lyrics.CustomerId, orderItemId: lyrics.OrderItemId).Should().BeFalse();
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Retitle_WithEmptySongTitle_ShouldThrowBadRequestException(string? invalidSongTitle)
    {
        // Arrange
        LyricsEntity lyrics = CreateFreeLyrics();

        // Act
        Action act = () => lyrics.ReviseTitle(songTitle: invalidSongTitle!, artistName: "New Artist");

        // Assert
        act.Should().Throw<ContentRuleException>().Which.Code.Should().Be(ContentRuleCodes.SongTitleRequired);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Retitle_WithEmptyArtistName_ShouldThrowBadRequestException(string? invalidArtistName)
    {
        // Arrange
        LyricsEntity lyrics = CreateFreeLyrics();

        // Act
        Action act = () => lyrics.ReviseTitle(songTitle: "New Song", artistName: invalidArtistName!);

        // Assert
        act.Should().Throw<ContentRuleException>().Which.Code.Should().Be(ContentRuleCodes.LyricsArtistNameRequired);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void ReviseText_WithEmptyLyricsText_ShouldThrowBadRequestException(string? invalidLyricsText)
    {
        // Arrange
        LyricsEntity lyrics = CreateFreeLyrics();

        // Act
        Action act = () => lyrics.ReviseText(lyricsText: invalidLyricsText!, language: "en");

        // Assert
        act.Should().Throw<ContentRuleException>().Which.Code.Should().Be(ContentRuleCodes.LyricsTextRequired);
    }

    [Fact]
    public void ReviseSeo_WithUnchangedValues_ShouldReturnFalse()
    {
        // Arrange
        LyricsEntity lyrics = CreateFreeLyrics();
        lyrics.ReviseSeo("Meta Title", "Meta Description", "{}");

        // Act
        bool changed = lyrics.ReviseSeo("Meta Title", "Meta Description", "{}");

        // Assert
        changed.Should().BeFalse();
    }

    #endregion

    #region UpdateMetadata Tests

    [Fact]
    public void UpdateMetadata_ShouldSetAllFieldsIndependently()
    {
        // Arrange
        LyricsEntity lyrics = CreateFreeLyrics();

        // Act
        lyrics.UpdateMetadata(
            album: "Le Grand Kalle Et L'African Jazz",
            releaseYear: 1960,
            label: "Fiesta",
            songwriter: "Joseph Kabasele",
            producer: "Henri Bowane"
        );

        // Assert
        lyrics.Album.Should().Be("Le Grand Kalle Et L'African Jazz");
        lyrics.ReleaseYear.Should().Be(1960);
        lyrics.Label.Should().Be("Fiesta");
        lyrics.Songwriter.Should().Be("Joseph Kabasele");
        lyrics.Producer.Should().Be("Henri Bowane");
    }

    [Fact]
    public void UpdateMetadata_WithNullAlbum_ShouldClearAlbumOnly_AndLeaveOthersUntouched()
    {
        // Arrange
        LyricsEntity lyrics = CreateFreeLyrics();
        lyrics.UpdateMetadata("Album", 1990, "Label", "Songwriter", "Producer");

        // Act
        lyrics.UpdateMetadata(null, 1990, "Label", "Songwriter", "Producer");

        // Assert
        lyrics.Album.Should().BeNull();
        lyrics.ReleaseYear.Should().Be(1990);
        lyrics.Label.Should().Be("Label");
        lyrics.Songwriter.Should().Be("Songwriter");
        lyrics.Producer.Should().Be("Producer");
    }

    [Fact]
    public void UpdateMetadata_WithNullReleaseYear_ShouldClearReleaseYearOnly_AndLeaveOthersUntouched()
    {
        // Arrange
        LyricsEntity lyrics = CreateFreeLyrics();
        lyrics.UpdateMetadata("Album", 1990, "Label", "Songwriter", "Producer");

        // Act
        lyrics.UpdateMetadata("Album", null, "Label", "Songwriter", "Producer");

        // Assert
        lyrics.Album.Should().Be("Album");
        lyrics.ReleaseYear.Should().BeNull();
        lyrics.Label.Should().Be("Label");
        lyrics.Songwriter.Should().Be("Songwriter");
        lyrics.Producer.Should().Be("Producer");
    }

    [Fact]
    public void UpdateMetadata_WithNullLabel_ShouldClearLabelOnly_AndLeaveOthersUntouched()
    {
        // Arrange
        LyricsEntity lyrics = CreateFreeLyrics();
        lyrics.UpdateMetadata("Album", 1990, "Label", "Songwriter", "Producer");

        // Act
        lyrics.UpdateMetadata("Album", 1990, null, "Songwriter", "Producer");

        // Assert
        lyrics.Album.Should().Be("Album");
        lyrics.ReleaseYear.Should().Be(1990);
        lyrics.Label.Should().BeNull();
        lyrics.Songwriter.Should().Be("Songwriter");
        lyrics.Producer.Should().Be("Producer");
    }

    [Fact]
    public void UpdateMetadata_WithNullSongwriter_ShouldClearSongwriterOnly_AndLeaveOthersUntouched()
    {
        // Arrange
        LyricsEntity lyrics = CreateFreeLyrics();
        lyrics.UpdateMetadata("Album", 1990, "Label", "Songwriter", "Producer");

        // Act
        lyrics.UpdateMetadata("Album", 1990, "Label", null, "Producer");

        // Assert
        lyrics.Album.Should().Be("Album");
        lyrics.ReleaseYear.Should().Be(1990);
        lyrics.Label.Should().Be("Label");
        lyrics.Songwriter.Should().BeNull();
        lyrics.Producer.Should().Be("Producer");
    }

    [Fact]
    public void UpdateMetadata_WithNullProducer_ShouldClearProducerOnly_AndLeaveOthersUntouched()
    {
        // Arrange
        LyricsEntity lyrics = CreateFreeLyrics();
        lyrics.UpdateMetadata("Album", 1990, "Label", "Songwriter", "Producer");

        // Act
        lyrics.UpdateMetadata("Album", 1990, "Label", "Songwriter", null);

        // Assert
        lyrics.Album.Should().Be("Album");
        lyrics.ReleaseYear.Should().Be(1990);
        lyrics.Label.Should().Be("Label");
        lyrics.Songwriter.Should().Be("Songwriter");
        lyrics.Producer.Should().BeNull();
    }

    #endregion

    #region SetCoverImageFileId Tests

    [Fact]
    public void SetCoverImageFileId_ShouldSetTheFileId()
    {
        // Arrange
        LyricsEntity lyrics = CreateFreeLyrics();
        Guid fileId = Guid.NewGuid();

        // Act
        lyrics.SetCoverImageFileId(fileId);

        // Assert
        lyrics.CoverImageFileId.Should().Be(fileId);
    }

    [Fact]
    public void SetCoverImageFileId_WithNull_ShouldClearTheFileId()
    {
        // Arrange
        LyricsEntity lyrics = CreateFreeLyrics();
        lyrics.SetCoverImageFileId(Guid.NewGuid());

        // Act
        lyrics.SetCoverImageFileId(null);

        // Assert
        lyrics.CoverImageFileId.Should().BeNull();
    }

    #endregion

    #region LinkArtist / UnlinkArtist Tests

    [Fact]
    public void LinkArtist_ShouldSetArtistId()
    {
        // Arrange
        LyricsEntity lyrics = CreateFreeLyrics();
        Guid artistId = Guid.NewGuid();

        // Act
        lyrics.LinkArtist(artistId);

        // Assert
        lyrics.ArtistId.Should().Be(artistId);
    }

    [Fact]
    public void LinkArtist_ShouldNotTouchArtistName()
    {
        // Arrange
        LyricsEntity lyrics = CreateFreeLyrics();
        string originalArtistName = lyrics.ArtistName;

        // Act
        lyrics.LinkArtist(Guid.NewGuid());

        // Assert
        lyrics.ArtistName.Should().Be(originalArtistName);
    }

    [Fact]
    public void UnlinkArtist_ShouldClearArtistId()
    {
        // Arrange
        LyricsEntity lyrics = CreateFreeLyrics();
        lyrics.LinkArtist(Guid.NewGuid());

        // Act
        lyrics.UnlinkArtist();

        // Assert
        lyrics.ArtistId.Should().BeNull();
    }

    [Fact]
    public void UnlinkArtist_ShouldNotTouchArtistName()
    {
        // Arrange
        LyricsEntity lyrics = CreateFreeLyrics();
        lyrics.LinkArtist(Guid.NewGuid());
        string originalArtistName = lyrics.ArtistName;

        // Act
        lyrics.UnlinkArtist();

        // Assert
        lyrics.ArtistName.Should().Be(originalArtistName);
    }

    #endregion

    #region LinkAlbum / UnlinkAlbum Tests

    [Fact]
    public void LinkAlbum_ShouldSetAlbumId()
    {
        // Arrange
        LyricsEntity lyrics = CreateFreeLyrics();
        Guid albumId = Guid.NewGuid();

        // Act
        lyrics.LinkAlbum(albumId);

        // Assert
        lyrics.AlbumId.Should().Be(albumId);
    }

    [Fact]
    public void LinkAlbum_ShouldNotTouchFreeTextAlbum()
    {
        // Arrange
        LyricsEntity lyrics = CreateFreeLyrics();
        lyrics.UpdateMetadata("Free Text Album", 1990, "Label", "Songwriter", "Producer");

        // Act
        lyrics.LinkAlbum(Guid.NewGuid());

        // Assert
        lyrics.Album.Should().Be("Free Text Album");
    }

    [Fact]
    public void UnlinkAlbum_ShouldClearAlbumId()
    {
        // Arrange
        LyricsEntity lyrics = CreateFreeLyrics();
        lyrics.LinkAlbum(Guid.NewGuid());

        // Act
        lyrics.UnlinkAlbum();

        // Assert
        lyrics.AlbumId.Should().BeNull();
    }

    [Fact]
    public void UnlinkAlbum_ShouldNotTouchFreeTextAlbum()
    {
        // Arrange
        LyricsEntity lyrics = CreateFreeLyrics();
        lyrics.UpdateMetadata("Free Text Album", 1990, "Label", "Songwriter", "Producer");
        lyrics.LinkAlbum(Guid.NewGuid());

        // Act
        lyrics.UnlinkAlbum();

        // Assert
        lyrics.Album.Should().Be("Free Text Album");
    }

    #endregion

    #region StampPromotion Tests

    [Fact]
    public void StampPromotion_ShouldSetIsPromotedAndPromotedUntil()
    {
        // Arrange
        LyricsEntity lyrics = CreateFreeLyrics();
        Guid promotionLevelId = Guid.NewGuid();
        DateTimeOffset until = DateTimeOffset.UtcNow.AddDays(7);

        // Act
        lyrics.StampPromotion(promotionLevelId, until);

        // Assert
        lyrics.IsPromoted.Should().BeTrue();
        lyrics.PromotedUntil.Should().Be(until);
    }

    [Fact]
    public void StampPromotion_ShouldNotSetAnyUnpromotedAuditField()
    {
        // Arrange
        // IsPromoted/PromotedUntil only); this proves stamping promotion alone leaves the
        // force-unpromote audit trio untouched.
        LyricsEntity lyrics = CreateFreeLyrics();

        // Act
        lyrics.StampPromotion(Guid.NewGuid(), DateTimeOffset.UtcNow.AddDays(30));

        // Assert
        lyrics.UnpromotedAt.Should().BeNull();
        lyrics.UnpromotedBy.Should().BeNull();
        lyrics.UnpromotedReason.Should().BeNull();
    }

    [Fact]
    public void StampPromotion_WhenCalledAgain_ShouldOverwritePromotedUntil()
    {
        // Arrange
        LyricsEntity lyrics = CreateFreeLyrics();
        lyrics.StampPromotion(Guid.NewGuid(), DateTimeOffset.UtcNow.AddDays(7));
        DateTimeOffset extendedUntil = DateTimeOffset.UtcNow.AddDays(30);

        // Act
        lyrics.StampPromotion(Guid.NewGuid(), extendedUntil);

        // Assert
        lyrics.IsPromoted.Should().BeTrue();
        lyrics.PromotedUntil.Should().Be(extendedUntil);
    }

    #endregion

    #region ForceUnpromote Tests

    [Fact]
    public void ForceUnpromote_WhenPromoted_ShouldClearFlagAndSetAuditTrio()
    {
        // Arrange
        LyricsEntity lyrics = CreateFreeLyrics();
        lyrics.StampPromotion(Guid.NewGuid(), DateTimeOffset.UtcNow.AddDays(7));
        const string unpromotedBy = "super-admin-user-id";
        const string reason = "Government takedown request.";

        // Act
        lyrics.ForceUnpromote(unpromotedBy, reason, TestConstants.Clock.Instant);

        // Assert
        lyrics.IsPromoted.Should().BeFalse();
        lyrics.PromotedUntil.Should().BeNull();
        lyrics.UnpromotedAt.Should().NotBeNull();
        lyrics.UnpromotedBy.Should().Be(unpromotedBy);
        lyrics.UnpromotedReason.Should().Be(reason);
    }

    [Fact]
    public void ForceUnpromote_ShouldRaiseContentPromotionRemovedEvent()
    {
        // Arrange
        LyricsEntity lyrics = CreateFreeLyrics();
        lyrics.StampPromotion(Guid.NewGuid(), DateTimeOffset.UtcNow.AddDays(7));
        lyrics.ClearDomainEvents();
        const string reason = "Government takedown request.";

        // Act
        lyrics.ForceUnpromote("super-admin-user-id", reason, TestConstants.Clock.Instant);

        // Assert
        lyrics
            .DomainEvents.OfType<ContentPromotionRemovedEvent>()
            .Should()
            .ContainSingle()
            .Which.Should()
            .Be(
                new ContentPromotionRemovedEvent(
                    lyrics.Id,
                    EnumCoreContentType.Lyrics,
                    lyrics.CustomerId,
                    lyrics.SongTitle,
                    reason
                )
            );
    }

    [Fact]
    public void ForceUnpromote_WhenNotCurrentlyPromoted_ShouldThrowBadRequestException()
    {
        // Arrange
        LyricsEntity lyrics = CreateFreeLyrics();

        // Act
        Action act = () =>
            lyrics.ForceUnpromote("super-admin-user-id", "Government takedown request.", TestConstants.Clock.Instant);

        // Assert
        act.Should().Throw<ContentRuleException>().Which.Code.Should().Be(ContentRuleCodes.LyricsNotPromoted);
    }

    #endregion

    #region IncrementViewCount / IncrementLikeCount / DecrementLikeCount / IncrementShareCount Tests

    #endregion

    #region ReplaceLyricsText Tests

    [Fact]
    public void ReplaceLyricsText_ShouldSetLyricsTextOnly()
    {
        // Arrange
        LyricsEntity lyrics = CreateFreeLyrics();
        const string newLyricsText = "These are the corrected, community-accepted lyrics.";

        // Act
        lyrics.ReplaceLyricsText(newLyricsText);

        // Assert
        lyrics.LyricsText.Should().Be(newLyricsText);
    }

    [Fact]
    public void ReplaceLyricsText_ShouldNotTouchAnyOtherField()
    {
        // Arrange
        LyricsEntity lyrics = CreateFreeLyrics();
        Guid originalId = lyrics.Id;
        Guid originalCategoryId = lyrics.CategoryId;
        string originalSongTitle = lyrics.SongTitle;
        string originalArtistName = lyrics.ArtistName;
        string originalLanguage = lyrics.Language;
        string originalSlug = lyrics.Slug;
        Guid originalAuthorId = lyrics.AuthorId;
        EnumContentStatus originalStatus = lyrics.Status;

        // Act
        lyrics.ReplaceLyricsText("These are the corrected, community-accepted lyrics.");

        // Assert
        lyrics.Id.Should().Be(originalId);
        lyrics.CategoryId.Should().Be(originalCategoryId);
        lyrics.SongTitle.Should().Be(originalSongTitle);
        lyrics.ArtistName.Should().Be(originalArtistName);
        lyrics.Language.Should().Be(originalLanguage);
        lyrics.Slug.Value.Should().Be(originalSlug);
        lyrics.AuthorId.Should().Be(originalAuthorId);
        lyrics.Status.Should().Be(originalStatus);
    }

    #endregion

    private static LyricsEntity CreateFreeLyrics()
    {
        return LyricsEntity.CreateFree(
            Guid.NewGuid(),
            CategoryId,
            null,
            TestConstants.Lyrics.ValidSongTitle,
            TestConstants.Lyrics.ValidArtistName,
            TestConstants.Lyrics.ValidLyricsText,
            TestConstants.Lyrics.ValidLanguage,
            TestConstants.Lyrics.ValidSlug,
            AuthorId
        );
    }

    [Fact]
    public void ReviseSlug_WithANewSlug_ShouldMoveTheRecord()
    {
        // Arrange
        var lyrics = LyricsEntity.CreateFree(
            Guid.NewGuid(),
            CategoryId,
            null,
            TestConstants.Lyrics.ValidSongTitle,
            TestConstants.Lyrics.ValidArtistName,
            TestConstants.Lyrics.ValidLyricsText,
            TestConstants.Lyrics.ValidLanguage,
            "a-slug",
            AuthorId
        );

        // Act
        bool changed = lyrics.ReviseSlug("a-brand-new-slug");

        // Assert
        changed.Should().BeTrue();
        lyrics.Slug.Value.Should().Be("a-brand-new-slug");
    }

    [Fact]
    public void ReviseSlug_WithTheSameSlug_ShouldReportNoChange()
    {
        // Arrange
        var lyrics = LyricsEntity.CreateFree(
            Guid.NewGuid(),
            CategoryId,
            null,
            TestConstants.Lyrics.ValidSongTitle,
            TestConstants.Lyrics.ValidArtistName,
            TestConstants.Lyrics.ValidLyricsText,
            TestConstants.Lyrics.ValidLanguage,
            "a-slug",
            AuthorId
        );
        string current = lyrics.Slug.Value;

        // Act
        bool changed = lyrics.ReviseSlug(current);

        // Assert
        changed.Should().BeFalse();
        lyrics.Slug.Value.Should().Be(current);
    }
}
