using PersonalSite.Application.Search;

namespace PersonalSite.UnitTests.Search;

public sealed class ContentIndexJobsTests
{
    [Fact]
    public async Task Finish_LastOfTwoJobs_IsNotBusyAnyMore()
    {
        var ct = TestContext.Current.CancellationToken;
        var jobs = new ContentIndexJobs();
        var project = Guid.NewGuid();
        jobs.Enqueue(ContentIndexJob.Everything(rebuild: true));
        jobs.Enqueue(ContentIndexJob.ForProject(project));

        await using var reader = jobs.ReadAllAsync(ct).GetAsyncEnumerator(ct);

        (await reader.MoveNextAsync()).ShouldBeTrue();
        reader.Current.ShouldBe(ContentIndexJob.Everything(rebuild: true));
        jobs.Finish(succeeded: false);
        jobs.IsBusy.ShouldBeTrue();
        jobs.LastJobFailed.ShouldBeTrue();

        (await reader.MoveNextAsync()).ShouldBeTrue();
        reader.Current.ShouldBe(ContentIndexJob.ForProject(project));
        jobs.Finish(succeeded: true);
        jobs.IsBusy.ShouldBeFalse();
        jobs.LastJobFailed.ShouldBeFalse();
    }
}
