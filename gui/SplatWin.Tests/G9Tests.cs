using System.Text.Json;
using SplatWin.Core;

namespace SplatWin.Tests;

// Stage G9: the talk-out and talk-in arithmetic, checked against examples worked by hand.
public class LinkCheckTests
{
    // K4HTA's receive side from the trustee (2026-12-05): DR-2X 0.2 µV, 6 dBd antenna, 0.7 dB coax + 3.0 dB duplexer.
    static readonly RepeaterReceive K4hta = new() { SensitivityUv = 0.2, AntennaGainDbi = 8.15, FeedLossDb = 3.7 };

    [Fact]
    public void Microvolts_convert_to_dBm_across_50_ohms()
    {
        Assert.Equal(-120.97, LinkMath.UvToDbm(0.2), 2);   // 20 log 0.2 = -13.98; -13.98 - 106.99
        Assert.Equal(-117.45, LinkMath.UvToDbm(0.3), 2);
        Assert.Equal(-106.99, LinkMath.UvToDbm(1.0), 2);
        Assert.Equal(36.99, LinkMath.WattsToDbm(5), 2);
        Assert.Equal(47.40, LinkMath.WattsToDbm(55), 2);   // the T-MARC form: 55 W = 47.4 dBm
    }

    [Fact]
    public void EIRP_and_field_strength_follow_SPLATs_own_formulas()
    {
        // The golden report: ERP 93 W (+49.68 dBm), EIRP +51.82 dBm; 55.73 dBuV/m is -64.86 dBm at 146.685 MHz.
        Assert.Equal(51.82, LinkMath.EirpDbm(93), 2);
        Assert.Equal(-64.86, LinkMath.FieldToDbm(55.73, 146.685), 2);
        Assert.Equal(-80.31, LinkMath.FieldToDbm(40.28, 146.685), 1);   // the antenna-pattern case
    }

    [Fact]
    public void The_report_gives_SPLATs_received_power_and_loss()
    {
        var r = ReportLink.Parse(Repo.Text("P01/K4HTA-to-KK4DAS.txt"))!;
        Assert.Equal(-64.86, r.ReceivedDbm);
        Assert.Equal(116.68, r.TotalLossDb);
        Assert.Equal(93, r.ErpWatts, 0);
        Assert.False(r.Pattern);
        // The repeater's EIRP minus the loss is the received power, so the two agree.
        Assert.Equal(r.ReceivedDbm, LinkMath.EirpDbm(93) - r.TotalLossDb, 1);
    }

    [Fact]
    public void With_an_antenna_pattern_the_total_loss_is_used_both_ways()
    {
        // The repeater receives on the same antenna it transmits on, so talk-in takes the pattern too.
        var r = ReportLink.Parse(Repo.Text("P07/K4HTA_pattern-to-KK4DAS.txt"))!;
        Assert.True(r.Pattern);
        Assert.Equal(132.13, r.TotalLossDb);
        Assert.Equal(-80.31, r.ReceivedDbm);
    }

    [Fact]
    public void A_report_without_signal_levels_has_no_link()
    {
        string t = Repo.Text("P01/K4HTA-to-KK4DAS.txt").Replace("Signal power level at KK4DAS: -64.86 dBm\n", "");
        Assert.Null(ReportLink.Parse(t));
    }

    [Fact]
    public void Worked_example_handheld_at_KK4DAS()
    {
        // By hand, from the golden report (signal -64.86 dBm, loss 116.68 dB) and a 5 W, -5 dBi handheld:
        //   talk-out: -64.86 - 5 = -69.86 dBm; needs -120.97; margin 51.11 dB (solid)
        //   talk-in: 36.99 - 5 - 116.68 + 8.15 - 3.7 = -80.24 dBm; needs -120.97; margin 40.73 dB (solid)
        var hh = MemberRadio.Preset(RadioKind.Handheld);
        var r = LinkResult.Compute(-64.86, 116.68, hh, K4hta);
        Assert.Equal(-69.86, r.OutLevelDbm, 2);
        Assert.Equal(51.11, r.OutMarginDb, 2);
        Assert.Equal(-80.24, r.InLevelDbm!.Value, 2);
        Assert.Equal(40.73, r.InMarginDb!.Value, 2);
        Assert.Equal(Verdict.SolidBoth, r.Both);
        Assert.Contains(r.Steps, s => s.Contains("SPLAT!'s path loss") && s.Contains("-116.7"));
        Assert.DoesNotContain(r.Steps, s => s.Contains("+-"));                                   // no feed line: +0.0, not +-0.0
        Assert.Contains(r.Steps, s => s.Contains("your feed-line loss") && s.Contains("+0.0 dB"));
    }

