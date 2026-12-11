#!/bin/bash
cd "$(dirname "$0")"; source lib.sh
u cs/_reimp.cs >/dev/null; sleep 3
compile || exit 1
bash props.sh "synthwave light"
