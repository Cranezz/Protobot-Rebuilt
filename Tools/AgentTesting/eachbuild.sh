# eachbuild.sh SCRIPT.cs FILE...: opens a copy of each build and runs the script on it. Each copy has its own name: Autosave wrote the open
# build back over a copy that reused one, and every build measured was the first. The parts say which build is open.
cd "$(dirname "$0")"; . ./lib.sh; mkdir -p ../../Temp/pt/each; s=$1; shift; i=0
for f in "$@"; do i=$((i+1)); n="e$(date +%H%M%S)_$i.pbb"; cp "$f" ../../Temp/pt/each/$n; echo "$(cd ../..; pwd -W)/Temp/pt/each/$n" > ../../Temp/openfile.txt; u cs/t_closewin.cs >/dev/null; o=$(u cs/t_openfile.cs)
  for k in 1 2; do echo 20 > ../../Temp/steps.txt; call cs/t_step.cs 200 >/dev/null || echo "$R"; done; echo "$(echo "$f" | grep -o '20[0-9-]* [0-9]* [^/]*' | head -1 | cut -c1-16)$(basename "$f"), ${o##*: }: $(u $s)"; done
