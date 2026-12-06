using System.Globalization;
using System.Text;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;

namespace SplatWin.Core;

// Stage G9 ("Will my radio work?", 1.0): a member's radio, a repeater's receive side, and the
// arithmetic that turns SPLAT!'s own numbers into talk-out and talk-in levels and a verdict.
// Nothing here models propagation: SPLAT!'s path loss (or its received power, which is its EIRP
// minus that loss) is the only link between the two ends.

public enum RadioKind { Handheld, Mobile, Base }

/// <summary>A member's radio at a station: what it transmits and how well it hears.</summary>
public sealed class MemberRadio
{
    public string Name { get; set; } = "";
    public RadioKind Kind { get; set; }
    public double PowerWatts { get; set; }
    public double AntennaGainDbi { get; set; }
    /// <summary>Feed line (coax, connectors) between the radio and the antenna, in dB.</summary>
    public double FeedLossDb { get; set; }
    /// <summary>The receiver's 12 dB SINAD sensitivity, in µV (as radio specifications give it).</summary>
    public double SensitivityUv { get; set; } = 0.2;
    /// <summary>Used indoors: a building loss each way (decision G14: 10 dB).</summary>
    public bool Indoors { get; set; }
    /// <summary>The antenna's height above ground in feet; null means the station's own height.</summary>
    public double? HeightFeet { get; set; }

    public const double IndoorLossDb = 10;
    [JsonIgnore] public double SensitivityDbm => LinkMath.UvToDbm(SensitivityUv);
    [JsonIgnore] public double BuildingLossDb => Indoors ? IndoorLossDb : 0;

    public MemberRadio Clone() => (MemberRadio)MemberwiseClone();
    public override string ToString() => Name;

    /// <summary>
    /// The starting values (decision G14, 2026-12-05): handheld 5 W, stock antenna -5 dBi, no feed
    /// line, 6 ft; mobile 50 W, roof whip 0 dBi, 1 dB of coax, 6 ft; base 50 W, 3 dBi vertical, the
    /// coax's loss worked out from its type and length, the station's own height. All receivers
    /// 0.2 µV (-121 dBm). A member adjusts any of them.
    /// </summary>
    public static MemberRadio Preset(RadioKind kind) => kind switch
    {
        RadioKind.Handheld => new() { Name = "Handheld", Kind = kind, PowerWatts = 5, AntennaGainDbi = -5, FeedLossDb = 0, HeightFeet = 6 },
        RadioKind.Mobile => new() { Name = "Mobile", Kind = kind, PowerWatts = 50, AntennaGainDbi = 0, FeedLossDb = 1, HeightFeet = 6 },
        _ => new() { Name = "Base station", Kind = kind, PowerWatts = 50, AntennaGainDbi = 3, FeedLossDb = 0, HeightFeet = null },
    };

    /// <summary>Why these values can't be used, or null.</summary>
    public string? Problem()
    {
        string n = Name.Trim();
        if (n.Length == 0) return "Give the radio a name, such as \"Handheld\".";
        if (n.Length > 40) return "The radio's name can have at most 40 characters.";
        if (!(PowerWatts > 0 && PowerWatts <= 2000)) return "Enter the radio's transmit power in watts (more than 0, at most 2000).";
        if (!(AntennaGainDbi >= -30 && AntennaGainDbi <= 30)) return "Enter the antenna gain in dBi, between -30 and 30 (a handheld's stock antenna is about -5).";
        if (!(FeedLossDb >= 0 && FeedLossDb <= 30)) return "Enter the feed-line loss in dB, from 0 to 30.";
        if (!(SensitivityUv > 0 && SensitivityUv <= 100)) return "Enter the receiver's sensitivity in µV (12 dB SINAD), more than 0; 0.2 is typical.";
        if (HeightFeet is double h && !(h > 0 && h <= 3000)) return "Enter the antenna height above ground in feet (more than 0), or leave it empty for the station's height.";
        return null;
    }
}

/// <summary>
/// A repeater's receive side (the trustee's numbers): its receiver's 12 dB SINAD sensitivity, its
/// antenna's gain, the loss from the antenna to the receiver (feed line plus duplexer), and an
/// allowance for local noise or desense at the site (decision G16: 0 dB until measured).
/// </summary>
public sealed record RepeaterReceive
{
    public double SensitivityUv { get; init; } = 0.2;
    public double AntennaGainDbi { get; init; }
    public double FeedLossDb { get; init; }
    public double NoiseAllowanceDb { get; init; }

