# Golden outputs

`linux\` (Stage 1 suite) and `linux-g5\` (Stage G5 cases) are SPLAT! 1.4.2 outputs from the Linux
reference build in the `splat-ref` WSL distro. The Windows build must reproduce them
(`scripts\compare_outputs.py`, `scripts\gui_path_equiv.ps1`, `scripts\gui_coverage_equiv.ps1`).

## FIX F1 (2026-11-25): one deliberate change to upstream

Upstream `ElevationAngle()` applied the Law of Cosines with the distance along the ground where the
straight-line distance belongs. It overstated angles near an antenna, and returned NaN when a
point was closer than about the height difference (seen as `-nan(ind)` in a member's elevation
graph, 237 ft from K4HTA's 240 ft tower). This port computes the angle exactly (see the comment in
`src\splat.cpp`). Owner approved, 2026-11-25.

So that "matches Linux" still means something, the reference was rebuilt on Linux from the
unmodified upstream source plus **only** that function (`scripts\linux-ref\linux_f1.sh`), and the
whole suite was run again. Against the unmodified upstream run, 12 of 128 files differ, all of
them elevation-angle values:

| Case | File | Change |
|---|---|---|
| P03, P04, M06, P10 | `*-to-Legion_Hall.txt` | "Depression angle to Legion_Hall" -0.6317 -> -0.6316 degrees |
| P03 | `profile.gp`, `curvature.gp`, `splat.gp` | height graph: a few hundredths of a foot; y ranges |
| P04 | `profile.gp`, `curvature.gp`, `clutter.gp` | normalized height graph: the same |
| P03, P04 | `height.png`, `normheight.png` | the pictures of those graphs (not tracked here) |

Every coverage map, KML, terrain file and exit code is unchanged. The files above were copied from
the F1 run into `linux\` and `linux-g5\` (the binary path in `cmd.log` aside). The full F1 runs are
in `data\golden-linux-f1` and `data\golden-linux-g5-f1`; the unmodified-upstream runs stay in
`data\golden-linux` and `data\golden-linux-g5`, and in git history before this change.
