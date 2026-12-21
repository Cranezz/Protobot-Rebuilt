# Issue #33: the lift reversed mid-travel (as a player tapping J/K): up UPF frames, down DNF frames, read every 15.
# Run b33.sh first (it opens the build); this restarts the simulation.
cd "$(dirname "$0")"
. ./lib.sh
st(){ echo $1 > ../../Temp/steps.txt; call cs/t_step.cs 200 || fail "step: $R"; }
b(){ echo "$1" > ../../Temp/b33.txt; call cs/_b33.cs 120 || fail "_b33 $1: $R"; }
sl(){ b read; echo "$1 $(echo "$R" | head -1 | cut -c1-80) | $(echo "$R" | sed -n 2p) | $(echo "$R" | grep '^cascade rope' | cut -c14-80) | $(echo "$R" | grep '^string' | cut -c1-60)"; }
b stop; b sim; st 60; sl settled
for r in 1 2 3; do
  b "drive 1"; for i in $(seq 1 ${UPN:-5}); do st 15; sl up; done
  b "drive -1"; for i in $(seq 1 ${DNN:-5}); do st 15; sl down; done
done
b "drive 0"; for i in 1 2 3 4; do st 15; sl held; done
b stop
