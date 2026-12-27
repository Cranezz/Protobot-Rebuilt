# stuck39.sh N M: (#39's build, LIFT39) N fresh Play sessions, in each M openings, in each two Simulate starts: K held, does the lift climb?
# Prints the height of the first stage (0.147) after K; under 12 = stuck.
cd "$(dirname "$0")"; . ./lib.sh
off(){ call cs/t_playstop.cs || true; wait_play False 90; }
on(){ call cs/t_playunfocused.cs || true; for i in 1 2 3; do state; [ "$P" = True ] && break; call cs/play.cs || true; wait_play True 240 && break; done; sleep 3; }
st(){ echo $1 > ../../Temp/steps.txt; call cs/t_step.cs 200 >/dev/null || echo "$R"; }
b(){ echo "$1" > ../../Temp/b39.txt; u cs/_b39.cs; }
g(){ echo "$1" > ../../Temp/gamblift.txt; u cs/_gamblift.cs >/dev/null; }
h(){ b read | grep -o " 0.147:[0-9.]*" | cut -d: -f2; }
mkdir -p ../../Temp/pt
ONE=${ONE:-2}; for p in $(seq 1 $1); do off; on; u cs/t_closewin.cs >/dev/null; for o in $(seq 1 $2); do cp "$LIFT39" ../../Temp/pt/lift39.pbb; echo "$(cd ../..; pwd -W)/Temp/pt/lift39.pbb" > ../../Temp/openfile.txt; u cs/t_openfile.cs >/dev/null; for i in 1 2 3; do st 30; done
  for s in $(seq 1 $ONE); do g sim; st 30; [ -n "$PROBE" ] && u $PROBE > "$OUT/p$p.o$o.s$s.txt"; a=$(h); b "hold K" >/dev/null; for i in 1 2 3; do st 40; done; z=$(h); b free >/dev/null; g stop; st 5
    printf "play %s open %s start %s: %s -> %s %s\n" $p $o $s "$a" "$z" "$(awk -v z="$z" 'BEGIN{print z<12?"STUCK":""}')"; done; done; done
