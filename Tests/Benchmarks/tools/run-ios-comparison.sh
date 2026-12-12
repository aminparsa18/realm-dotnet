#!/bin/bash
# Runs the Realm-vs-SQLite comparison on a connected iPhone, one benchmark class per app launch, and copies the results to a folder.
# Each launch first waits (up to 10 minutes) until the phone's thermal state is Nominal, and records the temperature state at its start
# and end, so throttling can be seen in the results. Keep the phone unlocked, awake and in the foreground.
#
# Usage: run-ios-comparison.sh <device id> <bundle id> <run name> <output folder> [job: default|short|dry]
# Device ids: xcrun devicectl list devices
set -u
device="$1"; bundle="$2"; run="$3"; out="$4"; job="${5:-default}"
mkdir -p "$out/logs"

classes="BulkInsertComparison SingleInsertComparison ReadByKeyComparison QueryFilterOrderComparison QueryTopComparison CountComparison \
UpdateComparison DeleteOneComparison DeleteManyComparison EnumerateAllComparison RelationComparison OpenComparison \
AggregateComparison TakeDistinctComparison EncryptionComparison EncryptedBulkInsertComparison"

for cls in $classes; do
  echo "$(date +%T) $cls"
  xcrun devicectl device process launch --device "$device" --console --terminate-existing "$bundle" \
    --headless --job "$job" --run "$run" --thermal-wait --filter "*Comparison.$cls.*" > "$out/logs/$cls.log" 2>&1
  grep -E "BENCHMARKS FAILED|Unhandled" "$out/logs/$cls.log" && echo "FAILED: $cls"
done

xcrun devicectl device copy from --device "$device" --domain-type appDataContainer --domain-identifier "$bundle" \
  --source "Documents/benchmarks/$run" --destination "$out/run"
echo "$(date +%T) finished"
