using System.Linq.Expressions;
using _116.BuildingBlocks.Domain.Specifications;
using _116.Content.Domain.Entities;
using _116.Content.Domain.Enums;

namespace _116.Content.Application.Editorial.Specifications;

/// <summary>
/// Specification that matches a slug within its namespace, current and retired rows alike.
/// This is the claim check: a slug any record has ever used is never free again.
/// </summary>
public class ContentSlugByNamespaceSpecification(EnumCoreContentType contentType, string slug)
    : Specification<ContentSlugEntity>
{
    /// <inheritdoc />
    public override Expression<Func<ContentSlugEntity, bool>> ToExpression()
    {
        return row => row.ContentType == contentType && row.Slug == slug;
    }
}

/// <summary>
/// Specification that matches the slug a record is served under today.
/// </summary>
public class CurrentContentSlugSpecification(EnumCoreContentType contentType, Guid contentId)
    : Specification<ContentSlugEntity>
{
    /// <inheritdoc />
    public override Expression<Func<ContentSlugEntity, bool>> ToExpression()
    {
        return row => row.ContentType == contentType && row.ContentId == contentId && row.IsCurrent;
    }
}
