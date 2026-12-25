using Microsoft.AspNetCore.Http.HttpResults;
using PersonalSite.Api.Demos;
using PersonalSite.Api.Infrastructure;
using PersonalSite.Application.Demos;

namespace PersonalSite.Api.Endpoints;

/// <summary>
/// <c>/api/demos/cinema</c>: seat picking (P6-T11), inside the rate-limited demo group. The <see cref="DemoSession"/>
/// parameter says who asks, and gives a new visitor their cookie.
/// </summary>
public static class CinemaDemoEndpoints
{
    public static IEndpointRouteBuilder MapCinemaDemoEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var cinema = endpoints.MapGroup(Routes.Cinema);

        cinema.MapGet("/", GetHallAsync)
            .WithName("GetCinemaHall")
            .WithSummary("The hall as this visitor sees it: free, held or sold, and which seats are theirs.");

        cinema.MapPut(Routes.CinemaSeatHold, HoldAsync)
            .WithName("HoldCinemaSeat")
            .WithSummary("Holds a seat for this visitor for a few minutes; 409 when somebody else has it.")
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        cinema.MapDelete(Routes.CinemaSeatHold, ReleaseAsync)
            .WithName("ReleaseCinemaSeat")
            .WithSummary("Gives a held seat back.")
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound);

        cinema.MapPost(Routes.CinemaPurchases, BuyAsync)
            .WithName("BuyCinemaSeats")
            .WithSummary("Buys all of the seats or none; 409 when one of them is taken.")
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        return endpoints;
    }

    private static async Task<Ok<CinemaHallDto>> GetHallAsync(DemoSession visitor, CinemaService cinema, CancellationToken ct) =>
        TypedResults.Ok(await cinema.GetHallAsync(visitor.Id, ct));

    private static async Task<Results<Ok<CinemaHallDto>, ProblemHttpResult>> HoldAsync(
        int row, int number, DemoSession visitor, CinemaService cinema, CancellationToken ct)
    {
        var result = await cinema.HoldAsync(visitor.Id, new SeatPlace(row, number), ct);
        return result.IsSuccess ? TypedResults.Ok(result.Value) : result.Error.ToProblem();
    }

    private static async Task<Results<Ok<CinemaHallDto>, ProblemHttpResult>> ReleaseAsync(
        int row, int number, DemoSession visitor, CinemaService cinema, CancellationToken ct)
    {
        var result = await cinema.ReleaseAsync(visitor.Id, new SeatPlace(row, number), ct);
        return result.IsSuccess ? TypedResults.Ok(result.Value) : result.Error.ToProblem();
    }

    private static async Task<Results<Ok<CinemaPurchaseDto>, ProblemHttpResult>> BuyAsync(
        CinemaPurchaseRequest request, DemoSession visitor, CinemaService cinema, CancellationToken ct)
    {
        var result = await cinema.BuyAsync(visitor.Id, request.Seats, ct);
        return result.IsSuccess ? TypedResults.Ok(result.Value) : result.Error.ToProblem();
    }
}
