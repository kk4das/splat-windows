using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using SplatWin.Core;

namespace SplatWin.App;

/// <summary>An entry in the "Your radio" list: none, a radio saved with the station, or a new one from a preset.</summary>
public sealed record RadioChoice(string Label, MemberRadio? Saved, RadioKind? New)
{
    public override string ToString() => Label;   // what screen readers (and UI tests) read
}

// Stage G9 ("Will my radio work?"): the repeater's receive side, the member's radio, and the
// talk-out / talk-in lines in the path summary. All of it is arithmetic on SPLAT!'s own numbers.
public partial class MainWindow
{
    /// <summary>What the last path analysis was run with, for its talk-in and talk-out lines.</summary>
    (MemberRadio Radio, RepeaterReceive? Receive, string Repeater)? _pathLink;

    static string N2(double v) => v.ToString("0.###", CultureInfo.CurrentCulture);

    void LoadReceive(Station tx)
    {
        var r = tx.Receive;
        RepOnBox.IsChecked = r != null;
        var v = r ?? new RepeaterReceive();
        RepSensBox.Text = N2(v.SensitivityUv);
        RepGainBox.Text = r != null ? N2(v.AntennaGainDbi) : "";
        RepLossBox.Text = r != null ? N2(v.FeedLossDb) : "";
        RepNoiseBox.Text = N2(v.NoiseAllowanceDb);
        RepFields.IsEnabled = r != null;
        RepBox.IsExpanded = false;
    }

    void RepOn_Click(object sender, RoutedEventArgs e) => RepFields.IsEnabled = RepOnBox.IsChecked == true;

