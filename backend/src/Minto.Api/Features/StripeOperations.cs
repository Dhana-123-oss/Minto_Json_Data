using System.Globalization;
using System.Net.Http.Headers;
using System.Text.Json;
using Minto.Domain;

namespace Minto.Api.Features;

/// <summary>Server-to-server Stripe operations. Every mutation uses a stable provider idempotency key.</summary>
public sealed class StripeOperations(IHttpClientFactory clients, IConfiguration configuration)
{
    public async Task<StripeOperationResult> RefundAsync(Refund refund, string paymentIntentId, CancellationToken ct)
    {
        var form = new Dictionary<string, string>
        {
            ["payment_intent"] = paymentIntentId,
            ["amount"] = ToMinorUnits(refund.Amount).ToString(CultureInfo.InvariantCulture),
            ["metadata[MINTO_refund_id]"] = refund.Id.ToString("D"),
            ["metadata[MINTO_order_id]"] = refund.OrderId.ToString("D"),
            ["metadata[MINTO_attempt_id]"] = (refund.ProviderAttemptId ?? refund.Id).ToString("D")
        };
        return await PostAsync("/v1/refunds", form, $"minto-refund-{refund.Id:N}-{(refund.ProviderAttemptId ?? refund.Id):N}", null, ct);
    }

    public async Task<StripeCheckoutResult> CreateCheckoutSessionAsync(Order order, string idempotencyKey, CancellationToken ct)
    {
        var baseUrl = configuration["Stripe:CheckoutBaseUrl"]?.TrimEnd('/');
        if (!Uri.TryCreate(baseUrl, UriKind.Absolute, out var appUri) || (appUri.Scheme != Uri.UriSchemeHttps && !(appUri.IsLoopback && appUri.Scheme == Uri.UriSchemeHttp)))
            throw new InvalidOperationException("Set Stripe:CheckoutBaseUrl to the customer app's HTTPS origin (HTTP is allowed only on localhost in development).");
        var orderId = order.Id.ToString("D");
        var form = new Dictionary<string, string>
        {
            ["mode"] = "payment",
            ["client_reference_id"] = orderId,
            ["success_url"] = $"{baseUrl}/?stripe_session_id={{CHECKOUT_SESSION_ID}}&order_id={Uri.EscapeDataString(orderId)}",
            ["cancel_url"] = $"{baseUrl}/?stripe_cancelled=1&order_id={Uri.EscapeDataString(orderId)}",
            ["line_items[0][price_data][currency]"] = "inr",
            ["line_items[0][price_data][unit_amount]"] = ToMinorUnits(order.Total).ToString(CultureInfo.InvariantCulture),
            ["line_items[0][price_data][product_data][name]"] = $"Minto order {order.Id.ToString("N")[..12]}",
            ["line_items[0][quantity]"] = "1",
            ["metadata[MINTO_order_id]"] = orderId,
            ["payment_intent_data[metadata][MINTO_order_id]"] = orderId
        };
        using var request = CreateRequest(HttpMethod.Post, "/v1/checkout/sessions", new FormUrlEncodedContent(form), idempotencyKey, null);
        using var response = await clients.CreateClient("Stripe").SendAsync(request, ct);
        using var body = await ReadResponseAsync(response, ct);
        return new StripeCheckoutResult(body.RootElement.GetProperty("id").GetString()!, body.RootElement.GetProperty("url").GetString()!);
    }

