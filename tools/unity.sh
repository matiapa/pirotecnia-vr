#!/bin/bash
# Uso: tools/unity.sh compile | edit [filtro] | play [filtro] | run Clase.Metodo [args...]
# Corre Unity por consola sobre ESTE worktree (nunca sobre el proyecto abierto en el editor).
set -u
ROOT="$(cd "$(dirname "$0")/.." && pwd)"
UNITY="/Applications/Unity/Hub/Editor/6000.3.21f1/Unity.app/Contents/MacOS/Unity"
MODE="${1:-compile}"; shift || true
mkdir -p "$ROOT/Logs"
LOG="$ROOT/Logs/cli-$MODE.log"; RES="$ROOT/Logs/cli-$MODE.xml"
rm -f "$RES"
BASE=(-batchmode -projectPath "$ROOT" -buildTarget Android -logFile "$LOG")
case "$MODE" in
  compile) "$UNITY" "${BASE[@]}" -quit; CODE=$? ;;
  edit|play)
    P=EditMode; [ "$MODE" = play ] && P=PlayMode
    F=(); [ $# -gt 0 ] && F=(-testFilter "$1")
    "$UNITY" "${BASE[@]}" -runTests -testPlatform $P -testResults "$RES" ${F[@]+"${F[@]}"}; CODE=$? ;;
  run) M="$1"; shift; "$UNITY" "${BASE[@]}" -executeMethod "$M" -quit "$@"; CODE=$? ;;
  *) echo "modo desconocido: $MODE"; exit 2 ;;
esac
grep -E "error CS[0-9]+|Shader error|Unhandled|executeMethod .* (threw|could not)|Scripts have compiler errors|HandleProjectAlreadyOpen|No valid Unity" "$LOG" | sort -u | head -40
if [ -f "$RES" ]; then python3 - "$RES" <<'P'
import sys,xml.etree.ElementTree as E
r=E.parse(sys.argv[1]).getroot(); print("tests:",r.get("total"),"ok:",r.get("passed"),"fallan:",r.get("failed"),"omitidos:",r.get("skipped"))
for c in r.iter("test-case"):
    if c.get("result")=="Failed": print("FALLA",c.get("fullname"),"|",(c.findtext("failure/message") or "").strip()[:400])
P
fi
echo "exit=$CODE log=$LOG"; exit $CODE
