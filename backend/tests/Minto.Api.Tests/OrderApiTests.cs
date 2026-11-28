using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Minto.Api.Data;
using Xunit;

namespace Minto.Api.Tests;

public sealed class OrderApiTests
{
    private sealed class ApiFactory : WebApplicationFactory<Program>
    {
        protected override void ConfigureWebHost(IWebHostBuilder builder) => builder.UseEnvironment("Development");
    }

    private static async Task<HttpClient> Login(ApiFactory factory, string role)
    {
        var client = factory.CreateClient();
        var response = await client.PostAsJsonAsync("/api/v1/identity/login", new { email = $"{role}@minto.local", password = "Minto@123" });
        response.EnsureSuccessStatusCode();
        var session = await response.Content.ReadFromJsonAsync<JsonElement>();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", session.GetProperty("accessToken").GetString());
        return client;
    }

    private static async Task<Guid> Create(HttpClient customer, string? key = null, int quantity = 1)
    {
        var products = await customer.GetFromJsonAsync<JsonElement>("/api/v1/commerce/products");
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/v1/commerce/orders")
        {
            Content = JsonContent.Create(new { address = "12 Test Street", paymentMethod = "COD", lines = new[] { new { productId = products[0].GetProperty("id").GetGuid(), quantity } } })
        };
        if (key is not null) request.Headers.Add("Idempotency-Key", key);
        var response = await customer.SendAsync(request);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();
    }

    private static Task<HttpResponseMessage> Move(HttpClient client, Guid id, string role, string status, string? code = null) =>
        client.PostAsJsonAsync($"/api/v1/operations/{role}/orders/{id}/transition", new { status, actorId = "spoofed-actor", pickupCode = code });