    public async Task<StripeCheckoutResult> CreateWalletTopupSessionAsync(string customerId, Guid topupId, decimal amount, CancellationToken ct)
    {
        var baseUrl = configuration["Stripe:CheckoutBaseUrl"]?.TrimEnd('/');
        if (!Uri.TryCreate(baseUrl, UriKind.Absolute, out var appUri) || (appUri.Scheme != Uri.UriSchemeHttps && !(appUri.IsLoopback && appUri.Scheme == Uri.UriSchemeHttp)))
            throw new InvalidOperationException("Set Stripe:CheckoutBaseUrl to the customer app's HTTPS origin (HTTP is allowed only on localhost in development).");
        var topup = topupId.ToString("D");
        var form = new Dictionary<string, string>
        {
            ["mode"] = "payment",
            ["client_reference_id"] = topup,
            ["success_url"] = $"{baseUrl}/?wallet_topup=success&topup_id={Uri.EscapeDataString(topup)}",
            ["cancel_url"] = $"{baseUrl}/?wallet_topup=cancelled",
            ["line_items[0][price_data][currency]"] = "inr",
            ["line_items[0][price_data][unit_amount]"] = ToMinorUnits(amount).ToString(CultureInfo.InvariantCulture),
            ["line_items[0][price_data][product_data][name]"] = "Minto wallet top-up",
            ["line_items[0][quantity]"] = "1",
            ["metadata[MINTO_wallet_topup_id]"] = topup,
            ["metadata[MINTO_wallet_customer_id]"] = customerId,
            ["payment_intent_data[metadata][MINTO_wallet_topup_id]"] = topup,
            ["payment_intent_data[metadata][MINTO_wallet_customer_id]"] = customerId
        };
        using var request = CreateRequest(HttpMethod.Post, "/v1/checkout/sessions", new FormUrlEncodedContent(form), $"minto-wallet-topup-{topupId:N}", null);
        using var response = await clients.CreateClient("Stripe").SendAsync(request, ct);
        using var body = await ReadResponseAsync(response, ct);
        return new StripeCheckoutResult(body.RootElement.GetProperty("id").GetString()!, body.RootElement.GetProperty("url").GetString()!);
    }

    public async Task<string?> GetCheckoutSessionUrlAsync(string sessionId, CancellationToken ct)
    {
        using var request = CreateRequest(HttpMethod.Get, $"/v1/checkout/sessions/{Uri.EscapeDataString(sessionId)}", null, null, null);
        using var response = await clients.CreateClient("Stripe").SendAsync(request, ct);
        using var body = await ReadResponseAsync(response, ct);
        return body.RootElement.TryGetProperty("url", out var url) && url.ValueKind == JsonValueKind.String ? url.GetString() : null;
    }

    public async Task<StripeOperationResult> PayoutAsync(AdminPayout payout, CancellationToken ct)
    {
        if (!payout.PayeeId.StartsWith("acct_", StringComparison.Ordinal)) throw new InvalidOperationException("Stripe Connect payout requires the payee's verified connected account ID (acct_...).");
        var account = await GetConnectedAccountAsync(payout.PayeeId, ct);
        if (account.PayoutsEnabled is false || account.DetailsSubmitted is false) throw new InvalidOperationException("The connected account must finish Stripe onboarding and have payouts enabled before a payout can be sent.");
        var form = new Dictionary<string, string>
        {
            ["amount"] = ToMinorUnits(payout.Amount).ToString(CultureInfo.InvariantCulture),
            ["currency"] = "inr",
            ["description"] = string.IsNullOrWhiteSpace(payout.Note) ? $"Minto payout {payout.Id:D}" : payout.Note[..Math.Min(500, payout.Note.Length)],
            ["metadata[MINTO_payout_id]"] = payout.Id.ToString("D"),
            ["metadata[MINTO_payee_type]"] = payout.PayeeType,
            ["metadata[MINTO_attempt_id]"] = (payout.ProviderAttemptId ?? payout.Id).ToString("D")
        };
        return await PostAsync("/v1/payouts", form, $"minto-payout-{payout.Id:N}-{(payout.ProviderAttemptId ?? payout.Id):N}", payout.PayeeId, ct);
    }

    public async Task<StripeOperationResult> TransferToConnectedAccountAsync(AdminPayout payout, CancellationToken ct)
    {
        if (!payout.PayeeId.StartsWith("acct_", StringComparison.Ordinal)) throw new InvalidOperationException("A verified Stripe connected account is required before transferring payout funds.");
        var form = new Dictionary<string, string>
        {
            ["amount"] = ToMinorUnits(payout.Amount).ToString(CultureInfo.InvariantCulture),
            ["currency"] = "inr",
            ["destination"] = payout.PayeeId,
            ["metadata[MINTO_payout_id]"] = payout.Id.ToString("D"),
            ["metadata[MINTO_payee_type]"] = payout.PayeeType,
            ["metadata[MINTO_recipient_id]"] = payout.RecipientId ?? string.Empty
        };
        return await PostAsync("/v1/transfers", form, $"minto-payout-transfer-{payout.Id:N}", null, ct);
    }

