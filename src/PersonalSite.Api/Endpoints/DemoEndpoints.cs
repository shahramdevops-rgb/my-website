using Microsoft.AspNetCore.Http.HttpResults;
using PersonalSite.Api.Configuration;
using PersonalSite.Api.Infrastructure;
using PersonalSite.Application.Demos;
using PersonalSite.Domain.Projects;

namespace PersonalSite.Api.Endpoints;

/// <summary>
/// <c>/api/demos</c>: the live demos (ADR-027). Anybody may write here, but only to sandbox data, so the whole group has
/// one rate limit; an endpoint added to it can't forget it.
/// </summary>
public static class DemoEndpoints
{
    public static IEndpointRouteBuilder MapDemoEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var demos = endpoints.MapGroup(Routes.Demos)
            .WithTags("Demos")
            .RequireRateLimiting(RateLimitPolicies.PublicApi)
            .ProducesProblem(StatusCodes.Status429TooManyRequests);

        demos.MapPost(Routes.DemoReset, ResetAsync)
            .WithName("ResetDemo")
            .WithSummary("Puts a demo back in its starting state, for everybody; 409 while the last reset is too recent.")
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status409Conflict);

        demos.MapCinemaDemoEndpoints();
        demos.MapGymDemoEndpoints();

        return endpoints;
    }

    private static async Task<Results<Ok<DemoResetDto>, ProblemHttpResult>> ResetAsync(
        EnumParameter<DemoKey> key, DemoSandboxService sandboxes, CancellationToken ct)
    {
        var result = await sandboxes.ResetAsync(key.Value, ct);
        return result.IsSuccess ? TypedResults.Ok(result.Value) : result.Error.ToProblem();
    }
}
