namespace SplatWin.Core;

/// <summary>
/// 0.9.2 (KA4CDN): a plain explanation of the propagation model's error number, shown under
/// SPLAT!'s own warning. The causes are the range checks in src/itwom3.0.cpp (the same for ITWOM and
/// Longley-Rice): frequency from wn = MHz / 47.7, antenna height hg in meters, distance in meters.
/// </summary>
public static class ModelWarnings
{
    public static string? Explain(int? errorNumber) => errorNumber switch
    {
        null or 0 => null,
        1 => "What this means: the model is near the edge of what it was built for, most often a frequency " +
             "from 20 to 40 MHz or above 10 GHz, an antenna lower than about 3 ft or higher than about 3,300 ft, " +
             "or a path longer than about 620 miles. The numbers and graphs are still worked out; treat them as a rough guide.",
        2 => "What this means: SPLAT! replaced a setting it couldn't use with its default value.",
        3 => "What this means: the terrain makes this path unusual for the model, for example a steep angle to the " +
             "horizon or a hill very close to one antenna. The terrain and line-of-sight results are still right; " +
             "the loss and signal numbers may be well off. Trying the other propagation model can help.",
        _ => "What this means: a setting is outside what the model accepts, such as a frequency below 20 MHz or above " +
             "20 GHz, a path shorter than about 0.6 miles, an antenna lower than about 1.6 ft, or unusual ground or " +
             "atmosphere values. The terrain and line-of-sight results are still right; don't rely on the loss and signal numbers.",
    };
}
