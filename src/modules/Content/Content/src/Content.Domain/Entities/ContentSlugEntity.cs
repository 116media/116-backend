using System.ComponentModel.DataAnnotations;
using _116.Content.Domain.Constants;
using _116.Content.Domain.Enums;
using _116.Content.Domain.Exceptions;
using _116.Content.Domain.StateMachines;
using _116.Content.Domain.ValueObjects;
using _116.Shared.Domain;

namespace _116.Content.Domain.Entities;

/// <summary>
/// One slug a piece of content has ever been published under. The current slug is a row like
/// any other, flagged by <see cref="IsCurrent" />, so a retired slug resolves in one hop rather
/// than by walking a chain of previous values.
/// </summary>
/// <remarks>
/// Rows outlive the content they point at. A deleted article keeps its history, which is how a
/// withdrawn URL answers 410 rather than 404, and is why no foreign key cascades into this table.
/// </remarks>
public class ContentSlugEntity : Entity<Guid>
{
    /// <summary>
    /// The namespace the slug belongs to, so <c>/articles/x</c> and <c>/videos/x</c> can coexist.
    /// </summary>
    public EnumCoreContentType ContentType { get; private set; }

    /// <summary>
    /// The content this slug resolves to.
    /// </summary>
    public Guid ContentId { get; private set; }

    /// <summary>
    /// The slug itself, unique within its content type across live and retired rows alike.
    /// </summary>
    [MaxLength(length: ContentConstants.MaxSlugLength)]
    public Slug Slug { get; private set; } = null!;

    /// <summary>
    /// Whether this is the slug the content is served under today.
    /// </summary>
    public bool IsCurrent { get; private set; }

    /// <summary>
    /// Private parameterless constructor required by Entity Framework Core.
    /// </summary>
    private ContentSlugEntity() { }

    /// <summary>
    /// Records a slug as the one a piece of content is now served under.
    /// </summary>
    /// <param name="contentType">The namespace the slug belongs to.</param>
    /// <param name="contentId">The content the slug resolves to.</param>
    /// <param name="slug">The slug being claimed.</param>
    /// <returns>A new current <see cref="ContentSlugEntity" />.</returns>
    /// <exception cref="ContentRuleException">Thrown when the content id is empty.</exception>
    public static ContentSlugEntity Create(EnumCoreContentType contentType, Guid contentId, string slug)
    {
        if (contentId == Guid.Empty)
        {
            throw new ContentRuleException(ContentRuleCodes.InvalidSlug, slug);
        }

        return new ContentSlugEntity
        {
            Id = Guid.NewGuid(),
            ContentType = contentType,
            ContentId = contentId,
            Slug = slug,
            IsCurrent = true,
        };
    }

    /// <summary>
    /// Drops this slug from being the current one, leaving the row in place so the old URL
    /// keeps resolving.
    /// </summary>
    /// <returns><c>true</c> if the slug was current; otherwise <c>false</c>.</returns>
    public bool ClearCurrent()
    {
        if (!IsCurrent)
        {
            return false;
        }

        IsCurrent = false;

        return true;
    }
}
