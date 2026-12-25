using System.Threading.Channels;
using PersonalSite.Domain.Search;

namespace PersonalSite.Application.Search;

/// <summary>
/// Work for the index, done one after the other by a background worker: embedding a long case study takes a second or
/// more, and the admin's save must not wait for it. A job names what changed, not how, and the worker reads the current
/// state when it gets to it, so a job done twice or late does no harm.
/// In memory on purpose: a job lost in a restart is made up for by the check of everything at the next start.
/// </summary>
public sealed class ContentIndexJobs
{
    private readonly Channel<ContentIndexJob> _channel =
        Channel.CreateUnbounded<ContentIndexJob>(new UnboundedChannelOptions { SingleReader = true });

    private int _open;
    private volatile bool _lastJobFailed;

    /// <summary>Whether a job is waiting or being done.</summary>
    public bool IsBusy => Volatile.Read(ref _open) > 0;

    public bool LastJobFailed => _lastJobFailed;

    public void Enqueue(ContentIndexJob job)
    {
        Interlocked.Increment(ref _open);
        // An unbounded channel that is never completed takes every item.
        _channel.Writer.TryWrite(job);
    }

    /// <summary>For the worker, the only reader. It reports each job with <see cref="Finish"/>.</summary>
    public IAsyncEnumerable<ContentIndexJob> ReadAllAsync(CancellationToken ct) => _channel.Reader.ReadAllAsync(ct);

    public void Finish(bool succeeded)
    {
        _lastJobFailed = !succeeded;
        Interlocked.Decrement(ref _open);
    }
}

/// <summary>
/// Bring the chunks of one page or project up to date, or of everything (<see cref="OwnerKey"/> null).
/// <see cref="Rebuild"/> computes every embedding again, also where nothing seems to have changed.
/// </summary>
public sealed record ContentIndexJob
{
    private ContentIndexJob()
    {
    }

    public ContentOwnerType OwnerType { get; private init; }

    public string? OwnerKey { get; private init; }

    public bool Rebuild { get; private init; }

    public static ContentIndexJob Everything(bool rebuild) => new() { Rebuild = rebuild };

    public static ContentIndexJob ForProject(Guid id) =>
        new() { OwnerType = ContentOwnerType.Project, OwnerKey = id.ToString() };
}
