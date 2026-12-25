using Microsoft.AspNetCore.Http.HttpResults;
using PersonalSite.Api.Infrastructure;
using PersonalSite.Application.Search;

namespace PersonalSite.Api.Endpoints;

/// <summary><c>/api/admin/content-index</c>: the embeddings behind the AI features (P12-T2).</summary>
public static class AdminContentIndexEndpoints
{
    public static IEndpointRouteBuilder MapAdminContentIndexEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var index = endpoints.MapGroup(Routes.ContentIndex);

        index.MapGet("/", GetStatusAsync)
            .WithName("GetContentIndex")
            .WithSummary("How many documents and chunks are indexed, with which model, and whether work is under way.");

        index.MapPost(Routes.Rebuild, RebuildAsync)
            .WithName("RebuildContentIndex")
            .WithSummary("Computes every embedding again, in the background; refused while no feature needs the index.")
            .ProducesProblem(StatusCodes.Status409Conflict);

        return endpoints;
    }

    private static async Task<Ok<ContentIndexStatusDto>> GetStatusAsync(ContentIndexService index, CancellationToken ct) =>
        TypedResults.Ok(await index.GetStatusAsync(ct));

    // 202: accepted, not done. The status says when it is.
    private static async Task<Results<Accepted, ProblemHttpResult>> RebuildAsync(ContentIndexService index, CancellationToken ct)
    {
        var result = await index.RebuildAsync(ct);
        return result.IsSuccess ? TypedResults.Accepted((string?)null) : result.Error.ToProblem();
    }
}
