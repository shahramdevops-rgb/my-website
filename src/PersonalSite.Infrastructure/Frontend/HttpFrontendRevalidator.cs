using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using PersonalSite.Application.Common.Abstractions;

namespace PersonalSite.Infrastructure.Frontend;

/// <summary>
/// <c>POST {FrontendUrl}/internal/revalidate</c> with the shared secret. A singleton with one HttpClient: the handler
/// keeps the connection open between saves, and <see cref="SocketsHttpHandler.PooledConnectionLifetime"/> makes it
/// look the name up again now and then — after a deploy the front-end's container has another address.
/// </summary>
public sealed partial class HttpFrontendRevalidator : IFrontendRevalidator, IDisposable
{
    private readonly HttpClient _http;
    private readonly ILogger<HttpFrontendRevalidator> _logger;

    public HttpFrontendRevalidator(IOptions<RevalidateOptions> options, ILogger<HttpFrontendRevalidator> logger)
    {
        ArgumentNullException.ThrowIfNull(options);
        _logger = logger;
        _http = new HttpClient(new SocketsHttpHandler
        {
            PooledConnectionLifetime = TimeSpan.FromMinutes(2),
            // The hook never redirects: an answer like that comes from something else, and must not count as done.
            AllowAutoRedirect = false,
        })
        {
            BaseAddress = new Uri(options.Value.FrontendUrl),
            Timeout = options.Value.Timeout,
        };
        _http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", options.Value.Secret);
    }

    public async Task RevalidateAsync(params IReadOnlyCollection<string> tags)
    {
        try
        {
            using var response = await _http.PostAsJsonAsync("/internal/revalidate", new { tags });
            if (!response.IsSuccessStatusCode)
            {
                LogRefused(_logger, string.Join(", ", tags), (int)response.StatusCode);
            }
        }
        // Unreachable, or no answer in time (HttpClient reports its own timeout as a cancellation).
        catch (Exception exception) when (exception is HttpRequestException or OperationCanceledException)
        {
            LogUnreachable(_logger, exception, string.Join(", ", tags));
        }
    }

    public void Dispose() => _http.Dispose();

    [LoggerMessage(Level = LogLevel.Warning, Message = "The front-end refused to revalidate {Tags}: HTTP {StatusCode}. Visitors may see the old content until it expires")]
    private static partial void LogRefused(ILogger logger, string tags, int statusCode);

    [LoggerMessage(Level = LogLevel.Warning, Message = "The front-end could not be told to revalidate {Tags}. Visitors may see the old content until it expires")]
    private static partial void LogUnreachable(ILogger logger, Exception exception, string tags);
}
