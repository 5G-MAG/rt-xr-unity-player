#!/usr/bin/env bash
# License: 5G-MAG Public License (v1.0)
# Author: Nils Duval (MotionSpell)
# Copyright: (C) 2026 MotionSpell
#
# For full license terms please see the LICENSE file distributed with this program. If this file is missing then the
# license can be retrieved from https://www.5g-mag.com/license.

# Starts the Linux player headless, as an OpenXR app for a Monado runtime (electric-maple), the way hello_xr is started.
#
#   tools/run-linux.sh [options] [--scene <name>] [-- <player args...>]
#
#   --scene <name>    open a scene of the Paths file and play it (same as -- -xrtest "<name>|autoplay")
#   --restart         start the player again each time it quits by itself (server stopped or restarted); Ctrl-C ends
#   --wait <s>        wait up to <s> seconds for the runtime's socket before each start (default 30; 0: do not wait)
#   --socket <path>   runtime socket to wait for (default: $XDG_RUNTIME_DIR/em_comp_ipc, electric-maple's)
#   --player <path>   player executable (default: Build/linux/XRScenePlayer.x86_64)
#   --runtime <json>  OpenXR runtime manifest (default: $XR_RUNTIME_JSON, else the system's active OpenXR runtime)
#   --display         use the current DISPLAY / WAYLAND_DISPLAY instead of a private Xvfb (to see the window)
#   --size WxH        size of the private Xvfb screen, which the window fills (default 64x64; larger to look at the mirror view)
#   --log <file>      player log file (default: Build/player.log; "-" for the terminal); with --restart, each run overwrites it
#   -- <args...>      arguments passed to the player, e.g. -- -xrtest "hello_xr|autoplay"
#
# The player quits by itself when the runtime ends its session or goes away (unity-openxr-linux), so with --restart a
# server restart is followed by a new player once the runtime's socket answers again.
#
# The Unity player cannot start without a display server (it crashes in DisplayManagerVK::Initialize, even with -batchmode),
# while the XR images go to the runtime through OpenXR. So by default it runs full screen on a private 64x64 Xvfb display:
# no desktop session is needed, and the window costs almost nothing. Xvfb is stopped when the player exits.
set -euo pipefail

ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
PLAYER="$ROOT/Build/linux/XRScenePlayer.x86_64"
RUNTIME="${XR_RUNTIME_JSON:-}"
USE_DISPLAY=0 SIZE=64x64 LOGFILE="$ROOT/Build/player.log" PLAYER_ARGS=() SCENE="" RESTART=0 WAIT=30
SOCKET="${XDG_RUNTIME_DIR:-/run/user/$(id -u)}/em_comp_ipc"

usage() { sed -n '9,27p' "$0" | sed 's/^# \{0,1\}//'; }
die() { echo "run-linux: $*" >&2; exit 1; }

while [ $# -gt 0 ]; do
    case "$1" in
        --player) [ $# -ge 2 ] || die "--player needs a path"; PLAYER="$2"; shift 2 ;;
        --runtime) [ $# -ge 2 ] || die "--runtime needs a file"; RUNTIME="$2"; shift 2 ;;
        --scene) [ $# -ge 2 ] || die "--scene needs a name"; SCENE="$2"; shift 2 ;;
        --restart) RESTART=1; shift ;;
        --wait) [ $# -ge 2 ] || die "--wait needs seconds"; WAIT="$2"; shift 2 ;;
        --socket) [ $# -ge 2 ] || die "--socket needs a path"; SOCKET="$2"; shift 2 ;;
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
# without one, the OpenXR loader uses the active runtime (active_runtime.json under ~/.config/openxr/1 or /etc/xdg/openxr/1)
if [ -n "$RUNTIME" ]; then
    [ -f "$RUNTIME" ] || die "OpenXR runtime manifest not found: $RUNTIME"
    export XR_RUNTIME_JSON="$RUNTIME"
fi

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

[ -n "$SCENE" ] && PLAYER_ARGS=(-xrtest "$SCENE|autoplay" "${PLAYER_ARGS[@]}")

# true once something accepts connections on the runtime's socket (a stale socket file is not enough)
runtime_up() { python3 -c 'import socket,sys; s=socket.socket(socket.AF_UNIX); s.settimeout(1); s.connect(sys.argv[1])' "$SOCKET" 2>/dev/null; }
wait_runtime()
{
    [ "$WAIT" -gt 0 ] || return 0
    runtime_up && return 0
    echo "run-linux: waiting up to ${WAIT}s for the runtime ($SOCKET)"
    local end=$((SECONDS + WAIT))
    while [ $SECONDS -lt $end ]; do
        [ "$STOP" -eq 1 ] && return 1
        runtime_up && return 0
        sleep 1
    done
    echo "run-linux: the runtime does not answer on $SOCKET (start the server, or --wait 0)" >&2
    return 1
}

echo "run-linux: $PLAYER"
echo "run-linux: XR_RUNTIME_JSON=${XR_RUNTIME_JSON:-<active runtime>} DISPLAY=${DISPLAY:-} log=$LOGFILE"
cd "$(dirname "$PLAYER")"
# a stop signal goes to the player, and Xvfb stays until the player has ended its OpenXR session and exited
STOP=0 PLAYER_PID=""
trap 'STOP=1; [ -n "$PLAYER_PID" ] && kill -TERM "$PLAYER_PID" 2>/dev/null' INT TERM
status=0
while :; do
    if ! wait_runtime; then
        [ "$STOP" -eq 1 ] && break
        status=3
        [ "$RESTART" -eq 1 ] && continue
        break
    fi
    "./$(basename "$PLAYER")" -screen-fullscreen 1 -logFile "$LOGFILE" "${PLAYER_ARGS[@]}" &
    PLAYER_PID=$!
    set +e
    while :; do
        wait "$PLAYER_PID"
        status=$?
        kill -0 "$PLAYER_PID" 2>/dev/null || break # wait also returns when a trapped signal arrives
    done
    set -e
    PLAYER_PID=""
    echo "run-linux: player exited with $status"
    [ "$RESTART" -eq 1 ] && [ "$STOP" -eq 0 ] || break
    sleep 2 # let the runtime notice the old client is gone
    echo "run-linux: restarting the player"
done
exit "$status"
