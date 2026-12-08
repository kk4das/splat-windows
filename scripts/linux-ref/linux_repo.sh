#!/bin/bash
# Portability check (2026-12-08): build THIS repository's engine source (src/) on Linux, unchanged,
# and run the Stage 1 suite and the G5 cases. The results must match the current Linux reference
# (the F1 runs) file for file. This proves the engine in this repository still builds and gives the
# same answers on Linux, now that this repository is SPLAT!'s maintained home.
# Only the configure output (splat.h, std-parms, hd-parms) comes from the configured upstream tree.
# Run as: wsl -d splat-ref -u root -- bash /mnt/d/ClaudeAI/projects/SPLATWIN/scripts/linux-ref/linux_repo.sh
set -euo pipefail
R="/mnt/d/ClaudeAI/projects/SPLATWIN"
rm -rf /opt/splat-repo /opt/repo-bin /opt/ref/work-repo /opt/ref-g5/work-repo
cp -a /opt/splat /opt/splat-repo && mkdir -p /opt/repo-bin
cd "$R/src"
cp splat.cpp itwom3.0.cpp fontdata.h /opt/splat-repo/
cp utils/*.c /opt/splat-repo/utils/
cd /opt/splat-repo
grep -c 'WIN32PORT' splat.cpp utils/srtm2sdf.c utils/usgs2sdf.c | tr '\n' ' '; echo
./build all 2>&1 | grep -E 'Compiling|Done|failed|error|warning' | tr '\n' ' '; echo
cp splat splat-hd utils/srtm2sdf utils/citydecoder utils/usgs2sdf utils/bearing utils/fontdata /opt/repo-bin/
ln -s srtm2sdf /opt/repo-bin/srtm2sdf-hd
sha256sum /opt/f1-bin/splat /opt/repo-bin/splat /opt/f1-bin/splat-hd /opt/repo-bin/splat-hd
cd /opt/ref && python3 run_cases.py --bin /opt/repo-bin --work /opt/ref/work-repo --cases cases/cases.json --inputs cases/inputs --hgt3 hgt3 --hgt1 hgt1 > /tmp/repo-run.log 2>&1
cd /opt/ref-g5 && python3 run_cases.py --bin /opt/repo-bin --work /opt/ref-g5/work-repo --cases cases/cases-g5.json --inputs cases/inputs --hgt3 /opt/ref/hgt3 --hgt1 /opt/ref/hgt1 > /tmp/repo-g5.log 2>&1
python3 - <<'PY'
import json
bad=0
for ref,new in (('/opt/ref/work-f1','/opt/ref/work-repo'),('/opt/ref-g5/work-f1','/opt/ref-g5/work-repo')):
    a=json.load(open(ref+'/manifest.json'))['cases']; b=json.load(open(new+'/manifest.json'))['cases']
    n=d=0
    for k in a:
        for f,v in a[k]['files'].items():
            if f=='cmd.log': continue
            n+=1; w=b[k]['files'].get(f)
            if not w or w['sha256']!=v['sha256']: d+=1; print('DIFFERS',k,f)
        extra=set(b[k]['files'])-set(a[k]['files'])
        if extra: d+=1; print('EXTRA FILES',k,extra)
    ex=all(a[k]["exit"]==b[k]["exit"] for k in a)
    bad+=d+(0 if ex else 1)
    print(f'{new} vs {ref}: {n} files compared, {d} differ; exit codes equal: {ex}')
print('PORTABLE: this repository builds on Linux and matches the reference' if bad==0 else 'NOT EQUAL')
PY
