using Microsoft.EntityFrameworkCore;
using Minto.Infrastructure.Persistence;

namespace Minto.Api.Identity;

/// <summary>Applies persisted role grants to manager and picker feature routes, while retaining endpoint-specific ownership checks.</summary>
public sealed class RolePermissionEndpointFilter : IEndpointFilter
{
    public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        var user = context.HttpContext.User;
        if (user.IsInRole("Admin")) return await next(context);
        var role = user.IsInRole("Manager") ? "Manager" : user.IsInRole("Picker") ? "Picker" : null;
        var path = context.HttpContext.Request.Path.Value ?? string.Empty;
        var permission = ResolvePermission(path, context.HttpContext.Request.Method, role);
        if (role is null || permission is null) return await next(context);
        var actorDb = context.HttpContext.RequestServices.GetRequiredService<MintoDbContext>();
        var granted = await actorDb.RolePermissionGrants.AsNoTracking().AnyAsync(x => x.Role == role && x.Permission == permission && x.Enabled, context.HttpContext.RequestAborted);
        return granted ? await next(context) : Results.Forbid();
    }

    private static string? ResolvePermission(string path, string method, string? role)
    {
        var read = HttpMethods.IsGet(method) || HttpMethods.IsHead(method);
        if (path.Contains("/orders", StringComparison.OrdinalIgnoreCase)) return read ? "orders.read" : "orders.manage";
        if (path.Contains("/inventory", StringComparison.OrdinalIgnoreCase) || path.Contains("/catalog", StringComparison.OrdinalIgnoreCase) || path.Contains("/purchase-orders", StringComparison.OrdinalIgnoreCase) || path.Contains("/stock-transfers", StringComparison.OrdinalIgnoreCase) || path.Contains("/suppliers", StringComparison.OrdinalIgnoreCase)) return read ? "catalog.read" : "catalog.manage";
        if (path.Contains("/staff", StringComparison.OrdinalIgnoreCase) || path.Contains("/shifts", StringComparison.OrdinalIgnoreCase) || path.Contains("/performance", StringComparison.OrdinalIgnoreCase) || path.Contains("/leave", StringComparison.OrdinalIgnoreCase) || path.Contains("/picker", StringComparison.OrdinalIgnoreCase)) return read ? "staff.read" : "staff.manage";
        if (path.Contains("/refund", StringComparison.OrdinalIgnoreCase) || path.Contains("/settlement", StringComparison.OrdinalIgnoreCase) || path.Contains("/finance", StringComparison.OrdinalIgnoreCase) || path.Contains("/withdrawal", StringComparison.OrdinalIgnoreCase)) return read ? "finance.read" : "finance.manage";
        if (path.Contains("/coupon", StringComparison.OrdinalIgnoreCase) || path.Contains("/gig", StringComparison.OrdinalIgnoreCase) || path.Contains("/broadcast", StringComparison.OrdinalIgnoreCase)) return read ? "marketing.read" : "marketing.manage";
        if (path.Contains("/audit", StringComparison.OrdinalIgnoreCase) || path.Contains("/login-history", StringComparison.OrdinalIgnoreCase) || path.Contains("/permissions", StringComparison.OrdinalIgnoreCase)) return "access.manage";
        if (path.Contains("/report", StringComparison.OrdinalIgnoreCase) || path.Contains("/dashboard", StringComparison.OrdinalIgnoreCase) || path.Contains("/export", StringComparison.OrdinalIgnoreCase)) return "analytics.read";
        if (path.Contains("/stores", StringComparison.OrdinalIgnoreCase) || path.Contains("/serviceability", StringComparison.OrdinalIgnoreCase)) return read ? "stores.read" : "stores.manage";
        if (role == "Picker" && path.Contains("/quality-check", StringComparison.OrdinalIgnoreCase)) return "orders.manage";
        return null;
    }
}
