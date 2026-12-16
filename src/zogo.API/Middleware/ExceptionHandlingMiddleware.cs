using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using zogo.API.Extensions;
using zogo.Application.Common;
using zogo.Application.Exceptions;
using zogo.Domain.Exceptions;

namespace zogo.API.Middleware;

/// <summary>
/// Last line of defence: turns any unhandled exception into a friendly
/// <see cref="ApiResponse"/> envelope. Full details are logged server-side only;
/// clients never see stack traces, SQL errors or provider messages.
/// </summary>
public sealed class ExceptionHandlingMiddleware
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private readonly RequestDelegate _next;
    private readonly ILogger<ExceptionHandlingMiddleware> _logger;

    public ExceptionHandlingMiddleware(RequestDelegate next, ILogger<ExceptionHandlingMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (OperationCanceledException) when (context.RequestAborted.IsCancellationRequested)
        {
            // Client went away (closed the app / navigated off). Nothing to report.
            if (!context.Response.HasStarted)
            {
                context.Response.StatusCode = 499;
            }
        }
        catch (Exception ex)
        {
            var (status, message, errors) = Map(ex);

            if (status >= 500)
            {
                _logger.LogError(ex,
                    "Unhandled exception for {Method} {Path} (trace {TraceId})",
                    context.Request.Method, context.Request.Path, context.TraceIdentifier);
            }
            else
            {
                _logger.LogWarning(ex,
                    "Request failed for {Method} {Path} with {Status}",
                    context.Request.Method, context.Request.Path, status);
            }

            if (context.Response.HasStarted)
            {
                throw;
            }

            context.Response.Clear();
            context.Response.StatusCode = status;
            context.Response.ContentType = "application/json";

            var payload = ApiResponse.Fail(message, errors);
            await context.Response.WriteAsync(JsonSerializer.Serialize(payload, JsonOptions));
        }
    }

    private static (int Status, string Message, IReadOnlyList<string>? Errors) Map(Exception ex)
    {
        switch (ex)
        {
            case ValidationException validation:
                return (StatusCodes.Status400BadRequest,
                    "Please check the highlighted details and try again.",
                    validation.Errors.Values.SelectMany(v => v).ToList());

            case NotFoundException:
            case KeyNotFoundException:
                return (StatusCodes.Status404NotFound,
                    ex.ToUserMessage("The item you requested could not be found. It may have been removed."),
                    null);

            case UnauthorizedAccessException:
                return (StatusCodes.Status403Forbidden,
                    ex.ToUserMessage("You don't have permission to perform this action."),
                    null);

            case DbUpdateConcurrencyException:
                return (StatusCodes.Status409Conflict,
                    "This record was changed by someone else. Please refresh and try again.",
                    null);

            case DbUpdateException dbUpdate:
                return MapDbUpdate(dbUpdate);

            case DomainException:
            case ArgumentException:
            case InvalidOperationException when !ex.IsInfrastructureFailure():
                return (StatusCodes.Status400BadRequest, ex.ToUserMessage(), null);

            case BadHttpRequestException:
                return (StatusCodes.Status400BadRequest,
                    "The request could not be read. Please check the details and try again.",
                    null);
        }

        if (ex.IsInfrastructureFailure())
        {
            return (StatusCodes.Status503ServiceUnavailable,
                ExceptionMessageExtensions.ServiceUnavailableMessage,
                null);
        }

        return (StatusCodes.Status500InternalServerError,
            "Something went wrong on our side. Please try again shortly.",
            null);
    }

    private static (int, string, IReadOnlyList<string>?) MapDbUpdate(DbUpdateException ex)
    {
        if (ex.InnerException is PostgresException pg)
        {
            switch (pg.SqlState)
            {
                case PostgresErrorCodes.UniqueViolation:
                    return (StatusCodes.Status409Conflict,
                        "This record already exists. Please use different details.", null);
                case PostgresErrorCodes.ForeignKeyViolation:
                    return (StatusCodes.Status409Conflict,
                        "This item is linked to other records and can't be changed right now.", null);
                case PostgresErrorCodes.NotNullViolation:
                case PostgresErrorCodes.StringDataRightTruncation:
                case PostgresErrorCodes.CheckViolation:
                    return (StatusCodes.Status400BadRequest,
                        "Some details are missing or too long. Please review the form and try again.", null);
            }
        }

        return (StatusCodes.Status500InternalServerError,
            ExceptionMessageExtensions.SaveFailedMessage, null);
    }
}
