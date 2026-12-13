#!/bin/bash
# features.sh [compile] [NAMES...]: records each feature video demo in Tools/Video/features (or the ones named, by the
# start of their file name) into C:/Dev/ProtobotRebuiltV2/Video/features/<name>, one fresh Play session each.
cd "$(dirname "$0")"
first=$1
if [ "$first" = "compile" ]; then shift; else first=""; fi
out=C:/Dev/ProtobotRebuiltV2/Video/features
for f in ../Video/features/*.demo; do
  name=$(basename "$f" .demo)
  if [ $# -gt 0 ]; then keep=0; for n in "$@"; do case "$name" in "$n"*) keep=1;; esac; done; [ $keep = 1 ] || continue; fi
  echo "=== $name"
  bash demo_run.sh "$(cd "$(dirname "$f")" && pwd -W)/$(basename "$f")" "$out/$name" $first 2>&1 | tail -3
  first=""
done