    [Fact]
    public void Indoors_costs_ten_dB_each_way()
    {
        var hh = MemberRadio.Preset(RadioKind.Handheld);
        var outside = LinkResult.Compute(-100, 150, hh, K4hta);
        hh.Indoors = true;
        var inside = LinkResult.Compute(-100, 150, hh, K4hta);
        Assert.Equal(10, outside.OutMarginDb - inside.OutMarginDb, 6);
        Assert.Equal(10, outside.InMarginDb!.Value - inside.InMarginDb!.Value, 6);
        Assert.Contains(inside.Steps, s => s.Contains("building loss"));
    }

    [Fact]
    public void The_runbooks_handheld_imbalance_is_10_4_dB()
    {
        // Runbook, 2026-12-05: a 5 W, -5 dBi handheld gets in to 157.4 dB of path loss but hears K4HTA
        // (93.3 W ERP per T-MARC) to 167.8 dB. At the talk-in limit the talk-out margin is the difference.
        var hh = MemberRadio.Preset(RadioKind.Handheld);
        double erp = 93.3;
        double limitIn = LinkMath.WattsToDbm(5) - 5 + 8.15 - 3.7 - LinkMath.UvToDbm(0.2);
        Assert.Equal(157.4, limitIn, 1);
        var r = LinkResult.Compute(LinkMath.EirpDbm(erp) - limitIn, limitIn, hh, K4hta);
        Assert.Equal(0, r.InMarginDb!.Value, 6);
        Assert.Equal(10.4, r.OutMarginDb, 1);
        Assert.Equal(Verdict.Marginal, r.Both);
        // Three dB more loss: still heard, can't get in.
        var worse = LinkResult.Compute(LinkMath.EirpDbm(erp) - limitIn - 3, limitIn + 3, hh, K4hta);
        Assert.Equal(Verdict.HearsCantGetIn, worse.Both);
        // A 50 W mobile with a 0 dBi whip is nearly balanced (172.4 in, 172.8 out: 0.4 dB).
        var mob = MemberRadio.Preset(RadioKind.Mobile);
        mob.FeedLossDb = 0;
        var m = LinkResult.Compute(LinkMath.EirpDbm(erp) - 170, 170, mob, K4hta);
        Assert.Equal(0.4, m.OutMarginDb - m.InMarginDb!.Value, 1);
    }

    [Fact]
    public void Without_the_repeaters_receive_side_only_talk_out_is_given()
    {
        var r = LinkResult.Compute(-90, 140, MemberRadio.Preset(RadioKind.Mobile), null);
        Assert.Null(r.InLevelDbm);
        Assert.Null(r.Both);
        Assert.Equal(Grade.Solid, r.OutGrade);   // -90 - 1 + 120.97 = 29.97 dB
    }

    [Fact]
    public void Site_noise_raises_what_the_repeater_needs()
    {
        var hh = MemberRadio.Preset(RadioKind.Handheld);
        var quiet = LinkResult.Compute(-100, 150, hh, K4hta);
        var noisy = LinkResult.Compute(-100, 150, hh, K4hta with { NoiseAllowanceDb = 6 });
        Assert.Equal(6, quiet.InMarginDb!.Value - noisy.InMarginDb!.Value, 6);
        Assert.Equal(quiet.OutMarginDb, noisy.OutMarginDb);
    }