    [JsonIgnore] public double SensitivityDbm => LinkMath.UvToDbm(SensitivityUv);

    public string? Problem()
    {
        if (!(SensitivityUv > 0 && SensitivityUv <= 100)) return "Enter the repeater receiver's sensitivity in µV (12 dB SINAD), more than 0; 0.2 is typical.";
        if (!(AntennaGainDbi >= -10 && AntennaGainDbi <= 30)) return "Enter the repeater antenna's gain in dBi, between -10 and 30 (dBd + 2.15).";
        if (!(FeedLossDb >= 0 && FeedLossDb <= 30)) return "Enter the repeater's feed-line and duplexer loss in dB, from 0 to 30.";
        if (!(NoiseAllowanceDb >= 0 && NoiseAllowanceDb <= 40)) return "Enter the site noise allowance in dB, from 0 to 40 (0 unless the site is known to be noisy).";
        return null;
    }
}

public static class LinkMath
{
    /// <summary>µV across 50 Ω to dBm: dBm = dBµV - 107 (0.2 µV is -121.0 dBm).</summary>
    public static double UvToDbm(double uv) => 20 * Math.Log10(uv) - 106.9897;   // 10*log10(1e-12/50/1e-3) = -106.99
    public static double WattsToDbm(double w) => 10 * Math.Log10(w * 1000);
    /// <summary>SPLAT!'s EIRP for an ERP: ERP x 1.636816521 (2.14 dB), as both its report and its -dbm map use.</summary>
    public static double EirpDbm(double erpWatts) => WattsToDbm(erpWatts * 1.636816521);
    /// <summary>
    /// SPLAT!'s received power (dBm, into a 0 dBi antenna) for its field strength (dBµV/m) at a frequency.
    /// From SPLAT!'s own two formulas (splat.cpp): field = 139.4 + 20 log f - loss + 10 log(ERP/1000) and
    /// dBm = 10 log(ERP x 1000) + 2.14 - loss, so dBm = field - 20 log f - 77.26.
    /// </summary>
    public static double FieldToDbm(double dBuVm, double freqMHz) => dBuVm - 20 * Math.Log10(freqMHz) - 77.26;
}

/// <summary>The decision G13 verdict for one direction: how far the signal is above what the receiver needs.</summary>
public enum Grade { Solid, ShouldWork, Marginal, No }

/// <summary>The one-line answer for both directions.</summary>
public enum Verdict { SolidBoth, ShouldWorkBoth, Marginal, HearsCantGetIn, GetsInCantHear, No }

public static class Verdicts
{
    // Decision G13 (2026-12-05): margins above the receiver's 12 dB SINAD sensitivity.
    public const double SolidDb = 20, ShouldWorkDb = 10, MarginalDb = 0;

    public static Grade Of(double margin) => margin >= SolidDb ? Grade.Solid : margin >= ShouldWorkDb ? Grade.ShouldWork : margin >= MarginalDb ? Grade.Marginal : Grade.No;

    public static Verdict Of(double outMargin, double inMargin)
    {
        double m = Math.Min(outMargin, inMargin);
        if (m >= SolidDb) return Verdict.SolidBoth;
        if (m >= ShouldWorkDb) return Verdict.ShouldWorkBoth;
        if (m >= MarginalDb) return Verdict.Marginal;
        if (outMargin >= MarginalDb) return Verdict.HearsCantGetIn;
        if (inMargin >= MarginalDb) return Verdict.GetsInCantHear;
        return Verdict.No;
    }

    public static string Words(Grade g) => g switch
    {
        Grade.Solid => "Solid",
        Grade.ShouldWork => "Should work (may be noisy in spots)",
        Grade.Marginal => "Marginal (may not work reliably)",
        _ => "Not expected to work",
    };

    public static string Words(Verdict v) => v switch
    {
        Verdict.SolidBoth => "Solid both ways",
        Verdict.ShouldWorkBoth => "Should work both ways (may be noisy in spots)",
        Verdict.Marginal => "Marginal: may not work reliably",
        Verdict.HearsCantGetIn => "Hears the repeater, but can't get in",
        Verdict.GetsInCantHear => "Gets into the repeater, but won't hear it well",
        _ => "Not expected to work",
    };
}

/// <summary>The numbers a link check needs from a SPLAT! path report, as SPLAT! printed them.</summary>
public sealed record ReportLink(double ReceivedDbm, double TotalLossDb, double ErpWatts, bool Pattern)
{
    static readonly Regex Num = new(@"[-+]?\d+(\.\d+)?", RegexOptions.CultureInvariant);
    static double? First(string? s) => s != null && Num.Match(s) is { Success: true } m ? double.Parse(m.Value, CultureInfo.InvariantCulture) : null;

