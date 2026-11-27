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

    private static async Task<Guid> Create(HttpClient customer, string? key = null)
    {
        var products = await customer.GetFromJsonAsync<JsonElement>("/api/v1/commerce/products");
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/v1/commerce/orders")
        {
            Content = JsonContent.Create(new { address = "12 Test Street", paymentMethod = "COD", lines = new[] { new { productId = products[0].GetProperty("id").GetGuid(), quantity = 1 } } })
        };
        if (key is not null) request.Headers.Add("Idempotency-Key", key);
        var response = await customer.SendAsync(request);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();
    }

    private static Task<HttpResponseMessage> Move(HttpClient client, Guid id, string role, string status, string? code = null) =>
        client.PostAsJsonAsync($"/api/v1/operations/{role}/orders/{id}/transition", new { status, actorId = "spoofed-actor", pickupCode = code });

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
        var id = await Create(customer);
        (await Move(picker, id, "picker", "Picking")).EnsureSuccessStatusCode();
        var items = await picker.GetFromJsonAsync<JsonElement>($"/api/v1/features/orders/{id}/picking-checklist");
        var item = items[0];
        var lineId = item.GetProperty("id").GetGuid();
        var payload = new { barcode = item.GetProperty("barcode").GetString(), quantity = 1 };
        (await picker.PostAsJsonAsync($"/api/v1/features/orders/{id}/pick-items/{lineId}", payload)).EnsureSuccessStatusCode();
        items = await picker.GetFromJsonAsync<JsonElement>($"/api/v1/features/orders/{id}/picking-checklist");
        Assert.Equal(1, items[0].GetProperty("picked").GetInt32());
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<MintoDbContext>();
        var order = await db.Orders.SingleAsync(x => x.Id == id);
        order.PickerId = "other-picker";
        await db.SaveChangesAsync();
        Assert.Equal(HttpStatusCode.Forbidden, (await picker.PostAsJsonAsync($"/api/v1/features/orders/{id}/pick-items/{lineId}", payload)).StatusCode);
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
