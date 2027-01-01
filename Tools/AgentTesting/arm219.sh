# arm219.sh "SWITCHES"...: how far the demo robot slides while its arm goes up, holds, comes down (one line per run)
cd "$(dirname "$0")"; . ./lib.sh; st(){ echo $1 > ../../Temp/steps.txt; call cs/t_step.cs 200 >/dev/null; }; m(){ echo read > ../../Temp/b35.txt; u cs/_b35.cs | head -1 | sed 's/.*main (\([^)]*\)).*/\1/' | tr -d '\r\n'; }
bash open219.sh "../../Sample Builds/Override Demo Robot.pbb" >/dev/null; for i in 1 2 3 4; do st 30; done
for t in "$@"; do echo "$t" > ../../Temp/flags219.txt; u cs/_setany.cs >/dev/null; u cs/_notnow.cs >/dev/null; echo sim > ../../Temp/b35.txt; u cs/_b35.cs >/dev/null; st 40; l="$(m)"
for p in 1 0 -1 0; do echo $p > ../../Temp/b195arm.txt; u cs/_b195arm.cs >/dev/null; st 45; st 45; l="$l | $(m)"; done; echo "$t: $l"; echo stop > ../../Temp/b35.txt; u cs/_b35.cs >/dev/null; st 5; done
echo "SpinBackOff=0 ShakeStopOff=0" > ../../Temp/flags219.txt; u cs/_setany.cs >/dev/null
