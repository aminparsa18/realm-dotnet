#!/bin/bash
# Measures first use of each database in a freshly started app process on a connected iPhone: native library load, open, first lookup,
# first filtered query. One app launch per measurement; the order of the engines rotates between rounds so no engine always goes first.
# The files are created by a "prepare" launch first; they are in the OS file cache afterwards, so this is a cold process, not a cold disk.
#
# Usage: run-ios-cold-start.sh <device id> <bundle id> <output folder> [rounds, default 7]
set -u
device="$1"; bundle="$2"; out="$3"; rounds="${4:-7}"
mkdir -p "$out"
modes=(realm realm-encrypted sqlite-net mds)

# macOS has no timeout(1); perl's alarm kills a launch that never returns (devicectl occasionally hangs), and the launch is retried once.
launch() {
  local attempt output
  for attempt in 1 2; do
    output=$(perl -e 'alarm 90; exec @ARGV' xcrun devicectl device process launch --device "$device" --console --terminate-existing "$bundle" --headless --cold-start "$1" 2>&1)
    if echo "$output" | grep -q "COLDSTART"; then echo "$output"; return; fi
    echo "launch of $1 produced no result (attempt $attempt)" >&2
  done
}

launch prepare > "$out/prepare.log"
for ((round = 0; round < rounds; round++)); do
  for ((i = 0; i < ${#modes[@]}; i++)); do
    mode="${modes[$(((i + round) % ${#modes[@]}))]}"
    launch "$mode" | grep "COLDSTART" | sed 's/.*COLDSTART //' >> "$out/cold-start.jsonl"
  done
  echo "$(date +%T) round $((round + 1)) of $rounds"
done
