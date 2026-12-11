#!/bin/bash
cd "$(dirname "$0")"; source lib.sh
compile || exit 1
bash play.sh "default light synthwave"
bash sim.sh "default light aurora"
