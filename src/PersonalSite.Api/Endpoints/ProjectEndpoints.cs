using Microsoft.AspNetCore.Http.HttpResults;
using PersonalSite.Api.Infrastructure;
using PersonalSite.Application.Common.Paging;
using PersonalSite.Application.Projects;

namespace PersonalSite.Api.Endpoints;

/// <summary><c>/api/projects</c>: the portfolio as visitors read it (P6-T7). Writing is under <c>/api/admin</c>.</summary>
public static class ProjectEndpoints
{
    public static IEndpointRouteBuilder MapProjectEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var projects = endpoints.MapGroup(Routes.Projects).WithTags("Projects");

        projects.MapGet("/", ListAsync)
            .WithName("ListProjects")
            .WithSummary("One language's projects, paged, in the order set in the admin panel.")
            .ProducesProblem(StatusCodes.Status400BadRequest);

        projects.MapGet(Routes.ProjectHealth, ListHealthAsync)
            .WithName("ListProjectHealth")
            .WithSummary("Live status of one language's watched projects: the last check, at most a few minutes old.")
            .ProducesProblem(StatusCodes.Status400BadRequest);

        projects.MapGet(Routes.ByLanguageAndSlug, GetAsync)
            .WithName("GetProject")
            .WithSummary("One project's case study.")
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound);

        return endpoints;
    }

    private static async Task<Ok<PagedList<PublicProjectDto>>> ListAsync(
        LanguageParameter lang, int? page, int? pageSize, ProjectService projects, CancellationToken ct) =>
        TypedResults.Ok(await projects.ListAsync(lang.Value, PageRequest.Create(page, pageSize), ct));

    private static async Task<Ok<IReadOnlyList<ProjectHealthDto>>> ListHealthAsync(
        LanguageParameter lang, ProjectHealthService health, CancellationToken ct) =>
        TypedResults.Ok(await health.ListAsync(lang.Value, ct));

    private static async Task<Results<Ok<PublicProjectDetailsDto>, ProblemHttpResult>> GetAsync(
        LanguageParameter lang, string slug, ProjectService projects, CancellationToken ct)
    {
        var result = await projects.GetAsync(lang.Value, slug, ct);
        return result.IsSuccess ? TypedResults.Ok(result.Value) : result.Error.ToProblem();
    }
}
