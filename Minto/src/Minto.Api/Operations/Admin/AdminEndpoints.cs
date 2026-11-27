namespace Minto.Api.Operations.Admin;

/// <summary>Admin operational routes.</summary>
public static class AdminEndpoints
{
    /// <summary>Maps admin summary operations.</summary>
    public static IEndpointRouteBuilder MapAdminEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/v1/operations/admin").WithTags("Admin").RequireAuthorization("Admin"); group.MapGetSummary(); group.MapTransitionOperation(); return app;
    }
}