    /// <summary>
    /// From the report text: the signal power at the receiver, and the path loss SPLAT! used for it
    /// (the "Total path loss including ... antenna pattern" when the transmitter has a pattern, as the
    /// repeater's receive antenna is the same antenna). Null when the report has no signal level (no ERP).
    /// </summary>
    public static ReportLink? Parse(string reportText)
    {
        string? total = null, model = null, power = null, erp = null;
        foreach (var raw in reportText.Replace("\r\n", "\n").Split('\n'))
        {
            string l = raw.Trim();
            int c = l.IndexOf(": ", StringComparison.Ordinal);
            if (c <= 0) continue;
            string key = l[..c], val = l[(c + 2)..];
            if (key.StartsWith("Total path loss including ")) total ??= val;
            else if (key.EndsWith(" path loss") && key != "Free space path loss") model ??= val;
            else if (key.StartsWith("Signal power level at ")) power ??= val;
            else if (key == "Transmitter ERP") erp ??= val;
        }
        if (First(power) is not double p || First(total ?? model) is not double loss) return null;
        // The ERP line: "93 Watts (+49.68 dBm)", "1.5 Watts", "500.0 milliwatts" or "1.200 kilowatts".
        double erpW = 0;
        if (erp != null && Regex.Match(erp, @"\(([-+]?\d+(\.\d+)?) dBm\)") is { Success: true } dm)
            erpW = Math.Pow(10, double.Parse(dm.Groups[1].Value, CultureInfo.InvariantCulture) / 10) / 1000;
        return new ReportLink(p, loss, erpW, total != null);
    }
}

/// <summary>Talk-out and talk-in for one member radio and one repeater, worked out from SPLAT!'s numbers.</summary>
public sealed record LinkResult(
    double OutLevelDbm, double OutNeedDbm, double OutMarginDb,
    double? InLevelDbm, double? InNeedDbm, double? InMarginDb,
    Verdict? Both, IReadOnlyList<string> Steps)
{
    public Grade OutGrade => Verdicts.Of(OutMarginDb);
    public Grade? InGrade => InMarginDb is double m ? Verdicts.Of(m) : null;

    static string D(double v) => v.ToString("0.0", CultureInfo.InvariantCulture);
    // Rounded first, so -0.04 (and -0) shows as +0.0, never +-0.0.
    static string S(double v) { double r = Math.Round(v, 1) + 0.0; return (r >= 0 ? "+" : "") + D(r == 0 ? 0 : r); }

    /// <summary>
    /// <paramref name="receivedDbm"/> is SPLAT!'s received power at the member's antenna height (into a
    /// 0 dBi antenna) and <paramref name="totalLossDb"/> the path loss it used. Talk-in is null when
    /// the repeater's receive side isn't known.
    /// </summary>
    public static LinkResult Compute(double receivedDbm, double totalLossDb, MemberRadio radio, RepeaterReceive? rep,
                                     string repeaterName = "the repeater", string radioName = "your radio")
    {
        var st = new List<string>();
        void L(string label, double v, string unit) => st.Add($"  {label.PadRight(40)} {S(v),8} {unit}");
        string W(double v) => v.ToString("0.###", CultureInfo.InvariantCulture);
        double building = radio.BuildingLossDb;
        double outLevel = receivedDbm + radio.AntennaGainDbi - radio.FeedLossDb - building;
        double outNeed = radio.SensitivityDbm;
        st.Add($"Talk-out ({repeaterName} heard on {radioName}):");
        L("SPLAT!'s signal at your antenna (0 dBi)", receivedDbm, "dBm");
        L("+ your antenna gain", radio.AntennaGainDbi, "dBi");
        L("- your feed-line loss", -radio.FeedLossDb, "dB");
        if (building > 0) L("- building loss (indoors)", -building, "dB");
        L("= at your radio", outLevel, "dBm");
        L($"your radio needs ({W(radio.SensitivityUv)} µV)", outNeed, "dBm");
        st.Add($"  {"margin".PadRight(40)} {S(outLevel - outNeed),8} dB: {Verdicts.Words(Verdicts.Of(outLevel - outNeed))}");
        double? inLevel = null, inNeed = null;
        if (rep != null)
        {
            double pwr = LinkMath.WattsToDbm(radio.PowerWatts);
            inLevel = pwr + radio.AntennaGainDbi - radio.FeedLossDb - building - totalLossDb + rep.AntennaGainDbi - rep.FeedLossDb;
            inNeed = rep.SensitivityDbm + rep.NoiseAllowanceDb;
            st.Add($"Talk-in ({radioName} heard at {repeaterName}):");
            L($"your power ({W(radio.PowerWatts)} W)", pwr, "dBm");
            L("+ your antenna gain", radio.AntennaGainDbi, "dBi");
            L("- your feed-line loss", -radio.FeedLossDb, "dB");
            if (building > 0) L("- building loss (indoors)", -building, "dB");
            L("- SPLAT!'s path loss", -totalLossDb, "dB");
            L("+ repeater antenna gain", rep.AntennaGainDbi, "dBi");
            L("- repeater feed line and duplexer", -rep.FeedLossDb, "dB");
            L("= at the repeater's receiver", inLevel.Value, "dBm");
            L($"the repeater needs ({W(rep.SensitivityUv)} µV{(rep.NoiseAllowanceDb > 0 ? $" + {D(rep.NoiseAllowanceDb)} dB noise" : "")})", inNeed.Value, "dBm");
            st.Add($"  {"margin".PadRight(40)} {S(inLevel.Value - inNeed.Value),8} dB: {Verdicts.Words(Verdicts.Of(inLevel.Value - inNeed.Value))}");
        }
        st.Add("Verdict levels: 20 dB or more above what the receiver needs is solid; 10 to 20 should work; 0 to 10 marginal.");
        double outMargin = outLevel - outNeed;
        double? inMargin = inLevel - inNeed;
        return new LinkResult(outLevel, outNeed, outMargin, inLevel, inNeed, inMargin,
                              inMargin is double im ? Verdicts.Of(outMargin, im) : null, st);
    }
}

