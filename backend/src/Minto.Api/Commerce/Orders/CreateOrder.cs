using MediatR;
using Microsoft.AspNetCore.Mvc;
using Minto.Application.Features.Orders.Commands;
using Minto.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using Minto.Domain.Geography;
using Minto.Domain;

namespace Minto.Api.Commerce.Orders;

/// <summary><c>POST /api/v1/commerce/orders</c> — creates an order and reserves inventory.</summary>
public static class CreateOrder
{
    /// <summary>Maps the order-create route.</summary>
    public static IEndpointRouteBuilder MapCreateOrder(this IEndpointRouteBuilder group)
    {
        group.MapPost("", HandleAsync).WithName("CreateOrder").Produces<OrderResponse>(StatusCodes.Status201Created)
            .ProducesProblem(400).ProducesProblem(409);
        return group;
    }

    private static async Task<IResult> HandleAsync(CreateOrderRequest request, IMediator mediator, MintoDbContext db, ClaimsPrincipal user, Microsoft.AspNetCore.Hosting.IWebHostEnvironment environment,
        [FromHeader(Name = "Idempotency-Key")] string? idempotencyKey, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(request.StoreId) || request.Latitude is null || request.Longitude is null)
            return Results.BadRequest(new { error = "Choose a serviceable delivery address and store before checkout." });
        if (request.Latitude is < -90 or > 90 || request.Longitude is < -180 or > 180)
            return Results.BadRequest(new { error = "Delivery coordinates are invalid." });
        var store = await db.Stores.SingleOrDefaultAsync(item => item.Id.ToString() == request.StoreId && item.IsOpen, ct);
        if (store is null) return Results.BadRequest(new { error = "The selected store is unavailable. Choose a serviceable store again." });
        var distance = DistanceKm((double)request.Latitude.Value, (double)request.Longitude.Value, (double)store.Latitude, (double)store.Longitude);
        var localDemoLocation = environment.IsDevelopment() && request.Latitude == store.Latitude && request.Longitude == store.Longitude;
        var zones = await db.ServiceZones.Where(zone => zone.StoreId == store.Id.ToString()).ToListAsync(ct);
        var activeCities = await db.Cities.Where(city => city.IsActive).ToListAsync(ct);
        var hasZones = zones.Count > 0;
        var activeCityIds = activeCities.Select(city => city.Id).ToHashSet();
        var isInsideZone = zones.Any(zone => zone.IsActive && activeCityIds.Contains(zone.CityId) && ServiceZoneBoundary.Contains(zone.BoundaryGeoJson, request.Latitude.Value, request.Longitude.Value));
        var covered = hasZones ? isInsideZone : (decimal)distance <= store.DeliveryRadiusKm;
        var storeTimeZone = ResolveStoreTimeZone(store, zones, activeCities);
        var localNow = TimeZoneInfo.ConvertTime(DateTimeOffset.UtcNow, storeTimeZone);
        var now = TimeOnly.FromDateTime(localNow.DateTime);
        var openNow = store.OpensAt <= store.ClosesAt ? now >= store.OpensAt && now <= store.ClosesAt : now >= store.OpensAt || now <= store.ClosesAt;
        if ((!openNow && !localDemoLocation) || !covered)
            return Results.BadRequest(new { error = "The selected store does not serve this delivery location right now. Choose another address or store." });
        if (request.ScheduledFor is not null)
        {
            var scheduledTime = TimeOnly.FromDateTime(TimeZoneInfo.ConvertTime(request.ScheduledFor.Value, storeTimeZone).DateTime);
            var openAtSchedule = store.OpensAt <= store.ClosesAt ? scheduledTime >= store.OpensAt && scheduledTime <= store.ClosesAt : scheduledTime >= store.OpensAt || scheduledTime <= store.ClosesAt;
            if (!openAtSchedule) return Results.BadRequest(new { error = "The selected store is closed at that delivery time. Choose another slot." });
        }
        var customerId = user.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var command = new CreateOrderCommand(request.Address, request.PaymentMethod,
            request.Lines.Select(line => new CreateOrderItem(line.ProductId, line.Quantity)).ToList(),
            request.CouponCode, customerId, idempotencyKey, store.Id.ToString(), request.ScheduledFor, request.WalletApplied, (decimal)distance);
        var order = await mediator.Send(command, ct);
        return Results.Created($"/api/v1/commerce/orders/{order.Id}", OrderResponse.From(order) with
        {
            DeliveryOtp = order.RequiresOpenBoxDelivery ? order.DeliveryOtp : null
        });
    }

    private static double DistanceKm(double latitude1, double longitude1, double latitude2, double longitude2)
    {
        var dLat = (latitude2 - latitude1) * Math.PI / 180;
        var dLon = (longitude2 - longitude1) * Math.PI / 180;
        var a = Math.Pow(Math.Sin(dLat / 2), 2) + Math.Cos(latitude1 * Math.PI / 180) * Math.Cos(latitude2 * Math.PI / 180) * Math.Pow(Math.Sin(dLon / 2), 2);
        return 6371 * 2 * Math.Atan2(Math.Sqrt(a), Math.Sqrt(1 - a));
    }
    private static TimeZoneInfo ResolveStoreTimeZone(StoreBranch store, IEnumerable<ServiceZone> zones, IEnumerable<City> cities)
    {
        var cityId = zones.FirstOrDefault(zone => zone.IsActive)?.CityId;
        var city = cityId is null ? cities.FirstOrDefault(item => item.Name.Equals(store.City, StringComparison.OrdinalIgnoreCase)) : cities.FirstOrDefault(item => item.Id == cityId);
        try { return TimeZoneInfo.FindSystemTimeZoneById(city?.TimeZoneId ?? "Asia/Kolkata"); }
        catch (TimeZoneNotFoundException) { return TimeZoneInfo.Local; }
        catch (InvalidTimeZoneException) { return TimeZoneInfo.Local; }
    }
}
