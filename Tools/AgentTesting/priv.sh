# Phase B (private replays): bash priv.sh "CMD" ... runs cs/_private.cs per command (Play must be on).
cd "$(dirname "$0")"; source lib.sh
for c in "$@"; do
  case "$c" in sleep*) sleep "${c#sleep }"; continue;; esac
  echo "$c" > ../../Temp/private.txt; u cs/_private.cs
done