    [Theory]
    [InlineData(20, 25, Verdict.SolidBoth)]
    [InlineData(19.99, 30, Verdict.ShouldWorkBoth)]
    [InlineData(10, 10, Verdict.ShouldWorkBoth)]
    [InlineData(9.99, 40, Verdict.Marginal)]
    [InlineData(0, 0, Verdict.Marginal)]
    [InlineData(5, -0.01, Verdict.HearsCantGetIn)]
    [InlineData(-0.01, 3, Verdict.GetsInCantHear)]
    [InlineData(-1, -1, Verdict.No)]
    public void Verdict_boundaries_decision_G13(double outM, double inM, Verdict want) => Assert.Equal(want, Verdicts.Of(outM, inM));

    [Theory]
    [InlineData(20, Grade.Solid)]
    [InlineData(19.999, Grade.ShouldWork)]
    [InlineData(10, Grade.ShouldWork)]
    [InlineData(9.999, Grade.Marginal)]
    [InlineData(0, Grade.Marginal)]
    [InlineData(-0.001, Grade.No)]
    public void Grade_boundaries_decision_G13(double m, Grade want) => Assert.Equal(want, Verdicts.Of(m));

    [Fact]
    public void Presets_are_decision_G14()
    {
        var h = MemberRadio.Preset(RadioKind.Handheld);
        Assert.Equal((5.0, -5.0, 0.0, 6.0), (h.PowerWatts, h.AntennaGainDbi, h.FeedLossDb, h.HeightFeet!.Value));
        var m = MemberRadio.Preset(RadioKind.Mobile);
        Assert.Equal((50.0, 0.0, 1.0, 6.0), (m.PowerWatts, m.AntennaGainDbi, m.FeedLossDb, m.HeightFeet!.Value));
        var b = MemberRadio.Preset(RadioKind.Base);
        Assert.Equal((50.0, 3.0), (b.PowerWatts, b.AntennaGainDbi));
        Assert.Null(b.HeightFeet);   // the station's own height
        foreach (var p in new[] { h, m, b }) { Assert.Equal(0.2, p.SensitivityUv); Assert.False(p.Indoors); Assert.Null(p.Problem()); }
    }

    [Fact]
    public void Bad_values_are_refused_with_a_reason()
    {
        var r = MemberRadio.Preset(RadioKind.Handheld);
        r.PowerWatts = 0; Assert.Contains("power", r.Problem());
        r = MemberRadio.Preset(RadioKind.Handheld); r.SensitivityUv = 0; Assert.Contains("sensitivity", r.Problem());
        r = MemberRadio.Preset(RadioKind.Handheld); r.Name = " "; Assert.Contains("name", r.Problem());
        r = MemberRadio.Preset(RadioKind.Handheld); r.HeightFeet = 0; Assert.Contains("height", r.Problem());
        Assert.Null(K4hta.Problem());
        Assert.Contains("feed-line", (K4hta with { FeedLossDb = -1 }).Problem());
    }

    [Fact]
    public void Coax_loss_matches_the_table_and_scales_with_length()
    {
        int lmr400 = Coax.Types.ToList().FindIndex(t => t.Name == "LMR-400");
        Assert.Equal(1.5, Coax.LossDb(lmr400, 100, 150), 6);
        Assert.Equal(2.7, Coax.LossDb(lmr400, 100, 450), 6);
        Assert.Equal(0.75, Coax.LossDb(lmr400, 50, 150), 6);
        double at146 = Coax.LossDb(lmr400, 100, 146.685);
        Assert.InRange(at146, 1.45, 1.5);
    }
}

// Stage G9: the "both ways" map's color levels, against SPLAT!'s own way of painting a -dbm map.
public class BothWaysMapTests
{
    static readonly RepeaterReceive K4hta = new() { SensitivityUv = 0.2, AntennaGainDbi = 8.15, FeedLossDb = 3.7 };

