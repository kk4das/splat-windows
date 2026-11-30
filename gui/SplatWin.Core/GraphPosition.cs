using System.Globalization;
using System.Text.RegularExpressions;

namespace SplatWin.Core;

/// <summary>
/// 0.9.2 (KA4CDN): the place on the map for a distance on a path graph. SPLAT!'s x label ends with
/// the path's whole length, "(4.69 miles)" or "(7.55 kilometers)". The point is that fraction of the
/// way along the great circle from the station at the graph's left end, as SPLAT!'s own path points
/// are (ReadPath steps along the great circle on its 3959-mile sphere).
/// </summary>
public static class GraphPosition
{
    static readonly Regex Total = new(@"\((\d+(?:\.\d+)?) (miles|kilometers)\)\s*$", RegexOptions.CultureInvariant);

    /// <summary>The path's length and its unit from a graph's x label, or null if it doesn't give one.</summary>
    public static (double Length, string Unit)? PathLength(string xLabel)
    {
        var m = Total.Match(xLabel);
        if (!m.Success) return null;
        double v = double.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture);
        return v > 0 ? (v, m.Groups[2].Value == "miles" ? "mi" : "km") : null;
    }

    /// <summary>
    /// The point at graph distance <paramref name="x"/> (in the graph's own unit) from the station at
    /// its left end, toward the one at its right end. Latitudes and longitudes east-positive.
    /// </summary>
    public static (double Lat, double Lon)? At(string xLabel, double x, (double Lat, double Lon) left, (double Lat, double Lon) right)
    {
        if (PathLength(xLabel) is not { } total || !double.IsFinite(x)) return null;
        double f = Math.Clamp(x / total.Length, 0, 1);
        double miles = SplatGeo.Distance(left.Lat, -left.Lon, right.Lat, -right.Lon);
        if (!(miles > 0)) return left;
        double az = SplatGeo.Azimuth(left.Lat, -left.Lon, right.Lat, -right.Lon);
        var (lat, west) = SplatGeo.Destination(left.Lat, -left.Lon, az, f * miles);
        return (lat, SplatGeo.East(west));
    }
}
