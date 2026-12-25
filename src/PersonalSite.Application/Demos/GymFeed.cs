namespace PersonalSite.Application.Demos;

/// <summary>
/// Tells everybody who watches the gym demo that something changed (P6-T12). Only <em>that</em>, not what: a watcher then
/// reads the gym itself. Changes sent along could overtake each other on the way and leave an old one on the screen; a
/// read that starts after the signal can only be newer. Ten changes during one read are one signal, so a slow watcher
/// never has a queue.
/// </summary>
/// <remarks>
/// In memory, so it reaches the watchers of this process only. That is all of them while one API runs; with a second one
/// the signal would have to go through the database (PostgreSQL's LISTEN/NOTIFY).
/// </remarks>
public sealed class GymFeed
{
    /// <summary>
    /// Each watcher is an open connection and a read per change. Beyond this many the demo still works, by asking every few
    /// seconds, so this is a brake against a flood and no limit a visitor notices.
    /// </summary>
    public const int MaxWatchers = 50;

    private TaskCompletionSource _next = NewSignal();
    private int _watchers;

    /// <summary>Ends with the next change. Whoever waits takes it before reading, or misses what happens in between.</summary>
    public Task NextChange => Volatile.Read(ref _next).Task;

    /// <summary>How many are watching right now.</summary>
    public int Watchers => Volatile.Read(ref _watchers);

    public bool IsFull => Watchers >= MaxWatchers;

    /// <summary>To be called after the commit: a watcher that reads earlier would still see the old state.</summary>
    public void Publish() => Interlocked.Exchange(ref _next, NewSignal()).SetResult();

    internal void Enter() => Interlocked.Increment(ref _watchers);

    internal void Leave() => Interlocked.Decrement(ref _watchers);

    // Without this option SetResult would run all the watchers one after another, inside the request that made the change.
    private static TaskCompletionSource NewSignal() => new(TaskCreationOptions.RunContinuationsAsynchronously);
}
