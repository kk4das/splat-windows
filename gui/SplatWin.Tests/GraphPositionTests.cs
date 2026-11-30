using SplatWin.Core;

namespace SplatWin.Tests;

public class GraphPositionTests
{
    static readonly (double Lat, double Lon) Kk4das = (38.96, -77.28), K4hta = (38.924216, -77.205793);
    const string Miles = "Distance Between KK4DAS and K4HTA (4.69 miles)";

    [Fact]
    public void ReadsThePathLengthFromSplatsXLabel()
    {
        Assert.Equal((4.69, "mi"), GraphPosition.PathLength(Miles));
        Assert.Equal((7.55, "km"), GraphPosition.PathLength("Distance Between KK4DAS and K4HTA (7.55 kilometers)"));
        Assert.Null(GraphPosition.PathLength("Distance"));
        Assert.Null(GraphPosition.At("Distance", 1, Kk4das, K4hta));
    }

    [Fact]
    public void EndsAreTheStationsAndTheMiddleIsBetween()
    {
        var a = GraphPosition.At(Miles, 0, Kk4das, K4hta)!.Value;
        Assert.Equal(Kk4das.Lat, a.Lat, 9); Assert.Equal(Kk4das.Lon, a.Lon, 9);
        var b = GraphPosition.At(Miles, 4.69, Kk4das, K4hta)!.Value;
        Assert.Equal(K4hta.Lat, b.Lat, 6); Assert.Equal(K4hta.Lon, b.Lon, 6);
        var c = GraphPosition.At(Miles, 4.69 / 2, Kk4das, K4hta)!.Value;
        Assert.Equal((Kk4das.Lat + K4hta.Lat) / 2, c.Lat, 4); Assert.Equal((Kk4das.Lon + K4hta.Lon) / 2, c.Lon, 4);
        // Beyond the ends stays on the ends; the same fraction in kilometers gives the same point.
        Assert.Equal(b, GraphPosition.At(Miles, 9, Kk4das, K4hta)!.Value);
        var k = GraphPosition.At("x (7.55 kilometers)", 7.55 / 2, Kk4das, K4hta)!.Value;
        Assert.Equal(c.Lat, k.Lat, 9); Assert.Equal(c.Lon, k.Lon, 9);
    }
}
