using Microsoft.Extensions.DependencyInjection;
using PersonalSite.Application.Projects;
using PersonalSite.Domain.Common;
using PersonalSite.IntegrationTests.Infrastructure;
using static PersonalSite.IntegrationTests.Projects.ProjectAdminServiceTests;

namespace PersonalSite.IntegrationTests.Projects;

/// <summary>
/// Every change of a project reaches the front-end (P6-T6): the app of <see cref="WebAppFactory"/> is configured with
/// the address of a fake one. Other tests save projects at the same time, so each test looks for its own ids.
/// </summary>
public sealed class ProjectRevalidationTests(WebAppFactory factory)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task CreateUpdateFeatureDelete_EachTellsTheFrontend()
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var service = scope.ServiceProvider.GetRequiredService<ProjectAdminService>();
        var command = NewCommand(Language.En);

        var project = (await service.CreateAsync(command, Ct)).ShouldSucceed();
        CallsFor(project.Id).ShouldBe(1);
        (await service.UpdateAsync(project.Id, ToUpdate(command), Ct)).ShouldSucceed();
        CallsFor(project.Id).ShouldBe(2);
        (await service.SetFeaturedAsync(project.Id, new(IsFeatured: true), Ct)).IsSuccess.ShouldBeTrue();
        CallsFor(project.Id).ShouldBe(3);
        (await service.DeleteAsync(project.Id, Ct)).IsSuccess.ShouldBeTrue();
        CallsFor(project.Id).ShouldBe(4);

        factory.Frontend.Calls.ShouldAllBe(call => call.Authorization == $"Bearer {WebAppFactory.RevalidateSecret}");
    }

    [Fact]
    public async Task RefusedChange_TellsTheFrontendNothing()
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var service = scope.ServiceProvider.GetRequiredService<ProjectAdminService>();
        var command = NewCommand(Language.En);
        var project = (await service.CreateAsync(command, Ct)).ShouldSucceed();

        (await service.UpdateAsync(project.Id, ToUpdate(command) with { Title = "" }, Ct)).IsSuccess.ShouldBeFalse();

        CallsFor(project.Id).ShouldBe(1);
    }

    [Fact]
    public async Task Reorder_TellsTheFrontend()
    {
        await using var isolated = await IsolatedProjects.BeginAsync(factory, Ct);
        var project = (await isolated.Service.CreateAsync(NewCommand(Language.En), Ct)).ShouldSucceed();
        // The transaction of IsolatedProjects holds every other writer off: all calls from here on are this test's.
        var before = factory.Frontend.Calls.Count;

        (await isolated.Service.ReorderAsync(new(Language.En, [project.Id]), Ct)).IsSuccess.ShouldBeTrue();

        factory.Frontend.Calls.Skip(before).ShouldContain(call => call.Tags.Count == 1 && call.Tags[0] == "projects");
    }

    private int CallsFor(Guid id) => factory.Frontend.Calls.Count(call => call.Tags.SequenceEqual(["projects", $"project:{id}"]));
}
