#!/usr/bin/env bash
# License: 5G-MAG Public License (v1.0)
# Author: Nils Duval (MotionSpell)
# Copyright: (C) 2026 MotionSpell
#
# For full license terms please see the LICENSE file distributed with this program. If this file is missing then the
# license can be retrieved from https://www.5g-mag.com/license.

# Builds the Android app (XRScenePlayer scene) from the command line, and optionally installs and starts it: the phone app (ARCore)
# by default, the Meta Quest app (OpenXR) with --quest.
#
#   tools/build-android.sh [--quest] [--output <apk>] [--dev] [--install] [--run] [-s <serial>] [--no-build]
#
#   --quest         build for Meta Quest (OpenXR loader instead of ARCore, for this build only)
#   --output <apk>  where to write the APK (default: Build/phone/rt-xr-unity-player.apk,
#                   or Build/quest/rt-xr-unity-player-quest.apk with --quest)
#   --dev           development build
#   --install       install the APK on the connected device (adb install -r)
#   --run           install, then start the app
#   -s <serial>     the adb device to use when several are connected
#   --no-build      skip the build and only install or run the existing APK
#
# Unity is found from ProjectSettings/ProjectVersion.txt in the Unity Hub folder; set UNITY to the editor executable to use
# another one. The Unity editor must not have this project open: batch mode cannot share it.
#
# A build in batch mode rewrites some tracked files (Player and XR settings) and deletes the tracked .meta files of the
# libraries of other platforms (macOS, Windows) that a checkout for Android does not hold. Files that were unchanged before
# the build are put back afterwards; the script lists them.
set -euo pipefail

ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
PACKAGE="com.fivegmag.rtxrplayer"
ACTIVITY="com.unity3d.player.UnityPlayerActivity"
OUTPUT=""
LOG="$ROOT/Build/build-android.log"
DEV=0 INSTALL=0 RUN=0 BUILD=1 SERIAL="" QUEST=0

usage() { sed -n '2,17p' "$0" | sed 's/^# \{0,1\}//'; }
die() { echo "build-android: $*" >&2; exit 1; }

while [ $# -gt 0 ]; do
    case "$1" in
        --output) [ $# -ge 2 ] || die "--output needs a path"; OUTPUT="$2"; shift 2 ;;
        --quest) QUEST=1; shift ;;
        --dev) DEV=1; shift ;;
        --install) INSTALL=1; shift ;;
        --run) INSTALL=1; RUN=1; shift ;;
        -s) [ $# -ge 2 ] || die "-s needs a device serial"; SERIAL="$2"; shift 2 ;;
        --no-build) BUILD=0; shift ;;
        -h|--help) usage; exit 0 ;;
        *) usage >&2; die "unknown option: $1" ;;
    esac
done

if [ -z "$OUTPUT" ]; then
    if [ "$QUEST" -eq 1 ]; then OUTPUT="Build/quest/rt-xr-unity-player-quest.apk"; else OUTPUT="Build/phone/rt-xr-unity-player.apk"; fi
