# unsaved.sh "calm FILE..." : opens each build (a copy) untouched; unsaved at once, after it settled, after more frames, after a look at the
# devices, after Simulate and back? All must say saved. "unsaved.sh edits FILE": each kind of edit alone, undone, redone, saved.
cd "$(dirname "$0")"; . ./lib.sh
st(){ echo $1 > ../../Temp/steps.txt; call cs/t_step.cs 200 >/dev/null || echo "$R"; }
n(){ printf '%s\n' "$@" > ../../Temp/unsaved.txt; u cs/t_unsaved.cs; }
g(){ echo "$1" > ../../Temp/gamblift.txt; u cs/_gamblift.cs >/dev/null; }
open(){ mkdir -p ../../Temp/pt; cp "$1" ../../Temp/pt/uns.pbb; echo "$(cd ../..; pwd -W)/Temp/pt/uns.pbb" > ../../Temp/openfile.txt; u cs/t_openreal.cs; }
say(){ local r; r=$(n check); printf "%s %s%s | " "$1" "$(echo "$r" | grep -o 'UNSAVED\|saved' | head -1)" "$(echo "$r" | grep -q 'settling True' && echo ' (settling)')"; }
kept(){ cmp -s "$1" ../../Temp/pt/uns.pbb && echo "file untouched" || echo "FILE REWRITTEN"; }   # (autosave would hide a false alarm by saving it)
what=$1; shift
case $what in
 calm) for f in "$@"; do echo "## $(basename "$f") $(open "$f")"; st 3; say opening; st 50; sleep 1.7; st 50; say settled; st 60; say later; n devices >/dev/null; st 20; say devices
   g sim; st 40; g stop; st 30; say simulated; n check | grep -o "[0-9.]* ms"; kept "$f"; n why | cut -c1-900 | tail -n +2 | head -5; done;;
 edits) open "$1"; st 50; sleep 3; st 60; say settled; for e in ${KINDS:-color multi drill turns insert inscolor port}; do r="$(n $e | cut -c1-60)"; st 3; printf "%s -> " "$r"; say edited
   if [ $e != port ]; then n undo >/dev/null; st 6; say undone; n redo >/dev/null; st 6; say redone; fi; n save >/dev/null; st 3; say "after saving"; [ $e != port ] && { n undo >/dev/null; st 6; say "undone after saving"; n save >/dev/null; }; echo; done;;
esac