    /// <summary>What SPLAT!'s WritePPMDBM paints at a point: its power rounded with rint, then the first level at or below it.</summary>
    static Verdict? Painted(IReadOnlyList<BothWaysMap.Band> bands, double p)
    {
        int stored = (int)Math.Round(p, MidpointRounding.ToEven);   // splat.cpp: ifs = 200 + (int)rint(dBm)
        if (stored >= bands[0].Level) return bands[0].Verdict;
        for (int z = 1; z < bands.Count; z++)
            if (stored < bands[z - 1].Level && stored >= bands[z].Level) return bands[z].Verdict;
        return null;   // no color: not expected to work
    }

    static int Rank(Verdict? v) => v switch
    {
        Verdict.SolidBoth => 0, Verdict.ShouldWorkBoth => 1, Verdict.Marginal => 2,
        Verdict.HearsCantGetIn or Verdict.GetsInCantHear => 3, _ => 4,
    };

    [Theory]
    [InlineData(RadioKind.Handheld, false)]
    [InlineData(RadioKind.Handheld, true)]
    [InlineData(RadioKind.Mobile, false)]
    [InlineData(RadioKind.Base, false)]
    public void Every_point_is_painted_with_its_verdict_or_one_band_worse(RadioKind kind, bool indoors)
    {
        var radio = MemberRadio.Preset(kind);
        radio.Indoors = indoors;
        var bands = BothWaysMap.Bands(93, radio, K4hta);
        var (kOut, kIn) = BothWaysMap.Constants(93, radio, K4hta);
        int exact = 0, total = 0;
        for (double p = -150; p <= -30; p += 0.05)
        {
            // What the path analysis would say at this received power (loss = EIRP - power).
            var r = LinkResult.Compute(p, LinkMath.EirpDbm(93) - p, radio, K4hta);
            Assert.Equal(Verdicts.Of(p + kOut, p + kIn), r.Both);
            Verdict? want = r.Both == Verdict.No ? null : r.Both;
            Verdict? got = Painted(bands, p);
            total++;
            if (got == want) { exact++; continue; }
            // Never better than the truth, and only near a boundary (within 1 dB of the next better verdict).
            Assert.True(Rank(got) > Rank(want), $"At {p:0.00} dBm the map shows {got}, better than {want}");
            var nearer = LinkResult.Compute(p - 1, LinkMath.EirpDbm(93) - p + 1, radio, K4hta).Both;
            Assert.True(Rank(nearer == Verdict.No ? null : nearer) >= Rank(got), $"At {p:0.00} dBm the map shows {got}, more than 1 dB worse than {want}");
        }
        Assert.True(exact > total * 0.9, $"only {exact} of {total} points painted exactly");
    }

    [Fact]
    public void A_handheld_shows_the_hears_but_cant_get_in_band()
    {
        var bands = BothWaysMap.Bands(93, MemberRadio.Preset(RadioKind.Handheld), K4hta);
        Assert.Equal(new[] { Verdict.SolidBoth, Verdict.ShouldWorkBoth, Verdict.Marginal, Verdict.HearsCantGetIn }, bands.Select(b => b.Verdict));
        // About 10.4 dB wide (the handheld's imbalance), give or take SPLAT!'s whole-dB levels.
        Assert.InRange(bands[2].Level - bands[3].Level, 9, 12);
        Assert.True(bands.Zip(bands.Skip(1)).All(p => p.First.Level > p.Second.Level), "levels must fall, as SPLAT! reads them");
    }

    [Fact]
    public void The_color_file_is_in_SPLATs_format_and_reads_back()
    {
        var bands = BothWaysMap.Bands(93, MemberRadio.Preset(RadioKind.Handheld), K4hta);
        string dcf = BothWaysMap.Dcf(bands, "K4HTA and a handheld");
        var key = ColourKey.Parse(dcf, ColourKey.Kinds.Power);
        Assert.Equal(bands.Select(b => (b.Level, b.R, b.G, b.B)), key.Bands);
        Assert.All(dcf.Split("\r\n").Where(l => l.Length > 0 && l[0] != ';'), l => Assert.Matches(@"^[-+]\d+: +\d+, +\d+, +\d+\t; ", l));
    }
}

