# stop Play, refresh, wait for the reload; prints compile errors
cd "$(dirname "$0")"
timeout 60 python -I umcp.py cs cs/t_playstop.cs >/dev/null; sleep 12
L="$LOCALAPPDATA/Unity/Editor/Editor.log"; n=$(grep -a -c "Domain Reload Profiling" "$L")
timeout 60 python -I umcp.py cs cs/t_refresh.cs >/dev/null
for i in $(seq 1 40); do sleep 5; m=$(grep -a -c "Domain Reload Profiling" "$L"); [ "$m" -gt "$n" ] && { echo reloaded; break; }
 s=$(grep -a -n "Requested through public api\|Reloading assemblies" "$L" | tail -1 | cut -d: -f1); tail -n +$s "$L" | grep -a -q "error CS" && break; done
s=$(grep -a -n "Requested through public api\|Reloading assemblies" "$L" | tail -1 | cut -d: -f1); tail -n +$s "$L" | grep -a "error CS" | sort -u | head | tee ../../Temp/rc_err.txt
[ -s ../../Temp/rc_err.txt ] && exit 1 || exit 0
