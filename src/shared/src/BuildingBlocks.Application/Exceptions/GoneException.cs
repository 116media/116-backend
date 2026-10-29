namespace _116.BuildingBlocks.Application.Exceptions;

/// <summary>
/// Exception that represents content that existed and has been withdrawn (HTTP 410 Gone),
/// as distinct from a URL that never resolved.
/// </summary>
/// <remarks>
/// Search engines drop a 410 from the index faster than a 404 and stop recrawling it, so this
/// is the right answer for an archived or deleted record whose old URL is still being shared.
/// </remarks>
public class GoneException : Exception
{
    /// <summary>
    /// Initializes a new instance of the <see cref="GoneException" /> class with a custom message.
    /// </summary>
    /// <param name="message">The error message describing what was withdrawn.</param>
    public GoneException(string message)
        : base(message) { }

    /// <summary>
    /// Initializes a new instance of the <see cref="GoneException" /> class for an entity.
    /// </summary>
    /// <param name="entityName">The entity's technical name (e.g. "Article").</param>
    /// <param name="key">The identifier the caller asked for.</param>
    public GoneException(string entityName, object? key)
        : base($"{entityName} with key '{key}' is no longer available")
    {
        EntityName = entityName;
        Key = key;
    }

    /// <summary>
    /// Gets the entity name that was withdrawn, if provided.
    /// </summary>
    public string? EntityName { get; }

    /// <summary>
    /// Gets the identifier the caller asked for, if provided.
    /// </summary>
    public object? Key { get; }
}
