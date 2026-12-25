using Microsoft.AspNetCore.Http.HttpResults;
using PersonalSite.Api.Infrastructure;
using PersonalSite.Application.Blog;
using PersonalSite.Application.Common.Paging;
using PersonalSite.Domain.Blog;

namespace PersonalSite.Api.Endpoints;

/// <summary>
/// <c>/api/admin/posts</c>: list, read, create, replace, publish and delete posts. Mapped inside the admin group, so every
/// one requires the <c>Admin</c> policy. Each handler binds, calls one service method and maps the result.
/// </summary>
public static class AdminPostEndpoints
{
    public static IEndpointRouteBuilder MapAdminPostEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var posts = endpoints.MapGroup(Routes.Posts);

        posts.MapGet("/", ListAsync)
            .WithName("ListAdminPosts")
            .WithSummary("The posts of every status, paged, the last changed first; optionally of one language or status, or with a word in the title.")
            .ProducesProblem(StatusCodes.Status400BadRequest);

        posts.MapGet(Routes.ById, GetAsync)
            .WithName("GetAdminPost")
            .WithSummary("One post with everything the editor needs.")
            .ProducesProblem(StatusCodes.Status404NotFound);

        posts.MapPost("/", CreateAsync)
            .WithName("CreatePost")
            .WithSummary("Creates a draft, or a translation of a post when translationGroup is set.")
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status409Conflict);

        posts.MapPut(Routes.ById, UpdateAsync)
            .WithName("UpdatePost")
            .WithSummary("Replaces every editable field of a post; status, language and translation group stay.")
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        posts.MapPut(Routes.ById + Routes.Status, ChangeStatusAsync)
            .WithName("ChangePostStatus")
            .WithSummary("Publishes the post as it was last saved, takes it back to a draft, or archives it.")
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        posts.MapDelete(Routes.ById, DeleteAsync)
            .WithName("DeletePost")
            .WithSummary("Deletes one post; its translations, tags and images stay.")
            .ProducesProblem(StatusCodes.Status404NotFound);

        return endpoints;
    }

    private static async Task<Ok<PagedList<PostListItemDto>>> ListAsync(
        LanguageParameter? lang, EnumParameter<PostStatus>? status, string? search, int? page, int? pageSize,
        PostAdminService posts, CancellationToken ct) =>
        TypedResults.Ok(await posts.ListAsync(new PostListFilter(lang?.Value, status?.Value, search), PageRequest.Create(page, pageSize), ct));

    private static async Task<Results<Ok<PostDetailsDto>, ProblemHttpResult>> GetAsync(Guid id, PostAdminService posts, CancellationToken ct)
    {
        var result = await posts.GetAsync(id, ct);
        return result.IsSuccess ? TypedResults.Ok(result.Value) : result.Error.ToProblem();
    }

    private static async Task<Results<Created<PostDetailsDto>, ProblemHttpResult>> CreateAsync(
        CreatePostCommand command, PostAdminService posts, CancellationToken ct)
    {
        var result = await posts.CreateAsync(command, ct);
        return result.IsSuccess
            ? TypedResults.Created($"{Routes.Api}{Routes.Admin}{Routes.Posts}/{result.Value.Id}", result.Value)
            : result.Error.ToProblem();
    }

    private static async Task<Results<Ok<PostDetailsDto>, ProblemHttpResult>> UpdateAsync(
        Guid id, UpdatePostCommand command, PostAdminService posts, CancellationToken ct)
    {
        var result = await posts.UpdateAsync(id, command, ct);
        return result.IsSuccess ? TypedResults.Ok(result.Value) : result.Error.ToProblem();
    }

    private static async Task<Results<Ok<PostDetailsDto>, ProblemHttpResult>> ChangeStatusAsync(
        Guid id, ChangePostStatusCommand command, PostAdminService posts, CancellationToken ct)
    {
        var result = await posts.ChangeStatusAsync(id, command, ct);
        return result.IsSuccess ? TypedResults.Ok(result.Value) : result.Error.ToProblem();
    }

    private static async Task<Results<NoContent, ProblemHttpResult>> DeleteAsync(Guid id, PostAdminService posts, CancellationToken ct)
    {
        var result = await posts.DeleteAsync(id, ct);
        return result.IsSuccess ? TypedResults.NoContent() : result.Error.ToProblem();
    }
}