    [Fact]
    public async Task Rider_finance_is_scoped_and_settlements_cannot_be_submitted_for_another_rider()
    {
        await using var factory = new ApiFactory();
        using var rider = await Login(factory, "rider");
        using var admin = await Login(factory, "admin");
        Guid storeId;
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<MintoDbContext>();
            var store = await db.Stores.FirstAsync(); storeId = store.Id;
            db.Orders.Add(new Minto.Api.Domain.Order { CustomerId = "customer-1", Address = "Test", RiderId = "rider-1", Status = Minto.Api.Domain.OrderStatus.Delivered, PaymentMethod = "COD", Total = 80m });
            await db.SaveChangesAsync();
        }
        var forbidden = await rider.PostAsJsonAsync("/api/v1/features/settlements", new { riderId = "another-rider", expectedAmount = 1m, collectedAmount = 1m });
        Assert.Equal(HttpStatusCode.Forbidden, forbidden.StatusCode);
        var beforeResponse = await rider.GetAsync("/api/v1/features/riders/me/finance"); beforeResponse.EnsureSuccessStatusCode();
        using var beforeFinance = JsonDocument.Parse(await beforeResponse.Content.ReadAsStringAsync());
        var outstandingBefore = beforeFinance.RootElement.GetProperty("cashInHand").GetDecimal();
        var invalid = await rider.PostAsJsonAsync("/api/v1/features/settlements", new { riderId = "rider-1", expectedAmount = outstandingBefore + 1, collectedAmount = outstandingBefore + 1, storeId = storeId.ToString() });
        Assert.True(invalid.StatusCode == HttpStatusCode.Conflict, $"Expected settlement overage conflict, received {(int)invalid.StatusCode}: {await invalid.Content.ReadAsStringAsync()}");
        var submitted = await rider.PostAsJsonAsync("/api/v1/features/settlements", new { riderId = "rider-1", expectedAmount = outstandingBefore, collectedAmount = outstandingBefore, storeId = storeId.ToString() });
        submitted.EnsureSuccessStatusCode();
        var duplicate = await rider.PostAsJsonAsync("/api/v1/features/settlements", new { riderId = "rider-1", expectedAmount = 50m, collectedAmount = 50m, storeId = storeId.ToString() });
        Assert.True(duplicate.StatusCode == HttpStatusCode.Conflict, $"Expected duplicate/overage conflict, received {(int)duplicate.StatusCode}: {await duplicate.Content.ReadAsStringAsync()}");
        var response = await rider.GetAsync("/api/v1/features/riders/me/finance");
        response.EnsureSuccessStatusCode();
        using var finance = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.False(finance.RootElement.GetProperty("walletProviderConnected").GetBoolean());
        Assert.False(finance.RootElement.GetProperty("payoutsAvailable").GetBoolean());
        Assert.Equal(0m, finance.RootElement.GetProperty("cashInHand").GetDecimal());
        Assert.Equal(finance.RootElement.GetProperty("cashLimit").GetDecimal(), finance.RootElement.GetProperty("availableCashLimit").GetDecimal());
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.PostAsJsonAsync("/api/v1/features/settlements", new { riderId = "rider-1", expectedAmount = 0m, collectedAmount = 0m })).StatusCode);
        var settlementId = JsonDocument.Parse(await submitted.Content.ReadAsStringAsync()).RootElement.GetProperty("id").GetGuid();
        Assert.Equal(HttpStatusCode.Forbidden, (await rider.PostAsync($"/api/v1/features/settlements/{settlementId}/settle", null)).StatusCode);
        (await admin.PostAsync($"/api/v1/features/settlements/{settlementId}/settle", null)).EnsureSuccessStatusCode();
        Assert.Equal(HttpStatusCode.Conflict, (await admin.PostAsync($"/api/v1/features/settlements/{settlementId}/settle", null)).StatusCode);
    }

    [Fact]
    public async Task Rider_gigs_are_persisted_scoped_and_reject_overlapping_bookings()
    {
        await using var factory = new ApiFactory();
        using var rider = await Login(factory, "rider");
        using var customer = await Login(factory, "customer");
        var initialSchedule = await rider.GetFromJsonAsync<JsonElement>("/api/v1/features/riders/me/gigs");
        var initialSlot = initialSchedule.GetProperty("slots")[0];
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<MintoDbContext>();
            db.RiderGigSlots.Add(new Minto.Api.Domain.RiderGigSlot { Title = "Overlapping test slot", Area = initialSlot.GetProperty("area").GetString()!, StartsAt = initialSlot.GetProperty("startsAt").GetDateTimeOffset(), EndsAt = initialSlot.GetProperty("endsAt").GetDateTimeOffset(), MinimumHourlyPay = 40, MaximumHourlyPay = 50 });
            await db.SaveChangesAsync();
        }
        var schedule = await rider.GetFromJsonAsync<JsonElement>("/api/v1/features/riders/me/gigs");
        Assert.True(schedule.GetProperty("slots").GetArrayLength() >= 2);
        Assert.Equal(HttpStatusCode.Forbidden, (await customer.GetAsync("/api/v1/features/riders/me/gigs")).StatusCode);
        var slots = schedule.GetProperty("slots").EnumerateArray().ToArray();
        var firstId = slots[0].GetProperty("id").GetGuid();
        var booked = await rider.PostAsync($"/api/v1/features/riders/me/gigs/{firstId}/book", null);
        booked.EnsureSuccessStatusCode();
        Assert.Equal(HttpStatusCode.Conflict, (await rider.PostAsync($"/api/v1/features/riders/me/gigs/{firstId}/book", null)).StatusCode);
        var firstSlot = slots.Single(item => item.GetProperty("id").GetGuid() == firstId);
        var overlappingId = slots.First(item => item.GetProperty("id").GetGuid() != firstId && item.GetProperty("startsAt").GetDateTimeOffset() == firstSlot.GetProperty("startsAt").GetDateTimeOffset()).GetProperty("id").GetGuid();
        Assert.Equal(HttpStatusCode.Conflict, (await rider.PostAsync($"/api/v1/features/riders/me/gigs/{overlappingId}/book", null)).StatusCode);
        var offers = await rider.GetFromJsonAsync<JsonElement>("/api/v1/features/riders/me/offers");
        Assert.True(offers.GetArrayLength() >= 1);
    }

    [Fact]
    public async Task Customer_picker_rider_delivery_requires_correct_sequence_pickup_and_proof()
    {
        await using var factory = new ApiFactory();
        using var customer = await Login(factory, "customer");
        using var picker = await Login(factory, "picker");
        using var rider = await Login(factory, "rider");
        (await picker.GetAsync("/api/v1/features/replacement-products")).EnsureSuccessStatusCode();
        Assert.Equal(HttpStatusCode.Forbidden, (await rider.GetAsync("/api/v1/features/replacement-products")).StatusCode);
        var id = await Create(customer);
        Assert.Equal(HttpStatusCode.Forbidden, (await Move(customer, id, "picker", "Picking")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await customer.PostAsJsonAsync($"/api/v1/commerce/orders/{id}/transition", new { status = "Delivered", actorId = "customer-1" })).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await Move(picker, id, "picker", "Packed")).StatusCode);
        (await Move(picker, id, "picker", "Picking")).EnsureSuccessStatusCode();
        Assert.Equal(HttpStatusCode.Conflict, (await Move(picker, id, "picker", "Picked")).StatusCode);
        var checklist = await picker.GetFromJsonAsync<JsonElement>($"/api/v1/features/orders/{id}/picking-checklist");
        foreach (var item in checklist.EnumerateArray())
        {
            var lineId = item.GetProperty("id").GetGuid();
            var quantity = item.GetProperty("quantity").GetInt32();
            var barcode = item.GetProperty("barcode").GetString();
            Assert.Equal(HttpStatusCode.BadRequest, (await picker.PostAsJsonAsync($"/api/v1/features/orders/{id}/pick-items/{lineId}", new { barcode = "wrong", quantity })).StatusCode);
            (await picker.PostAsJsonAsync($"/api/v1/features/orders/{id}/pick-items/{lineId}", new { barcode, quantity })).EnsureSuccessStatusCode();
        }
        (await Move(picker, id, "picker", "Picked")).EnsureSuccessStatusCode();
        (await Move(picker, id, "picker", "Packed")).EnsureSuccessStatusCode();
        Assert.Equal(HttpStatusCode.Conflict, (await Move(picker, id, "picker", "ReadyForPickup")).StatusCode);
        (await picker.PostAsJsonAsync($"/api/v1/features/orders/{id}/quality-check", new { freshnessPassed = true, damageFree = true, packingComplete = true })).EnsureSuccessStatusCode();
        (await Move(picker, id, "picker", "ReadyForPickup")).EnsureSuccessStatusCode();
        (await Move(rider, id, "rider", "Assigned")).EnsureSuccessStatusCode();
        (await Move(rider, id, "rider", "Accepted")).EnsureSuccessStatusCode();
        Assert.Equal(HttpStatusCode.Conflict, (await Move(rider, id, "rider", "OutForDelivery", "incorrect")).StatusCode);
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<MintoDbContext>();
        var order = await db.Orders.AsNoTracking().SingleAsync(x => x.Id == id);
        Assert.Equal("picker-1", order.PickerId);
        Assert.Equal("rider-1", order.RiderId);
        (await Move(rider, id, "rider", "OutForDelivery", order.PickupCode)).EnsureSuccessStatusCode();
        var queue = await rider.GetFromJsonAsync<JsonElement>("/api/v1/operations/rider/queue");
        Assert.Contains(queue.EnumerateArray(), item => item.GetProperty("id").GetGuid() == id);
        Assert.Equal(HttpStatusCode.Conflict, (await Move(rider, id, "rider", "Delivered")).StatusCode);
        var proof = await rider.PostAsJsonAsync($"/api/v1/features/orders/{id}/delivery-proof", new { otp = order.DeliveryOtp });
        proof.EnsureSuccessStatusCode();
        (await Move(rider, id, "rider", "Delivered")).EnsureSuccessStatusCode();
        Assert.Equal(HttpStatusCode.Conflict, (await Move(rider, id, "rider", "Delivered")).StatusCode);
    }

    [Fact]
    public async Task Customer_details_support_and_refund_contracts_enforce_ownership_and_validation()
    {
        await using var factory = new ApiFactory();
        using var customer = await Login(factory, "customer");
        using var picker = await Login(factory, "picker");
        var id = await Create(customer);
        var details = await customer.GetFromJsonAsync<JsonElement>($"/api/v1/features/orders/{id}/details");
        Assert.False(string.IsNullOrWhiteSpace(details.GetProperty("deliveryOtp").GetString()));
        var staffDetails = await picker.GetFromJsonAsync<JsonElement>($"/api/v1/features/orders/{id}/details");
        Assert.Equal(JsonValueKind.Null, staffDetails.GetProperty("deliveryOtp").ValueKind);
        Assert.Equal(HttpStatusCode.BadRequest, (await customer.PostAsJsonAsync("/api/v1/features/refunds", new { orderId = id, amount = 99999 })).StatusCode);
        (await customer.PostAsJsonAsync("/api/v1/features/support", new { orderId = id, message = "Please check the delivery address." })).EnsureSuccessStatusCode();
        Assert.Equal(HttpStatusCode.BadRequest, (await customer.PostAsJsonAsync("/api/v1/features/subscriptions", new { productName = "Milk", quantity = -1, frequency = "Daily", nextDelivery = DateTimeOffset.UtcNow.AddDays(1) })).StatusCode);
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<MintoDbContext>();
        var order = await db.Orders.SingleAsync(x => x.Id == id);
        order.CustomerId = "someone-else";
        await db.SaveChangesAsync();
        Assert.Equal(HttpStatusCode.NotFound, (await customer.GetAsync($"/api/v1/commerce/orders/{id}")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await customer.GetAsync($"/api/v1/features/orders/{id}/details")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await customer.PostAsJsonAsync("/api/v1/features/support", new { orderId = id, message = "Not my order" })).StatusCode);
    }

    [Fact]
    public async Task Checklist_persists_verification_and_rejects_another_picker()
    {
        await using var factory = new ApiFactory();
        using var customer = await Login(factory, "customer");
        using var picker = await Login(factory, "picker");
        var id = await Create(customer, quantity: 3);
        (await Move(picker, id, "picker", "Picking")).EnsureSuccessStatusCode();
        var items = await picker.GetFromJsonAsync<JsonElement>($"/api/v1/features/orders/{id}/picking-checklist");
        var item = items[0];
        var lineId = item.GetProperty("id").GetGuid();
        var barcode = item.GetProperty("barcode").GetString();
        var payload = new { barcode, quantity = 1 };
        (await picker.PostAsJsonAsync($"/api/v1/features/orders/{id}/pick-items/{lineId}", payload)).EnsureSuccessStatusCode();
        items = await picker.GetFromJsonAsync<JsonElement>($"/api/v1/features/orders/{id}/picking-checklist");
        Assert.Equal(1, items[0].GetProperty("picked").GetInt32());
        (await picker.PostAsJsonAsync($"/api/v1/features/orders/{id}/pick-items/{lineId}", payload)).EnsureSuccessStatusCode();
        items = await picker.GetFromJsonAsync<JsonElement>($"/api/v1/features/orders/{id}/picking-checklist");
        Assert.Equal(2, items[0].GetProperty("picked").GetInt32());
        Assert.Equal(HttpStatusCode.BadRequest, (await picker.PostAsJsonAsync($"/api/v1/features/orders/{id}/pick-items/{lineId}", new { barcode, quantity = 2 })).StatusCode);
        (await picker.PostAsJsonAsync($"/api/v1/features/orders/{id}/pick-items/{lineId}", payload)).EnsureSuccessStatusCode();
        items = await picker.GetFromJsonAsync<JsonElement>($"/api/v1/features/orders/{id}/picking-checklist");
        Assert.Equal(3, items[0].GetProperty("picked").GetInt32());
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<MintoDbContext>();
        var order = await db.Orders.SingleAsync(x => x.Id == id);
        order.PickerId = "other-picker";
        await db.SaveChangesAsync();
        Assert.Equal(HttpStatusCode.Forbidden, (await picker.PostAsJsonAsync($"/api/v1/features/orders/{id}/pick-items/{lineId}", payload)).StatusCode);
    }

    [Fact]
    public async Task Rider_can_decline_only_own_assignment_and_queue_hides_pickup_code()
    {
        await using var factory = new ApiFactory();
        using var customer = await Login(factory, "customer");
        using var rider = await Login(factory, "rider");
        var id = await Create(customer);
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<MintoDbContext>();
        var order = await db.Orders.SingleAsync(item => item.Id == id);
        order.Status = Minto.Api.Domain.OrderStatus.Assigned;
        order.RiderId = "rider-1";
        order.PickupCode = "654321";
        await db.SaveChangesAsync();

        var queue = await rider.GetFromJsonAsync<JsonElement>("/api/v1/operations/rider/queue");
        var queuedOrder = queue.EnumerateArray().Single(item => item.GetProperty("id").GetGuid() == id);
        Assert.Equal(JsonValueKind.Null, queuedOrder.GetProperty("pickupCode").ValueKind);
        var details = await rider.GetFromJsonAsync<JsonElement>($"/api/v1/features/orders/{id}/details");
        Assert.Equal(JsonValueKind.Null, details.GetProperty("order").GetProperty("pickupCode").ValueKind);

        (await rider.PostAsJsonAsync($"/api/v1/operations/rider/orders/{id}/reject", new { reason = "Vehicle issue" })).EnsureSuccessStatusCode();
        order = await db.Orders.AsNoTracking().SingleAsync(item => item.Id == id);
        Assert.Equal(Minto.Api.Domain.OrderStatus.ReadyForPickup, order.Status);
        Assert.Null(order.RiderId);

        queue = await rider.GetFromJsonAsync<JsonElement>("/api/v1/operations/rider/queue");
        queuedOrder = queue.EnumerateArray().Single(item => item.GetProperty("id").GetGuid() == id);
        Assert.Equal(JsonValueKind.Null, queuedOrder.GetProperty("pickupCode").ValueKind);
        Assert.Equal(HttpStatusCode.Forbidden, (await rider.PostAsJsonAsync($"/api/v1/operations/rider/orders/{id}/reject", new { reason = "Again" })).StatusCode);
    }

    [Fact]
    public async Task Rider_must_submit_kyc_and_get_approved_before_going_online()
    {
        await using var factory = new ApiFactory();
        using var rider = await Login(factory, "rider");
        Assert.Equal(HttpStatusCode.Conflict, (await rider.PostAsJsonAsync("/api/v1/features/riders/rider-1/availability", new { online = true })).StatusCode);

        var submitted = await rider.PostAsJsonAsync("/api/v1/features/riders/rider-1/kyc", new { type = "Identity and rider documents", name = "Minto Rider", vehicle = "Bicycle", documentReference = "encrypted-upload-reference" });
        submitted.EnsureSuccessStatusCode();
        Assert.Equal("Pending", (await submitted.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("status").GetString());
        Assert.Equal(HttpStatusCode.Conflict, (await rider.PostAsJsonAsync("/api/v1/features/riders/rider-1/availability", new { online = true })).StatusCode);

        using var admin = await Login(factory, "admin");
        (await admin.PostAsJsonAsync("/api/v1/features/riders/rider-1/kyc/review", new { approved = true })).EnsureSuccessStatusCode();
        (await rider.PostAsJsonAsync("/api/v1/features/riders/rider-1/availability", new { online = true })).EnsureSuccessStatusCode();
    }

    [Fact]
    public async Task Swagger_document_remains_available_after_dependency_update()
    {
        await using var factory = new ApiFactory();
        using var client = factory.CreateClient();
        (await client.GetAsync("/swagger/v1/swagger.json")).EnsureSuccessStatusCode();
    }

    [Fact]
    public async Task Unpaid_online_order_cannot_be_delivered_even_with_proof()
    {
        await using var factory = new ApiFactory();
        using var customer = await Login(factory, "customer");
        using var rider = await Login(factory, "rider");
        var id = await Create(customer);
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<MintoDbContext>();
        var order = await db.Orders.SingleAsync(x => x.Id == id);
        order.Status = Minto.Api.Domain.OrderStatus.OutForDelivery;
        order.RiderId = "rider-1";
        order.PaymentMethod = "UPI";
        db.DeliveryProofs.Add(new Minto.Api.Domain.DeliveryProof { OrderId = id, SubmittedBy = "rider-1", CustomerOtp = order.DeliveryOtp });
        await db.SaveChangesAsync();
        Assert.Equal(HttpStatusCode.Conflict, (await Move(rider, id, "rider", "Delivered")).StatusCode);
        Assert.False((await db.Orders.AsNoTracking().SingleAsync(x => x.Id == id)).PaymentCompleted);
    }

    [Fact]
    public async Task Assigned_staff_ownership_is_enforced_and_checkout_retries_do_not_duplicate()
    {
        await using var factory = new ApiFactory();
        using var customer = await Login(factory, "customer");
        using var picker = await Login(factory, "picker");
        using var rider = await Login(factory, "rider");
        var key = Guid.NewGuid().ToString();
        var id = await Create(customer, key);
        Assert.Equal(id, await Create(customer, key));
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<MintoDbContext>();
        var order = await db.Orders.SingleAsync(x => x.Id == id);
        order.PickerId = "another-picker";
        await db.SaveChangesAsync();
        Assert.Equal(HttpStatusCode.Forbidden, (await Move(picker, id, "picker", "Picking")).StatusCode);
        var pickerQueue = await picker.GetFromJsonAsync<JsonElement>("/api/v1/operations/picker/queue");
        Assert.DoesNotContain(pickerQueue.EnumerateArray(), item => item.GetProperty("id").GetGuid() == id);
        order.Status = Minto.Api.Domain.OrderStatus.Assigned;
        order.RiderId = "another-rider";
        await db.SaveChangesAsync();
        Assert.Equal(HttpStatusCode.Forbidden, (await Move(rider, id, "rider", "Accepted")).StatusCode);
        var riderQueue = await rider.GetFromJsonAsync<JsonElement>("/api/v1/operations/rider/queue");
        Assert.DoesNotContain(riderQueue.EnumerateArray(), item => item.GetProperty("id").GetGuid() == id);
        using var anonymous = factory.CreateClient();
        Assert.Equal(HttpStatusCode.Unauthorized, (await anonymous.GetAsync("/api/v1/commerce/orders")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await picker.GetAsync("/api/v1/commerce/orders")).StatusCode);
    }
}
