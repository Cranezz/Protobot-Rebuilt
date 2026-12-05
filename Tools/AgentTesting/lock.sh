# Phase C (Locker): bash lock.sh "CMD" ... runs cs/_locker.cs per command (Play must be on); "sleep N" waits.
cd "$(dirname "$0")"; source lib.sh
for c in "$@"; do
  case "$c" in sleep*) sleep "${c#sleep }"; continue;; esac
  echo "$c" > ../../Temp/locker.txt; u cs/_locker.cs
done
