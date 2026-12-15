using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Minto.Domain;
using Minto.Infrastructure.Persistence;

namespace Minto.Api.Features;

public static class StripeWebhookEndpoint
{
    public static IEndpointRouteBuilder MapStripeWebhook(this IEndpointRouteBuilder app)
    {
        app.MapPost("/api/v1/webhooks/stripe", Handle).AllowAnonymous();
        return app;
    }

    private static async Task<IResult> Handle(HttpRequest request, MintoDbContext db, IConfiguration configuration, CancellationToken ct)
    {
        var secret = configuration["Stripe:WebhookSecret"];
        if (string.IsNullOrWhiteSpace(secret) || !request.Headers.TryGetValue("Stripe-Signature", out var signature)) return Results.Problem("Stripe webhook is not configured.", statusCode: 503);
        if (request.ContentLength is > 1_000_000) return Results.StatusCode(413);
        using var payloadStream = new MemoryStream(); var buffer = new byte[8192]; int bytesRead;
        while ((bytesRead = await request.Body.ReadAsync(buffer.AsMemory(), ct)) > 0)
        {
            if (payloadStream.Length + bytesRead > 1_000_000) return Results.StatusCode(413);
            await payloadStream.WriteAsync(buffer.AsMemory(0, bytesRead), ct);
        }
        var payload = Encoding.UTF8.GetString(payloadStream.ToArray());
        if (!VerifySignature(payload, signature.ToString(), secret)) return Results.Unauthorized();
        using var document = JsonDocument.Parse(payload);
        var root = document.RootElement;
        var eventId = Text(root, "id"); var type = Text(root, "type"); var obj = root.GetProperty("data").GetProperty("object"); var providerId = Text(obj, "id");
        if (string.IsNullOrWhiteSpace(eventId) || string.IsNullOrWhiteSpace(type)) return Results.BadRequest();
        if (await db.StripeWebhookEvents.AnyAsync(x => x.EventId == eventId, ct)) return Results.Ok(new { received = true, duplicate = true });
        db.StripeWebhookEvents.Add(new StripeWebhookEvent { EventId = eventId, EventType = type });
        DateTimeOffset? providerEventTime = root.TryGetProperty("created", out var createdValue) && createdValue.TryGetInt64(out var createdSeconds) ? DateTimeOffset.FromUnixTimeSeconds(createdSeconds) : null;
        if (type.StartsWith("refund.", StringComparison.Ordinal))
        {
            var refundId = Guid.TryParse(MetadataText(obj, "MINTO_refund_id"), out var parsedRefundId) ? parsedRefundId : Guid.Empty;
            var attemptId = Guid.TryParse(MetadataText(obj, "MINTO_attempt_id"), out var parsedAttemptId) ? parsedAttemptId : Guid.Empty;
            var refund = await db.Refunds.SingleOrDefaultAsync(x => x.ProviderRefundId == providerId || x.Id == refundId, ct);
            if (refund is not null && (attemptId == Guid.Empty ? refund.ProviderRefundId == providerId : refund.ProviderAttemptId == attemptId) && (providerEventTime is null || refund.ProviderEventCreatedAt is null || providerEventTime >= refund.ProviderEventCreatedAt)) { refund.ProviderRefundId = providerId; refund.ProviderStatus = Text(obj, "status"); refund.ProviderEventCreatedAt = providerEventTime; db.AuditEntries.Add(new AuditEntry { ActorId = "stripe-webhook", Action = "Stripe refund status received", Resource = $"Refund:{refund.Id};ProviderStatus:{refund.ProviderStatus}" }); }
        }
        else if (type.StartsWith("payout.", StringComparison.Ordinal))
        {
            var payoutId = Guid.TryParse(MetadataText(obj, "MINTO_payout_id"), out var parsedPayoutId) ? parsedPayoutId : Guid.Empty;
            var attemptId = Guid.TryParse(MetadataText(obj, "MINTO_attempt_id"), out var parsedAttemptId) ? parsedAttemptId : Guid.Empty;
            var payout = await db.AdminPayouts.SingleOrDefaultAsync(x => x.ProviderReference == providerId || x.Id == payoutId, ct);
            if (payout is not null && (attemptId == Guid.Empty ? payout.ProviderReference == providerId : payout.ProviderAttemptId == attemptId) && (providerEventTime is null || payout.ProviderEventCreatedAt is null || providerEventTime >= payout.ProviderEventCreatedAt)) { payout.ProviderReference = providerId; payout.Status = $"Stripe:{Text(obj, "status")}"; payout.ProviderEventCreatedAt = providerEventTime; db.AuditEntries.Add(new AuditEntry { ActorId = "stripe-webhook", Action = "Stripe payout status received", Resource = $"Payout:{payout.Id};ProviderStatus:{payout.Status}" }); }
        }
        else if (type == "account.updated")
        {
            var account = await db.StripeConnectedAccounts.SingleOrDefaultAsync(x => x.StripeAccountId == providerId, ct);
            if (account is not null)
            {
                account.DetailsSubmitted = obj.TryGetProperty("details_submitted", out var detailsSubmitted) && detailsSubmitted.ValueKind == JsonValueKind.True;
                account.PayoutsEnabled = obj.TryGetProperty("payouts_enabled", out var payoutsEnabled) && payoutsEnabled.ValueKind == JsonValueKind.True;
                account.UpdatedAt = providerEventTime ?? DateTimeOffset.UtcNow;
                db.AuditEntries.Add(new AuditEntry { ActorId = "stripe-webhook", Action = "Stripe connected account updated", Resource = $"Partner:{account.PayeeType}:{account.PayeeId};Account:{providerId};PayoutsEnabled:{account.PayoutsEnabled}" });
            }
        }
        else if (type is "payment_intent.succeeded" or "payment_intent.payment_failed")
        {
            var metadata = obj.TryGetProperty("metadata", out var metadataValue) ? metadataValue : default;
            if (metadata.ValueKind == JsonValueKind.Object && metadata.TryGetProperty("MINTO_order_id", out var orderIdValue) && Guid.TryParse(orderIdValue.GetString(), out var orderId))
            {
                var order = await db.Orders.FindAsync([orderId], ct);
                var amount = obj.TryGetProperty("amount", out var amountValue) ? amountValue.GetInt64() : 0;
                var currency = Text(obj, "currency");
                if (order is not null && currency == "inr" && amount == decimal.ToInt64(decimal.Round(order.Total * 100m, 0, MidpointRounding.AwayFromZero)))
                {
                    var payment = await db.Payments.SingleOrDefaultAsync(x => x.OrderId == orderId, ct);
                    if (type == "payment_intent.succeeded")
                    {
                        if (payment is null) { payment = new PaymentRecord { OrderId = orderId, CustomerId = order.CustomerId, Method = "Stripe", Amount = order.Total }; db.Payments.Add(payment); }
                        payment.Method = "Stripe"; payment.Reference = providerId; payment.Amount = order.Total; payment.Status = "Succeeded"; order.PaymentCompleted = true;
                    }
                    else if (payment is not null) payment.Status = "Failed";
                    db.AuditEntries.Add(new AuditEntry { ActorId = "stripe-webhook", Action = $"Stripe payment {type}", Resource = $"Order:{orderId};PaymentIntent:{providerId}" });
                }
            }
            else if (type == "payment_intent.succeeded" && metadata.ValueKind == JsonValueKind.Object
                && metadata.TryGetProperty("MINTO_wallet_topup_id", out var topupValue) && Guid.TryParse(topupValue.GetString(), out var topupId)
                && metadata.TryGetProperty("MINTO_wallet_customer_id", out var customerValue) && customerValue.ValueKind == JsonValueKind.String)
            {
                var customerId = customerValue.GetString();
                var amount = obj.TryGetProperty("amount", out var amountValue) ? amountValue.GetInt64() : 0;
                if (!string.IsNullOrWhiteSpace(customerId) && Text(obj, "currency") == "inr" && amount is >= 10000 and <= 1000000)
                {
                    var rupees = amount / 100m;
                    var previous = await db.WalletEntries.SingleOrDefaultAsync(item => item.AdminRequestId == topupId, ct);
                    if (previous is null)
                    {
                        var wallet = await db.CustomerWallets.FindAsync([customerId], ct) ?? new CustomerWallet { CustomerId = customerId };
                        wallet.Balance += rupees; db.CustomerWallets.Update(wallet);
                        db.WalletEntries.Add(new WalletEntry { AdminRequestId = topupId, CustomerId = customerId, Amount = rupees, Type = "StripeTopup", Description = $"Stripe wallet top-up · {providerId}" });
                        db.AuditEntries.Add(new AuditEntry { ActorId = "stripe-webhook", Action = "Stripe wallet top-up credited", Resource = $"Customer:{customerId};Topup:{topupId};PaymentIntent:{providerId};Amount:{rupees}" });
                    }
                    else if (previous.CustomerId != customerId || previous.Amount != rupees || previous.Type != "StripeTopup")
                    {
                        db.AuditEntries.Add(new AuditEntry { ActorId = "stripe-webhook", Action = "Stripe wallet top-up conflict", Resource = $"Topup:{topupId};PaymentIntent:{providerId}" });
                    }
                }
            }
        }
        await db.SaveChangesAsync(ct);
        return Results.Ok(new { received = true });
    }

