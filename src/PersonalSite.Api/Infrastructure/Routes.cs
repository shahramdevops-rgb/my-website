namespace PersonalSite.Api.Infrastructure;

/// <summary>
/// Fixed paths of the API. Feature endpoints live in the <see cref="Api"/> group (paths below are relative to it);
/// infrastructure endpoints don't.
/// </summary>
public static class Routes
{
    public const string Health = "/health";
    public const string HealthReady = "/health/ready";

    /// <summary>Prefix of every feature endpoint; Caddy routes it to the API (architecture.md §6).</summary>
    public const string Api = "/api";
    public const string Site = "/site";
    public const string Resume = "/resume";
    /// <summary>The portfolio: public here, managed under <see cref="Admin"/> with the same name.</summary>
    public const string Projects = "/projects";
    /// <summary>The blog's posts; so far managed under <see cref="Admin"/> only (P7-T3).</summary>
    public const string Posts = "/posts";
    public const string ByLanguageAndSlug = "/{lang}/{slug}";
    /// <summary>The projects' live status, below <see cref="Projects"/> (P6-T8); not the API's own health.</summary>
    public const string ProjectHealth = "/health";

    /// <summary>The live demos (P6-T10): sandbox data only, open to everybody.</summary>
    public const string Demos = "/demos";
    public const string DemoReset = "/{key}/reset";
    public const string Cinema = "/cinema";
    public const string CinemaSeatHold = "/seats/{row:int}/{number:int}/hold";
    public const string CinemaPurchases = "/purchases";
    public const string Gym = "/gym";
    public const string GymStream = "/stream";
    public const string GymCheckIns = "/checkins";
    public const string GymCheckOut = "/checkins/{visitId:guid}/checkout";

    /// <summary>The public assistant (P12-T8): <see cref="Messages"/> takes a question and streams the answer.</summary>
    public const string Assistant = "/assistant";
    public const string Messages = "/messages";

    /// <summary>Admin sign-in (P5-T3): <see cref="Login"/>, <see cref="Logout"/> and <see cref="Me"/> are below it.</summary>
    public const string Auth = "/auth";
    public const string Login = "/login";
    public const string Logout = "/logout";
    public const string Me = "/me";

    /// <summary>Admin endpoints (P5-T4): the whole group requires the <c>Admin</c> policy.</summary>
    public const string Admin = "/admin";
    public const string Dashboard = "/dashboard";
    public const string ById = "/{id:guid}";
    public const string Order = "/order";
    public const string Featured = "/featured";
    public const string Status = "/status";
    public const string ContentIndex = "/content-index";
    public const string Rebuild = "/rebuild";

    /// <summary>
    /// Uploaded files: served at <c>/media/{key}</c> (outside <see cref="Api"/>, like an ordinary static file; Caddy
    /// routes it to the API) and uploaded at <c>/api/admin/media</c>.
    /// </summary>
    public const string Media = "/media";
}