/// <summary>
/// The "both ways" map (decision G17): SPLAT!'s received-power (-dbm) map, painted with a color file
/// (&lt;site&gt;.dcf) whose levels are the received powers where the verdict changes. Talk-out and
/// talk-in margins are both the map's received power plus a constant, so each verdict boundary is
/// one power level, and every pixel is SPLAT!'s own calculation.
/// </summary>
public static class BothWaysMap
{
    /// <summary>The first line of a both-ways .dcf, which is how a map is recognized as one.</summary>
    public const string Marker = "\"both ways\" map";

    /// <summary>
    /// The bands of a both-ways .dcf this app wrote (level, color, verdict from the color), or null if
    /// the text isn't one.
    /// </summary>
    public static IReadOnlyList<Band>? Read(string dcfText)
    {
        if (!dcfText.Contains(Marker, StringComparison.Ordinal)) return null;
        var key = ColourKey.Parse(dcfText, ColourKey.Kinds.Power);
        var list = new List<Band>();
        foreach (var (level, r, g, b) in key.Bands)
        {
            var v = Enum.GetValues<Verdict>().Where(x => x != Verdict.No).FirstOrDefault(x => Colour(x) == (r, g, b), Verdict.No);
            list.Add(new Band(level, v, r, g, b));
        }
        return list;
    }

    /// <summary>What a pixel of a both-ways map means, from its color. Null for a SPLAT! marking.</summary>
    public static string? Describe(IReadOnlyList<Band> bands, byte r, byte g, byte b)
    {
        if ((r == g && g == b) || (r == 0 && g == 0 && b == 170)) return Verdicts.Words(Verdict.No);
        var band = bands.FirstOrDefault(x => x.R == r && x.G == g && x.B == b);
        return band == null ? null : Verdicts.Words(band.Verdict);
    }

    public sealed record Band(int Level, Verdict Verdict, byte R, byte G, byte B);

    public static (byte R, byte G, byte B) Colour(Verdict v) => v switch
    {
        Verdict.SolidBoth => (0, 160, 0),
        Verdict.ShouldWorkBoth => (140, 210, 60),
        Verdict.Marginal => (255, 210, 0),
        Verdict.HearsCantGetIn => (230, 80, 200),
        Verdict.GetsInCantHear => (80, 140, 255),
        _ => (0, 0, 0),
    };

