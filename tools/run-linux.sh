#!/usr/bin/env bash
# Starts the Linux player headless, as an OpenXR app for a Monado runtime (electric-maple), the way hello_xr is started.
#
#   tools/run-linux.sh [--player <path>] [--runtime <json>] [--display] [--size WxH] [--log <file>] [-- <player args...>]
#
#   --player <path>   player executable (default: Build/linux/XRScenePlayer.x86_64)
#   --runtime <json>  OpenXR runtime manifest (default: $XR_RUNTIME_JSON, else the electric-maple dev manifest)
#   --display         use the current DISPLAY / WAYLAND_DISPLAY instead of a private Xvfb (to see the window)
#   --size WxH        size of the private Xvfb screen, which the window fills (default 64x64; larger to look at the mirror view)
#   --log <file>      player log file (default: Build/player.log; "-" for the terminal)
#   -- <args...>      arguments passed to the player, e.g. -- -xrtest "hello_xr|autoplay"
#
# The Unity player cannot start without a display server (it crashes in DisplayManagerVK::Initialize, even with -batchmode),
# while the XR images go to the runtime through OpenXR. So by default it runs full screen on a private 64x64 Xvfb display:
# no desktop session is needed, and the window costs almost nothing. Xvfb is stopped when the player exits.
set -euo pipefail

ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
PLAYER="$ROOT/Build/linux/XRScenePlayer.x86_64"
EM_RUNTIME="/mnt/shared/code/electric-maple/server/build/openxr_electricmaple-dev.json"
RUNTIME="${XR_RUNTIME_JSON:-$EM_RUNTIME}"
USE_DISPLAY=0 SIZE=64x64 LOGFILE="$ROOT/Build/player.log" PLAYER_ARGS=()

usage() { sed -n '2,11p' "$0" | sed 's/^# \{0,1\}//'; }
die() { echo "run-linux: $*" >&2; exit 1; }

while [ $# -gt 0 ]; do
    case "$1" in
        --player) [ $# -ge 2 ] || die "--player needs a path"; PLAYER="$2"; shift 2 ;;
        --runtime) [ $# -ge 2 ] || die "--runtime needs a file"; RUNTIME="$2"; shift 2 ;;
        --display) USE_DISPLAY=1; shift ;;
        --size) [ $# -ge 2 ] || die "--size needs WxH"; SIZE="$2"; shift 2 ;;
        --log) [ $# -ge 2 ] || die "--log needs a file"; LOGFILE="$2"; shift 2 ;;
        --) shift; PLAYER_ARGS=("$@"); break ;;
        -h|--help) usage; exit 0 ;;
        *) usage >&2; die "unknown option: $1" ;;
    esac
done

case "$LOGFILE" in -|/*) ;; *) LOGFILE="$PWD/$LOGFILE" ;; esac # the player runs from its own folder
[ -x "$PLAYER" ] || die "player not found: $PLAYER (build it with tools/build-linux.sh)"
[ -f "$RUNTIME" ] || die "OpenXR runtime manifest not found: $RUNTIME (set XR_RUNTIME_JSON or --runtime)"
export XR_RUNTIME_JSON="$RUNTIME"

XVFB_PID="" DISPFILE=""
cleanup()
{
    [ -n "$XVFB_PID" ] && kill "$XVFB_PID" 2>/dev/null
    [ -n "$DISPFILE" ] && rm -f "$DISPFILE"
    return 0
}
trap cleanup EXIT

if [ "$USE_DISPLAY" -eq 1 ]; then
    [ -n "${DISPLAY:-}" ] || [ -n "${WAYLAND_DISPLAY:-}" ] || die "--display: no DISPLAY or WAYLAND_DISPLAY set"
else
    command -v Xvfb >/dev/null || die "Xvfb not found (sudo apt install xvfb)"
    # Xvfb picks a free display number and writes it to the file once it accepts connections
    DISPFILE="$(mktemp)"
    # own session: Ctrl-C or timeout signal the whole process group, and Xvfb must outlive the player's shutdown
    setsid Xvfb -displayfd 3 -screen 0 "${SIZE}x24" -nolisten tcp 3>"$DISPFILE" 2>/dev/null &
    XVFB_PID=$!
    for _ in $(seq 100); do
        [ -s "$DISPFILE" ] && break
        kill -0 "$XVFB_PID" 2>/dev/null || die "Xvfb exited at start"
        sleep 0.1
    done
    DISPNUM="$(head -n 1 "$DISPFILE")"
    [ -n "$DISPNUM" ] || die "Xvfb did not start within 10 s"
    unset WAYLAND_DISPLAY
    export DISPLAY=":$DISPNUM"
fi

echo "run-linux: $PLAYER"
echo "run-linux: XR_RUNTIME_JSON=$XR_RUNTIME_JSON DISPLAY=${DISPLAY:-} log=$LOGFILE"
cd "$(dirname "$PLAYER")"
# a stop signal goes to the player, and Xvfb stays until the player has ended its OpenXR session and exited
"./$(basename "$PLAYER")" -screen-fullscreen 1 -logFile "$LOGFILE" "${PLAYER_ARGS[@]}" &
PLAYER_PID=$!
trap 'kill -TERM "$PLAYER_PID" 2>/dev/null' INT TERM
set +e
while :; do
    wait "$PLAYER_PID"
    status=$?
    kill -0 "$PLAYER_PID" 2>/dev/null || break # wait also returns when a trapped signal arrives
done
set -e
echo "run-linux: player exited with $status"
exit "$status"
