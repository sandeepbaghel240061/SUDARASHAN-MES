using System.Diagnostics;
using MES.Application.Common;
using MES.Domain.Common;
using MES.Infrastructure.Persistence;
using MES.Infrastructure.Security;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace MES.API.Infrastructure;

/// <summary>Exposes the request principal to the application layer.</summary>
internal sealed class HttpPrincipalAccessor(IHttpContextAccessor httpContext) : PrincipalAccessor
{
    private System.Security.Claims.ClaimsPrincipal? _explicit;

    public override System.Security.Claims.ClaimsPrincipal? Principal
    {
        get => _explicit ?? httpContext.HttpContext?.User;
        set => _explicit = value;
    }
}

internal sealed class HttpCorrelationIdAccessor(IHttpContextAccessor httpContext) : ICorrelationIdAccessor
{
    public string? CorrelationId => httpContext.HttpContext?.TraceIdentifier;
}

/// <summary>Accepts or creates an X-Correlation-ID and echoes it, so logs, traces and audit rows line up.</summary>
internal sealed class CorrelationIdMiddleware(RequestDelegate next)
{
    public const string Header = "X-Correlation-ID";

    public Task InvokeAsync(HttpContext context)
    {
        var incoming = context.Request.Headers[Header].ToString();
        context.TraceIdentifier = !string.IsNullOrWhiteSpace(incoming) && incoming.Length <= 100
            ? incoming
            : Activity.Current?.TraceId.ToString() ?? Guid.NewGuid().ToString("N");
        context.Response.Headers[Header] = context.TraceIdentifier;
        return next(context);
    }
}

/// <summary>Maps expected application errors to RFC 7807 problem details; hides internals of unexpected ones.</summary>
internal sealed class ProblemExceptionHandler(
    IProblemDetailsService problems,
    ILogger<ProblemExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext context,
        Exception exception,
        CancellationToken cancellationToken)
    {
        var (status, title) = exception switch
        {
            ValidationFailedException => (StatusCodes.Status400BadRequest, "Validation failed"),
            DomainException => (StatusCodes.Status422UnprocessableEntity, "Business rule violated"),
            NotFoundException => (StatusCodes.Status404NotFound, "Not found"),
            ConflictException => (StatusCodes.Status409Conflict, "Conflict"),
            MES.Application.Licensing.LicenceLimitException => (StatusCodes.Status403Forbidden, "Licence limit reached"),
            ForbiddenException => (StatusCodes.Status403Forbidden, "Forbidden"),
            UnauthenticatedException => (StatusCodes.Status401Unauthorized, "Unauthorized"),
            BadHttpRequestException => (StatusCodes.Status400BadRequest, "Bad request"),
            _ => (StatusCodes.Status500InternalServerError, "Unexpected error"),
        };
        if (status == StatusCodes.Status500InternalServerError)
        {
            logger.LogError(exception, "Unhandled exception");
        }

        var problem = new ProblemDetails
        {
            Status = status,
            Title = title,
            Detail = status == StatusCodes.Status500InternalServerError
                ? "An unexpected error occurred. Quote the correlation id when reporting it."
                : exception.Message,
            Instance = context.Request.Path,
        };
        problem.Extensions["correlationId"] = context.TraceIdentifier;
        if (exception is ValidationFailedException otherException)
        {
            problem.Extensions["errors"] = otherException.Errors;
        }
        if (exception is MES.Application.Licensing.LicenceLimitException licenceException)
        {
            problem.Extensions["licenceCode"] = licenceException.Code;
        }

        context.Response.StatusCode = status;
        return await problems.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = context,
            ProblemDetails = problem,
            Exception = exception
        });
    }
}
