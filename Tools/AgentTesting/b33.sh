# Issue #33: a cascade lift rigged with one string over a post. Temp/openfile.txt = a COPY of the build (autosave writes
# to it). Opens it in Play, steps until screws connect, simulates, lifts up, lowers, holds; prints the string and slides.
cd "$(dirname "$0")"
. ./lib.sh
st(){ echo $1 > ../../Temp/steps.txt; call cs/t_step.cs 200 || fail "step: $R"; }
b(){ echo "$1" > ../../Temp/b33.txt; call cs/_b33.cs 120 || fail "_b33 $1: $R"; }
play
step "open"
b stop
u cs/t_openfile.cs
for i in $(seq 1 11); do st 30; done
step "simulate"
b sim; echo "$R"
st 30; b read; echo "settled: $R"
step "up"
b "drive ${UP:-1}"; for i in 1 2 3 4 5 6; do st ${N:-15}; b read; echo "up: $R"; done
step "down"
b "drive -${UP:-1}"; for i in 1 2 3 4 5 6; do st ${N:-15}; b read; echo "down: $R"; done
step "hold"
b "drive 0"; for i in 1 2 3; do st ${N:-15}; b read; echo "held: $R"; done
b stop