    void RxBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (RxBox.SelectedItem is Station rx) LoadMyRadios(rx);
    }

    void LoadMyRadios(Station rx, string? select = null)
    {
        var items = new List<RadioChoice> { new("None: SPLAT!'s numbers only", null, null) };
        foreach (var r in rx.Radios ?? new()) items.Add(new($"{r.Name} (saved with {rx.Name})", r, null));
        items.Add(new("New: handheld", null, RadioKind.Handheld));
        items.Add(new("New: mobile (car)", null, RadioKind.Mobile));
        items.Add(new("New: base station", null, RadioKind.Base));
        MyRadioBox.ItemsSource = items;
        MyRadioBox.SelectedItem = items.FirstOrDefault(i => i.Saved != null && select != null && string.Equals(i.Saved.Name, select, StringComparison.OrdinalIgnoreCase))
                                  ?? items.FirstOrDefault(i => i.Saved != null) ?? items[0];
        if (CoaxTypeBox.Items.Count == 0)
        {
            foreach (var c in Coax.Types) CoaxTypeBox.Items.Add(c.Name);
            CoaxTypeBox.SelectedIndex = Coax.Types.ToList().FindIndex(c => c.Name == "LMR-400");
        }
    }

    void MyRadioBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        var rx = RxBox.SelectedItem as Station;
        if (MyRadioBox.SelectedItem is not RadioChoice c || c.Saved == null && c.New == null)
        {
            MyRadioFields.Visibility = Visibility.Collapsed;
            MyRadioHint.Text = "Choose the radio at the receiving station to see whether it will hear the repeater (talk-out) and get into it (talk-in). " +
                               "The repeater is the transmitter above.";
            return;
        }
        var r = c.Saved?.Clone() ?? MemberRadio.Preset(c.New!.Value);
        if (c.Saved == null && rx?.Radios is { } have)   // a new radio gets a name of its own
            for (int n = 2; have.Any(h => string.Equals(h.Name, r.Name, StringComparison.OrdinalIgnoreCase)); n++)
                r.Name = $"{MemberRadio.Preset(r.Kind).Name} {n}";
        MyNameBox.Text = r.Name;
        MyPowerBox.Text = N2(r.PowerWatts);
        MyGainBox.Text = N2(r.AntennaGainDbi);
        MyLossBox.Text = N2(r.FeedLossDb);
        MySensBox.Text = N2(r.SensitivityUv);
        MyHeightBox.Text = r.HeightFeet is double h ? N2(h) : "";
        MyIndoorsBox.IsChecked = r.Indoors;
        _myRadioKind = r.Kind;
        MyRadioFields.Visibility = Visibility.Visible;
        MyRadioHint.Text = (c.Saved != null ? $"Saved with {rx?.Name}." : $"A new radio, from typical values: adjust them to yours. It is saved with {rx?.Name} when you click Analyze.") +
                           " SPLAT! runs with this radio's antenna height (empty: the station's).";
    }

    RadioKind _myRadioKind;

    void CoaxUse_Click(object sender, RoutedEventArgs e)
    {
        PathError.Text = "";
        if (Read(CoaxFeetBox) is not double ft || !(ft > 0 && ft <= 2000)) { PathError.Text = "Enter the coax length in feet (more than 0)."; return; }
        if (Read(FreqBox) is not double f || !(f >= 20 && f <= 20000)) { PathError.Text = "Enter the frequency first: coax loss depends on it."; return; }
        double loss = Coax.LossDb(Math.Max(0, CoaxTypeBox.SelectedIndex), ft, f);
        MyLossBox.Text = loss.ToString("0.0", CultureInfo.CurrentCulture);
        Status.Text = $"{ft:0.#} ft of {Coax.Types[Math.Max(0, CoaxTypeBox.SelectedIndex)].Name} at {f:0.###} MHz: about {loss:0.0} dB.";
    }

    /// <summary>The radio as typed (null for none), or a reason it can't be used.</summary>
    (MemberRadio? Radio, string? Problem) ReadMyRadio()
    {
        if (MyRadioBox.SelectedItem is not RadioChoice c || c.Saved == null && c.New == null) return (null, null);
        double? Num(TextBox b) => Read(b);
        var r = new MemberRadio
        {
            Name = MyNameBox.Text.Trim(), Kind = _myRadioKind,
            PowerWatts = Num(MyPowerBox) ?? double.NaN, AntennaGainDbi = Num(MyGainBox) ?? double.NaN,
            FeedLossDb = Num(MyLossBox) ?? double.NaN, SensitivityUv = Num(MySensBox) ?? double.NaN,
            Indoors = MyIndoorsBox.IsChecked == true,
            HeightFeet = MyHeightBox.Text.Trim().Length == 0 ? null : Num(MyHeightBox) ?? double.NaN,
        };
        return (r, r.Problem() is { } p ? "Your radio: " + p : null);
    }

    /// <summary>The repeater receive numbers as typed (null when not a repeater), or a reason they can't be used.</summary>
    (RepeaterReceive? Receive, string? Problem) ReadReceive()
    {
        if (RepOnBox.IsChecked != true) return (null, null);
        var r = new RepeaterReceive
        {
            SensitivityUv = Read(RepSensBox) ?? double.NaN, AntennaGainDbi = Read(RepGainBox) ?? double.NaN,
            FeedLossDb = Read(RepLossBox) ?? double.NaN, NoiseAllowanceDb = Read(RepNoiseBox) ?? double.NaN,
        };
        return (r, r.Problem() is { } p ? "Repeater receiver: " + p : null);
    }

    /// <summary>The receiver as SPLAT! should see it: with the radio's own antenna height, if it has one.</summary>
    static Station WithRadioHeight(Station rx, MemberRadio? radio) => radio?.HeightFeet is not double h ? rx : new Station
    {
        Name = rx.Name, Lat = rx.Lat, Lon = rx.Lon, AntennaHeight = h, HeightUnit = HeightUnit.Feet,
        Source = rx.Source, Updated = rx.Updated, Radio = rx.Radio, Pattern = rx.Pattern, Radios = rx.Radios, Receive = rx.Receive,
    };

    /// <summary>Saves the repeater numbers with the transmitter and the radio with the receiver (replacing one of the same name).</summary>
    string? SaveLinkSettings(Station tx, Station rx, MemberRadio? radio, RepeaterReceive? rec)
    {
        var (beforeRec, beforeRadios) = (tx.Receive, rx.Radios?.ToList());
        bool changed = tx.Receive != rec;
        tx.Receive = rec;
        if (radio != null)
        {
            var list = rx.Radios ?? new List<MemberRadio>();
            int i = list.FindIndex(x => string.Equals(x.Name.Trim(), radio.Name, StringComparison.OrdinalIgnoreCase));
            if (i < 0 && MyRadioBox.SelectedItem is RadioChoice { Saved: { } old }) i = list.IndexOf(old);   // renamed
            if (i >= 0) list[i] = radio.Clone(); else list.Add(radio.Clone());
            rx.Radios = list;
            changed = true;
        }
        if (!changed || _library == null) return null;
        try { _library.Save(); return null; }
        catch (Exception ex) { tx.Receive = beforeRec; rx.Radios = beforeRadios; return "The radio settings couldn't be saved with the stations: " + ex.Message; }
    }

    /// <summary>The talk-out and talk-in lines in the summary, from the report SPLAT! just wrote.</summary>
    void ShowLink(PathResult r)
    {
        SumLinkBox.Visibility = Visibility.Collapsed;
        if (_pathLink is not { } k) return;
        var s = r.Summary;
        var colour = (SolidColorBrush)new BrushConverter().ConvertFrom("#8A8886")!;
        SumLinkBox.Visibility = Visibility.Visible;
        if (ReportLink.Parse(r.ReportText) is not { } rep)
        {
            SumVerdict.Text = $"With your {k.Radio.Name}: no answer";
            SumLinkLines.Text = "SPLAT! gave no signal level for this path (it needs the transmitter's ERP).";
            SumHow.Text = "";
            SumLinkBox.BorderBrush = colour;
            return;
        }
        var link = LinkResult.Compute(rep.ReceivedDbm, rep.TotalLossDb, k.Radio, k.Receive, k.Repeater, $"your {k.Radio.Name}");
        string D(double v) => v.ToString("0.0", CultureInfo.CurrentCulture);
        string Above(double m) => m >= 0 ? $"{D(m)} dB more than it needs" : $"{D(-m)} dB less than it needs";
        var lines = new List<string>
        {
            $"Talk-out: {k.Repeater} at your {k.Radio.Name}: {D(link.OutLevelDbm)} dBm, {Above(link.OutMarginDb)}. {Verdicts.Words(link.OutGrade)}.",
        };
        if (link.InLevelDbm is double inL && link.InMarginDb is double inM)
            lines.Add($"Talk-in: your {k.Radio.Name} at {k.Repeater}: {D(inL)} dBm, {Above(inM)}. {Verdicts.Words(link.InGrade!.Value)}.");
        else
            lines.Add($"Talk-in: needs {k.Repeater}'s receiver numbers (Repeater receiver, above).");
        if (k.Radio.HeightFeet is double h) lines.Add($"With your {k.Radio.Name}'s antenna at {N2(h)} ft{(k.Radio.Indoors ? ", indoors" : "")}.");
        else if (k.Radio.Indoors) lines.Add("Indoors.");
        SumVerdict.Text = link.Both is Verdict v ? $"With your {k.Radio.Name}: {Verdicts.Words(v)}." : $"With your {k.Radio.Name}: {Verdicts.Words(link.OutGrade)} to hear {k.Repeater}.";
        SumLinkLines.Text = string.Join("\n", lines);
        var how = link.Steps.ToList();
        how.Add("Talk-in uses the path loss of SPLAT!'s run from the repeater (its models aren't the same both ways round).");
        if (rep.Pattern) how.Add("The loss includes the repeater's antenna pattern, which works the same way when it receives.");
        SumHow.Text = string.Join("\n", how);
        var worst = link.Both is Verdict b ? b switch
        {
            Verdict.SolidBoth => Grade.Solid, Verdict.ShouldWorkBoth => Grade.ShouldWork, Verdict.Marginal => Grade.Marginal, _ => Grade.No,
        } : link.OutGrade;
        SumLinkBox.BorderBrush = (SolidColorBrush)new BrushConverter().ConvertFrom(worst switch
        {
            Grade.Solid => "#107C10", Grade.ShouldWork => "#5C9E31", Grade.Marginal => "#C8A000", _ => "#D13438",
        })!;
        System.Windows.Automation.AutomationProperties.SetName(SumLinkBox, SumVerdict.Text);
    }

    // ---- Coverage maps: the both-ways map, and reading a signal or power map in a radio's terms ----

    /// <summary>The coverage map now shown (for the readout).</summary>
    JobRecord? _covShown;

    /// <summary>The coverage panel's radio list: none, every radio saved with a station, and the typical radios.</summary>
    void LoadCovRadios()
    {
        var keep = (CovMyRadioBox.SelectedItem as RadioChoice)?.Label;
        var items = new List<RadioChoice> { new("None", null, null) };
        foreach (var s in _library!.Stations.OrderBy(s => s.Name, StringComparer.OrdinalIgnoreCase))
            foreach (var r in s.Radios ?? new()) items.Add(new($"{r.Name} (saved with {s.Name})", r, null));
        items.Add(new("Typical handheld", null, RadioKind.Handheld));
        items.Add(new("Typical mobile (car)", null, RadioKind.Mobile));
        items.Add(new("Typical base station", null, RadioKind.Base));
        CovMyRadioBox.ItemsSource = items;
        CovMyRadioBox.SelectedItem = items.FirstOrDefault(i => i.Label == keep) ?? items.FirstOrDefault(i => i.Saved != null) ?? items[0];
    }

    /// <summary>The radio chosen in the coverage panel, or null for none.</summary>
    MemberRadio? CovRadio() => CovMyRadioBox.SelectedItem is RadioChoice c
        ? c.Saved?.Clone() ?? (c.New is { } k ? MemberRadio.Preset(k) : null) : null;

    void CovMyRadioBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (CovMyRadioHint == null) return;
        var kind = (CoverageKind)Math.Max(0, CovKindBox.SelectedIndex);
        var r = CovRadio();
        var tx = CovTxBox.SelectedItem as Station;
        string hint;
        if (r == null)
            hint = kind == CoverageKind.BothWays
                ? "Choose your radio. Add your own in Analyze a path (Your radio); it's saved with your station."
                : "Optional: choose a radio, and a click on the map also says whether that radio would work there.";
        else
        {
            hint = $"{r.Name}: {N2(r.PowerWatts)} W, antenna {N2(r.AntennaGainDbi)} dBi, feed line {N2(r.FeedLossDb)} dB, receiver {N2(r.SensitivityUv)} µV"
                 + (r.Indoors ? ", indoors" : "")
                 + (r.HeightFeet is double h ? $", antenna at {N2(h)} ft (used instead of the receiver height above)." : ", antenna at the receiver height above.");
            if (r.Kind == RadioKind.Base && r.FeedLossDb == 0) hint += " The typical base station has no feed-line loss here: save your own, with its coax, in Analyze a path.";
            if (tx != null && tx.Receive == null)
                hint += $" Talk-in needs {tx.Name}'s repeater receiver numbers (Analyze a path, Repeater receiver).";
        }
        CovMyRadioHint.Text = hint;
    }

    /// <summary>The both-ways map's own key: one color per verdict, and SPLAT!'s power level where each starts.</summary>
    void ShowVerdictKey(IReadOnlyList<BothWaysMap.Band> bands, JobRecord? rec)
    {
        void Row(Brush fill, string text)
        {
            var row = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 4) };
            row.Children.Add(new Border { Width = 16, Height = 16, Background = fill, BorderBrush = Brushes.Gray, BorderThickness = new Thickness(1), Margin = new Thickness(0, 0, 8, 0) });
            var t = new TextBlock { Text = text, TextWrapping = TextWrapping.Wrap, VerticalAlignment = VerticalAlignment.Center, MaxWidth = 300 };
            System.Windows.Automation.AutomationProperties.SetName(row, text);
            row.Children.Add(t);
            CovVerdictKey.Children.Add(row);
        }
        if (rec?.Coverage?.MyRadio is { } r)
            CovVerdictKey.Children.Add(new TextBlock { Text = $"With {r.Name}{(r.Indoors ? ", indoors" : "")}:", FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 0, 0, 4) });
        foreach (var b in bands)
            Row(new SolidColorBrush(Color.FromRgb(b.R, b.G, b.B)), $"{Verdicts.Words(b.Verdict)} (SPLAT!'s power {b.Level} dBm or more)");
        Row(Brushes.Transparent, $"No color: {Verdicts.Words(Verdict.No).ToLowerInvariant()}");
        CovVerdictKey.Visibility = Visibility.Visible;
    }

    /// <summary>
    /// For a signal or power map with a radio chosen: whether that radio would work at the clicked point,
    /// from the bottom of the map's band there (so never better than the map). Null when it doesn't apply.
    /// </summary>
    string? RadioReadout(double lat, double lon)
    {
        if (_map?.Key is not { } key || _map.BothWays != null || _covShown is not { Coverage: { } c, Radio: { } radio }) return null;
        if (c.Kind is not (CoverageKind.PowerDbm or CoverageKind.FieldStrength)) return null;
        if (CovRadio() is not { } my || _map.PixelAt(lat, lon) is not var (r, g, b)) return null;
        if (key.Lowest(r, g, b, smooth: c.Smooth) is not double low) return null;
        double p = c.Kind == CoverageKind.PowerDbm ? low : LinkMath.FieldToDbm(low, radio.FrequencyMHz);
        var tx = _library?.Stations.FirstOrDefault(s => string.Equals(s.Name.Trim(), _covShown.Transmitter.Trim(), StringComparison.OrdinalIgnoreCase));
        var link = LinkResult.Compute(p, LinkMath.EirpDbm(radio.ErpWatts) - p, my, tx?.Receive, _covShown.Transmitter, my.Name);
        string D(double v) => v.ToString("0", CultureInfo.CurrentCulture);
        // The band's bottom gives the least the margin can be.
        string M(double m) => m >= 0 ? $"at least {D(m)} dB more than it needs" : $"at most {D(-m)} dB short of what it needs";
        string text = $"With {my.Name}: talk-out {M(link.OutMarginDb)} ({Verdicts.Words(link.OutGrade).ToLowerInvariant()} or better)";
        text += link.InMarginDb is double im
            ? $"; talk-in {M(im)} ({Verdicts.Words(link.InGrade!.Value).ToLowerInvariant()} or better)."
            : $"; talk-in needs {_covShown.Transmitter}'s repeater receiver numbers.";
        if (my.HeightFeet is double h && Math.Abs((c.Metric ? h * 0.3048 : h) - c.RxHeight) > 0.5)
            text += $" (The map is for a receiver at {c.RxHeight:0.##} {(c.Metric ? "m" : "ft")}, not {my.Name}'s {N2(h)} ft.)";
        return text;
    }
}