public class G9StationTests
{
    [Fact]
    public void Radios_and_the_receive_side_are_saved_with_the_station()
    {
        string dir = Path.Combine(Path.GetTempPath(), "splatwin-g9-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        try
        {
            string file = Path.Combine(dir, "stations.json");
            var lib = StationLibrary.Load(file);
            var rpt = Repo.Site("k4hta.qth");
            rpt.Receive = new RepeaterReceive { SensitivityUv = 0.2, AntennaGainDbi = 8.15, FeedLossDb = 3.7 };
            var home = Repo.Site("kk4das.qth");
            var hh = MemberRadio.Preset(RadioKind.Handheld); hh.Indoors = true;
            home.Radios = new() { hh, MemberRadio.Preset(RadioKind.Mobile) };
            lib.Stations.AddRange(new[] { rpt, home });
            lib.Save();
            var back = StationLibrary.Load(file);
            Assert.Equal(8.15, back.Find("K4HTA")!.Receive!.AntennaGainDbi);
            var radios = back.Find("KK4DAS")!.Radios!;
            Assert.Equal(new[] { "Handheld", "Mobile" }, radios.Select(r => r.Name));
            Assert.True(radios[0].Indoors);
            Assert.Equal(RadioKind.Mobile, radios[1].Kind);
            Assert.Null(back.Find("KK4DAS")!.Receive);
            Assert.Contains("\"Kind\": \"Handheld\"", File.ReadAllText(file));   // readable in the file
        }
        finally { Directory.Delete(dir, true); }
    }

    [Fact]
    public void A_stations_file_from_before_G9_still_loads()
    {
        string json = "{\"Format\":\"SPLATforWindows.stations\",\"Version\":1,\"Stations\":[{\"Name\":\"K4HTA\",\"Lat\":38.9,\"Lon\":-77.2,\"AntennaHeight\":240}]}";
        string f = Path.Combine(Path.GetTempPath(), "splatwin-g9-old-" + Guid.NewGuid().ToString("N") + ".json");
        File.WriteAllText(f, json);
        try
        {
            var s = StationLibrary.Load(f).Find("K4HTA")!;
            Assert.Null(s.Radios);
            Assert.Null(s.Receive);
        }
        finally { File.Delete(f); }
    }
}

// Stage G9 on coverage maps: the both-ways job, reading its map back, and a radio's terms on a power map.
public class G9CoverageTests
{
    static string Sdf3 => Path.Combine(Repo.Root, "data", "sdf3");
    static string Dist => Path.Combine(Repo.Root, "dist");
    static RadioSettings Radio => LrpFile.Parse(Repo.Input("k4hta.lrp"));
    static readonly RepeaterReceive K4hta = new() { SensitivityUv = 0.2, AntennaGainDbi = 8.15, FeedLossDb = 3.7 };

    [Fact]
    public void A_both_ways_job_writes_its_colors_and_runs_a_power_map()
    {
        var tx = Repo.Site("k4hta.qth");
        string jobs = Directory.CreateTempSubdirectory("splat-g9-").FullName;
        try
        {
            var o = new CoverageOptions(CoverageKind.BothWays, 30, 6, Smooth: true, MyRadio: MemberRadio.Preset(RadioKind.Handheld), Receive: K4hta);
            Assert.Null(CoverageJob.Problem(tx, Radio, o, Dist));
            var j = CoverageJob.Create(jobs, tx, Radio, o, Sdf3, Dist);
            Assert.Contains("-dbm", j.Args());
            Assert.DoesNotContain("-sc", j.Args());   // whole bands only: smooth colors would blend verdicts
            string dcf = File.ReadAllText(Path.Combine(j.Folder, "k4hta.dcf"));
            var bands = BothWaysMap.Read(dcf)!;
            Assert.Equal(BothWaysMap.Bands(Radio.ErpWatts, o.MyRadio!, K4hta).Select(b => (b.Level, b.Verdict)), bands.Select(b => (b.Level, b.Verdict)));
            Assert.Contains("both ways, Handheld", JobRecord.Read(j.Folder)!.Describe());
        }
        finally { Directory.Delete(jobs, true); }
    }

