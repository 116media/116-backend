using _116.BuildingBlocks.Application.Exceptions;
using _116.BuildingBlocks.Application.Exceptions.Messages;
using _116.BuildingBlocks.Presentation.Exceptions.Handlers.Contracts;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;

namespace _116.BuildingBlocks.Presentation.Exceptions.Handlers.Strategies;

/// <summary>
/// Strategy for handling GoneException instances.
/// </summary>
public sealed class GoneExceptionHandler : BaseExceptionStrategy<GoneException>
{
    /// <inheritdoc />
    public override ProblemDetails CreateProblemDetails(GoneException exception, HttpContext context)
    {
        string detail = exception.Message;

        if (exception.EntityName is not null)
        {
            var msg = context.RequestServices.GetRequiredService<SharedExceptionMessage>();
            detail = msg.EntityGone(exception.EntityName);
        }

        return CreateStandardProblemDetails(
            title: nameof(GoneException),
            detail: detail,
            statusCode: StatusCodes.Status410Gone,
            context: context
        );
    }
}
