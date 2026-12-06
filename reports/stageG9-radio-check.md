# Stage G9 report: "Will my radio work?" (2026-12-05)

## What this stage was meant to accomplish
1.0's main feature, planned in `reference/gui-plan.md` on your words "Plan 1.0" and started on "Yes,
start G9". The goal: say whether a member's own radio will work through a repeater from a given place,
both ways, in plain words:
- **talk-out:** the repeater reaching the member (can they hear it?);
- **talk-in:** the member reaching the repeater (can it hear them?).

Decisions G13–G17 were taken as recommended, and you decided G19 during the stage:
- **G13:** four verdict levels;
- **G14:** the radio presets;
- **G15:** a K4HTA station file;
- **G16:** a 0 dB site noise allowance to start;
- **G17:** the both-ways map in 1.0;
- **G19:** talk-in uses the path loss from SPLAT!'s run from the repeater.

## Outcome: built and checked; the review is yours
The app in `gui\publish` has it.

- **In Analyze a path**, with the repeater as the transmitter:
  - **Repeater receiver (for talk-in)**, saved with the repeater: sensitivity, antenna gain, feed line
    plus duplexer, and site noise allowance.
  - **Your radio**, saved with the receiving station under its name. Start from a saved radio or a
    new handheld, mobile or base station, and adjust power, antenna gain, feed-line loss, receiver
    sensitivity, antenna height and indoors.
  - **Work out the coax loss** gives a base station's feed-line loss from the cable type and length at
    the repeater's frequency.
  - After **Analyze**, the summary gets a box:
    - the verdict, for example *"With your Handheld: Solid both ways."*;
    - a line for each direction (level in dBm, and how much more or less than it needs);
    - **How this was worked out**, the arithmetic one line per step, checkable against your own
      numbers.

    The box's border is green, yellow or red.
- **The both-ways coverage map.** In Coverage map, What to show is **Will my radio work? (both
  ways)**, with Your radio set to a saved or typical radio. The map is painted by verdict:
  - solid (dark green);
  - should work (light green);
  - marginal (yellow);
  - hears but can't get in (pink);
  - gets in but won't hear (blue);
  - no color: not expected to work.

  The app's own key replaces SPLAT!'s dBm key. A click on the map gives the verdict there.
- **Other maps in your radio's terms.** On a signal strength or received power map, with Your radio
  chosen, a click also gives talk-out and talk-in at that point as "at least" margins, from the bottom
  of the color band.
- **Station files (G15).** **Share…** saves a station, with its radio settings, antenna pattern,
  repeater receiver and radios, as one `.json` file. **Import…** (renamed from Import .qth…) adds it;
  if a station of that name exists, it asks first and keeps radios you saved with it. The zip gets
  `Stations\K4HTA.json` with the trustee's numbers, and the package script checks it's there.
- **Help:** a new page, "Will my radio work?". Troubleshooting covers all 17 new messages; Getting
  started tells members to import `K4HTA.json`; Path analysis, Coverage maps, Stations and the index
  link to the new page. The README mentions the feature.

## How it stays faithful to SPLAT!
- **No change to SPLAT! or to what it computes.** Everything is arithmetic on SPLAT!'s own report:
  its received power ("Signal power level"), its total path loss (including the antenna pattern, when
  there is one), and the ERP it printed.
- **SPLAT!'s received power is into a 0 dBi antenna** (EIRP less path loss), which I confirmed from
  its source and the golden reports. Two places in the app said otherwise, and both are corrected: the
  coverage help said "a dipole", and the coverage hint now says 0 dBi.
- **The both-ways map is SPLAT!'s own received-power map (`-dbm`)**, painted through a color file the
  app writes beside the job (`<transmitter>.dcf`), so SPLAT! does the painting.
  - Both margins are SPLAT!'s power plus a constant, so each verdict boundary is one power level.
  - SPLAT! rounds each point to a whole dBm before choosing a color, so the app sets each level so
    that a point is **never shown better than it is**. Within about 1 dB of a boundary, it can show one
    band worse.
  - A test simulates SPLAT!'s painting from −150 to −30 dBm in 0.05 dB steps to prove this.
  - Smoothing (`-sc`) is turned off for this map.
- **G19, talk-in loss.** SPLAT!'s models are not reciprocal (`scripts\g9_reciprocity.ps1`, 128
  pairs). With ITWOM the two directions differ by up to 24.6 dB (median 14.9). With Longley-Rice they
  differ by up to 28.9 dB (median 3.2). Talk-in uses the repeater's run, as you decided, and the help
  and the arithmetic say so.