    [Fact]
    public void A_both_ways_map_needs_a_radio_and_the_receive_side()
    {
        var tx = Repo.Site("k4hta.qth");
        var none = new CoverageOptions(CoverageKind.BothWays, Receive: K4hta);
        Assert.Contains("Choose your radio", CoverageJob.Problem(tx, Radio, none, Dist));
        var noRx = new CoverageOptions(CoverageKind.BothWays, MyRadio: MemberRadio.Preset(RadioKind.Mobile));
        Assert.Contains("repeater receiver numbers", CoverageJob.Problem(tx, Radio, noRx, Dist));
        var bad = new CoverageOptions(CoverageKind.BothWays, MyRadio: new MemberRadio { Name = "X", PowerWatts = 0 }, Receive: K4hta);
        Assert.StartsWith("Your radio: ", CoverageJob.Problem(tx, Radio, bad, Dist));
    }

    [Fact]
    public void A_both_ways_map_reads_back_as_verdicts()
    {
        var bands = BothWaysMap.Bands(93, MemberRadio.Preset(RadioKind.Handheld), K4hta);
        var read = BothWaysMap.Read(BothWaysMap.Dcf(bands, "K4HTA and Handheld"))!;
        foreach (var b in bands)
            Assert.Equal(Verdicts.Words(b.Verdict), BothWaysMap.Describe(read, b.R, b.G, b.B));
        Assert.Equal("Not expected to work", BothWaysMap.Describe(read, 128, 128, 128));   // terrain shading: no color
        Assert.Null(BothWaysMap.Describe(read, 255, 0, 0));                              // a SPLAT! marking
        Assert.Null(BothWaysMap.Read("-90: 0, 255, 0\r\n"));                              // an ordinary .dcf
    }

    [Fact]
    public void A_long_name_stays_on_one_line_for_SPLAT()
    {
        var bands = BothWaysMap.Bands(93, MemberRadio.Preset(RadioKind.Handheld), K4hta);
        string dcf = BothWaysMap.Dcf(bands, new string('A', 120) + "\nB");
        Assert.All(dcf.Split("\r\n"), l => Assert.True(l.Length < 79, l));   // SPLAT! reads lines with fgets(string, 80)
        Assert.Equal(bands.Count, ColourKey.Parse(dcf, ColourKey.Kinds.Power).Bands.Count);
    }

    [Fact]
    public void The_lowest_value_of_a_color_is_the_bottom_of_its_band()
    {
        var key = ColourKey.Parse("-60: 255, 0, 0\r\n-80: 0, 255, 0\r\n-100: 0, 0, 255\r\n", ColourKey.Kinds.Power);
        Assert.Equal(-60, key.Lowest(255, 0, 0, smooth: false));
        Assert.Equal(-80, key.Lowest(0, 255, 0, smooth: false));
        Assert.Null(key.Lowest(100, 100, 100, smooth: false));    // no color: below the key
        Assert.Null(key.Lowest(10, 20, 30, smooth: false));       // not a band's color
        // Smooth colors: halfway between -80 (green) and -60 (red) is about -70; one step lower to be safe.
        Assert.Equal(-71, key.Lowest(128, 128, 0, smooth: true)!.Value, 0);
        Assert.Null(ColourKey.Parse("100: 0, 0, 255\r\n", ColourKey.Kinds.Loss).Lowest(0, 0, 255, false));
    }
}

// Stage G9, decision G15: station files to share, and the club's K4HTA file in the package.
public class StationFileTests
{
    [Fact]
    public void A_station_file_carries_everything_and_reads_back()
    {
        string dir = Directory.CreateTempSubdirectory("splat-g15-").FullName;
        try
        {
            var s = new Station
            {
                Name = "W1AW", Lat = 41.7147, Lon = -72.7272, AntennaHeight = 30, Source = "test",
                Radio = new RadioSettings { FrequencyMHz = 147.0, ErpWatts = 50 },
                Receive = new RepeaterReceive { AntennaGainDbi = 5, FeedLossDb = 2, NoiseAllowanceDb = 3 },
                Radios = new() { MemberRadio.Preset(RadioKind.Handheld) },
            };
            string f = Path.Combine(dir, "W1AW.json");
            File.WriteAllText(f, StationLibrary.StationFileText(s));
            var back = Assert.Single(StationLibrary.ReadStationFile(f));
            Assert.Equal(JsonSerializer.Serialize(s), JsonSerializer.Serialize(back));
            Assert.Null(back.FileProblem(Array.Empty<Station>()));
        }
        finally { Directory.Delete(dir, true); }
    }

