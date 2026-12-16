using System.Data.Common;
using System.Net.Sockets;
using Microsoft.EntityFrameworkCore;
using zogo.Domain.Exceptions;
using AppException = zogo.Application.Exceptions.ApplicationException;

namespace zogo.API.Extensions;

/// <summary>
/// Converts exceptions into messages that are safe to show to end users.
/// Business messages written by ZoGo code are passed through; anything raised by
/// the framework, the database driver, the network stack or cloud SDKs is replaced
/// with a friendly, non-technical message so internal details never leak to clients.
/// </summary>
public static class ExceptionMessageExtensions
{
    public const string GenericMessage =
        "We couldn't complete your request. Please try again.";

    public const string ServiceUnavailableMessage =
        "Our service is temporarily busy. Please try again in a moment.";

    public const string SaveFailedMessage =
        "We couldn't save your changes. Please try again.";

    public static string ToUserMessage(this Exception exception, string? fallback = null)
    {
        fallback ??= GenericMessage;

        if (IsInfrastructureFailure(exception))
        {
            return ServiceUnavailableMessage;
        }

        if (!IsRaisedByApplicationCode(exception))
        {
            return fallback;
        }

        var message = exception.Message?.Trim();
        return string.IsNullOrWhiteSpace(message) ? fallback : message;
    }

    /// <summary>
    /// True when the failure was caused by the database, network or a cloud dependency
    /// (as opposed to a business rule), i.e. something the user cannot fix themselves.
    /// </summary>
    public static bool IsInfrastructureFailure(this Exception exception)
    {
        for (var current = exception; current is not null; current = current.InnerException)
        {
            if (current is DbException
                or TimeoutException
                or SocketException
                or HttpRequestException
                or DbUpdateException)
            {
                return true;
            }

            var ns = current.GetType().Namespace ?? string.Empty;
            if (ns.StartsWith("Npgsql", StringComparison.Ordinal) ||
                ns.StartsWith("Amazon", StringComparison.Ordinal))
            {
                return true;
            }
        }

        return false;
    }

    private static bool IsRaisedByApplicationCode(Exception exception)
    {
        if (exception is AppException or DomainException)
        {
            return true;
        }

        var declaringType = exception.TargetSite?.DeclaringType;
        if (declaringType is null)
        {
            return false;
        }

        var ns = declaringType.Namespace ?? declaringType.DeclaringType?.Namespace ?? string.Empty;
        return ns.StartsWith("zogo", StringComparison.Ordinal);
    }
}
