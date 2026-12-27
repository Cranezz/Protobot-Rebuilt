# frames58.sh FILE...: opens a copy of each build, starts Simulate and prints each string's frame and moving points (#58: which
# body a string's walls are held to). Compare the output before and after a change to Sandbox.MakeString.
cd "$(dirname "$0")"; . ./lib.sh; mkdir -p ../../Temp/pt/each; i=0
st(){ echo $1 > ../../Temp/steps.txt; call cs/t_step.cs 200 >/dev/null || echo "$R"; }
for f in "$@"; do i=$((i+1)); n="f$(date +%H%M%S)_$i.pbb"; cp "$f" ../../Temp/pt/each/$n; echo "$(cd ../..; pwd -W)/Temp/pt/each/$n" > ../../Temp/openfile.txt
  u cs/t_closewin.cs >/dev/null; u cs/t_openfile.cs >/dev/null; st 15; st 15
  echo sim > ../../Temp/s58.txt; u cs/_s58.cs >/dev/null; st 10; echo "## $(basename "$(dirname "$f")")/$(basename "$f")"; u cs/_s58frames.cs; u cs/_s58ropes.cs
  echo stop > ../../Temp/s58.txt; u cs/_s58.cs >/dev/null; st 3; done
