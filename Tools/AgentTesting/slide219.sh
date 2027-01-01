# slide219.sh "FLAGS"...: the 6-motor drive's straight, arc, spin and swings (t_slide.cs) with each set of test switches
cd "$(dirname "$0")"; . ./lib.sh; bash open219.sh "../../Sample Builds/6 Motor Drive (3.25 omni, 360 rpm).pbb" | tail -1; for i in 1 2 3 4; do echo 30 > ../../Temp/steps.txt; call cs/t_step.cs 200 >/dev/null; done
for t in "$@"; do echo "## $t"; echo "$t" > ../../Temp/flags219.txt; u cs/_setany.cs >/dev/null; u cs/t_slide.cs >/dev/null; for i in $(seq 1 16); do echo 40 > ../../Temp/steps.txt; call cs/t_step.cs 200 >/dev/null; u cs/t_slide_read.cs >/dev/null; case "$R" in *stop3*) break;; esac; done; echo "$R" | tr '\r' '\n' | cut -c1-140; done
echo "SpinBackOff=0 ShakeStopOff=0" > ../../Temp/flags219.txt; u cs/_setany.cs >/dev/null