fi
case "$OUTPUT" in /*) APK="$OUTPUT" ;; *) APK="$ROOT/$OUTPUT" ;; esac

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
    die "Unity $ver not found in the Unity Hub folder; install it with the Android module, or set UNITY"
}

# tracked files the build may change or delete: restored afterwards when they had no local change before the build
GUARDED=(ProjectSettings Assets/XR Packages/rt.xr.maf)
guarded_clean() { git -C "$ROOT" diff --name-only -- "${GUARDED[@]}" 2>/dev/null || true; }
restore_guarded() {
    local before="$1" after changed
    after="$(guarded_clean)"
    # only what Unity changes: deleted files, and the settings assets it rewrites (never other edits made during the build)
    changed="$(printf '%s\n' "$after" | grep -Fxv -f <(printf '%s\n' "$before") | sed '/^$/d' |
        while IFS= read -r f; do
            if [ ! -e "$ROOT/$f" ] || [[ "$f" == ProjectSettings/*.asset ]] || [[ "$f" == Assets/XR/*.asset ]]; then echo "$f"; fi
        done || true)"
    [ -n "$changed" ] || return 0
    echo "build-android: putting back $(echo "$changed" | wc -l) tracked file(s) the build changed or deleted:"
    echo "$changed" | sed 's/^/    /'
    echo "$changed" | (cd "$ROOT" && xargs -d '\n' git checkout --)
}

if [ "$BUILD" -eq 1 ]; then
    UNITY_BIN="$(find_unity)"
    IN_GIT=0
    git -C "$ROOT" rev-parse --is-inside-work-tree >/dev/null 2>&1 && IN_GIT=1
    [ "$IN_GIT" -eq 1 ] && BEFORE="$(guarded_clean)"
    mkdir -p "$(dirname "$LOG")"
    args=(-batchmode -quit -projectPath "$ROOT" -buildTarget Android
          -executeMethod BuildCli.BuildAndroid -buildOutput "$APK" -logFile "$LOG")
    [ "$DEV" -eq 1 ] && args+=(-development)
    [ "$QUEST" -eq 1 ] && args+=(-quest)
    echo "build-android: building with $UNITY_BIN (log: $LOG)"
    set +e
    "$UNITY_BIN" "${args[@]}"
    status=$?
    set -e
    [ "$IN_GIT" -eq 1 ] && restore_guarded "$BEFORE"
    if [ "$status" -ne 0 ]; then
        if grep -q "another Unity instance is running" "$LOG" 2>/dev/null; then
            die "the project is open in the Unity editor; close it and try again"
        fi
        if [ "$status" -eq 198 ] || grep -qiE "No valid Unity Editor license|License is not active|licen[cs]e.*(not found|invalid|expired)" "$LOG" 2>/dev/null; then
            die "Unity has no active licence: sign in to Unity Hub and activate a licence (Hub > Preferences > Licenses), then try again"
        fi
        if grep -qiE "Android SDK not found|Unable to (find|locate) Android SDK|Android NDK not found|JDK not found|Java Development Kit .*not found" "$LOG" 2>/dev/null; then
            die "Unity found no Android SDK, NDK or JDK: install the Android Build Support module with its OpenJDK and Android SDK & NDK Tools in Unity Hub, or set them in Edit > Preferences > External Tools (see README, Requirements)"
        fi
        grep -E "^BuildCli: |error CS[0-9]+|Error building Player" "$LOG" 2>/dev/null | tail -n 20 >&2 || true
        die "build failed (exit $status), see $LOG"
    fi
    grep "^BuildCli: " "$LOG" | tail -n 1 || true
    [ -f "$APK" ] || die "Unity reported success but $APK is missing"
    echo "build-android: $APK"
fi

if [ "$INSTALL" -eq 1 ]; then
    command -v adb >/dev/null 2>&1 || die "adb not found on the PATH"
    [ -f "$APK" ] || die "no APK at $APK"
    ADB=(adb)
    [ -n "$SERIAL" ] && ADB+=(-s "$SERIAL")
    "${ADB[@]}" get-state >/dev/null 2>&1 || die "no device connected (or several: choose one with -s <serial>)"
    echo "build-android: installing on $("${ADB[@]}" get-serialno)"
    set +e
    out="$("${ADB[@]}" install -r "$APK" 2>&1)"
    status=$?
    set -e
    echo "$out"
    if [ "$status" -ne 0 ] || echo "$out" | grep -q "Failure"; then
        if echo "$out" | grep -q "INSTALL_FAILED_UPDATE_INCOMPATIBLE"; then
            die "the device has the app signed with another key (built on another computer): uninstall it first with '${ADB[*]} uninstall $PACKAGE' (this removes its data, including the content in its data folder), then run again"
        fi
        die "adb install failed"
    fi
    if [ "$RUN" -eq 1 ]; then
        "${ADB[@]}" shell am start -S -n "$PACKAGE/$ACTIVITY"
    fi
fi
