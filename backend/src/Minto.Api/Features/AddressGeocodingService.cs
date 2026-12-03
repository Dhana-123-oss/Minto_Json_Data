using System.Collections.Concurrent;
using System.Net.Http.Json;
using System.Text.Json.Serialization;

namespace Minto.Api.Features;

/// <summary>One-shot, cached address lookup for customer initiated delivery checks.</summary>
public sealed class AddressGeocodingService
{
    private static readonly HttpClient Client = new() { Timeout = TimeSpan.FromSeconds(10) };
    private static readonly SemaphoreSlim RequestGate = new(1, 1);
    private static readonly ConcurrentDictionary<string, (DateTimeOffset ExpiresAt, GeocodedAddress? Result)> Cache = new(StringComparer.OrdinalIgnoreCase);
    private static DateTimeOffset _lastRequestAt;

    public async Task<GeocodedAddress?> FindAsync(string address, CancellationToken ct)
    {
        var query = string.Join(' ', address.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
        if (query.Length is < 4 or > 240) return null;
        var cacheKey = query.ToLowerInvariant();
        if (Cache.TryGetValue(cacheKey, out var cached) && cached.ExpiresAt > DateTimeOffset.UtcNow) return cached.Result;

        await RequestGate.WaitAsync(ct);
        try
        {
            if (Cache.TryGetValue(cacheKey, out cached) && cached.ExpiresAt > DateTimeOffset.UtcNow) return cached.Result;
            var parts = address.Split(',').Select(part => part.Trim()).Where(part => part.Length > 0)
                .Where(part => !part.StartsWith("floor ", StringComparison.OrdinalIgnoreCase) && !part.StartsWith("near ", StringComparison.OrdinalIgnoreCase))
                .Where(part => !part.Equals("India", StringComparison.OrdinalIgnoreCase)).ToArray();
            var geographicParts = parts.Where(part => !System.Text.RegularExpressions.Regex.IsMatch(part, @"^\d{6}$")).ToArray();
            var stateIndex = Array.FindIndex(geographicParts, part => part.Equals("Tamil Nadu", StringComparison.OrdinalIgnoreCase));
            var cityIndex = stateIndex > 0 ? stateIndex - 1 : geographicParts.Length - 1;
            var localityParts = geographicParts.Skip(1).Take(Math.Max(0, cityIndex - 1)).ToArray();
            var city = cityIndex >= 0 && cityIndex < geographicParts.Length ? geographicParts[cityIndex] : null;
            var searchQueries = new List<string> { string.Join(", ", parts) };
            if (parts.Length > 1) searchQueries.Add(string.Join(", ", parts.Skip(1)));
            if (localityParts.Length > 0 && !string.IsNullOrWhiteSpace(city))
                searchQueries.Add(string.Join(", ", localityParts.TakeLast(2).Append(city).Append("Tamil Nadu")));

            GeocodedAddress? location = null;
            foreach (var searchQuery in searchQueries.Distinct(StringComparer.OrdinalIgnoreCase))
            {
                location = await FindQueryAsync(searchQuery, query, ct);
                if (location is not null) break;
            }
            Cache[cacheKey] = (DateTimeOffset.UtcNow.AddHours(1), location);
            return location;
        }
        finally { RequestGate.Release(); }
    }

    private static async Task<GeocodedAddress?> FindQueryAsync(string query, string fallbackName, CancellationToken ct)
    {
        var delay = TimeSpan.FromSeconds(1) - (DateTimeOffset.UtcNow - _lastRequestAt);
        if (delay > TimeSpan.Zero) await Task.Delay(delay, ct);
        _lastRequestAt = DateTimeOffset.UtcNow;

        var countryQuery = query.Contains("India", StringComparison.OrdinalIgnoreCase) ? query : $"{query}, India";
        using var request = new HttpRequestMessage(HttpMethod.Get, $"https://nominatim.openstreetmap.org/search?format=jsonv2&limit=1&countrycodes=in&q={Uri.EscapeDataString(countryQuery)}");
        request.Headers.UserAgent.ParseAdd("MINTO-Customer-App/1.0");
        request.Headers.AcceptLanguage.ParseAdd("en-IN,en;q=0.8");
        using var response = await Client.SendAsync(request, ct);
        response.EnsureSuccessStatusCode();
        var results = await response.Content.ReadFromJsonAsync<NominatimResult[]>(cancellationToken: ct) ?? [];
        var match = results.FirstOrDefault();
        if (match is not null && decimal.TryParse(match.Latitude, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var latitude) && decimal.TryParse(match.Longitude, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var longitude))
            return new GeocodedAddress(latitude, longitude, match.DisplayName ?? fallbackName);
        return null;
    }

    private sealed record NominatimResult(
        [property: JsonPropertyName("lat")] string Latitude,
        [property: JsonPropertyName("lon")] string Longitude,
        [property: JsonPropertyName("display_name")] string? DisplayName);
}

public sealed record GeocodedAddress(decimal Latitude, decimal Longitude, string DisplayName);