    public async Task<StripeOnboardingLink> CreateConnectedAccountOnboardingLinkAsync(string email, string name, string payeeType, string payeeId, string? existingAccountId, CancellationToken ct)
    {
        var baseUrl = (payeeType.Equals("Rider", StringComparison.OrdinalIgnoreCase) ? configuration["Stripe:RiderConnectReturnBaseUrl"] : configuration["Stripe:ConnectReturnBaseUrl"])?.TrimEnd('/') ?? (payeeType.Equals("Rider", StringComparison.OrdinalIgnoreCase) ? null : configuration["Stripe:CheckoutBaseUrl"]?.TrimEnd('/'));
        if (!Uri.TryCreate(baseUrl, UriKind.Absolute, out var appUri) || (appUri.Scheme != Uri.UriSchemeHttps && !(appUri.IsLoopback && appUri.Scheme == Uri.UriSchemeHttp))) throw new InvalidOperationException(payeeType.Equals("Rider", StringComparison.OrdinalIgnoreCase) ? "Set Stripe:RiderConnectReturnBaseUrl to the rider app's HTTPS origin before creating a payout onboarding link." : "Set Stripe:ConnectReturnBaseUrl to the admin app's HTTPS origin before creating an onboarding link.");
        var country = (configuration["Stripe:ConnectAccountCountry"] ?? "IN").Trim().ToUpperInvariant();
        if (country.Length != 2 || country.Any(character => character is < 'A' or > 'Z')) throw new InvalidOperationException("Stripe:ConnectAccountCountry must be a two-letter country code.");
        string accountId;
        if (existingAccountId is not null) accountId = existingAccountId;
        else
        {
            var accountForm = new Dictionary<string, string>
            {
                ["type"] = "express", ["country"] = country, ["email"] = email, ["business_type"] = "individual",
                ["capabilities[transfers][requested]"] = "true",
                ["metadata[MINTO_payee_type]"] = payeeType,
                ["metadata[MINTO_payee_id]"] = payeeId
            };
            using var accountRequest = CreateRequest(HttpMethod.Post, "/v1/accounts", new FormUrlEncodedContent(accountForm), $"minto-connect-{payeeType.ToLowerInvariant()}-{payeeId}", null);
            using var accountResponse = await clients.CreateClient("Stripe").SendAsync(accountRequest, ct);
            using var accountBody = await ReadResponseAsync(accountResponse, ct);
            accountId = accountBody.RootElement.GetProperty("id").GetString() ?? throw new InvalidDataException("Stripe did not return a connected account ID.");
        }
        var linkForm = new Dictionary<string, string>
        {
            ["account"] = accountId, ["type"] = "account_onboarding",
            ["return_url"] = $"{baseUrl}/?payout_onboarding=return",
            ["refresh_url"] = $"{baseUrl}/?payout_onboarding=refresh"
        };
        using var linkRequest = CreateRequest(HttpMethod.Post, "/v1/account_links", new FormUrlEncodedContent(linkForm), null, null);
        using var linkResponse = await clients.CreateClient("Stripe").SendAsync(linkRequest, ct);
        using var linkBody = await ReadResponseAsync(linkResponse, ct);
        var status = await GetConnectedAccountAsync(accountId, ct);
        return new StripeOnboardingLink(accountId, linkBody.RootElement.GetProperty("url").GetString()!, status.DetailsSubmitted, status.PayoutsEnabled);
    }

    public async Task<StripeConnectedAccountStatus> GetConnectedAccountAsync(string accountId, CancellationToken ct)
    {
        using var request = CreateRequest(HttpMethod.Get, $"/v1/accounts/{Uri.EscapeDataString(accountId)}", null, null, null);
        using var response = await clients.CreateClient("Stripe").SendAsync(request, ct);
        using var body = await ReadResponseAsync(response, ct);
        var root = body.RootElement;
        return new StripeConnectedAccountStatus(root.TryGetProperty("details_submitted", out var details) && details.GetBoolean(), root.TryGetProperty("payouts_enabled", out var payouts) && payouts.GetBoolean());
    }

    public async Task<string?> GetCheckoutPaymentIntentAsync(string checkoutSessionId, CancellationToken ct)
    {
        using var request = CreateRequest(HttpMethod.Get, $"/v1/checkout/sessions/{Uri.EscapeDataString(checkoutSessionId)}", null, null, null);
        using var response = await clients.CreateClient("Stripe").SendAsync(request, ct);
        using var body = await ReadResponseAsync(response, ct);
        if (body.RootElement.TryGetProperty("payment_intent", out var pi) && pi.ValueKind == JsonValueKind.String) return pi.GetString();
        return null;
    }