    [Fact]
    public void Something_else_is_refused_with_a_reason()
    {
        string dir = Directory.CreateTempSubdirectory("splat-g15-").FullName;
        try
        {
            string f = Path.Combine(dir, "x.json");
            File.WriteAllText(f, "{\"hello\": 1}");
            Assert.Contains("not a SPLAT! for Windows stations file", Assert.Throws<InvalidDataException>(() => StationLibrary.ReadStationFile(f)).Message);
            File.WriteAllText(f, "{\"Format\": \"SPLATforWindows.stations\", \"Version\": 1, \"Stations\": []}");
            Assert.Contains("no stations", Assert.Throws<InvalidDataException>(() => StationLibrary.ReadStationFile(f)).Message);
            Assert.Contains("wasn't found", Assert.Throws<InvalidDataException>(() => StationLibrary.ReadStationFile(Path.Combine(dir, "none.json"))).Message);
        }
        finally { Directory.Delete(dir, true); }
    }

    [Fact]
    public void Bad_settings_in_a_file_are_caught()
    {
        var s = new Station { Name = "X", Lat = 39, Lon = -77, AntennaHeight = 10 };
        s.Receive = new RepeaterReceive { SensitivityUv = 0 };
        Assert.StartsWith("Repeater receiver: ", s.FileProblem(Array.Empty<Station>()));
        s.Receive = null; s.Radios = new() { new MemberRadio { Name = "HT", PowerWatts = -1 } };
        Assert.StartsWith("Radio HT: ", s.FileProblem(Array.Empty<Station>()));
        s.Radios = null; s.Radio = new RadioSettings { FrequencyMHz = 1 };
        Assert.StartsWith("Radio settings: ", s.FileProblem(Array.Empty<Station>()));
    }

    [Fact]
    public void Importing_over_a_station_keeps_the_radios_saved_with_it()
    {
        var mine = new Station { Name = "K4HTA", Radios = new() { new MemberRadio { Name = "Handheld", PowerWatts = 5 }, new MemberRadio { Name = "Car", PowerWatts = 50 } } };
        var file = new Station { Name = "K4HTA", Radios = new() { new MemberRadio { Name = "handheld", PowerWatts = 8 } } };
        var merged = StationLibrary.Merge(file, mine);
        Assert.Equal(new[] { ("handheld", 8.0), ("Car", 50.0) }, merged.Radios!.Select(r => (r.Name, r.PowerWatts)));
        Assert.Null(StationLibrary.Merge(new Station { Name = "A" }, null).Radios);
    }

    [Fact]
    public void The_club_K4HTA_file_has_the_trustees_numbers()
    {
        var k = Assert.Single(StationLibrary.ReadStationFile(Path.Combine(Repo.Root, "packaging", "stations", "K4HTA.json")));
        Assert.Null(k.FileProblem(Array.Empty<Station>()));
        // The owner's pin on the building outline (2026-12-06), not the test cases' position (about 80 m away).
        Assert.Equal((38.923485, -77.205961, 240.0), (k.Lat, k.Lon, k.AntennaHeight));
        Assert.Equal(JsonSerializer.Serialize(LrpFile.Parse(Repo.Input("k4hta.lrp"))), JsonSerializer.Serialize(k.Radio));
        Assert.Equal(new RepeaterReceive { SensitivityUv = 0.2, AntennaGainDbi = 8.15, FeedLossDb = 3.7 }, k.Receive);
        Assert.Null(k.Pattern);
        Assert.Null(k.Radios);
    }
}