    private static bool VerifySignature(string payload, string header, string secret)
    {
        var fields = header.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries).Select(part => part.Split('=', 2)).Where(parts => parts.Length == 2).ToArray();
        var timestamp = fields.FirstOrDefault(parts => parts[0] == "t")?[1];
        var signatures = fields.Where(parts => parts[0] == "v1").Select(parts => parts[1]).ToArray();
        if (!long.TryParse(timestamp, NumberStyles.None, CultureInfo.InvariantCulture, out var unixTime) || signatures.Length == 0) return false;
        DateTimeOffset eventTime; try { eventTime = DateTimeOffset.FromUnixTimeSeconds(unixTime); } catch (ArgumentOutOfRangeException) { return false; }
        if ((DateTimeOffset.UtcNow - eventTime).Duration() > TimeSpan.FromMinutes(5)) return false;
        var signedPayload = Encoding.UTF8.GetBytes(timestamp + "." + payload);
        var expected = HMACSHA256.HashData(Encoding.UTF8.GetBytes(secret), signedPayload);
        foreach (var signature in signatures)
        {
            try { if (CryptographicOperations.FixedTimeEquals(expected, Convert.FromHexString(signature))) return true; }
            catch (FormatException) { }
        }
        return false;
    }

    private static string Text(JsonElement element, string name) => element.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString() ?? string.Empty : string.Empty;
    private static string MetadataText(JsonElement element, string name) => element.TryGetProperty("metadata", out var metadata) && metadata.ValueKind == JsonValueKind.Object ? Text(metadata, name) : string.Empty;
}