    /// <summary>
    /// Talk-out margin = P + KOut and talk-in margin = P + KIn, where P is SPLAT!'s received power (dBm,
    /// 0 dBi antenna) at the point.
    /// </summary>
    public static (double KOut, double KIn) Constants(double erpWatts, MemberRadio radio, RepeaterReceive rep)
    {
        double b = radio.BuildingLossDb;
        double kOut = radio.AntennaGainDbi - radio.FeedLossDb - b - radio.SensitivityDbm;
        // Path loss = EIRP - P, so talk-in level = power + gains - losses - (EIRP - P).
        double kIn = LinkMath.WattsToDbm(radio.PowerWatts) + radio.AntennaGainDbi - radio.FeedLossDb - b
                     - LinkMath.EirpDbm(erpWatts) + rep.AntennaGainDbi - rep.FeedLossDb - rep.SensitivityDbm - rep.NoiseAllowanceDb;
        return (kOut, kIn);
    }

    /// <summary>
    /// SPLAT! stores each pixel's power rounded to a whole dBm (rint) and paints it when that is at or
    /// above a level. A level L then takes powers from L - 0.5 up, so each true boundary t becomes
    /// L = ceil(t + 0.5): a point is never shown better than it is (it may show one band worse when
    /// within 1 dB of a boundary).
    /// </summary>
    public static int Level(double t) => (int)Math.Ceiling(t + 0.5 - 1e-9);

    /// <summary>The bands, strongest first, as SPLAT! reads them; below the last, no color ("not expected to work").</summary>
    public static IReadOnlyList<Band> Bands(double erpWatts, MemberRadio radio, RepeaterReceive rep)
    {
        var (kOut, kIn) = Constants(erpWatts, radio, rep);
        double kMin = Math.Min(kOut, kIn), kMax = Math.Max(kOut, kIn);
        var list = new List<(double T, Verdict V)>
        {
            (Verdicts.SolidDb - kMin, Verdict.SolidBoth),
            (Verdicts.ShouldWorkDb - kMin, Verdict.ShouldWorkBoth),
            (Verdicts.MarginalDb - kMin, Verdict.Marginal),
        };
        // Below the marginal level one direction still works down to -kMax.
        if (kMax > kMin) list.Add((-kMax, kOut > kIn ? Verdict.HearsCantGetIn : Verdict.GetsInCantHear));
        var bands = new List<Band>();
        foreach (var (t, v) in list)
        {
            int l = Math.Clamp(Level(t), -200, 40);   // SPLAT!'s limits for .dcf levels
            if (bands.Count > 0 && l >= bands[^1].Level) continue;   // a band rounded away (narrower than 1 dB)
            var (r, g, b) = Colour(v);
            bands.Add(new Band(l, v, r, g, b));
        }
        return bands;
    }

    /// <summary>The .dcf file SPLAT! reads (its LoadDBMColors format: "dBm: red, green, blue").</summary>
    public static string Dcf(IReadOnlyList<Band> bands, string about)
    {
        var sb = new StringBuilder();
        sb.Append("; SPLAT! for Windows: \"both ways\" map (received power, dBm, 0 dBi antenna)\r\n");
        // SPLAT! reads each line into 80 characters (fgets), so a long name is shortened to keep the
        // rest of the line from being read as a line of its own.
        string a = about.Replace("\r", " ").Replace("\n", " ");
        if (a.Length > 70) a = a[..70];
        sb.Append("; ").Append(a).Append("\r\n;\r\n");
        foreach (var b in bands)
            sb.Append(CultureInfo.InvariantCulture, $"{b.Level:+0;-0;+0}: {b.R,3}, {b.G,3}, {b.B,3}\t; {Verdicts.Words(b.Verdict)}\r\n");
        return sb.ToString();
    }
}

/// <summary>Typical coax loss, for the base-station preset (decision G14: loss from type and length).</summary>
public static class Coax
{
    // dB per 100 ft at 150 and 450 MHz: typical values from manufacturers' published tables.
    public static readonly IReadOnlyList<(string Name, double At150, double At450)> Types = new[]
    {
        ("RG-58", 6.2, 11.6),
        ("RG-8X", 4.5, 8.6),
        ("LMR-240", 3.0, 5.3),
        ("RG-213", 2.8, 5.2),
        ("LMR-400", 1.5, 2.7),
    };

    /// <summary>
    /// Loss in dB for <paramref name="feet"/> of the cable at <paramref name="freqMHz"/>, interpolated
    /// on a log-log line through the two table values (coax loss rises close to a power of frequency).
    /// </summary>
    public static double LossDb(int type, double feet, double freqMHz)
    {
        var (_, a, b) = Types[type];
        double k = Math.Log(b / a) / Math.Log(3.0);
        return a * Math.Pow(freqMHz / 150.0, k) * feet / 100.0;
    }
}
