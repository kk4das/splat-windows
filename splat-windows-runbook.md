# SPLAT! for Windows — Runbook

A native Windows build of **SPLAT!** (KD2BD's terrestrial RF path and terrain analysis tool, v1.4.2),
ported from the Linux source at `https://github.com/jmcmellen/splat`. The result is a set of `.exe`
files (`splat`, `splat-hd`, `srtm2sdf`, `srtm2sdf-hd`, `citydecoder`, `bearing`, `usgs2sdf`) that run
from PowerShell or `cmd` and **produce the same answers as the Linux build** for the same inputs.

> **Why this project (the real objectives — shapes every decision):**
> 1. **Run SPLAT! on Windows without a Linux box or VM**: point-to-point path reports, terrain and
>    path-loss plots, and coverage maps (PPM/KML) for the club's and the owner's stations.
> 2. **Hands-on practice with semi-autonomous agent development**, in the same working style as the
>    Flex Radio and data-analysis projects (owner directs, Code builds, human-in-the-loop gates).
>
> **Working style:** owner directs and judges; Code writes, runs, verifies, and commits. The owner does
> not want to hand-write code or scripts. Every stage opens with a **plain-language statement of what
> it will accomplish**, then the evidence. Meta-observations (where the agent needed catching, where
> the upstream docs are wrong or out of date) are first-class outputs.

> **OPERATING GUARDRAILS (owner-set; bind every stage and every session).** Carried over from the
> Flex Radio runbook.
>
> 1. **No autonomous stage advancement.** Finishing a stage means producing its report and
>    **halting for owner review.** Crossing a gate is always the owner's call.
> 2. **No autonomous scope decisions.** Code may *recommend* deferring or dropping something, with
>    reasons. Only the owner defers, and a deferral isn't real until it is recorded here.
> 3. **Toolchain verified at both ends of every stage.** Prove each tool on real output (a compiled
>    `.exe` that runs and prints its banner, a real SDF file, a real plot), not an exit code. A broken
>    toolchain means halt and escalate. It never means proceed anyway.
> 4. **Bounded attempts, then escalate (the anti-thrash rule).** On a blocker, make at most **2–3
>    distinct** attempts, each testing a different hypothesis. If attempts stop producing new
>    information, stop and report what was tried, what each attempt showed, and the current best
>    hypothesis.
> 5. **Churn is a diagnostic signal.** If attempts repeat without converging (for example, chasing
>    floating-point diffs by flipping compiler flags), question the approach, not just the parameters.
> 6. **A "matches Linux" result is only as good as the comparison's coverage.** Every equivalence
>    check must be shown to **fire**: before trusting "Windows output = Linux output", prove the
>    compare script reports a mismatch when one really exists (a deliberately altered report line, a
>    changed pixel, a shifted elevation). Untested checks are not checks.

> **PROJECT-SPECIFIC HARD CONSTRAINTS (owner-set).**
> - **Port, don't rewrite.** The goal is the same program on a new OS. Every source change must be
>   needed for Windows, kept as small as possible, and marked in the code with a
>   `/* WIN32PORT: <why> */` comment. Behaviour changes (new options, new formats, "improvements")
>   need owner approval and are recorded here as such.
> - **Upstream is preserved verbatim.** The first commit is the unmodified upstream tree (commit
>   `08f06f5`, 2015-08-18). Every port change is a later, reviewable commit, so `git diff upstream`
>   always shows exactly what the port changed.
> - **The Linux build is the oracle.** "Correct" means "matches unmodified SPLAT! 1.4.2 built on
>   Linux for the same inputs", within a tolerance the owner ratifies (Stage 3). It does not mean
>   "looks plausible".
> - **UPDATED 2026-12-08 (D14): this repository is now SPLAT!'s maintained home.** The original
>   repository (`jmcmellen/splat`) is being archived, read-only, by its owner. From here on:
>   - **Engine changes are allowed** when they're needed (bug fixes, owner-approved features), as
>     long as the engine **still builds and gives the same answers on Linux and Windows**. The two
>     bullets above still hold in spirit: changes stay small and reviewable, nothing is rewritten
>     for its own sake, and `git diff upstream-1.4.2 -- src/` still shows everything changed.
>   - **Marking:** `WIN32PORT` for Windows-only port changes; `SPLATWIN FIX Fn` (or
>     `SPLATWIN CHANGE Cn` for a new feature) for deliberate engine changes, as FIX F1 did.
>   - **The oracle is this repository's own engine built on Linux** (`scripts/linux-ref/linux_repo.sh`
>     in `splat-ref`). Windows must match it, as before. A change that moves any answer is
>     deliberate: the Linux run lists every file that differs from the previous reference, the
>     owner approves the differences, the Linux reference is rebuilt and the goldens updated (as
>     FIX F1 did in `tests/golden/README.md`).
>   - **Bug reports and pull requests are taken here**, on GitHub. Nothing is sent upstream any more.
>     A contributor's pull request is held to the same checks before it's merged
>     (`CONTRIBUTING.md`), and merging is always the owner's call.
> - **Don't break existing environments.** Do not install into or modify the system Python
>   (`C:\Users\dsoul\AppData\Local\Programs\Python\Python310`), the `E:\work\*-venv` venvs, Java, the
>   .NET runtime, Docker, or the existing **Debian** WSL distro. Any new global install (MSYS2, Visual
>   Studio Build Tools, gnuplot, a new WSL distro) needs **explicit owner approval first**, and is
>   recorded in §Environment notes with its location and how to remove it.
> - **Nothing on the system PATH without approval.** Build tools are invoked by full path from the
>   project's scripts. The finished SPLAT! binaries live in the project's `dist\` folder until the
>   owner decides where they go.
> - **GPLv2 compliance.** SPLAT! and ITWOM 3.0 are GPLv2. Any copy of the Windows binaries given to
>   anyone else ships with `COPYING` and the matching source (or a written offer). The original
>   authorship and copyright headers are never removed.
> - **Code does not type passwords.** If a terrain-data site (NASA Earthdata, USGS EarthExplorer)
>   needs a login, the owner signs in in the browser. Downloaded terrain tiles are data, not code.
> - **Terrain data and large outputs stay out of git.** `data\` (HGT/SDF tiles) and `work\` (run
>   outputs) are git-ignored. Small, redistributable golden fixtures are the exception (Stage 1).

---

## Environment notes (this machine, surveyed 2026-11-21)

| Tool | Location / version | Use here |
|---|---|---|
| C/C++ compiler | Before Stage 0: **none** (no gcc, clang, MSVC, or Visual Studio). **Installed 2026-11-21 (D1): MSYS2 at `C:\msys64`**, UCRT64 GCC 16.2.0, binutils 2.47, bzip2 1.0.8, zlib 1.4 (static libs). 895 MB. **Not on any PATH.** | Call it by full path: `C:\msys64\ucrt64\bin\g++.exe`. Remove with `winget uninstall MSYS2.MSYS2`. The first `pacman -Syu` kills its own shell (exit 1, no output). That's normal; run it again. |
| Git line endings | **System-wide `core.autocrlf=true`** (Git for Windows default) | This repo sets `core.autocrlf=false` locally. Any git command run *outside* this repo (for example `git archive` from another clone) converts to CRLF. Stage 0 caught this corrupting the first import. |
| make / CMake / Ninja | not installed | Not needed for the recommended path (a PowerShell build script calls the compiler directly, like upstream's `build` shell script). |
| Git | 2.34.0 (`C:\Program Files\Git`), global identity `kk4das` | Local repo. Git's `mingw64\bin` has a `bzip2.exe` **tool**, but no compiler, headers, or `libbz2` to link against. |
| Python | 3.10.6 (system), `py` launcher | Allowed for the compare/test scripts, in a project `.venv\` only. Never `pip install` into the system Python. |
| VS Code | 1.146.0 (`%LOCALAPPDATA%\Programs\Microsoft VS Code`), with the C/C++ extension pack (`ms-vscode.cpptools`), CMake Tools, and Remote-WSL | Optional editor/debugger for the port. It's an editor, not a compiler, and works with MSYS2 UCRT64 GCC: point IntelliSense at `C:\msys64\ucrt64\bin\g++.exe` (mode `windows-gcc-x64`) and debug with MSYS2's `gdb`. Remote-WSL can open the Linux reference tree. A tracked `.vscode/` config is optional; the build never depends on VS Code. |
| winget | present | Proposed installer for MSYS2 (with approval). |
| WSL | `Debian` (stopped, default), `docker-desktop` (stopped). **Added 2026-11-21: `splat-ref`** (Debian 13.5, `%LOCALAPPDATA%\wsl\{ebb27f84-3027-43a7-b551-44aade80d4a1}`, 2.86 GB) with g++ 14.2, libbz2-dev 1.0.8, gnuplot 6.0.2; upstream built in `/opt/splat`, reference runs in `/opt/ref` | The Linux oracle. **Never modify the existing `Debian`.** Run work in `splat-ref` as script files (`wsl -d splat-ref -u root -- bash /mnt/c/.../x.sh`); `bash -c` strings through `wsl.exe` get mangled. A harmless "Failed to detect nested virtualization" warning prints on every call. Remove with `wsl --unregister splat-ref`. |
| gnuplot | **Installed 2026-11-22 (D8): MSYS2 `mingw-w64-ucrt-x86_64-gnuplot` 6.0.6** (about 1 GB with its GUI dependencies, inside `C:\msys64`; not on PATH) | `dist\gnuplot.cmd` (written by `build.ps1`) points SPLAT! at it; put `dist\` on PATH for the session. fontconfig's install hook warns "failed to write cache"; that's harmless (a per-user cache exists). |
| .NET SDK (GUI) | **10.0.404, installed 2026-11-22 for G0** (owner: "start G0") at `D:\ClaudeAI\tools\dotnet10` (775 MB), via Microsoft's signed `dotnet-install.ps1`, **not on PATH**, no admin | Used only through `gui\build-gui.ps1`, which turns off .NET telemetry and puts the NuGet cache at `D:\ClaudeAI\tools\nuget-packages` (439 MB). Kept off C:, which has only about 23 GB free. A .NET 6 runtime at `C:\Program Files\dotnet` was there before and is untouched. |
| WebView2 runtime | 157 (part of Windows 11) | The GUI's map view. |
| Google Earth Pro | installed by the owner, `C:\Program Files\Google\Google Earth Pro\client\googleearth.exe` | The GUI's "Open in Google Earth Pro" button. |
| Image viewer for PPM | none needed (D9) | `scripts\ppm2png.ps1` converts maps to PNG with .NET, plus a Google Earth `*-png.kml` (Pro) and `.kmz` (web). Google Earth Pro installed by the owner 2026-11-22; both it and Google Earth on the web are used. |
| Hardware | Ryzen 9 5950X (16C/32T), 64 GB RAM | Enough for the largest SPLAT! HD build (8×8°, about 3.3 GB). |

**Claude-app PATH caveat (inherited lesson):** the desktop app captures PATH at launch. If a newly
installed tool "isn't found," relaunch the app or use the full path. The build script always uses full
paths for this reason.

### Version control & runbook handling (git)
Same rules as the Flex Radio project:
- **Git versions how the project works** (port source, scripts, runbook, reports, prompts, small
  golden fixtures). It never versions terrain data, run outputs, or build products (see `.gitignore`).
- **Code owns all git operations.** The owner asks for outcomes in plain English ("undo the last
  change", "what changed in Stage 2", "show me everything the port changed from upstream"). Commit at
  each gate and after each verified change.
- **Tag `upstream-1.4.2`** on the verbatim import commit. `git diff upstream-1.4.2 -- src/` is the
  complete port patch at any time.
- **Remote: https://github.com/kk4das/splat-windows** (D6), the maintained home of SPLAT! (D14).
  Issues and pull requests are taken there; nothing is sent upstream.
- **The committed on-disk runbook is canonical.** Make edits as targeted insertions or replacements,
  never a whole-file paste-over.
- **Reports are immutable records; the runbook is the mutable head.** A stage report says what was
  known when it ran. Corrections and ratifications go here.
- **Prompts live in `prompts/`** and are committed.

### Repository layout (proposed)
```
splat-windows-runbook.md   ← this file (canonical, mutable head)
README.md                  ← short how-to-use for whoever runs the Windows build
src/                       ← SPLAT! source: upstream import, then port commits
  splat.cpp itwom3.0.cpp fontdata.h utils/*.c docs/ sample_data/ (upstream layout kept)
  win32/                   ← small port helpers (compat shim header), if needed
build.ps1                  ← replaces configure + build: picks MAXPAGES, compiles all exes
scripts/                   ← verify_toolchain.ps1, compare_outputs.py, data helpers (postdownload.ps1)
tests/golden/              ← Linux-reference outputs for the sample cases (small, tracked)
tests/cases/               ← the test-case definitions (QTH/LRP files + command lines)
reference/                 ← port-assessment.md and other notes (tracked)
prompts/                   ← Code-session prompts (tracked)
reports/                   ← stage reports (immutable once written)
data/  work/  build/  dist/  ← terrain tiles, run outputs, objects, finished exes (ignored)
```

---

## Research summary — what SPLAT! is and what the port must change

Full findings, with file and line references, are in `reference/port-assessment.md`. In short:

- **Size and shape:** about 12,000 lines in three files: `splat.cpp` (8,838 lines, one `main`),
  `itwom3.0.cpp` (2,863 lines, the ITM/ITWOM propagation models, pure maths), and `fontdata.h`. Plus
  five small C utilities in `utils/`. It is a **command-line program**: no GUI, no threads, no
  network. That makes a native port very tractable.
- **Dependencies:** the C/C++ standard library, `libbz2` (reads `.sdf.bz2` terrain files), and `zlib`
  (only for the `fontdata` utility). It calls **gnuplot** as an external program for graphs.
- **How it is built on Linux:** `configure` asks two questions (maximum analysis region for standard
  and HD mode) and writes `#define MAXPAGES` into `splat.h`. `build` compiles `splat` and `splat-hd`
  with `g++ -O2 -ffast-math -march=x86-64 -mcmodel=medium`. These are bash scripts and won't run on
  Windows as-is.

### Things that will break on Windows (ranked)

| # | Problem | Why it matters | Planned fix |
|---|---|---|---|
| P1 | **SDF terrain filenames contain colons** (`40:41:74:75.sdf`, `…-hd.sdf`). Windows forbids `:` in filenames. | `srtm2sdf` can't write them and `splat` can't open them. **Nothing works without this fix.** | Use a Windows-legal separator in the names that are written and opened (decision D3), and keep the parsing tolerant. Provide a rename script for SDF files made on Linux. |
| P2 | **The terrain grid is one huge static array** (`dem[MAXPAGES]`, about 52 MB per page in HD mode; 3.3 GB at 8×8° HD). Linux uses `-mcmodel=medium`, which doesn't exist on Windows. Windows `.exe` images can't hold static data over about 2 GB. | Large HD builds won't link. | Allocate `dem` (and the big `path` arrays) on the heap at start-up. Same memory, same indexing, no behaviour change. |
| P3 | **`srtm2sdf` reads `.hgt` with `open(..., O_RDONLY)`**, which is *text mode* on Windows. | Bytes `0x1A` and `0x0D 0x0A` in the binary elevation data get mangled. **Silent wrong terrain**, the worst kind of bug. | Add `O_BINARY`. Guardrail 6 test: a tile whose data contains those byte values must convert identically to Linux. |
| P4 | **`$HOME/.splat_path`**: `HOME` is usually unset on Windows, so `getenv` returns NULL and is passed to `snprintf("%s")`. | A crash or garbage path on every run that doesn't use `-d`. | Fall back to `%USERPROFILE%` when `HOME` is unset (location decision D4). |
| P5 | **Temp file `/tmp/XXXXXX` via `mkstemp`** (the `-udt` user-terrain option). | `/tmp` doesn't exist; `mkstemp` isn't in MSVC. | Use the Windows temp directory. |
| P6 | **`srtm2sdf-hd` is a symlink**; the program picks HD mode from its own name (`argv[0]`). | Symlinks need admin or Developer Mode on Windows. | Build a second `.exe` named `srtm2sdf-hd.exe` (a copy). The name check still works; no code change. |
| P7 | **Shell scripts** (`configure`, `build`, `install`, `utils/build`, `utils/postdownload`). | Bash-only. | `build.ps1` replaces `configure`+`build`. `postdownload` becomes `postdownload.ps1` (it only decompresses and reblocks a file). There's no `install` step until D10 decides where binaries go. |
| P8 | **Graphs call `system("gnuplot splat.gp")`.** | Needs gnuplot on PATH, and the PNG terminal must exist in the Windows gnuplot build. | Install gnuplot (D8). Probably no code change. Verify each graph type renders. |
| P9 | **Text vs binary mode** in a few `fopen` calls (for example `usgs2sdf` writes SDF with `"w"`, giving CRLF line endings). | Output files differ from Linux byte-for-byte, though SPLAT! may still read them fine. | Use binary mode where Linux and Windows files should be identical; prove it with the compare script. |
| P11 | *(found in Stage 2)* **`srtm2sdf` finds the tile name after the last `/` only.** | A full Windows path (`C:\data\N38W078.hgt`) is rejected as "not a valid .hgt filename". | On Windows, use the last `\` or `/`. Fixed (`237b0e3`). |
| P12 | *(found in Stage 2)* **Stack overflow:** `LoadPAT()` keeps about 1.5 MB of local arrays; the Windows default stack is 1 MB (Linux 8 MB). | `splat.exe` crashes (`0xC00000FD`) on every run. | Link with `-Wl,--stack,8388608` (no source change). Fixed (`7392ee5`). |
| P10 | **`-ffast-math` + a different maths library** (MinGW/UCRT `libm` vs glibc). | Path-loss numbers may differ from Linux in the last digits. | Measure in Stage 3; the owner ratifies a tolerance (for example ±0.01 dB in reports, ≤0.1% of map pixels differing by one colour band). No flag-chasing (Guardrail 5). |

What does **not** need to change: the propagation models (`itwom3.0.cpp` is portable C++; it even
notes that "Windows dll-isms" were removed upstream), the PPM/KML/report writers (already binary
mode), the command-line options, and the file formats (QTH, LRP, AZ/EL, SCF/DCF/LCF, city and
boundary files).

---

## Recommended toolchain (owner decision D1)

**Recommended: MSYS2 with the UCRT64 environment (GCC/MinGW-w64).**
- It is the same compiler family as the Linux build, so the source changes stay minimal and
  `-O2 -ffast-math` keep their meaning.
- `bzip2`, `zlib`, and **gnuplot** all come from its package manager (`pacman`), so one install
  covers every dependency.
- With `-static` the finished `.exe` files need **no DLLs**, so they can be copied to any Windows 10/11
  PC (for example, a club member's) and just run.
- It's self-contained in `C:\msys64` (about 1–2 GB), doesn't touch the system PATH unless asked, and
  uninstalls cleanly. Install: `winget install MSYS2.MSYS2`, then
  `pacman -S mingw-w64-ucrt-x86_64-gcc mingw-w64-ucrt-x86_64-bzip2 mingw-w64-ucrt-x86_64-zlib`
  (and `…-gnuplot` if D8 chooses it).

**Alternative: Visual Studio 2022 Build Tools (MSVC) + vcpkg + CMake.** It's the "most native"
option and you'd want it for a later Windows GUI. But it is a 6–8 GB install, needs more source
changes (`unistd.h`, `rint`, `snprintf` quirks, `mkstemp`), and it introduces a second compiler whose
floating-point differences from Linux are larger. Recommended only as an optional Stage 6.

**For the Linux reference (decision D2): a new, disposable WSL distro** (for example a second Debian
imported as `splat-ref`), so the existing `Debian` distro is untouched. Install `g++ libbz2-dev`
there, build **unmodified** upstream, and generate the golden outputs. Remove the distro when the
project ends (`wsl --unregister splat-ref`).

---

## Plan — stages and gates (each ends in a report + HALT for owner review)

### Stage 0 — Scaffold & toolchain (DONE 2026-11-21; owner approved)
*Plain language:* set up the project, bring in the original SPLAT! source untouched, install the
compiler, and prove it can build a trivial Windows program, without touching anything else on the PC.
- `git init`; commit the **verbatim upstream tree** into `src/`; tag `upstream-1.4.2`. Record the
  upstream commit hash and URL in the report.
- Install the approved toolchain (D1). Record its location, version, and uninstall steps here.
- `scripts/verify_toolchain.ps1`: proves the compiler compiles and runs a hello-world, **links against
  `libbz2` and `zlib` statically** (a test program that compresses and decompresses a buffer), and that
  the resulting `.exe` has no unexpected DLL dependencies (checked with `objdump -p`).
- **Detector-fires tests:** wrong compiler path → FAIL; missing `bzlib.h` → FAIL; a dynamically linked
  test `.exe` → flagged by the DLL check.
- **Gate:** report with real output; system Python and the existing WSL distros are unchanged.

### Stage 1 — Linux reference baseline (the oracle) (DONE 2026-11-21; owner approved)
*Plain language:* build the original program on Linux and record exactly what it outputs, so we have
something objective to compare the Windows version against.
- In the reference WSL distro (D2), build **unmodified** upstream with its own `configure`/`build`
  (standard 3×3°, HD 1×1°; more if D5 asks).
- Get real terrain: at least **two SRTM tiles** (SRTM-3 for standard mode, SRTM-1 for HD) covering a
  real path the owner cares about (D7, for example the club's station to a member's QTH), plus the
  bundled `sample_data/wnju-dt` site.
- Define **8–12 test cases** in `tests/cases/` covering: `srtm2sdf` and `srtm2sdf-hd` conversion,
  a point-to-point report (`-t -r`), ITM vs ITWOM (`-olditm`), each graph type (`-p -e -h -H -l`),
  LOS coverage (`-c`), path loss (`-L`) with `-dbm`, `-kml` and `-geo` output, `-ano` alphanumeric
  output, metric mode, and `-udt` user terrain.
- Run them on Linux and save the outputs to `tests/golden/` (small, redistributable ones are tracked;
  large maps are stored as checksums plus a downscaled copy).
- **Gate:** report listing each case, its command line, and its golden outputs; owner confirms the
  case list covers how they'll actually use SPLAT!.

### Stage 2 — Minimum native port (make it compile and run) (DONE 2026-11-22; owner approved)
*Plain language:* make the smallest set of changes that lets every SPLAT! program build and run on
Windows.
- `build.ps1`: replaces `configure` + `build`. Takes `-StdPages 9 -HdPages 1` (or the D5 choices),
  writes `splat.h`, and compiles `splat.exe`, `splat-hd.exe`, and all utilities into `dist\` with
  upstream's optimisation flags (minus `-mcmodel=medium`, plus `-static`).
- Fix P1–P7 and P9, **one commit per problem**, each with `WIN32PORT` comments and a one-paragraph
  "why" in the commit message.
- Smoke test: every `.exe` prints its usage banner; `srtm2sdf` converts a real tile; `splat` loads it
  and writes a point-to-point report.
- **Gate:** report with the full port diff stat (`git diff --stat upstream-1.4.2`), the smoke-test
  output, and anything that surprised us.

### Stage 3 — Equivalence with Linux (prove it's the same program) (DONE 2026-11-22; owner approved)
*Plain language:* run every test case on Windows and show the answers match the Linux originals.
- `scripts/compare_outputs.py` (project `.venv`): text reports compared line-by-line with numeric
  tolerance; SDF files compared value-by-value; PPM maps compared pixel-by-pixel (count and location
  of differing pixels); KML/GEO compared structurally.
- **Detector-fires tests (Guardrail 6):** feed the comparer a deliberately altered report (one dB
  value changed), a PPM with 10 changed pixels, and an SDF with one changed elevation. Each must be
  reported as a mismatch.
- Measure floating-point differences (P10). If any exist, report their size and location. **The
  owner ratifies the tolerance**; Code doesn't pick one silently.
- **Gate:** a pass/fail table for every case, and the ratified tolerance recorded here.

### Stage 4 — Graphs, data pipeline, and helpers (DONE 2026-11-22; owner's end-to-end run done, with fixes; formal approval pending)
*Plain language:* make the everyday workflow work end-to-end on Windows: get terrain, convert it,
make plots.
- Install and verify gnuplot (D8); render every graph type on Windows and compare it visually to
  Linux's (owner eyeballs both side by side).
- `scripts/get_terrain.ps1` (optional, D7): given a lat/lon box, lists the needed SRTM tiles, and after
  the owner downloads them, unzips them and runs `srtm2sdf` into `data\sdf\`.
- `postdownload.ps1` replaces the bash `postdownload` (for old USGS DEM files; may be deferred if the
  owner never uses USGS DEM data).
- Image viewing (D9): document a free PPM viewer, or (owner approval needed, since it's a new feature)
  add a post-step that converts PPM to PNG.
- **Gate:** owner runs one real job end to end from the README instructions alone.

### Stage 5 — Packaging & hand-off (needs D10; the GUI plan proposes folding it into G7, formerly G6)
*Plain language:* produce a zip someone else can unpack and use.
- `dist\splat-1.4.2-win64.zip`: all `.exe`s, the English docs (text and PDF), sample data,
  `COPYING`, a Windows `README`, and the port's source (GPL).
- Test the zip on a clean account or PC: unzip, run the sample case, get the golden answer. No
  compiler or MSYS2 present.
- Decide where the binaries live on this PC (D10) and whether to add them to PATH (owner's call).
- **Gate:** clean-machine test report; README reviewed by the owner.

### Stage 6 — (optional, owner's call)
- MSVC/CMake build as a second toolchain cross-check.
- Runtime-selectable analysis region (heap allocation from P2 makes this easy) instead of separate
  compile-time builds.
- Multi-threading of coverage maps (the 5950X has 32 threads, and coverage runs are slow), **verified
  against golden output**.
- ~~A simple GUI or PowerShell front end.~~ Superseded by the GUI stages below.

### Stages G0–G7 — GUI front end (G0, G1 passed 2026-11-22; G2 passed 2026-11-22; G3 passed 2026-11-22; G4 passed 2026-11-23; G5 passed 2026-11-23; G6 passed 2026-11-24; G7 next)
*Plain language:* a normal Windows program, with no command line. Stations are located by call
sign (QRZ.com, or free callook.info for US calls), Maidenhead grid, coordinates or a map click. The
coverage map is shown in the window, with a button that opens it in Google Earth Pro.
- **Full plan, research and decisions: `reference/gui-plan.md`.** The GUI drives the verified
  `splat.exe` unchanged, so equivalence with Linux still holds.
- G0 spike (map overlay) → G1 stations → G2 QRZ → G3 path → G4 coverage → G5 Google Earth and polish
  → G6 help and getting started (added 2026-11-23) → G7 packaging (absorbs Stage 5; was G6).
- **Decided 2026-11-22:** G1 C#/.NET 10 WPF · G2 streets + terrain, no satellite · G3 QRZ subscriber
  · G4 app draws graphs · G5 club members too (settles **D10**) · G6 GUI first, Stage 5 → G6 · G7 GPLv2
  · G8 "SPLAT! for Windows".
- **Needs before G0:** approval to install the .NET 10 SDK (not on this PC), and an explicit "start
  Stage G0".
- **G0 approved** (owner, 2026-11-22: "Lines up, start G1"), which was also the go-ahead for G1.
- **GUI checks, every stage:** `gui\build-gui.ps1 test` (unit tests) and
  `scripts\gui_stations_uitest.ps1 -App gui\publish\SplatForWindows.exe -Work work\g1-uitest`
  (drives the real window with UI Automation, using its own stations file).
  Also, from G2, `scripts\gui_qrz_uitest.ps1 -App gui\publish\SplatForWindows.exe -Work work\g2-uitest`
  (QRZ sign-in and lookup against a stand-in on localhost, with a throwaway credential entry).
  From G3, `scripts\gui_path_uitest.ps1 -App gui\publish\SplatForWindows.exe -Work work\g3-uitest`
  (path analysis in the real window, on the test sites and `data\sdf3`) and the gate,
  `scripts\gui_path_equiv.ps1 -App gui\publish\SplatForWindows.exe -Work work\g3-equiv`
  (the app's own path jobs against the Linux goldens, via `compare_outputs.py`; must say EQUIVALENT).
  Every UI test passes a throwaway `--qrz-credential`, so none uses the owner's real QRZ sign-in.
  From G4, `scripts\gui_coverage_uitest.ps1 -App gui\publish\SplatForWindows.exe -Work work\g4-uitest`
  and `scripts\gui_coverage_equiv.ps1 -App gui\publish\SplatForWindows.exe -Work work\g4-equiv`
  (coverage from an empty terrain folder against the Linux goldens; must say EQUIVALENT). Both use
  `scripts\fake_terrain.ps1`, a localhost stand-in for the terrain sources, so tests never download.
  From G5, both gate scripts also run the G5 cases (P06, P07, P09, P10; M09, M10) against
  `tests\golden\linux-g5` and `data\golden-linux-g5` (made by `scripts\linux-ref\run_g5.sh` from
  `tests\cases\cases-g5.json`). The port itself on those cases:
  `python scripts\run_cases.py --bin dist --work work\g5-port --cases tests\cases\cases-g5.json --inputs tests\cases\inputs --hgt3 data\hgt3 --hgt1 data\hgt1`
  then `compare_outputs.py --linux data\golden-linux-g5 --windows work\g5-port --cases tests\cases\cases-g5.json --last-digit`.
  Every UI test also passes `--settings <its own file>`, so none touches the owner's settings.json.
  **Publish with `gui\build-gui.ps1 publish` (self-contained).** A framework-dependent publish
  makes Windows offer to install the .NET Desktop Runtime each time the app starts (G5 finding).
  The icon is drawn by `scripts\make_icon.ps1`.
  From G6, `scripts\gui_help_uitest.ps1 -App gui\publish\SplatForWindows.exe -Work work\g6-help-uitest`
  (first-run setup, help window, F1, file pickers). The other window tests mark the setup done in
  their own settings files. `scripts\help_screens.ps1` remakes Help > Getting started's pictures.
- **Run `verify_toolchain.ps1` from PowerShell, not Git Bash.** Git Bash sets `HOME`, so the
  "P4 HOME unset" finding can't reproduce there and the script reports PROBLEMS.

---

## Open decisions (owner) — must be resolved before the relevant stage

| # | Decision | Recommendation | Needed by |
|---|---|---|---|
| D1 | **Toolchain:** MSYS2 UCRT64 (GCC) vs Visual Studio Build Tools (MSVC) | MSYS2 UCRT64 | Stage 0 |
| D2 | **Linux reference build:** new disposable WSL distro / use the existing `Debian` / skip the oracle | New disposable distro `splat-ref` | Stage 0 |
| D3 | **SDF filename separator** to replace `:` (for example `40_41_74_75.sdf` or `40-41-74-75.sdf`), and whether `splat` should also try the old colon name for compatibility | `_` (underscore), no colon fallback since Windows can't store such files | Stage 2 |
| D4 | **Where `splat_path` lives:** `%USERPROFILE%\.splat_path` (same as Linux) or `%APPDATA%\splat\splat_path` (Windows convention) | `%USERPROFILE%\.splat_path`, plus `HOME` if set | Stage 2 |
| D5 | **Analysis-region sizes** to build (standard 2–8°, HD 1–8°). This PC has 64 GB, so the maximum is fine here, but other PCs may have less. | Standard 8×8°, HD 4×4° | Stage 1 |
| D6 | **Git hosting:** local only, or a public GitHub fork (makes GPL source distribution easy) | Local only until Stage 5 | Stage 5 |
| D7 | **Terrain-data source and test area:** NASA Earthdata / USGS EarthExplorer (owner login) or OpenTopography or viewfinderpanoramas.org (no login). Also which real path to use for tests. The old `dds.cr.usgs.gov` link in the docs is defunct. | Owner names the test path; source chosen in Stage 1 research | Stage 1 |
| D8 | **gnuplot:** MSYS2 package or the native Windows installer | MSYS2 package (no extra installer) | Stage 4 |
| D9 | **Viewing PPM maps:** document a free viewer (IrfanView/GIMP), or add a PNG conversion step (a new feature) | Document a viewer first | Stage 4 |
| D11 | **Text-output line endings on Windows:** keep CR-LF (upstream text mode) or force LF to be byte-identical to Linux | Keep CR-LF; Stage 3 compares text with line endings normalised | Stage 3 |
| D12 | **Numeric tolerance, Windows vs Linux** | Exact everywhere except `.gp` and `.ano` files: ±1 in the last printed digit (measured drift: 1e-6 in graph data, 1e-7° / 0.001° in `.ano` geometry; no dB value differs) | Stage 3 gate |
| D13 | **Graph PNGs in the acceptance test** (bytes never match across gnuplot versions) | **DECIDED 2026-11-22:** pass if same size and the `.gp` data passes D12; pixel-difference % reported for information | Stage 4 gate |
| D10 | **Who uses the Windows build** (just the owner, or club members) and where it's installed | — | Stage 5 |

### Decisions recorded
- **2026-11-21 — D2 → the Linux reference is built on a new WSL distro** (owner: "The linux version
  can be built on a new wsl distro"). The existing `Debian` distro stays untouched. The new distro's
  name, base image, and removal steps are recorded here when Stage 1 creates it.
- **2026-11-21 — D1 → MSYS2 UCRT64** (owner: "Approve, start Stage 0", in answer to "Approve MSYS2
  UCRT64 as the toolchain and start Stage 0?"). Installed in Stage 0. VS Code works with it (see
  §Environment notes); VS Code is optional.
- **2026-11-21 — D7 (test sites), partly decided.** The owner gave Google Maps links. The
  coordinates came from the links' redirects:

  | Site | Role | Lat, Lon (WGS84) | Antenna AGL | In git as |
  |---|---|---|---|---|
  | Club repeater **K4HTA** | TX | 38.924216, −77.205793 | 240 ft | exact (public site) |
  | KK4DAS home QTH | RX 1 | 38.963031, −77.276738 | 30 ft (second-story chimney mount) | **rounded to 38.96, −77.28** (private residence; about 0.6 mi, a negligible change at this path length) |
  | American Legion Hall, 330 Center St N, Vienna | RX 2 | 38.905259, −77.270717 | 6 ft (mobile) | exact (public site) |

  Radio: **146.685 MHz, ERP 93 W**, about 100 ft of hard line (negligible loss, already inside the
  ERP figure). Polarization is assumed **vertical** (FM repeater), to be confirmed. The paths are
  short: TX→home ≈ 4.7 mi (7.5 km), TX→Legion ≈ 3.7 mi (6.0 km). All three sites are in SRTM tile
  **N38W078**. A repeater coverage map out to about 30 mi also needs N38W077, N39W078, and N39W077
  (a 2×2° region).
- **2026-11-21 — D7 coverage radius → 25–30 mi** (owner: "25-30 miles is right"). Coverage test
  cases use `-R 30`. That needs the four tiles N38W078, N38W077, N39W078, and N39W077.
- **2026-11-21 — D7 receive sites completed** (owner: "american legion hall - use mobile - about
  6' - my QTH on second story chimney - about 30' - repeater call sign is K4HTS"). See the table
  above.
- **2026-11-21 — Correction: the repeater call sign is K4HTA, not K4HTS** (owner: "correction -
  repeater is k4hta"). The quote above is kept verbatim; the table is corrected.
- **2026-11-21 — Polarization → vertical, confirmed** (owner: "vertical polarization is correct").
  This completes D7.
- **2026-11-21 — D5 → standard 8×8° (MAXPAGES 64), HD 4×4° (MAXPAGES 16)** (owner: "Yes, start
  Stage 1", in answer to "Start Stage 1 with the recommended region sizes?").
- **2026-11-21 — Terrain source (part of D7) → public, no-login tiles** (owner chose "Yes, download
  both"): 1″ from the AWS `elevation-tiles-prod/skadi` bucket, 3″ from viewfinderpanoramas `dem3`.
- **2026-11-21 — D3 → underscore.** SDF names become `40_41_74_75.sdf` / `…-hd.sdf` (owner: "use
  underscore for filenames"). Stage 2 also makes the name parsing accept `_`.
- **2026-11-21 — D4 → `%USERPROFILE%\.splat_path`** (owner: "userprofile is good for settings").
  `HOME` is still used first if it is set (same as Linux); otherwise `USERPROFILE`.
- **2026-11-22 — D11 → keep CR-LF** for Windows text outputs (owner: "Approve, keep CR-LF").
  Stage 3 compares text with line endings normalised; that is the one ratified expected difference
  so far.
- **2026-11-22 — D12 → tolerance ratified** (owner: "Approve Stage 3 and D12"). Windows output must
  match Linux **exactly**, except in `.gp` (gnuplot data) and `.ano` (alphanumeric output) files,
  where a number may differ by 1 unit in its last printed digit. This is implemented as
  `compare_outputs.py --last-digit`, and it is the acceptance test for every later change to the port.
- **2026-11-22 — D8 → MSYS2 gnuplot** (owner: "Yes, start Stage 4" in answer to "Start Stage 4 and
  install gnuplot from MSYS2?"). Note: it installed at about 1 GB, not the ~50 MB Code quoted (see
  the Stage 4 report).
- **2026-11-22 — D9 → `ppm2png` helper** (owner chose "ppm2png helper (Recommended)").
- **2026-11-22 — DEFERRED by owner: PowerShell `postdownload` for old USGS DEM files** (owner chose
  "Defer it (Recommended)"). Add it only if USGS DEM data is ever needed; `usgs2sdf.exe` itself
  is built and starts.
- **2026-11-22 — D13 → graph PNGs pass on same size + passing data** (owner: "Accept D13").
  `compare_outputs.py` gives a same-size PNG the status **GRAPH** (a pass) and shows its pixel
  difference for information. It fails the graph if any `.gp` file of its case fails, if the size
  differs, or if the PNG is missing (gnuplot is installed now, so a missing PNG is no longer
  DEFERRED). Visual spot-checks with `compare_graphs.ps1` only when gnuplot changes version.
- **2026-11-22 — D10 → club members too** (via GUI decision G5, "Club members too (Recommended)").
- **2026-11-22 — D6 → the owner's GitHub (kk4das)** (owner: "we can host on my github - kk4das - I'll
  make generally available to hams once we have club members try it out"). Repo creation and the
  first push are outward-facing: Code asks first (name, and private vs public for the club trial).
- **2026-12-08 — D14 → kk4das/splat-windows is the maintained home ("gold standard") of SPLAT!**
  (owner: "he is going to make the repository read-only and archive ... Make my KK4DAS github
  repository the new "gold standard" for this project. From here forward we can make changes to
  the underlying Splat! code as necessary as long as we continue to maintain Linux and Windows
  portability of the engine. We can also accept bug reports and pull requests without worrying
  about pushing changes anywhere else."). Replaces "upstream behaviour: record it, don't fix it"
  and "unmodified upstream is the oracle"; see the updated hard constraints at the top. Checked on
  the day: this repository's `src/`, unchanged, builds on Linux with SPLAT!'s own `build` script
  and matches the current Linux reference in all 128 files of the Stage 1 and G5 suites
  (`scripts/linux-ref/linux_repo.sh`; its comparison is the one that caught FIX F1's 12 changed
  files, so it fires).
- **Still open:** none of D1–D14. GUI: all of G1–G8 decided.

---

## Best practices for this semi-autonomous project (recommended)
1. **One stage per Code session, and halt at the gate.** Start each session by pointing Code at this
   runbook and the stage's prompt in `prompts/`. End each session with a report in `reports/` and a
   commit.
2. **Golden outputs before code changes.** The Linux reference (Stage 1) exists before the first port
   edit, so every change is judged against it, not against memory.
3. **One problem per commit.** Each `WIN32PORT` change is its own commit, so any one can be reviewed or
   reverted alone, and `git diff upstream-1.4.2` stays readable.
4. **Prove every comparison can fire** (Guardrail 6). For each check, the report lists the
   deliberately broken input it caught.
5. **Separate "port bug" from "engine behaviour".** If Windows and Linux agree on something odd,
   that's engine behaviour: record it in the backlog. Fixing it is an engine change (D14): it needs
   the owner's approval and a rebuilt Linux reference (no autonomous scope decisions).
6. **Binary vs text mode is the classic Windows trap.** Every file read or written gets a deliberate
   choice, and the choice is noted.
7. **Record why odd choices were made** (inherited lesson). Comment the code and add a runbook note,
   so a later tidy-up doesn't undo a deliberate workaround.
8. **Watch for churn.** If floating-point output differs, measure and report it after 2–3 hypotheses;
   don't keep toggling compiler flags.

## Backlog
Work that has been raised but not yet asked for or scheduled. **Keep this list current:** add an
item when an idea, request or deferred fix comes up. When one is done, remove it and record it in
the change log; when one is dropped, remove it and say why in the change log. Each item says who
raised it, when, and what it waits on. Nothing here is built until the owner asks.

**Waiting on club feedback**
- **Club feedback on 0.9.2 and 1.0** (0.9.2 published 2026-11-30, 1.0.0 on 2026-12-08). Members'
  replies decide what goes into 1.0.x and later. A club e-mail for 1.0 is not drafted yet (G18 calls
  for one); the owner asks for it.

**Test setup**
- Windows Sandbox can't show the map on the owner's PC (found 2026-11-30): its registry names the
  WebView2 of its base image (155) while its program files come from the host (158 since 2026-11-24),
  and even with the registry corrected, the folder named directly, or Microsoft's installer run inside
  it (exit 0x80040902, "already installed"), WebView2 won't start there. The clean-PC test is
  unaffected (it checks SPLAT! itself, not the map), but the map can't be looked at in the Sandbox.
  To try the app as a new member on the owner's PC instead: `work\member-fresh\Start as a new
  member.cmd` (the release zip, its own empty stations and settings, no QRZ sign-in). **Fixed by the
  2026-12-01 overnight Windows update:** the Sandbox's own registry now names 158 and the map starts
  there (12 WebView2 processes, the app's map data folder made). The owner then followed the club
  e-mail's steps in the Sandbox: "everything is working now in Sandbox - including 3D path view". For a member's-eye look in the
  Sandbox: `work\member-sandbox\member-test.wsb` (0.9.2 unzipped to Documents, a desktop shortcut,
  the club e-mail, and a map check written to `work\member-sandbox\results\diagnose.txt`). If the
  map breaks there again after a WebView2 update, its kit's `fix-webview2.ps1` is the first thing
  to try.

**Requests from club members (KA4CDN, 2026-11-25 email on 0.9.1)**
- A simple antenna-pattern maker (beamwidth and front-to-back in, `.az` file out). Held at the
  2026-11-30 review: 0.9.2's help shows a hand-made 12-line `.az` file instead. Build it only if
  someone asks again.

**K4HTA talk-in calibration (found 2026-12-06; waiting on the trustee)**
- Three members' on-the-air talk-in is 50-60 dB worse than the app predicts: KK4DAS (handheld, 4.7 mi:
  marginal outdoors, fails indoors; about 51 dB of margin on paper), W2WCM (50 W base, 3.2 mi, line of
  sight: marginal; about 70 dB on paper) and KN4IJC (50 W base, 10 mi behind a ridge: very marginal;
  about 55 dB on paper). Talk-out matches experience. The likely cause is at K4HTA's receiver
  (desense, site noise), which the app's site noise allowance (G16, 0 dB today) is meant to hold.
  The owner sent the trustee a G9 test build and the three cases (2026-12-06) and said "Don't make any
  changes yet". 1.0.0 ships with 0 dB. Waits on the trustee's reply; then the owner sets the allowance.

**Requests from the repeater trustee (KD4MM, 2026-11-25): shipped in 1.0.0 as stage G9**
- Turn dBµV/m into something members can check their station against: dBm at the radio for a given
  antenna and feed-line loss, with what to expect, which also answers talk-in. The recommendations
  were shared as a private artifact; nothing is built yet. **Planned as 1.0's main feature**
  (2026-11-30 review): station profiles, a two-way check in path analysis, and the coverage-map
  readout in the member's terms; a "both ways" map later. Asked the trustee on 2026-11-30 for the
  repeater's numbers. **Answers received 2026-12-05** (from the trustee via the owner: the Yaesu
  DR-2X manual's specifications and the 2022 T-MARC coordination; the owner's copies, not in the
  repository, as the coordination form carries personal contact details):
  - Repeater: Yaesu DR-2X. Receiver 0.2 µV for 12 dB SINAD on FM (-121.0 dBm); 0.3 µV for 1 % BER
    digital (-117.4 dBm). No preamp is listed.
  - Transmitter 55 W (47.4 dBm) at the radio; duplexer insertion loss 3.0 dB; antenna system cable
    loss 0.7 dB; antenna gain 6.0 dBd (8.15 dBi), omnidirectional. ERP 49.7 dBm = 93.3 W, which
    matches the 93 W the app's K4HTA data uses.
  - Site: MITRE Building 4, Tysons. Ground 345 ft (SPLAT!'s terrain: 344.49 ft), antenna 240 ft AGL,
    HAAT 263 ft. 146.685 MHz output, 146.085 input, 110.9 Hz tone in.
  - **No signal-strength logging** at the repeater (owner, 2026-12-05), so predictions can't be checked
    against logs. A members' "can you hear it / get in" survey would have to do that instead.
  - Not answered: site noise or desense, top- or side-mounted (the form's tick boxes didn't survive
    conversion), and the exact preamp question.
  - T-MARC's coordinates (38°55'24.96"N 77°12'21.82"W = 38.923600, -77.206061) are 72 m from the
    app's K4HTA position (38.924216, -77.205793). **Keep the app's** (owner, 2026-12-05: it is the
    building rooftop; T-MARC's is the street address). Corrected 2026-12-06: the owner's own pin, on the
    building outline in the app, is 38.923485, -77.205961 (about 15 m from T-MARC's); 38.924216,
    -77.205793 is the test cases' position. The club file (now `tests/stations/K4HTA.json`, not in the release) uses the pin.
  - What the numbers mean (same path loss both ways, receivers alike at -121 dBm): a 5 W handheld
    with a -5 dBi antenna reaches the repeater to 157.4 dB of path loss, but hears it to 167.8 dB,
    10.4 dB more: the "hears it, can't get in" band. A 50 W mobile with a 0 dBi antenna is balanced
    (172.4 dB in, 172.8 out). Talk-in at the repeater's receiver: member's power + antenna gain -
    path loss + 8.15 dBi - 3.7 dB (feed line and duplexer).
  - **Planned 2026-12-05** (owner: "Plan 1.0") as **stage G9** in `reference/gui-plan.md`. Decisions
    G13-G17 taken as recommended the same day (four verdict levels; the radio presets; a K4HTA
    station file; 0 dB site noise allowance; the both-ways map in 1.0). Started 2026-12-05 ("Yes, start
    G9"); decision G19 the same day (talk-in uses the path loss of the repeater's run: SPLAT!'s models
    aren't reciprocal). Built and checked (`reports/stageG9-radio-check.md`); shipped in 1.0.0 (G18,
    2026-12-08).

**Engine (upstream SPLAT!)**
- Other places that use the same arc-for-chord shortcut as FIX F1: ElevationAngle2,
  ObstructionAnalysis, PlotLOSPath, PlotLRPath and the KML writer. These are cosine comparisons, with
  no NaN, but they decide obstructions and coverage. They are left as upstream and named in
  jmcmellen/splat#15. Upstream is archived (D14), so no reply is coming: fixing them is now this
  project's call. Each is a deliberate engine change needing the owner's approval and a rebuilt
  Linux reference, as FIX F1 did.

**After 1.0 is published** (1.0.0: 2026-12-08)
- Review other SPLAT! forks for fixes and features worth adopting, starting with
  https://github.com/hoche/splat (owner, 2026-11-25). Compare each fork with this port and list
  candidates, with their effect on Linux equivalence. Check whether any fork already fixes the engine
  item above.

## Backup
Add the project folder to the Nightly Backup job (owner action, or Code with approval). Terrain data in
`data\` can be re-downloaded and needn't be backed up if space matters.

## Change log
- **2026-12-08 — 1.0.0 republished with no call signs** (owner: "the public release should not
  include K4HTA or any other call signs - its meant to be used by anyone - not just our club";
  "Replace 1.0.0 in place"; "Keep author credit only"). **Standing rule:** the release zip, the
  help and the README name no club stations or call signs; SPLAT!'s author (KD2BD) and the app's
  author credit (KK4DAS) stay. `K4HTA.json` moved from the package to `tests/stations/` (a test
  fixture; the owner can send it to the club with an e-mail). Help pages (getting started, will my
  radio work, stations, job folders, troubleshooting), the call-sign hints and messages (no example
  call), the Import tooltip, README.txt (contact by GitHub issue; author credit added) and the README
  (contact; generic command-line example) made generic. Help pictures remade with stations named
  "Repeater" and "Home" (`scripts/help_screens.ps1`). `make_package.ps1` now refuses a package
  in which any file names the project's test or club call signs (searched as text and UTF-16,
  any case; the author credit and the github.com/kk4das address are allowed). It fired on its first
  run: three help pages still had `k4hta.qth`, `k4hta.lrp` and a K4HTA search keyword, now generic.
  Checks on the clean build: unit tests 379/379; window tests path 57, coverage 61, stations 36,
  help 30, QRZ 24, 3D 30, all passing; path and coverage gates EQUIVALENT; Windows Sandbox
  clean-PC test all passed (the splat-hd line is present this time, which supports the lost-line
  explanation below). New zip SHA-256 1e32e562...442d. The v1.0.0 tag was moved to the clean
  commit and the release's zip and notes replaced.
- **2026-12-08 — 1.0.0 published** (owner: "Push all 3 and make the 1.0 release"; this is decision
  G18). Pushed G9 (`f8eca7d`), the K4HTA pin (`dfce85e`) and D14 (`fac6126`). Version 1.0.0; "(preview)"
  dropped from the window title, README.txt and the README. Engine rebuilt from `src/` (unchanged
  since FIX F1): Stage 1 and G5 suites EQUIVALENT to the Linux reference (the first Stage 1 run had
  8 problems, all graph PNGs missing because gnuplot wasn't on that shell's PATH; rerun with it,
  EQUIVALENT). Unit tests 379/379; window tests path 57/57, coverage 61/61 (the real-mouse map
  checks skipped at G9 now pass), stations 36/36, help 30/30, QRZ 24/24, 3D 30/30; path and
  coverage gates EQUIVALENT (`tests/results/release-1.0.0-*.txt`). The two real-mouse tests now
  refuse to click when another window is in front of the app. Windows Sandbox clean-PC test of
  the zip (SHA-256 b4b2e353...ad0b): all passed. The "splat-hd.exe runs on its own" line is
  missing from that run's results file, most likely lost when the waiting script read the file
  at the moment it was written; splat-hd's saved output in the Sandbox shows its option list, so the
  check's condition holds. Published as a full release (not a pre-release), tag v1.0.0.
  The K4HTA site noise allowance stays 0 dB (see Backlog, talk-in calibration).
- **2026-12-08 — D14: this repository is SPLAT!'s maintained home.** The owner of
  `jmcmellen/splat` is archiving it read-only. Engine changes are now allowed when the engine
  still builds and gives the same answers on Linux and Windows; bug reports and pull requests are
  taken here. Hard constraints, best practice 5, the git section and the engine backlog updated;
  README and new `CONTRIBUTING.md` and GitHub issue and pull request templates say so. New
  `scripts/linux-ref/linux_repo.sh` builds this repository's `src/` on Linux, unchanged: 128 of 128
  files match the current Linux reference, exit codes equal.
- **2026-12-05 — Stage G9 built: "Will my radio work?"** (owner: "Yes, start G9"; G19: talk-in uses
  the repeater's run). Talk-out and talk-in in the path summary with the arithmetic shown; the
  repeater's receiver saved with it; member radios (presets, coax helper, indoors) saved with the
  receiving station; the both-ways coverage map (SPLAT!'s -dbm map painted through an app-written
  .dcf, never shown better than it is); radio terms in the click readout; station files (Share…,
  Import…) and `Stations\K4HTA.json` in the package; help page radio-check.html. Unit tests 379/379;
  window tests path 57/57, coverage 58/58 (two real-mouse checks skipped: another window was on top),
  stations 36/36, help 30/30; both GUI equivalence gates EQUIVALENT. No release build yet
  (G18). Report: `reports/stageG9-radio-check.md`.
- **2026-11-30 — Club e-mail for 0.9.2 sent** by the owner, after checking its steps on the owner's PC
  as a new member ("email instructions are clear and easy to follow"). The map couldn't be checked in
  Windows Sandbox (see Backlog, Test setup).
- **2026-11-30 — 0.9.2 published** (owner: "push 0.9.2 to github and prepare a draft email to the
  club"). Pushed main (5 held commits plus a README update: "0.9.x is a preview", graphs point to
  the map; a CRLF slip in that README commit fixed in the next). Tagged v0.9.2 at `72f4b60`, the
  build commit. GitHub pre-release with the zip and its .sha256; the downloaded zip matches
  33302e3b…3416. With every release a pre-release, the README's "latest release" link opens the
  release list (newest first). Club e-mail drafted for the whole club, written for members new to
  the app, with a short "what's new" for the testers.
- **2026-11-30 — 0.9.2: KA4CDN's requests** (owner: "go ahead with build 0.9.2 as proposed", after
  the backlog review). Besides FIX F1 and the graph end labels (`1566679`):
  - The path summary gives each station's ground elevation and antenna height, as SPLAT! read them.
  - Pointing at any path graph marks the place on the map's path line, with its distance from each
    station; a click pins it, shown as a dashed line on every graph. `GraphPosition` turns a graph
    distance into the great-circle point; the loss graph runs the other way.
  - The model's error number is explained in plain words under SPLAT!'s warning (`ModelWarnings`,
    from the range checks in `itwom3.0.cpp`). Help explains why 20 MHz to 20 GHz and what 20 to
    40 MHz means (error 1); the frequency boxes have a tooltip.
  - "Load from a .lrp file…" is now "Fill in from a SPLAT! file (.lrp)…", explained in the help.
  - Antenna-pattern help: SPLAT! interpolates between the directions given (checked in `LoadPAT`),
    with a 12-line example and the dB-to-amplitude rule.
  - The pattern maker was held (see Backlog).
  - Checks: unit tests 334/334; path window test 47/47, with new checks for each item, including
    real-mouse hover and pin (`-Shot` now pins a point first); coverage window test 52/52; 3D window
    test 30/30. The engine is unchanged since FIX F1. Windows Sandbox clean-PC test of the release
    zip (SHA-256 33302e3b…3416): all passed, path report and LOS map identical to Linux
    (`tests/results/release-0.9.2-sandbox-clean-pc.txt`).
- **2026-11-25 — Backlog section added** (owner: "update the runbook so that it keeps track of
  backlog issues"). It holds raised-but-not-scheduled work, seeded with the push hold, KA4CDN's and
  KD4MM's requests, the remaining arc-for-chord spots, and the post-1.0 fork review.
- **2026-11-25 — Path graphs name the station at each end** (owner: "fix the profile labels").
  KA4CDN read his own ground elevation at the wrong end of the terrain profile: SPLAT!'s titles say
  "Between RX and TX" for all four graphs, but the terrain, elevation and height graphs start at the
  receiver (x = 0) and the loss graph at the transmitter. Each graph now has a row under its
  distance axis, "◂ <name> (receiver)" at the left and "<name> (transmitter) ▸" at the right
  (reversed for the loss graph), also in its accessible name. SPLAT!'s own graph files are
  unchanged. Unit tests 326/326; path window test 41/41 (now checks the end labels).
- **2026-11-25 — FIX F1: SPLAT!'s ElevationAngle() corrected** (owner: "lets correct it for our
  build and submit an issue on the SPLAT! github"). Club member KA4CDN's elevation graph failed
  ("profile.gp, line 1, isn't two numbers: 0.044882 -nan(ind)") on a path to K4HTA's 240 ft
  antenna. Upstream's Law of Cosines used the ground distance as the chord, so angles near an
  antenna were overstated (-72.9 instead of -43.7 at 237 ft) and acos(>1) gave NaN. Now exact
  (atan2 from the center angle, as GraphHeight measures it), in `src/splat.cpp` and the C# mirror
  `SplatGeo.ElevationAngle`. **This departs from "unmodified upstream is the oracle"**, so a second
  Linux reference was built with only this function changed (`scripts/linux-ref/linux_f1.sh`,
  `/opt/splat-f1` in `splat-ref`): 12 of 128 files differ from upstream, all elevation-angle values
  (P03/P04/M06/P10 depression angle -0.6317 -> -0.6316; P03/P04 height-graph data). Goldens:
  `data/golden-linux-f1`, `data/golden-linux-g5-f1`; tracked fixtures updated
  (`tests/golden/README.md`); `gui_coverage_equiv.ps1` points at the F1 sets. Checks: Stage 1 and
  G5 suites EQUIVALENT to the F1 reference (against unmodified upstream, the 14 problems are only
  the F1 values: three reports' depression angle, P03/P04 height-graph data up to 0.017 ft, and the
  graph pictures of those two cases), unit tests 326/326, path and coverage gates EQUIVALENT, path window test
  41/41, 3D window test 30/30. Filed upstream as https://github.com/jmcmellen/splat/issues/15.
  Also from KA4CDN: his "wrong ground elevation" was the profile's left end, which is the
  receiver (SPLAT! plots receiver to transmitter); not a terrain error. **Not pushed** (owner's hold).
- **2026-11-24 — 3D view opens in the overview, 10x, ground colored by height** (owner). Nothing is
  remembered between windows; key G switches the ground. **Not pushed:** the owner holds GitHub
  changes until club members reply on 0.9.1.
- **2026-11-24 — 0.9.1 released** (owner: "Yes, make 0.9.1"): G8 3D view + the map-image fix, from
  main. Zip SHA-256 6e2b19a0...a23f5. On the unzipped package: help 30, stations 31, QRZ 24, path 41,
  3D view 25, coverage 52 (first run 2 failed on the mouse-click readout while the owner was using the
  PC; rerun 52/52), path and coverage equivalence EQUIVALENT; Windows Sandbox clean-PC test all passed.
  Tagged v0.9.1; GitHub pre-release with the zip. Club e-mail drafted for the owner to send.
- **2026-11-24 — Stage G8 approved** (owner: "map review complete - 3d view looks good"). Owner said
  "Yes, make 0.9.1" to a fix release; with G8 approved, 0.9.1 is built from main (3D view + map-image
  fix) rather than a fix-only branch (that branch was made locally, never pushed, and removed).
- **2026-11-24 — Stage G8 (3D path view) built; halted for owner review.** Started on "Yes, start G8"
  (decisions G10–G12 accepted as recommended: own window, topo map, 1 mi strip). The view's numbers are
  SPLAT!'s own arithmetic (new SplatGeo/SdfTerrain/PathScene), checked against each job's SPLAT! files
  (`--path3d-check`): 90/90 on all ten path cases, obstruction lists identical; graph data to 0.001 ft
  (one HD value differs by 0.000003 ft: acos near 1). Unit tests 326/326; all window tests incl. the new
  3D test (25/25); path and coverage equivalence EQUIVALENT. Exaggeration 1–20x (plan said 10x; 20x
  needed for long paths from the side). Google Earth path file gains the true-height line of sight,
  masts, obstruction pins and antenna views. **Found and fixed:** after the 08:41 restart (WebView2
  158) coverage maps no longer loaded in the app (also in the published 0.9.0): images now handed over
  by the app (WebResourceRequested), internal hosts renamed .local -> .example. Recommended: a 0.9.1
  for club members (owner's call). Report: reports/stageG8-3d-path.md.
- **2026-11-24 — Stage G8 (3D path view) planned** at the owner's request ("is it possible to
  produce a 3D view from transmitter to receiver or reverse to make it easier to see what might be
  blocking the signal"; owner: "Yes, plan it"). Plan and decisions G10-G12 in reference/gui-plan.md.
  Checked against SPLAT!'s own height-graph data and report, as before. Waiting on the owner's
  decisions and "start G8". (A club member's path that prompted it is not named here: the
  repository is public.)
- **2026-11-24 — 0.9.0 published.** Public repository https://github.com/kk4das/splat-windows
  (full history, 49 commits) and pre-release v0.9.0 with SPLATforWindows-0.9.0-win64.zip
  (SHA-256 817ca369…0e999, re-downloaded and checked) and its .sha256. Clean-PC test in Windows
  Sandbox (Windows 11 Enterprise, no .NET, no MSYS2): path report and LOS map identical to Linux,
  Start-menu scripts work; one FAIL was a fault in the check ("Usage" vs SPLAT!'s "Available
  Options"), corrected (tests/results/stageG7-sandbox-clean-pc.txt). Git pushes use gh's sign-in
  through this repository's own credential setting (global Git config untouched). Next: club
  members try it; their feedback decides 1.0.
- **2026-11-24 — Stage G7 (packaging) started** on the owner's words "Start G7". Owner's decisions:
  **a zip** (no installer; optional Start-menu shortcut script); **clean-PC test in Windows
  Sandbox** (the owner turns it on: admin and a restart); **version 0.9.0, still "(preview)"**
  for the club test, 1.0 after feedback; **GPL source: on the kk4das GitHub** (owner: "we'll put
  the source up on the kk4das github"; creating the repository and pushing wait for an explicit
  go-ahead).
  Then: repository **kk4das/splat-windows, public, with the 0.9.0 zip as the first release**
  (owner: "you can call the repository splat-windows, public - you can include the zip as the
  initial release"). **Full history is published as is**: the owner chose it over a single
  snapshot and said the home QTH needn't be hidden ("its openly available on QRZ and FCC
  database"), so the D7 rounding note no longer applies to publishing. A pre-publish search of
  all commits found no passwords, keys or tokens (the only e-mail address is upstream's, in
  src/CHANGES). GitHub CLI 2.105.0 kept portable in D:\ClaudeAI	ools\gh (checksum and
  signature checked), signed in as kk4das.
- **2026-11-24 — Owner's G6 review passed, with one change: American spelling.** Owner: "change
  colour to color and any other british english spellings to american english. Everything else
  with help looks good. setup wizard seems helpful - I'll have others test it when we get the app
  packaged." Done: 232 words in the app's text, messages, help and setup (color, analyze, meter,
  kilometer, license, center, gray, canceled, labeled, normalized, recognize), and in the tests
  that check that text. Whole words only, so code names (and job.json's stored ColourKey field)
  are unchanged; SPLAT!'s own output is untouched. Help pictures retaken. Unit tests 319; window
  tests help 30/30, coverage 52/52, path 41/41, stations 31/31, QRZ 24/24; gates EQUIVALENT;
  preflight OK. **Standing convention: American English in everything the user sees.**
  The owner will have club members test the setup once the app is packaged (G7).
- **2026-11-24 — Stage G6 (help and getting started) complete. HALT for owner review.**
  - Started on the owner's words "Start G6". **Decision G9 → short first-run setup** (owner: "Short
    wizard (Recommended)").
  - Help menu (Contents, Index, Search, Getting started, Setup…, Troubleshooting, About), F1 by
    view, "What does this mean?" buttons; 13 offline HTML pages; index and search built from the
    pages; troubleshooting covers every message in the code (a unit test fails if one is added
    without an entry); getting-started pictures from the real app.
  - Unit tests 319; window tests help 30/30, coverage 52/52, path 41/41, stations 31/31, QRZ 24/24;
    gates EQUIVALENT; 11 deliberate breakages caught; preflight OK at both ends. Version 0.7.0.
  - Findings: the G1 map hint showed over the map while placing a pin (fixed); the G5 report wrongly
    said the file pickers couldn't be tested (now tested); closing the main window now closes help.
    Report: `reports\stageG6-help.md`.
- **2026-11-23 — Owner's G5b check passed.** Owner: "switching works well and is easy enough." G6 waits for an explicit go-ahead.
- **2026-11-23 — Stage G5b (switching between panels) done. HALT for owner review.** At the
  owner's request before G6: the four buttons (Add station…, Import .qth…, Analyse a path…,
  Coverage map…) are fixed at the top of the left panel and switch views directly; the current
  one is highlighted; "Back to stations" (fixed, under them) replaces Close; Cancel is its own
  button while a job runs, and switching waits meanwhile. Window tests coverage 52/52, path 41/41,
  stations 31/31, QRZ 24/24; one deliberate breakage caught; preflight OK at both ends. Report:
  `reports\stageG5b-navigation.md`.
- **2026-11-23 — Owner's G5 review passed.** Owner: "all checks passed" (the coverage readout,
  terrain shading off, station pins in Google Earth, the path in Google Earth, Settings showing
  the terrain folder `data\sdf3`). G6 waits for an explicit go-ahead.
- **2026-11-23 — Stage G5 (Google Earth and polish) complete. HALT for owner review.**
  - Started on the owner's words "Start G5". Owner's scope choice (asked at the start): the
    planned items plus **stations in Google Earth, terrain shading off, antenna patterns and
    -udt**; not town names (after an explanation).
  - **Owner decision (2026-11-23): the last-digit tolerance now also covers point-to-point
    `.kml`** (owner: "Allow last digit (Recommended)"). The port's path KML first point differs
    from Linux by 0.000001° (lon1 − arccos(≈1), glibc vs UCRT). Coverage KML stays exact.
  - New Linux golden cases P09, P10, M09, M10 (WSL `splat-ref`, same binaries as Stage 1). The
    port: EQUIVALENT. App gates: path 10 cases and coverage 4 maps, EQUIVALENT.
  - Unit tests 304; window tests coverage 48/48, path 36/36, stations 31/31, QRZ 24/24; 12
    deliberate breakages all caught. Preflight OK at both ends. Report: `reports\stageG5-earth-polish.md`.
  - Finding: the first G5 test build was published framework-dependent by mistake, so each app
    start offered the .NET Desktop Runtime (the owner saw repeated prompts). Nothing was
    installed; rebuilt self-contained. Also fixed: two G4 runbook paths garbled by escape codes.
- **2026-11-23 — New stage G6, help and getting started,** at the owner's request: a Help menu
  with indexed, searchable offline help (including how to read the coverage colour key),
  step-by-step getting started, and decision **G9** (first-run wizard; open, recommended yes,
  decided at the start of G6). Packaging is renumbered G7. Details: `reference/gui-plan.md`.
- **2026-11-23 — Owner's G4 check passed.** Owner: "map looks good in the app - google earth
  opens and looks good." Noted: Google Earth shows only the transmitter (K4HTA), not the other
  stations. That is SPLAT!'s coverage KML as made; adding the library's stations to the KMZ is a
  G5 candidate, for the owner to decide. G5 waits for an explicit go-ahead.
- **2026-11-23 — Stage G4 (coverage) complete. HALT for owner review.**
  - Started on the owner's words "Start G4".
  - "Coverage map…": signal strength, received power, path loss or line of sight, with radius and
    receiver height.
  - Missing terrain is fetched automatically, for path analysis too. `get_terrain.ps1` is now in
    C#, with the same D7 sources, cache and checks; open water is recorded.
  - The map is shown in the window with SPLAT!'s colour key (also in the KMZ now). There is a
    cancel, and an "Earlier maps" history from each job folder's `job.json`.
  - The default terrain folder is `%LOCALAPPDATA%\SPLATforWindows\Terrain`; the owner's choice
    (`data\sdf3`) is kept.
  - Site files are now lower case (`k4hta.qth`), so SPLAT!'s `.scf` matches the CLI's.
  - Checks:
    - `gui_coverage_equiv.ps1` EQUIVALENT for M01 and M07 from an empty terrain folder (maps and KML
      byte-identical).
    - 273 unit tests; fetched SDFs are byte-identical to the Linux goldens.
    - Window tests: coverage 34/34, path 33/33, stations 31/31, QRZ 24/24.
    - Ten breakages caught; one was missed at first and its test was added.
    - One live download (K18.zip, 27 MB) worked.
  - Report: `reports/stageG4-coverage.md`.
- **2026-11-22 — Owner's G3 check passed.** Owner: "Paths look right", after choosing the terrain
  folder once (it asked, as designed; automatic terrain comes in G4). G4 waits for an explicit go-ahead.
- **2026-11-22 — Stage G3 (path analysis) complete. HALT for owner review.**
  - Started on the owner's words "Start G3".
  - "Analyse a path…": choose a transmitter and a receiver, and the transmitter's radio settings
    (the `.lrp` values), which are saved with that station. The app writes a job folder
    (`Documents\SPLAT\Jobs\<date> <tx> to <rx>`) and runs the unchanged `splat.exe`/`splat-hd.exe`
    there, once for the report and once per graph. `run-again.cmd` repeats it from the command line.
  - The summary shows SPLAT!'s own report text, never recomputed. Four graphs are drawn in the app
    from SPLAT!'s `.gp` data (no gnuplot). The map shows the path, green or red, with the obstructions.
  - Missing terrain tiles are named, and the job is refused, because SPLAT! would quietly use sea
    level. Fetching terrain is G4.
  - Gate: `gui_path_equiv.ps1` gave EQUIVALENT for P01, P02, P03, P04, P05 and P08 (20 files; the same
    3 last-digit `.gp` differences Stage 4 had). The result is in `testsesults\stageG3-gui-path-equiv.txt`.
  - Checks:
    - 248 unit tests.
    - Nine deliberate breakages were all caught.
    - Window tests: path 33/33, stations 31/31, QRZ 24/24. Broken builds fail both the gate and the
      window test.
  - Finding: the G1 stations test had been using the owner's real QRZ sign-in since G2 (three live
    lookups on 2026-11-22). Fixed with a throwaway credential.
  - Report: `reports/stageG3-path.md`.
- **2026-11-22 — Owner's G2 check passed.** Owner: "Lookups work". First live QRZ.com traffic:
  sign-in and call sign lookups in the app, with the password in Credential Manager. G3 waits for an
  explicit go-ahead.
- **2026-11-22 — Stage G2 (QRZ.com) complete. HALT for owner review.**
  - Started on the owner's words "Start G2".
  - QRZ sign-in window. The owner types the password; it is saved only once QRZ accepts it, in
    Windows Credential Manager (`SPLATforWindows/QRZ.com`), and Sign out deletes it.
  - The Call sign tab uses QRZ while signed in, and callook.info otherwise. Every position gets a
    note by its `geoloc`, and zip, state and country centres get a loud warning.
  - Per spec v1.34: requests by POST (so no password in URLs), session reuse, one re-sign-in on
    expiry, and a stop on "Connection refused".
  - Checks:
    - 207 unit tests, from the spec's example replies (not live recordings).
    - Seven deliberate breakages were each caught.
    - 24/24 window checks against a stand-in QRZ on localhost. They caught a real double-sign-in
      bug, now fixed. The G1 build fails the script.
    - The stations script still passes 31/31.
  - No live QRZ traffic yet: the owner's check is the first.
  - Report: `reports/stageG2-qrz.md`.
- **2026-11-22 — Owner's G1 check passed.** Owner: "address lookup worked for post-180 and for
  K4HTA … new address based with drag and pin is more accurate". All of KK4DAS, KD4MM, Post-180 and
  K4HTA were added without typing coordinates. K4HTA's new position is about 80 m from the old `.qth`
  site; coverage runs in G4 should use the library station. G2 waits for an explicit go-ahead.
- **2026-11-22 — G1 addition: street-address lookup. HALT for owner review.**
  - The owner's G1 check found that callook.info places K4HTA at its PO box, not the repeater
    site, and asked for a postal-address lookup.
  - New **Address** tab: free, no account. It asks the US Census geocoder (US, estimated along the
    street) and OpenStreetMap Nominatim (worldwide, often the building) at once and lists the
    matches with how exact each is. PO boxes are refused before anything is sent. Nominatim's policy
    is kept: the app identifies itself and sends at most one request a second.
  - Checks:
    - 153 unit tests, from recorded replies for public addresses only.
    - Five deliberate breakages were each caught.
    - 31/31 window checks, with live lookups of the ARRL HQ address only; the old G1 build fails
      the script.
  - Report: `reports/stageG1-stations.md` (addendum).
- **2026-11-22 — Stage G1 (stations) complete. HALT for owner review.**
  - G0 approved by the owner ("Lines up, start G1").
  - Stations panel: add by call sign (callook.info, US), grid square, coordinates or map click;
    every method ends with a pin the user drags or confirms. Also edit, delete, `.qth` import and
    export. The library is `Documents\SPLAT\stations.json` (on this PC, in OneDrive), with a `.bak`
    copy of the previous version.
  - The `.qth` reader mirrors SPLAT!'s `LoadQTH`/`ReadBearing` but refuses what SPLAT! would
    silently read as 0 or cut short. Exported files were read by the real `splat.exe` as expected
    (`9.14 meters` → 29.99 ft).
  - Checks:
    - 117 unit tests. Five deliberate breakages were each caught; one of them (the grid-edge nudge)
      first survived, which exposed a missing test, now added.
    - 27/27 checks driving the real window, and the same script fails (exit 1) on the G0 build.
    - The map page's pin, click, drag and station-dot behaviour, checked in a browser.
  - Report: `reports/stageG1-stations.md`.
- **2026-11-22 — Stage G0 (map spike) complete. HALT for owner review.**
  - WPF app in `gui\` (a Core library, 18 unit tests, and the app), the .NET 10 SDK on D:, and
    Leaflet 1.9.4 vendored (npm sha512 checked).
  - SPLAT! maps are re-sampled to Web Mercator rows; a naive overlay is up to 0.5 mi out at 39 N.
    End to end in the rendered page, 1600/1600 points show SPLAT!'s colour within one map pixel;
    unwarped, only 942/1600 do. The unit tests fail when the warp is removed.
  - **Found in the owner's run:**
    - Their `coverage.ppm` had no signal at all, because the command was `-L -R 30` (no height).
      SPLAT! silently skips the calculation; reproduced byte for byte.
    - `KK4DAS.qth` holds 9.14 without `meters`, so it is read as 9.14 ft.
    - The README now warns about both, and the GUI will validate these inputs.
  - Report: `reports/stageG0-map-spike.md`.
- **2026-11-22 — CHECKPOINT (owner: "Checkpoint and save now").**
  - **State:** the port is done and equivalent to Linux (Stages 0–3 approved). Stage 4 is done;
    the owner ran it end to end from the README (terrain, path reports, a coverage map, PNG, and
    Google Earth web and Pro). That run produced the README, KMZ and path-KML fixes below.
    Formal Stage 4 approval is pending.
  - **GUI front end planned** at the owner's request: `reference/gui-plan.md`, with stages G0–G6
    and decisions G1–G8.
  - **Research:** QRZ XML spec 1.34 (read in the browser; automated fetch was refused with 403):
    full data needs an XML subscription; the `geoloc` field gives the position source. callook.info
    is free, US only, and geocodes the mailing address.
  - **This PC:** WebView2 157 is present, the .NET SDK is not, Google Earth Pro is installed.
  - **Answered for the owner, no code change:** point-to-point `-kml` gives
    `<TX>-to-<RX>.kml` (both sites and the path); it opens in Google Earth Pro only (it has the
    same Pro-only icon). That file was never compared with Linux (it is a G5 test item).
- **2026-11-22 — Owner's README run (Stage 4 gate, in progress): fixes from what the owner hit.**
  - Project moved to `D:\ClaudeAI\projects\SPLATWIN` at the owner's request. The app's copy left
    out `.git`; Code copied it across (347 files, `git fsck` clean, all tracked files matched).
    `.venv` (pip and setuptools only) was not copied and isn't needed.
  - README step 4 opens with a worked example using the real folders. The owner found the
    commands table unclear.
  - README step 5 says to use the map's own file name. The owner's run without `-o` made
    `k4hta.ppm`, so `coverage.ppm` wasn't found.
  - Google Earth on the web can't load a KML's image from disk. It also rejects SPLAT!'s KML
    outright over `root://icons/palette-5.png`, an icon only Google Earth Pro has.
    `ppm2png.ps1` now also writes a verified `<name>.kmz` (doc.kml with that `<Style>` removed,
    plus the PNG). The owner loaded a hand-made one of these successfully, and the script's
    doc.kml is identical to it. Tested: the normal case, a forced verification failure (no KMZ
    and no `.part` left, PNG kept, exit 1), a re-run, and a map without KML. README step 5
    explains the web steps.
- **2026-11-22 — D13 accepted and implemented.** `compare_outputs.py` now decodes PNGs (stdlib
  only) and applies D13. Self-test is 20/20 (4 new graph checks: same size with other pixels
  passes; different size, missing PNG, and bad `.gp` data each fail). The Stage 4 run is
  **EQUIVALENT**: 26 SAME, 61 SAME*, 8 TOL, 8 GRAPH (2.70–5.72% of pixels differ, which matches the
  independent .NET check). Results: `tests/results/stage4-compare-d13.txt`,
  `stage4-selftest-d13.txt`. Stage 4 still waits on the owner's own README run.
- **2026-11-22 — Stage 4 complete: graphs, data pipeline, helpers. HALT for owner review and the
  owner's own end-to-end run from README.md.** MSYS2 gnuplot 6.0.6 plus a `dist\gnuplot.cmd` shim;
  all 8 graphs render. They are identical to Linux in data and commands, and the PNGs differ only in
  font rendering (2.7–5.7% of pixels, lettering only). `ppm2png.ps1` (pixel-verified, with a Google
  Earth KML companion), `get_terrain.ps1` (its SDFs are byte-identical to the Linux goldens), and
  `README.md` (dry-run followed literally: works). USGS postdownload deferred by owner. Install-size
  misquote (~1 GB vs ~50 MB) disclosed. D13 raised. Report: `reports/stage4-graphs-pipeline.md`.
- **2026-11-22 — Stage 3 approved by owner; D12 tolerance ratified** ("Approve Stage 3 and D12").
- **2026-11-22 — Stage 3 complete: equivalence with Linux. HALT for owner review.** All 20 cases
  run on Windows with the same exit codes. Of 103 files: **26 byte-identical (all 9 maps including
  the 155 MB HD map, all 8 SDFs, KML, GEO)**, 61 identical apart from the ratified expected
  differences (CR-LF, `_` SDF names, paths, gnuplot not installed), 8 differ only in the last
  printed digit (`.gp` graph data, `loss.ano` geometry; **no dB value differs anywhere**), and 8 PNGs
  deferred to Stage 4. **EQUIVALENT** under the proposed tolerance (D12). Comparer self-test 16/16;
  its first version passed for the wrong reason, which was caught and fixed. Report:
  `reports/stage3-equivalence.md`.
- **2026-11-22 — Stage 2 approved by owner; D11 → keep CR-LF** ("Approve, keep CR-LF").
- **2026-11-22 — Stage 2 complete: minimum native port. HALT for owner review.** `build.ps1` plus
  8 one-problem commits (P1–P7, P9, and new P11 backslash paths and P12 stack overflow), 110+/14−
  lines in 3 files, all Windows changes inside `#ifdef _WIN32`. **The patched source built on Linux
  reproduces 102/102 goldens bit-for-bit** (Linux untouched). Windows smoke test 27/27: all 5 SDF
  conversions are byte-identical to Linux, and every report is identical apart from CR-LF line
  endings (D11 raised). HD 8×8° (3.3 GB) builds and runs only with the P2 fix. Report:
  `reports/stage2-minimum-port.md`.
- **2026-11-21 — Stage 1 approved by owner** ("stage 1 approved"). D3 → `_`, D4 → `%USERPROFILE%`.
- **2026-11-21 — Stage 1 complete: Linux reference baseline. HALT for owner review.** New WSL distro
  `splat-ref` (the existing Debian is untouched). Upstream copied byte-exact and built with its own
  scripts (8×8° / 4×4°). 4 real tiles (1″ + 3″, about 36 MB, owner-approved). 18 cases + 2
  conversions all exit 0. **Linux is deterministic: 103/103 files identical on a second run.** The
  golden copy on Windows was verified 103/103 (a 1-bit change is detected); 77 small text outputs are
  tracked in `tests/golden/linux/`. Findings: the GitHub copy lost the exec bits on its scripts;
  **`-kml` together with `-geo` writes neither file** (upstream quirk, pinned as case M08); `-log`
  records the exe path (an expected difference for Stage 3). K4HTA→KK4DAS predicted at −64.9 dBm
  (owner sanity check requested). Report: `reports/stage1-linux-reference.md`.
- **2026-11-21 — Stage 0 complete: scaffold and toolchain. HALT for owner review.** Repo created,
  and upstream imported **verbatim** as tag `upstream-1.4.2` (the `src/` tree is the same git object
  as upstream, `ed514466`). The first import attempt was caught by the hash check (system
  `autocrlf=true` had converted it to CRLF) and redone. MSYS2 UCRT64 was installed at `C:\msys64`
  (GCC 16.2.0, bzip2 1.0.8, zlib 1.4). Preflight: 13/13 positive, 7/7 negatives fired, and 4/4
  port-assessment predictions (P1–P4) **reproduced for real**. System Python, WSL, PATH, and
  scheduled tasks are unchanged. Report: `reports/stage0-scaffold-toolchain.md`.
- **2026-11-21** — D2 decided (new WSL distro for the Linux reference). VS Code 1.146.0 with the
  C/C++ extension pack found and added to the environment notes; it is compatible with MSYS2 UCRT64.
- **2026-11-21** — Runbook created. Upstream examined (`jmcmellen/splat` @ `08f06f5`, SPLAT! 1.4.2).
  Port assessment written (`reference/port-assessment.md`). Toolchain surveyed: **no C/C++ compiler is
  installed**. Plan drafted. Awaiting owner review of the plan and decisions D1–D2; **no development
  started, nothing installed.**
