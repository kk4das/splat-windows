# Contributing to SPLAT! for Windows

This repository is the maintained home of **SPLAT!**, KD2BD's RF signal propagation, loss and
terrain analysis tool, and of the SPLAT! for Windows app built on it. The repository SPLAT! 1.4.2
came from (`jmcmellen/splat`) is archived, so bug reports, fixes and new work for SPLAT! itself
come here. Thank you for helping.

## Reporting a problem

Open an [issue](https://github.com/kk4das/splat-windows/issues) and say:

- the version (the app's **Help > About SPLAT! for Windows**, or the release zip's name), and Windows or Linux;
- what you did, what you expected, and what you got;
- for a wrong or surprising answer: the run's job folder from `Documents\SPLAT\Jobs` (zip it and
  attach it; it holds SPLAT!'s own input and output files and `run-again.cmd`), or the SPLAT!
  command line, the station files and the area the terrain covers;
- for an app problem: a screenshot helps.

If you've checked it against what happens on the air, say so: real-world reports are what find
the model's limits.

## The one rule for the engine: Linux and Windows give the same answers

The engine is the C/C++ code in `src/` (`splat.cpp`, `itwom3.0.cpp`, `utils/`). It must keep
**building on both Linux and Windows and giving the same answers on both**. That's how anyone can
check a result: the same command on either system gives the same report, byte for byte (Windows
reports have CR-LF line endings; the content is identical), and the same maps.

- **Keep changes small and reviewable.** No reformatting or rewrites for their own sake: `git diff
  upstream-1.4.2 -- src/` must stay a readable list of everything changed since SPLAT! 1.4.2.
- **Mark every change in the code** with a comment that says why:
  - `/* WIN32PORT: ... */` for a change that only Windows needs;
  - `/* SPLATWIN FIX Fn: ... */` for a bug fix, `/* SPLATWIN CHANGE Cn: ... */` for new behavior
    (the maintainer assigns the number).
- **If a change moves any answer** (a number in a report, a pixel in a map), say so in the pull
  request: which answers, by how much, and why the new one is right. The maintainer rebuilds the
  Linux reference results with the change and checks every file that differs, as was done for
  FIX F1 (`tests/golden/README.md`).
- **If it shouldn't move any answer,** it must not. The checks below find out.
- Keep options and file formats compatible with SPLAT! 1.4.2: existing command lines and files must
  still work.

### Building and checking

- **Windows:** `.\build.ps1` (MSYS2 UCRT64 at `C:\msys64`). Then `scripts\run_cases.py` and
  `scripts\compare_outputs.py --last-digit` compare it with the Linux reference results; they must
  say **EQUIVALENT**.
- **Linux:** `src/` builds with SPLAT!'s own `configure` and `build` scripts.
  `scripts/linux-ref/linux_repo.sh` builds it that way and compares its results with the Linux
  reference, file by file.

The test terrain and the full reference runs are large and aren't in the repository, so if you
can't run every check, build on the systems you have and say what you ran. The maintainer runs the
rest before merging.

## The app

The app is C#/.NET 10 WPF in `gui/`. `gui\build-gui.ps1 test` builds it and runs the unit tests;
`scripts\gui_*_uitest.ps1` are the window tests (they run against `gui\publish\SplatForWindows.exe`,
made by `gui\build-gui.ps1 publish`). Help pages are in `gui/SplatWin.App/help/`: if you change what
a screen does, change its help page too. Text the user sees is plain, short and in American English.

## Pull requests

- One problem per pull request, with a short description of what changed and why.
- Say what you built and ran (see above).
- By contributing you agree your work is released under the **GNU General Public License, version
  2**, like the rest of SPLAT! ([`src/COPYING`](src/COPYING)).
- Pull requests are reviewed by the maintainer, KK4DAS, who decides what's merged.
