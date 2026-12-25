using Microsoft.AspNetCore.Http.HttpResults;
using PersonalSite.Api.Infrastructure;
using PersonalSite.Application.Demos;

namespace PersonalSite.Api.Endpoints;

/// <summary>
/// <c>/api/demos/gym</c>: the front desk of the gym demo (P6-T12), inside the rate-limited demo group. Everybody sees and
/// changes the same gym, so there is no visitor's cookie here.
/// </summary>
public static class GymDemoEndpoints
{
    public static IEndpointRouteBuilder MapGymDemoEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var gym = endpoints.MapGroup(Routes.Gym);

        gym.MapGet("/", GetAsync)
            .WithName("GetGym")
            .WithSummary("The gym now: members, lockers, and the latest arrivals and departures.");

        gym.MapGet(Routes.GymStream, Watch)
            .WithName("WatchGym")
            .WithSummary("The gym now and after every change, as server-sent events; 204 when too many are watching: ask GET instead.")
            // The result type describes its events with .NET's own SseItem; what travels is the gym as JSON in each `data:`.
            .Produces<GymDto>(StatusCodes.Status200OK, "text/event-stream");

        gym.MapPost(Routes.GymCheckIns, CheckInAsync)
            .WithName("CheckInGymMember")
            .WithSummary("Lets a member in and gives them a locker; 409 when the locker is taken or the member is inside.")
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        gym.MapPost(Routes.GymCheckOut, CheckOutAsync)
            .WithName("CheckOutGymMember")
            .WithSummary("Ends a visit and frees its locker. Ending it twice is fine.")
            .ProducesProblem(StatusCodes.Status403Forbidden);

        return endpoints;
    }

    private static async Task<Ok<GymDto>> GetAsync(GymService gym, CancellationToken ct) =>
        TypedResults.Ok(await gym.GetAsync(ct));

    // ApplicationStopping: a stream never ends by itself, and at shutdown the server waits for running requests. Without
    // it every deploy would hang until the shutdown timeout as soon as one visitor has the demo open.
    // ct: passed on by hand. The result type hands its own token down only since ASP.NET Core 10.0.16; on 10.0.15 a closed tab
    // was noticed at the next write, and held its place until then.
    private static Results<ServerSentEventsResult<GymDto>, NoContent> Watch(
        GymService gym, GymFeed feed, IHostApplicationLifetime lifetime, HttpResponse response, CancellationToken ct)
    {
        if (feed.IsFull)
        {
            // To an EventSource, 204 is the one answer that means "don't come back by yourself".
            return TypedResults.NoContent();
        }

        // no-transform: a proxy that compresses would collect events until it has enough for a block, and the visitor would
        // see nothing for minutes (next dev does). In OnStarting, because the result sets this header itself.
        response.OnStarting(() =>
        {
            response.Headers.CacheControl = "no-cache, no-store, no-transform";
            return Task.CompletedTask;
        });
        return TypedResults.ServerSentEvents(gym.WatchAsync(lifetime.ApplicationStopping, ct));
    }

    private static async Task<Results<Ok<GymDto>, ProblemHttpResult>> CheckInAsync(
        GymCheckInRequest request, GymService gym, CancellationToken ct)
    {
        var result = await gym.CheckInAsync(request.MemberNumber, request.LockerNumber, ct);
        return result.IsSuccess ? TypedResults.Ok(result.Value) : result.Error.ToProblem();
    }

    private static async Task<Ok<GymDto>> CheckOutAsync(Guid visitId, GymService gym, CancellationToken ct) =>
        TypedResults.Ok(await gym.CheckOutAsync(visitId, ct));
}
