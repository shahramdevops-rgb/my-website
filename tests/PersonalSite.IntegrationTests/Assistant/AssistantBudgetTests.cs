using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using PersonalSite.Application.Assistant;
using PersonalSite.Infrastructure.Persistence;
using PersonalSite.IntegrationTests.Infrastructure;

namespace PersonalSite.IntegrationTests.Assistant;

/// <summary>The daily budget on a real database: what counts is what happens when questions come at the same moment.</summary>
public sealed class AssistantBudgetTests(WebAppFactory factory)
{
    // Every test has a day of its own, long before the endpoint tests' today.
    private static int _lastDay;

    private readonly DateOnly _day = new DateOnly(2001, 1, 1).AddDays(Interlocked.Increment(ref _lastDay));

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Reserve_ManyAtTheSameMoment_NeverPassesTheBudget()
    {
        // Room for three and a half; the first ones also race for creating the day's row.
        var reserved = await Task.WhenAll(Enumerable.Range(0, 20).Select(_ => ReserveAsync(tokens: 100, dailyBudget: 350)));

        reserved.Count(done => done).ShouldBe(3);
        (await UsageAsync()).ShouldBe((300, 3));
    }

    [Fact]
    public async Task Reserve_MoreThanAWholeDay_IsRefusedWithoutARow()
    {
        (await ReserveAsync(tokens: 101, dailyBudget: 100)).ShouldBeFalse();

        (await UsageAsync()).ShouldBeNull();
    }

    [Fact]
    public async Task Settle_AfterTheAnswer_FreesWhatWasNotUsed()
    {
        await ReserveAsync(tokens: 100, dailyBudget: 150);
        (await ReserveAsync(tokens: 100, dailyBudget: 150)).ShouldBeFalse();

        await BudgetAsync(budget => budget.SettleAsync(_day, reserved: 100, used: 30, Ct));

        (await UsageAsync()).ShouldBe((30, 1));
        (await ReserveAsync(tokens: 100, dailyBudget: 150)).ShouldBeTrue();
    }

    [Fact]
    public async Task Reserve_NextDay_StartsFromZero()
    {
        await ReserveAsync(tokens: 100, dailyBudget: 100);

        (await ReserveAsync(tokens: 100, dailyBudget: 100)).ShouldBeFalse();
        (await ReserveAsync(tokens: 100, dailyBudget: 100, _day.AddYears(1))).ShouldBeTrue();
    }

    private async Task<bool> ReserveAsync(long tokens, long dailyBudget, DateOnly? day = null)
    {
        var fits = false;
        await BudgetAsync(async budget => fits = await budget.TryReserveAsync(day ?? _day, tokens, dailyBudget, Ct));
        return fits;
    }

    // A scope each, as every request has: its own DbContext and its own connection.
    private async Task BudgetAsync(Func<IAssistantBudget, Task> use)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        await use(scope.ServiceProvider.GetRequiredService<IAssistantBudget>());
    }

    private async Task<(long Tokens, int Questions)?> UsageAsync()
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var usage = await scope.ServiceProvider.GetRequiredService<AppDbContext>().AssistantUsage.AsNoTracking()
            .SingleOrDefaultAsync(row => row.Day == _day, Ct);
        return usage is null ? null : (usage.Tokens, usage.Questions);
    }
}
