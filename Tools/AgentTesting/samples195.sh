# Every sample build: what HeldCheck/DriveCheck/doubles say, then 3 s standing in Simulate: how far and how fast things move.
cd "$(dirname "$0")"; . ./lib.sh
st(){ echo $1 > ../../Temp/steps.txt; call cs/t_step.cs 200 || echo "$R"; }
mkdir -p ../../Temp/pt
ls "${DIR:-../../Sample Builds}"/*.pbb | while read f; do
  case "$f" in *"${ONLY:-}"*) ;; *) continue;; esac
  echo "##### $(basename "$f")"
  cp "$f" ../../Temp/pt/sample.pbb; echo "$(cd ../..; pwd -W)/Temp/pt/sample.pbb" > ../../Temp/openfile.txt
  u cs/t_openfile.cs >/dev/null </dev/null; for i in $(seq 1 12); do st 30 </dev/null; done
  u cs/_heldcheck.cs </dev/null | cut -c1-230 | head -12
  u cs/_notnow.cs </dev/null >/dev/null; echo sim > ../../Temp/b35.txt; u cs/_b35.cs </dev/null >/dev/null
  for i in 1 2 3; do st 30 </dev/null; echo read > ../../Temp/b35.txt; u cs/_b35.cs </dev/null | head -3 | tr '\n' ' ' | cut -c1-200; echo; done
  echo stop > ../../Temp/b35.txt; u cs/_b35.cs </dev/null >/dev/null
done