## How it was checked
| Check | Result |
|---|---|
| Unit tests (30 new G9 test methods: arithmetic against hand-worked examples, presets, coax, report parsing, both-ways map levels and SPLAT!'s painting, reading the map back, station files, the K4HTA file) | **379 of 379 pass** |
| Path window test (10 new G9 checks on P01: receiver and handheld saved, the run still Linux golden P01, verdict, both lines, the arithmetic, indoors) | **57 of 57** |
| Coverage window test (9 new G9 checks: refusal without a radio, the map made with its color file, `-dbm` without `-sc`, the verdict key, the click readout) | **58 of 58** with the two real-mouse checks skipped (see the gaps) |
| Stations window test (5 new G9 checks: Share, and importing the club's K4HTA file over a station) | **36 of 36** |
| Help window test | **30 of 30** |
| GUI path and coverage equivalence gates (Linux reference) | **EQUIVALENT**, both |
| Reciprocity record (`tests\results\stageG9-reciprocity.txt`) | 128 pairs, 108 over 0.5 dB, largest 28.94 dB |

**The worked example (P01, K4HTA to KK4DAS, a 5 W handheld with a −5 dBi antenna, at 30 ft):**
- talk-out: −69.9 dBm, 51.1 dB more than it needs;
- talk-in: −80.2 dBm, 40.7 dB more than it needs;
- verdict: solid both ways;
- indoors, each margin is 10 dB less.

The test checks the window against these hand-worked numbers.

**The both-ways map for a typical handheld into K4HTA:** solid from −85 dBm of SPLAT!'s power. By
hand: the talk-in constant is 105.6 dB, and 20 − 105.6 = −85.6, which rounds to −85.

## Findings worth noting
1. **Bugs found by the new tests, fixed:**
   - The arithmetic showed "+-0.0 dB" for a zero feed-line loss.
   - The color file's first line was over 80 characters, the most SPLAT! reads per line.
   - A JSON file without the stations-file marker would have been accepted as a station file.
2. **A sharper readout on signal and power maps** needed the lowest value of a color band, added to
   the color-key reader. It also works with smooth colors, one step lower to stay on the safe side.
3. **On the map, a typical handheld is solid both ways almost everywhere within 20 miles of K4HTA**, by
   ITWOM at 6 ft. That's as optimistic as the model; the help says the margins near a boundary are a
   toss-up.

## Declared coverage gaps
- **The click readouts with the real mouse weren't rechecked at the end.** Another window, "Principal
  X", was on top of the app's map, and Windows didn't let the test bring the app forward. The test's
  clicks went to that window instead: a few clicks between about 10:00 and 10:25 pm. I'm sorry if that
  disturbed what you were doing there.
  - I stopped the mouse tests and added a `-NoMouse` switch to the coverage test for that situation.
  - The both-ways readout passed with the real mouse in an earlier run ("Solid both ways", matching
    SPLAT!'s files).
  - The G5 signal-map readout, and the path test's graph pointing after the last small layout change
    (two labels now wrap), are still to rerun.
- **Not built as a release zip, and not tried in Windows Sandbox.** The zip would still be labeled
  0.9.2. That belongs with the 1.0 release build (decision G18).
- **The coax figures** are typical manufacturers' values I put together. Check them against a cable
  chart you trust.

## Your check (the G9 review)
1. Analyze K4HTA to your station. Under Repeater receiver, tick the box and enter 0.2, 8.15, 3.7 and 0.
   Choose Your radio → New: handheld, and click Analyze. Read the box, and open How this was
   worked out.
2. Coverage map → Will my radio work? (both ways), Typical handheld, 20 mi, Run. Click around it.
3. Select K4HTA, click Share…, then Import… `packaging\stations\K4HTA.json` (in the zip it will be
   `Stations\K4HTA.json`).
4. Read the help page "Will my radio work?" with a member's eyes.

## Files added or changed
- **New:**
  - `gui/SplatWin.Core/LinkCheck.cs`, `gui/SplatWin.App/MainWindow.Radio.cs`;
  - `gui/SplatWin.App/help/radio-check.html`, `gui/SplatWin.Tests/G9Tests.cs`;
  - `packaging/stations/K4HTA.json`;
  - `scripts/g9_reciprocity.ps1`, `tests/results/stageG9-reciprocity.txt`.
- **Changed:**
  - `CoverageJob.cs`: the both-ways kind and its color file;
  - `ColourKey.cs`: the lowest value of a color;
  - `Stations.cs`: radios, the receiver, station files;
  - `HelpLibrary.cs`;
  - `MainWindow.xaml(.cs)`, `MainWindow.Path.cs`, `MainWindow.Coverage.cs`, `MainWindow.Stations.cs`,
    `MapLoader.cs`;
  - the help pages and README;
  - `make_package.ps1`;
  - the path, coverage and stations window tests;
  - `reference/gui-plan.md`.
