# Loads each sample with HoleDetector's nested-hole rule off, then on, and compares what every screw/shaft connects to
# (part ids without uids: a sample loaded twice gets new uids). Usage: bash sample_conns.sh "A.pbb" "B.pbb" ...
cd "$(dirname "${BASH_SOURCE[0]}")" || exit 1
. ./lib.sh
for name in "$@"; do
  for mode in off on; do
    echo "$mode" > ../../Temp/conns.txt; u cs/_conns.cs >/dev/null
    echo "$name" > ../../Temp/sample.txt; u cs/t_loadsample.cs >/dev/null
    sleep 50
    echo "dump $mode" > ../../Temp/conns.txt; r=$(u cs/_conns.cs)
    echo "$name [$mode] $r"
  done
  python -I - <<'PY'
import re,collections
def load(p): return collections.Counter(re.sub(r'#\d+','',l.strip()) for l in open(p,encoding='utf-8'))
a=load('../../Temp/conns_off.txt'); b=load('../../Temp/conns_on.txt')
print('   only old:', dict(a-b)); print('   only new:', dict(b-a))
PY
done
echo "on" > ../../Temp/conns.txt; u cs/_conns.cs >/dev/null
