#!/bin/bash
# compile, then the Shop/Inventory shots and the Simulate shots
cd "$(dirname "$0")"; source lib.sh
compile || exit 1
bash locker2.sh "${1:-default light}"
bash sim.sh "${2:-default light aurora}"
