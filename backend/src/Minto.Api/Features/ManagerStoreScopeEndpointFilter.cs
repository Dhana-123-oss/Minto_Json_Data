using System.Reflection;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Minto.Domain;
using Minto.Infrastructure.Persistence;

namespace Minto.Api.Features;

/// <summary>Restricts store manager operations to the single branch in the manager token.</summary>
public static class ManagerStoreScopeEndpointFilter
{
    private static readonly HashSet<string> StoreScopedLists = new(StringComparer.OrdinalIgnoreCase)
    {
        "/orders", "/handovers", "/reports", "/cancellations", "/sla", "/alerts", "/staff",
        "/staff/directory", "/inventory/movements", "/packing", "/batches", "/prices", "/capacity", "/audit"
    };

    public static async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        var user = context.HttpContext.User;
        if (!user.IsInRole("Manager")) return Results.Forbid();
        var storeId = user.FindFirst("store_id")?.Value;
        if (!Guid.TryParse(storeId, out _)) return Results.Forbid();

        var request = context.HttpContext.Request;
        var path = request.Path.Value ?? string.Empty;
        const string prefix = "/api/v1/manager";
        if (path.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)) path = path[prefix.Length..];
        if (request.Query.TryGetValue("storeId", out var queryStore) && !string.Equals(queryStore.ToString(), storeId, StringComparison.OrdinalIgnoreCase))
            return Results.Forbid();
        if (HttpMethods.IsGet(request.Method) && StoreScopedLists.Contains(path) && !request.Query.ContainsKey("storeId"))
            return Results.Forbid();

        foreach (var argument in context.Arguments)
        {
            if (argument is null) continue;
            var property = argument.GetType().GetProperty("StoreId", BindingFlags.Public | BindingFlags.Instance | BindingFlags.IgnoreCase);
            if (property?.GetValue(argument) is string requestedStore && !string.IsNullOrWhiteSpace(requestedStore)
                && !string.Equals(requestedStore, storeId, StringComparison.OrdinalIgnoreCase))
                return Results.Forbid();
        }

        var db = context.HttpContext.RequestServices.GetRequiredService<MintoDbContext>();
        if (await HasOutOfScopeResourceAsync(path, request.Method, request.RouteValues, context.Arguments, storeId, db, context.HttpContext.RequestAborted))
            return Results.Forbid();

        return await next(context);
    }

    private static async Task<bool> HasOutOfScopeResourceAsync(string path, string method, RouteValueDictionary route,
        IList<object?> arguments, string storeId, MintoDbContext db, CancellationToken ct)
    {
        if (path.StartsWith("/riders/", StringComparison.OrdinalIgnoreCase) && path.EndsWith("/store", StringComparison.OrdinalIgnoreCase))
        {
            var riderId = route.TryGetValue("id", out var rawRiderId) ? rawRiderId?.ToString() : null;
            var riderStore = await db.Riders.Where(x => x.Id == riderId).Select(x => x.StoreId).SingleOrDefaultAsync(ct);
            var requestedStore = arguments.Select(argument => argument?.GetType().GetProperty("StoreId")?.GetValue(argument)?.ToString()).FirstOrDefault(value => value is not null);
            return requestedStore is null ? riderStore != storeId : requestedStore != storeId;
        }
        if (!Guid.TryParse(route.TryGetValue("id", out var rawId) ? rawId?.ToString() : null, out var id)) return false;

        if (path.StartsWith("/orders/", StringComparison.OrdinalIgnoreCase) || path.StartsWith("/sla/", StringComparison.OrdinalIgnoreCase))
            return await db.Orders.Where(x => x.Id == id).Select(x => x.StoreId).SingleOrDefaultAsync(ct) is not { } orderStore || orderStore != storeId;
        if (path.StartsWith("/batches/", StringComparison.OrdinalIgnoreCase))
            return await db.InventoryBatches.Where(x => x.Id == id).Select(x => x.StoreId).SingleOrDefaultAsync(ct) is not { } batchStore || batchStore != storeId;
        if (path.StartsWith("/shifts/", StringComparison.OrdinalIgnoreCase))
            return await db.StaffShifts.Where(x => x.Id == id).Select(x => x.StoreId).SingleOrDefaultAsync(ct) is not { } shiftStore || shiftStore != storeId;
        if (path.StartsWith("/staff/accounts/", StringComparison.OrdinalIgnoreCase))
            return await db.StaffMembers.Where(x => x.Id == id).Select(x => x.StoreId).SingleOrDefaultAsync(ct) is not { } staffStore || staffStore != storeId;
        if (path.StartsWith("/staff/assignments/", StringComparison.OrdinalIgnoreCase))
            return await db.StaffAssignments.Where(x => x.Id == id).Select(x => x.StoreId).SingleOrDefaultAsync(ct) is not { } assignmentStore || assignmentStore != storeId;
        if (path.StartsWith("/transfers/", StringComparison.OrdinalIgnoreCase))
        {
            var transfer = await db.StockTransfers.Where(x => x.Id == id).Select(x => new { x.FromStoreId, x.ToStoreId }).SingleOrDefaultAsync(ct);
            if (transfer is null) return true;
            var receiving = path.EndsWith("/receive", StringComparison.OrdinalIgnoreCase);
            var expectedStore = receiving ? transfer.ToStoreId : transfer.FromStoreId;
            return expectedStore != storeId;
        }
        return false;
    }
}
