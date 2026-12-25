namespace PersonalSite.Api.Infrastructure;

/// <summary>What every endpoint that answers with Server-Sent Events needs besides the events.</summary>
public static class EventStreams
{
    /// <summary>
    /// Forbids everybody between us and the browser to change the answer on its way (<c>no-transform</c>). A proxy that
    /// compresses would collect events until it has enough for a block, and the visitor would see nothing for a long time
    /// (<c>next dev</c> does). In OnStarting, because the result sets this header itself.
    /// </summary>
    public static void ForbidTransform(this HttpResponse response)
    {
        ArgumentNullException.ThrowIfNull(response);
        response.OnStarting(() =>
        {
            response.Headers.CacheControl = "no-cache, no-store, no-transform";
            return Task.CompletedTask;
        });
    }
}
