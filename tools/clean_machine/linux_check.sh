#!/bin/sh
# Runs inside a clean Linux container: unpacks a download, starts the client and plays a short match against the host.
# It uses only sh, tar, timeout, grep and sed, and no Python, because Python would pull in libraries that the game may
# need and so hide a missing one. The tool in tools/clean_machine passes everything in as arguments:
#   1 the packages to install (space separated, may be empty)
#   2 the extra packages for a picture (space separated, may be empty)
#   3 the path of the archive
#   4 the line that the client prints when it is ready
#   5 the prefixes of the lines that mean an error, separated by |
#   6 the host's settings file text
#   7 "picture" or "no-picture"
#   8 and on: client output lines that are harmless, each matched by its exact text
# It prints CLEAN CHECK PASSED or CLEAN CHECK FAILED: <reason>, and exits with 0 or 1.

PACKAGES=$1
PICTURE_PACKAGES=$2
ARCHIVE=$3
READY_LINE=$4
ERROR_PREFIXES=$5
SETTINGS=$6
PICTURE=$7
shift 7

WORK=/tmp/aw-clean
LISTEN_WAIT_SECONDS=300

fail() {
    echo "CLEAN CHECK FAILED: $1"
    exit 1
}

mkdir -p "$WORK/home" "$WORK/data" "$WORK/config" "$WORK/cache" "$WORK/matches" "$WORK/logs" "$WORK/unpacked" || fail "could not make the work folders"
export HOME="$WORK/home" XDG_DATA_HOME="$WORK/data" XDG_CONFIG_HOME="$WORK/config" XDG_CACHE_HOME="$WORK/cache"

if [ "$PICTURE" = "picture" ]; then
    PACKAGES="$PACKAGES $PICTURE_PACKAGES"
fi
if [ -n "$(echo "$PACKAGES" | tr -d ' ')" ]; then
    export DEBIAN_FRONTEND=noninteractive
    apt-get update -qq || fail "apt-get update failed"
    # shellcheck disable=SC2086
    apt-get install -y -qq --no-install-recommends $PACKAGES || fail "apt-get install failed"
fi

tar -xzf "$ARCHIVE" -C "$WORK/unpacked" || fail "the archive could not be unpacked"
TOP=$(ls "$WORK/unpacked" | head -n 1)
[ -n "$TOP" ] || fail "the archive holds nothing"
cd "$WORK/unpacked/$TOP" || fail "the top folder is missing"

# Step 1 of the check: the client starts headless, prints its ready line and no error line.
timeout 120 ./AgentWars.x86_64 --headless --quit-after 120 > "$WORK/client.log" 2>&1
CLIENT_CODE=$?
cat "$WORK/client.log"
[ "$CLIENT_CODE" -eq 0 ] || fail "the client exited with code $CLIENT_CODE"
grep -qF "$READY_LINE" "$WORK/client.log" || fail "the client never printed its ready line"
: > "$WORK/allowed.txt"
for line in "$@"; do
    printf '%s\n' "$line" >> "$WORK/allowed.txt"
done
sed 's/^[[:space:]]*//' "$WORK/client.log" | grep -E "^($ERROR_PREFIXES)" | grep -v -x -F -f "$WORK/allowed.txt" > "$WORK/errors.txt"
if [ -s "$WORK/errors.txt" ]; then
    head -n 5 "$WORK/errors.txt"
    fail "the client printed an error line"
fi

if [ "$PICTURE" = "picture" ]; then
    timeout 300 xvfb-run -a ./AgentWars.x86_64 --resolution 960x540 -- map=western_europe screenshot="$WORK/picture.png"
    [ -s "$WORK/picture.png" ] || fail "the client drew no picture"
fi

# Step 2: the dedicated host finds the download's packs by itself and plays a short match with the joiner.
printf '%s' "$SETTINGS" > "$WORK/settings.json"
HOST=$(ls -d data_*/AgentWars.Host 2>/dev/null | head -n 1)
[ -n "$HOST" ] || fail "the download holds no host program"
timeout 900 "./$HOST" dedicated --settings "$WORK/settings.json" --matches "$WORK/matches" --logs "$WORK/logs" > "$WORK/host.log" 2>&1 &
HOST_PID=$!

WAITED=0
PORT=
while [ "$WAITED" -lt "$LISTEN_WAIT_SECONDS" ]; do
    PORT=$(sed -n 's/^.*Listening on port \([0-9][0-9]*\).*$/\1/p' "$WORK/host.log" | head -n 1)
    [ -n "$PORT" ] && break
    kill -0 "$HOST_PID" 2>/dev/null || break
    sleep 1
    WAITED=$((WAITED + 1))
done
if [ -z "$PORT" ]; then
    cat "$WORK/host.log"
    kill "$HOST_PID" 2>/dev/null
    fail "the host never said that it was listening"
fi

timeout 600 "./$HOST" join --seat 1 --port "$PORT" > "$WORK/join.log" 2>&1
JOIN_CODE=$?
if [ "$JOIN_CODE" -ne 0 ]; then
    kill "$HOST_PID" 2>/dev/null
fi
wait "$HOST_PID"
HOST_CODE=$?
cat "$WORK/host.log"
cat "$WORK/join.log"
[ "$JOIN_CODE" -eq 0 ] || fail "the joiner exited with code $JOIN_CODE"
[ "$HOST_CODE" -eq 0 ] || fail "the host exited with code $HOST_CODE"
grep -qF "The match ended" "$WORK/host.log" || fail "the host never said that the match ended"

echo "CLEAN CHECK PASSED"
exit 0
