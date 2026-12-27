# (each copy has its own name: Autosave writes the open build back over one that is reused)
# The batch release gate, run the same before and after a change. "batch.sh roundtrip [part of a name]": every sample build and
# the copies in Temp/pt/chain_*.pbb: parts, ties and export triangles as opened, then saved and opened again.
# "batch.sh speed": Temp/pt/chain_a.pbb on Very Low, still and with its chain running. "batch.sh lifts A B ...": lifts by name.
cd "$(dirname "$0")"; . ./lib.sh
st(){ echo $1 > ../../Temp/steps.txt; call cs/t_step.cs 200 || echo "$R"; }
b(){ echo "$1" > ../../Temp/batch.txt; u cs/t_batch.cs; }
open(){ [ -f "../../Temp/pt/orig/$(basename "$1")" ] && cp "../../Temp/pt/orig/$(basename "$1")" "../../$1"; echo "$(cd ../..; pwd -W)/$1" > ../../Temp/openfile.txt; u cs/t_closewin.cs >/dev/null; u cs/t_openfile.cs >/dev/null; for i in 1 2 3 4; do st 15; done; }
g(){ echo "$1" > ../../Temp/gamblift.txt; u cs/_gamblift.cs | cut -c1-230; }
what=$1; shift; mkdir -p ../../Temp/pt
case $what in
 roundtrip) for f in "../../Sample Builds"/*.pbb ../../Temp/pt/chain_*.pbb; do case "$f" in *"${1:-}"*) ;; *) continue;; esac
   c=$((c+1)); T=Temp/pt/rt$(date +%H%M%S)_$c.pbb; cp "$f" ../../$T; open $T; a=$(b count); b save >/dev/null; open $T; z=$(b count)
   echo "$(basename "$f"): $a | again: $z"; done;;
 speed) open Temp/pt/chain_a.pbb; echo "still: $(b 'ft 100')"; b "quiet 0.3"; echo "running: $(b 'ft 100')"; b "quiet 0"; st 20;;
 lifts) for n in "$@"; do [ -f "../../Temp/pt/orig/$n.pbb" ] && cp "../../Temp/pt/orig/$n.pbb" ../../Temp/pt/; f=$(ls "../../Sample Builds"/*"$n"*.pbb ../../Temp/pt/*"$n"*.pbb 2>/dev/null | head -1); echo "## $f"; c=$((c+1)); T=Temp/pt/rt$(date +%H%M%S)_$c.pbb; cp "$f" ../../$T; open $T
   g sim; st 30; g read; for w in 1 -1; do g "drive $w" >/dev/null; for i in 1 2 3; do st 40; g read | head -3; done; done; g stop; st 5; done;;
esac
