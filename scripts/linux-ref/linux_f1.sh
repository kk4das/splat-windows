#!/bin/bash
# FIX F1 (2026-11-25): the Linux reference with ONE change to upstream: ElevationAngle() as in this
# repo's src/splat.cpp (exact angle; upstream's could give NaN). Nothing else of the Windows port.
# Runs the Stage 1 suite and the G5 cases, lists every file that differs from the unmodified
# upstream run, and exports the results as data/golden-linux-f1 and data/golden-linux-g5-f1.
# Run as: wsl -d splat-ref -u root -- bash /mnt/d/ClaudeAI/projects/SPLATWIN/scripts/linux-ref/linux_f1.sh
set -euo pipefail
R="/mnt/d/ClaudeAI/projects/SPLATWIN"
rm -rf /opt/splat-f1 /opt/f1-bin /opt/ref/work-f1 /opt/ref-g5/work-f1
cp -a /opt/splat /opt/splat-f1 && mkdir -p /opt/f1-bin
python3 - "$R/src/splat.cpp" /opt/splat-f1/splat.cpp <<'PY'
import sys
def span(t):
    i=t.index('double ElevationAngle(struct site source, struct site destination)')
    return i, t.index('void ReadPath(struct site source, struct site destination)', i)
new=open(sys.argv[1],encoding='latin-1').read(); up=open(sys.argv[2],encoding='latin-1').read()
a,b=span(new); c,d=span(up)
assert 'SPLATWIN FIX F1' in new[a:b] and 'SPLATWIN' not in up, 'unexpected sources'
open(sys.argv[2],'w',encoding='latin-1').write(up[:c]+new[a:b]+up[d:])
print('ElevationAngle() replaced: upstream', d-c, 'chars ->', b-a, 'chars')
PY
cd /opt/splat-f1
./build all 2>&1 | grep -E 'Compiling|Done|failed|error' | tr '\n' ' '; echo
cp splat splat-hd utils/srtm2sdf utils/citydecoder utils/usgs2sdf utils/bearing utils/fontdata /opt/f1-bin/
ln -s srtm2sdf /opt/f1-bin/srtm2sdf-hd
sha256sum /opt/splat-bin/splat /opt/f1-bin/splat
cd /opt/ref && python3 run_cases.py --bin /opt/f1-bin --work /opt/ref/work-f1 --cases cases/cases.json --inputs cases/inputs --hgt3 hgt3 --hgt1 hgt1 > /tmp/f1-run.log 2>&1
cd /opt/ref-g5 && python3 run_cases.py --bin /opt/f1-bin --work /opt/ref-g5/work-f1 --cases cases/cases-g5.json --inputs cases/inputs --hgt3 /opt/ref/hgt3 --hgt1 /opt/ref/hgt1 > /tmp/f1-g5.log 2>&1
python3 - <<'PY'
import json
for up,f1 in (('/opt/ref/work','/opt/ref/work-f1'),('/opt/ref-g5/work','/opt/ref-g5/work-f1')):
    a=json.load(open(up+'/manifest.json'))['cases']; b=json.load(open(f1+'/manifest.json'))['cases']
    n=d=0
    for k in a:
        for f,v in a[k]['files'].items():
            if f=='cmd.log': continue
            n+=1; w=b[k]['files'].get(f)
            if not w or w['sha256']!=v['sha256']: d+=1; print('DIFFERS',k,f)
        extra=set(b[k]['files'])-set(a[k]['files'])
        if extra: d+=1; print('EXTRA FILES',k,extra)
    print(f'{f1} vs upstream: {n} files compared, {d} differ; exit codes equal: {all(a[k]["exit"]==b[k]["exit"] for k in a)}')
PY
rm -rf "$R"/data/golden-linux-f1 "$R"/data/golden-linux-g5-f1 && mkdir -p "$R"/data/golden-linux-f1 "$R"/data/golden-linux-g5-f1
cd /opt/ref/work-f1 && tar -cf - --transform 's/:/_/g' . | tar -xf - -C "$R"/data/golden-linux-f1
cd /opt/ref-g5/work-f1
for d in P09 P10 M09 M10 sdf3; do mkdir -p "$R/data/golden-linux-g5-f1/$d"; for f in "$d"/*; do cp "$f" "$R/data/golden-linux-g5-f1/$d/$(basename "$f" | tr ':' '_')"; done; done
cp manifest.json "$R"/data/golden-linux-g5-f1/
echo exported
