using Microsoft.AspNetCore.Http.HttpResults;
using PersonalSite.Api.Infrastructure;
using PersonalSite.Application.Common.Paging;
using PersonalSite.Application.Projects;

namespace PersonalSite.Api.Endpoints;

/// <summary>
/// <c>/api/admin/projects</c>: list, read, create, replace, order, feature and delete projects. Mapped inside the admin group, so
/// every one requires the <c>Admin</c> policy. Each handler binds, calls one service method and maps the result.
/// </summary>
public static class AdminProjectEndpoints
{
    public static IEndpointRouteBuilder MapAdminProjectEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var projects = endpoints.MapGroup(Routes.Projects);

        projects.MapGet("/", ListAsync)
            .WithName("ListAdminProjects")
            .WithSummary("Every project in both languages, paged (English first, then Persian, each in admin order).");

        projects.MapGet(Routes.ById, GetAsync)
            .WithName("GetAdminProject")
            .WithSummary("One project with everything the edit form needs.")
            .ProducesProblem(StatusCodes.Status404NotFound);

        projects.MapPost("/", CreateAsync)
            .WithName("CreateProject")
            .WithSummary("Creates a project, or a translation of one when translationGroup is set.")
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status409Conflict);

        projects.MapPut(Routes.ById, UpdateAsync)
            .WithName("UpdateProject")
            .WithSummary("Replaces every editable field of a project; language and translation group stay.")
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        projects.MapPut(Routes.Order, ReorderAsync)
            .WithName("ReorderProjects")
            .WithSummary("Sets the order of one language's projects; the body lists all of them, first to last.")
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status409Conflict);

        projects.MapPut(Routes.ById + Routes.Featured, SetFeaturedAsync)
            .WithName("SetProjectFeatured")
            .WithSummary("Puts a project on the home page or takes it off; an archived project is refused.")
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound);

        projects.MapDelete(Routes.ById, DeleteAsync)
            .WithName("DeleteProject")
            .WithSummary("Deletes one project; its translations and its cover image stay.")
            .ProducesProblem(StatusCodes.Status404NotFound);

        return endpoints;
    }

    private static async Task<Ok<PagedList<ProjectListItemDto>>> ListAsync(
        int? page, int? pageSize, ProjectAdminService projects, CancellationToken ct) =>
        TypedResults.Ok(await projects.ListAsync(PageRequest.Create(page, pageSize), ct));

    private static async Task<Results<Ok<ProjectDetailsDto>, ProblemHttpResult>> GetAsync(
        Guid id, ProjectAdminService projects, CancellationToken ct)
    {
        var result = await projects.GetAsync(id, ct);
        return result.IsSuccess ? TypedResults.Ok(result.Value) : result.Error.ToProblem();
    }

    private static async Task<Results<Created<ProjectDetailsDto>, ProblemHttpResult>> CreateAsync(
        CreateProjectCommand command, ProjectAdminService projects, CancellationToken ct)
    {
        var result = await projects.CreateAsync(command, ct);
        return result.IsSuccess
            ? TypedResults.Created($"{Routes.Api}{Routes.Admin}{Routes.Projects}/{result.Value.Id}", result.Value)
            : result.Error.ToProblem();
    }

    private static async Task<Results<Ok<ProjectDetailsDto>, ProblemHttpResult>> UpdateAsync(
        Guid id, UpdateProjectCommand command, ProjectAdminService projects, CancellationToken ct)
    {
        var result = await projects.UpdateAsync(id, command, ct);
        return result.IsSuccess ? TypedResults.Ok(result.Value) : result.Error.ToProblem();
    }

    private static async Task<Results<NoContent, ProblemHttpResult>> ReorderAsync(
        ReorderProjectsCommand command, ProjectAdminService projects, CancellationToken ct)
    {
        var result = await projects.ReorderAsync(command, ct);
        return result.IsSuccess ? TypedResults.NoContent() : result.Error.ToProblem();
    }

    private static async Task<Results<NoContent, ProblemHttpResult>> SetFeaturedAsync(
        Guid id, FeatureProjectCommand command, ProjectAdminService projects, CancellationToken ct)
    {
        var result = await projects.SetFeaturedAsync(id, command, ct);
        return result.IsSuccess ? TypedResults.NoContent() : result.Error.ToProblem();
    }

    private static async Task<Results<NoContent, ProblemHttpResult>> DeleteAsync(
        Guid id, ProjectAdminService projects, CancellationToken ct)
    {
        var result = await projects.DeleteAsync(id, ct);
        return result.IsSuccess ? TypedResults.NoContent() : result.Error.ToProblem();
    }
}
