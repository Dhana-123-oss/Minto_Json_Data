using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Minto.Domain;
using Minto.Infrastructure.Persistence;

namespace Minto.Api.Features;

public static class StoreAllocationQrEndpoints
{
    public static IEndpointRouteBuilder MapStoreAllocationQrEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/v1/features/stores/{storeId:guid}/allocation-qr", GetCurrent)
            .RequireAuthorization().WithTags("Store allocation QR");
        return app;
    }

    private static async Task<IResult> GetCurrent(Guid storeId, ClaimsPrincipal user, MintoDbContext db, CancellationToken ct)
    {
        if (!user.IsInRole("Manager") && !user.IsInRole("Admin")) return Results.Forbid();
        if (!await db.Stores.AnyAsync(store => store.Id == storeId, ct)) return Results.NotFound();
        var now = DateTimeOffset.UtcNow;
        var current = await db.StoreAllocationCodes.FirstOrDefaultAsync(code => code.StoreId == storeId && code.ExpiresAt > now, ct);
        if (current is null)
        {
            var token = Convert.ToHexString(RandomNumberGenerator.GetBytes(24));
            current = new StoreAllocationCode { StoreId = storeId, Token = token, TokenHash = Hash(token), ExpiresAt = now.AddMinutes(2) };
            db.StoreAllocationCodes.Add(current);
            await db.SaveChangesAsync(ct);
            return Results.Ok(new { payload = $"MINTO:ALLOCATE:{storeId:D}:{token}", expiresAt = current.ExpiresAt, refreshAfterSeconds = 3 });
        }

        if (current.ExpiresAt <= now.AddSeconds(15))
        {
            current.Token = Convert.ToHexString(RandomNumberGenerator.GetBytes(24));
            current.TokenHash = Hash(current.Token);
            current.Version++;
            current.ExpiresAt = now.AddMinutes(2);
            await db.SaveChangesAsync(ct);
        }
        return Results.Ok(new { payload = $"MINTO:ALLOCATE:{storeId:D}:{current.Token}", expiresAt = current.ExpiresAt, refreshAfterSeconds = 3 });
    }

    internal static string Hash(string token) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
}
