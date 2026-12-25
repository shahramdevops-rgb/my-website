using Microsoft.AspNetCore.Http.HttpResults;
using PersonalSite.Api.Configuration;
using PersonalSite.Api.Infrastructure;
using PersonalSite.Application.Assistant;

namespace PersonalSite.Api.Endpoints;

/// <summary><c>/api/assistant</c>: the public assistant (P12-T8, ADR-030). Exists only while the flag <c>Ai.Chat</c> is on.</summary>
public static class AssistantEndpoints
{
    public static IEndpointRouteBuilder MapAssistantEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGroup(Routes.Assistant)
            .WithTags("Assistant")
            .RequireRateLimiting(RateLimitPolicies.Assistant)
            .ProducesProblem(StatusCodes.Status429TooManyRequests)
            .MapPost(Routes.Messages, AskAsync)
            .WithName("AskAssistant")
            .WithSummary("Answers one question from the site's own text, as Server-Sent Events: the passages found, the answer piece by piece, the facts.")
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound);

        return endpoints;
    }

    // Server-Sent Events: a response that stays open, each event a line of JSON. The browser reads it with fetch;
    // EventSource can only GET, and a question doesn't belong in an address that every log on the way writes down.
    private static async Task<Results<ServerSentEventsResult<AssistantEvent>, ProblemHttpResult>> AskAsync(
        AssistantQuestion question, AssistantService assistant, HttpResponse response, CancellationToken ct)
    {
        var result = await assistant.AskAsync(question, ct);
        if (!result.IsSuccess)
        {
            return result.Error.ToProblem();
        }

        response.ForbidTransform();
        return TypedResults.ServerSentEvents(result.Value.Events);
    }
}
