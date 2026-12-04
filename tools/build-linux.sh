#!/usr/bin/env bash
# License: 5G-MAG Public License (v1.0)
# Author: Nils Duval (MotionSpell)
# Copyright: (C) 2026 MotionSpell
#
# For full license terms please see the LICENSE file distributed with this program. If this file is missing then the
# license can be retrieved from https://www.5g-mag.com/license.

# Builds the Linux x86_64 player of this Unity project from the command line, and optionally starts it.
#
#   tools/build-linux.sh [--output <path>] [--dev] [--no-xr] [--run] [--no-build] [-- <player args...>]
#
#   --output <path>  where to write the player executable (default: Build/linux/XRScenePlayer.x86_64)
#   --dev            development build (pass -development to Unity)
#   --no-xr          build with no XR loader (pass -noXR to Unity)
#   --run            after building, start the player
#   --no-build       skip the build (with --run: start the existing player)
#   -- <args...>     arguments passed to the player, e.g. -- -xrtest "hello_xr|autoplay"
#
# Unity is found from ProjectSettings/ProjectVersion.txt in the Unity Hub folder; set UNITY to the editor executable to use
# another one. The Unity editor must not have this project open: batch mode cannot share it.
set -euo pipefail

ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
OUTPUT="Build/linux/XRScenePlayer.x86_64"
LOG="$ROOT/Build/build-linux.log"
DEV=0 NO_XR=0 RUN=0 BUILD=1 PLAYER_ARGS=()

usage() { sed -n '9,21p' "$0" | sed 's/^# \{0,1\}//'; }
die() { echo "build-linux: $*" >&2; exit 1; }

while [ $# -gt 0 ]; do
    case "$1" in
        --output) [ $# -ge 2 ] || die "--output needs a path"; OUTPUT="$2"; shift 2 ;;
        --dev) DEV=1; shift ;;
        --no-xr) NO_XR=1; shift ;;
        --run) RUN=1; shift ;;
        --no-build) BUILD=0; shift ;;
        --) shift; PLAYER_ARGS=("$@"); break ;;
        -h|--help) usage; exit 0 ;;
        *) usage >&2; die "unknown option: $1" ;;
    esac
done

case "$OUTPUT" in /*) PLAYER="$OUTPUT" ;; *) PLAYER="$ROOT/$OUTPUT" ;; esac

find_unity() {
    if [ -n "${UNITY:-}" ]; then
        [ -x "$UNITY" ] || die "UNITY is set but not executable: $UNITY"
        echo "$UNITY"; return
    fi
    local ver
    ver="$(sed -n 's/^m_EditorVersion: *//p' "$ROOT/ProjectSettings/ProjectVersion.txt" | tr -d '\r')"
    [ -n "$ver" ] || die "cannot read the Unity version from ProjectSettings/ProjectVersion.txt"
    local c
    for c in "/Applications/Unity/Hub/Editor/$ver/Unity.app/Contents/MacOS/Unity" \
             "$HOME/Unity/Hub/Editor/$ver/Editor/Unity" \
             "/opt/unity/editors/$ver/Editor/Unity"; do
        if [ -x "$c" ]; then echo "$c"; return; fi
    done
    die "Unity $ver not found in the Unity Hub folder; install it with the Linux Build Support (Mono) module, or set UNITY"
}

if [ "$BUILD" -eq 1 ]; then
    UNITY_BIN="$(find_unity)"
    mkdir -p "$(dirname "$LOG")"
    args=(-batchmode -quit -projectPath "$ROOT" -buildTarget Linux64
          -executeMethod BuildCli.BuildLinux -buildOutput "$PLAYER" -logFile "$LOG")
    [ "$DEV" -eq 1 ] && args+=(-development)
    [ "$NO_XR" -eq 1 ] && args+=(-noXR)
    # without an X or Wayland display (ssh, TTY) the editor needs -nographics, else it stops at "cannot open display"
    [ -z "${DISPLAY:-}" ] && [ -z "${WAYLAND_DISPLAY:-}" ] && args+=(-nographics)
    echo "build-linux: building with $UNITY_BIN (log: $LOG)"
    set +e
    "$UNITY_BIN" "${args[@]}"
    status=$?
    set -e
    if [ "$status" -ne 0 ]; then
        if grep -q "another Unity instance is running" "$LOG" 2>/dev/null; then
            die "the project is open in the Unity editor; close it and try again"
        fi
        grep -E "^BuildCli: |error CS[0-9]+|Error building Player" "$LOG" 2>/dev/null | tail -n 20 >&2 || true
        die "build failed (exit $status), see $LOG"
    fi
    grep "^BuildCli: " "$LOG" | tail -n 1 || true
    [ -f "$PLAYER" ] || die "Unity reported success but $PLAYER is missing"
    echo "build-linux: $PLAYER"
fi

if [ "$RUN" -eq 1 ]; then
    if [ ! -f "$PLAYER" ]; then
        die "player not found: $PLAYER"
    fi
    if [ -z "${DISPLAY:-}" ] && [ -z "${WAYLAND_DISPLAY:-}" ]; then
        die "no DISPLAY or WAYLAND_DISPLAY set; run from a desktop session or set DISPLAY"
    fi
    echo "build-linux: XR_RUNTIME_JSON=${XR_RUNTIME_JSON:-<system default>}"
    cd "$(dirname "$PLAYER")"
    exec "./$(basename "$PLAYER")" -logFile - "${PLAYER_ARGS[@]}"
fi
