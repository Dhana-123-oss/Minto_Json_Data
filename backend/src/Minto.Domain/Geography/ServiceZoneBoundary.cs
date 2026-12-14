using System.Text.Json;

namespace Minto.Domain.Geography;

/// <summary>Validates and evaluates RFC 7946 GeoJSON Polygon boundaries (coordinates are [longitude, latitude]).</summary>
public static class ServiceZoneBoundary
{
    public static bool IsValid(string? geoJson)
    {
        try { _ = ReadRings(geoJson); return true; }
        catch (Exception exception) when (exception is JsonException or InvalidDataException or ArgumentNullException or InvalidOperationException or OverflowException) { return false; }
    }

    public static bool Contains(string geoJson, decimal latitude, decimal longitude)
    {
        if (latitude is < -90 or > 90 || longitude is < -180 or > 180) return false;
        var rings = ReadRings(geoJson);
        return InRing(rings[0], (double)longitude, (double)latitude)
            && !rings.Skip(1).Any(ring => InRing(ring, (double)longitude, (double)latitude));
    }

    private static List<List<(double Longitude, double Latitude)>> ReadRings(string? geoJson)
    {
        if (string.IsNullOrWhiteSpace(geoJson)) throw new InvalidDataException("A GeoJSON Polygon boundary is required.");
        using var document = JsonDocument.Parse(geoJson);
        var root = document.RootElement;
        if (!root.TryGetProperty("type", out var type) || type.ValueKind != JsonValueKind.String || type.GetString() != "Polygon" || !root.TryGetProperty("coordinates", out var coordinates) || coordinates.ValueKind != JsonValueKind.Array || coordinates.GetArrayLength() == 0 || coordinates.GetArrayLength() > 32)
            throw new InvalidDataException("Boundary must be a GeoJSON Polygon with at least one linear ring.");
        var rings = new List<List<(double Longitude, double Latitude)>>();
        foreach (var ring in coordinates.EnumerateArray())
        {
            if (ring.ValueKind != JsonValueKind.Array || ring.GetArrayLength() is < 4 or > 1002) throw new InvalidDataException("Each boundary ring must have 4 to 1002 coordinate pairs.");
            var points = new List<(double Longitude, double Latitude)>();
            foreach (var coordinate in ring.EnumerateArray())
            {
                if (coordinate.ValueKind != JsonValueKind.Array || coordinate.GetArrayLength() < 2) throw new InvalidDataException("Boundary coordinates must contain longitude and latitude.");
                var values = coordinate.EnumerateArray().ToArray();
                if (!values[0].TryGetDouble(out var longitude) || !values[1].TryGetDouble(out var latitude) || !double.IsFinite(longitude) || !double.IsFinite(latitude) || longitude is < -180 or > 180 || latitude is < -90 or > 90)
                    throw new InvalidDataException("Boundary coordinates must be valid longitude and latitude values.");
                points.Add((longitude, latitude));
            }
            if (points[0] != points[^1]) throw new InvalidDataException("Each polygon ring must be closed by repeating its first coordinate.");
            if (Math.Abs(SignedArea(points)) < 1e-12 || HasSelfIntersection(points)) throw new InvalidDataException("Polygon rings must have non-zero area and cannot cross themselves.");
            rings.Add(points);
        }
        if (rings.Skip(1).Any(hole => !InRing(rings[0], hole[0].Longitude, hole[0].Latitude))) throw new InvalidDataException("Polygon holes must be inside the outer boundary.");
        return rings;
    }

    private static bool InRing(IReadOnlyList<(double Longitude, double Latitude)> ring, double longitude, double latitude)
    {
        var inside = false;
        for (var i = 0; i < ring.Count - 1; i++)
        {
            var a = ring[i]; var b = ring[i + 1];
            if (OnSegment(a, b, longitude, latitude)) return true;
            if ((a.Latitude > latitude) != (b.Latitude > latitude)
                && longitude < (b.Longitude - a.Longitude) * (latitude - a.Latitude) / (b.Latitude - a.Latitude) + a.Longitude)
                inside = !inside;
        }
        return inside;
    }

    private static double SignedArea(IReadOnlyList<(double Longitude, double Latitude)> ring)
    {
        var area = 0d;
        for (var i = 0; i < ring.Count - 1; i++) area += ring[i].Longitude * ring[i + 1].Latitude - ring[i + 1].Longitude * ring[i].Latitude;
        return area / 2d;
    }

    private static bool HasSelfIntersection(IReadOnlyList<(double Longitude, double Latitude)> ring)
    {
        var edgeCount = ring.Count - 1;
        for (var i = 0; i < edgeCount; i++)
            for (var j = i + 1; j < edgeCount; j++)
            {
                if (j == i + 1 || (i == 0 && j == edgeCount - 1)) continue;
                if (Intersects(ring[i], ring[i + 1], ring[j], ring[j + 1])) return true;
            }
        return false;
    }

    private static bool Intersects((double Longitude, double Latitude) a, (double Longitude, double Latitude) b, (double Longitude, double Latitude) c, (double Longitude, double Latitude) d)
    {
        static double Cross((double Longitude, double Latitude) p, (double Longitude, double Latitude) q, (double Longitude, double Latitude) r) => (q.Longitude - p.Longitude) * (r.Latitude - p.Latitude) - (q.Latitude - p.Latitude) * (r.Longitude - p.Longitude);
        var abC = Cross(a, b, c); var abD = Cross(a, b, d); var cdA = Cross(c, d, a); var cdB = Cross(c, d, b);
        const double epsilon = 1e-12;
        if ((abC > epsilon && abD < -epsilon || abC < -epsilon && abD > epsilon) && (cdA > epsilon && cdB < -epsilon || cdA < -epsilon && cdB > epsilon)) return true;
        return Math.Abs(abC) <= epsilon && OnSegment(a, b, c.Longitude, c.Latitude)
            || Math.Abs(abD) <= epsilon && OnSegment(a, b, d.Longitude, d.Latitude)
            || Math.Abs(cdA) <= epsilon && OnSegment(c, d, a.Longitude, a.Latitude)
            || Math.Abs(cdB) <= epsilon && OnSegment(c, d, b.Longitude, b.Latitude);
    }

    private static bool OnSegment((double Longitude, double Latitude) a, (double Longitude, double Latitude) b, double longitude, double latitude)
    {
        var cross = (longitude - a.Longitude) * (b.Latitude - a.Latitude) - (latitude - a.Latitude) * (b.Longitude - a.Longitude);
        return Math.Abs(cross) < 1e-10 && longitude >= Math.Min(a.Longitude, b.Longitude) - 1e-10 && longitude <= Math.Max(a.Longitude, b.Longitude) + 1e-10 && latitude >= Math.Min(a.Latitude, b.Latitude) - 1e-10 && latitude <= Math.Max(a.Latitude, b.Latitude) + 1e-10;
    }
}
