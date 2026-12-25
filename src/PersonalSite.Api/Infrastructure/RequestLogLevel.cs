using Serilog.Events;

namespace PersonalSite.Api.Infrastructure;

/// <summary>
/// How loud the log line of a finished request is: Serilog's own rule, except for a client that hung up before the answer was
/// complete. That can end in an exception and is logged as "500", but nothing went wrong and nobody got a 500. Every event
/// stream (P6-T12) ends with a hang-up, and errors that mean nothing hide the ones that do.
/// </summary>
public static class RequestLogLevel
{
    public static LogEventLevel For(HttpContext context, double elapsedMilliseconds, Exception? exception)
    {
        ArgumentNullException.ThrowIfNull(context);

        return exception switch
        {
            OperationCanceledException when context.RequestAborted.IsCancellationRequested => LogEventLevel.Debug,
            not null => LogEventLevel.Error,
            _ => context.Response.StatusCode >= StatusCodes.Status500InternalServerError ? LogEventLevel.Error : LogEventLevel.Information,
        };
    }
}
