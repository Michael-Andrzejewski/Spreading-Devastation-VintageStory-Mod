#!/usr/bin/env bash
# Headless benchmark driver for Spreading Devastation.
#   run.sh prepare              generate the world region once and save it as pristine
#   run.sh bench <label> <zip> [speed] [seconds]   restore pristine world, run with that mod zip
set -u
HERE="$(cd "$(dirname "$0")" && pwd)"
DATA="$HERE/data"
VS="C:/Users/maaro/AppData/Roaming/Vintagestory"
SAVES="$DATA/Saves"
MODS="$DATA/Mods"

write_cfg() {
  python - "$1" "$2" "$3" "$4" "${5:-4}" <<'EOF'
import json,sys
mode,label,speed,dur,seed=sys.argv[1:6]
cfg={"Mode":mode,"Label":label,"Speed":float(speed),"DurationSeconds":int(dur),"RadiusChunks":5,"SeedWater":int(seed),"SeedLand":int(seed),"SeedMixed":int(seed),"LoadTimeoutSeconds":300}
import os
open(os.path.join(os.environ["DATA"],"sdbench.json"),"w").write(json.dumps(cfg,indent=2))
print(cfg)
EOF
}

run_server() {
  local label="$1"
  rm -f "$DATA/Logs/server-main.log"
  ( cd "$VS" && timeout 900 ./VintagestoryServer.exe --dataPath "$DATA" > "$HERE/console-$label.txt" 2>&1 )
  echo "server exited with $? (label $label)"
  grep -E "\[SDBench\]|Exception|FAIL|Error" "$DATA/Logs/server-main.log" | grep -v "SDBench\] loaded" | head -40
}

case "${1:-}" in
  prepare)
    rm -f "$MODS"/SpreadingDevastation*.zip
    cp "$HERE/baseline/SpreadingDevastation_v1.4.4.zip" "$MODS/" 2>/dev/null || cp "$HERE/../baseline/SpreadingDevastation_v1.4.4.zip" "$MODS/"
    rm -f "$SAVES"/sdbench.vcdbs*
    DATA="$DATA" write_cfg prepare prepare 1 10
    run_server prepare
    mkdir -p "$HERE/pristine" && rm -f "$HERE/pristine"/* && cp "$SAVES"/sdbench.vcdbs* "$HERE/pristine/" && ls -la "$HERE/pristine"
    ;;
  bench)
    label="$2"; zip="$3"; speed="${4:-20}"; dur="${5:-150}"
    rm -f "$MODS"/SpreadingDevastation*.zip
    cp "$zip" "$MODS/SpreadingDevastation_bench.zip"
    rm -f "$SAVES"/sdbench.vcdbs*
    cp "$HERE/pristine"/sdbench.vcdbs* "$SAVES/"
    rm -f "$DATA/sdbench-$label"*
    DATA="$DATA" write_cfg bench "$label" "$speed" "$dur"
    run_server "$label"
    ls -la "$DATA"/sdbench-"$label"* 2>/dev/null
    ;;
  restart)
    # Same as bench but starts from the saved post-run world (about 100 devastated chunks) with no new seeds:
    # measures the frontier rebuild every world load pays.
    label="$2"; zip="$3"; speed="${4:-1}"; dur="${5:-40}"
    rm -f "$MODS"/SpreadingDevastation*.zip
    cp "$zip" "$MODS/SpreadingDevastation_bench.zip"
    rm -f "$SAVES"/sdbench.vcdbs*
    cp "$HERE/postrun"/sdbench.vcdbs* "$SAVES/"
    rm -f "$DATA/sdbench-$label"*
    DATA="$DATA" write_cfg bench "$label" "$speed" "$dur" 0
    run_server "$label"
    ls -la "$DATA"/sdbench-"$label"* 2>/dev/null
    ;;
  *) echo "usage: run.sh prepare | bench <label> <zip> [speed] [seconds]"; exit 1;;
esac