    public async Task<bool> VerifyPaidCheckoutSessionAsync(string checkoutSessionId, Guid orderId, decimal expectedAmount, CancellationToken ct)
    {
        using var request = CreateRequest(HttpMethod.Get, $"/v1/checkout/sessions/{Uri.EscapeDataString(checkoutSessionId)}", null, null, null);
        using var response = await clients.CreateClient("Stripe").SendAsync(request, ct);
        using var body = await ReadResponseAsync(response, ct);
        var root = body.RootElement;
        return root.TryGetProperty("payment_status", out var paymentStatus) && paymentStatus.GetString() == "paid"
            && root.TryGetProperty("amount_total", out var amount) && amount.GetInt64() == ToMinorUnits(expectedAmount)
            && root.TryGetProperty("currency", out var currency) && currency.GetString() == "inr"
            && root.TryGetProperty("metadata", out var metadata) && metadata.TryGetProperty("MINTO_order_id", out var order) && order.GetString() == orderId.ToString("D")
            && root.TryGetProperty("payment_intent", out var paymentIntent) && paymentIntent.ValueKind == JsonValueKind.String && paymentIntent.GetString()?.StartsWith("pi_", StringComparison.Ordinal) == true;
    }

    private async Task<StripeOperationResult> PostAsync(string path, Dictionary<string, string> form, string idempotencyKey, string? connectedAccountId, CancellationToken ct)
    {
        using var request = CreateRequest(HttpMethod.Post, path, new FormUrlEncodedContent(form), idempotencyKey, connectedAccountId);
        using var response = await clients.CreateClient("Stripe").SendAsync(request, ct);
        using var body = await ReadResponseAsync(response, ct);
        var root = body.RootElement;
        return new StripeOperationResult(root.GetProperty("id").GetString()!, root.TryGetProperty("status", out var status) ? status.GetString() ?? "unknown" : "unknown");
    }

    private HttpRequestMessage CreateRequest(HttpMethod method, string path, HttpContent? content, string? idempotencyKey, string? connectedAccountId)
    {
        var secret = configuration["Stripe:SecretKey"];
        if (string.IsNullOrWhiteSpace(secret) || !(secret.StartsWith("sk_test_", StringComparison.Ordinal) || secret.StartsWith("sk_live_", StringComparison.Ordinal))) throw new InvalidOperationException("Stripe:SecretKey is not configured.");
        var request = new HttpRequestMessage(method, "https://api.stripe.com" + path) { Content = content };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", secret);
        if (idempotencyKey is not null) request.Headers.TryAddWithoutValidation("Idempotency-Key", idempotencyKey);
        if (connectedAccountId is not null) request.Headers.TryAddWithoutValidation("Stripe-Account", connectedAccountId);
        return request;
    }

    private static async Task<JsonDocument> ReadResponseAsync(HttpResponseMessage response, CancellationToken ct)
    {
        var json = await response.Content.ReadAsStringAsync(ct);
        if (!response.IsSuccessStatusCode) throw new StripeRequestException((int)response.StatusCode, response.Headers.TryGetValues("Request-Id", out var values) ? values.FirstOrDefault() : null);
        return JsonDocument.Parse(json);
    }

    private static long ToMinorUnits(decimal amount)
    {
        if (amount != decimal.Round(amount, 2, MidpointRounding.AwayFromZero)) throw new InvalidOperationException("INR amounts must be an exact number of paise (at most two decimal places).");
        var minor = decimal.Round(amount * 100m, 0, MidpointRounding.AwayFromZero);
        if (minor <= 0 || minor > 999_999_999) throw new InvalidOperationException("Stripe INR amounts must be positive and no greater than INR 9,999,999.99.");
        return decimal.ToInt64(minor);
    }
}

public sealed record StripeOperationResult(string Id, string Status);
public sealed record StripeCheckoutResult(string Id, string Url);
public sealed record StripeOnboardingLink(string AccountId, string Url, bool DetailsSubmitted, bool PayoutsEnabled);
public sealed record StripeConnectedAccountStatus(bool DetailsSubmitted, bool PayoutsEnabled);
public sealed class StripeRequestException(int statusCode, string? requestId) : Exception("Stripe rejected or could not complete the request.")
{
    public int StatusCode { get; } = statusCode;
    public string? RequestId { get; } = requestId;
}
