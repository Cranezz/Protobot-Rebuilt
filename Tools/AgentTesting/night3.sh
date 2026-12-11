#!/bin/bash
cd "$(dirname "$0")"; source lib.sh
compile || exit 1
bash sheet.sh "default light"
bash play.sh "default synthwave"
bash code.sh "default light crimson"
