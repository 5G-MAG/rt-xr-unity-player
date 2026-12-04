#!/usr/bin/env bash
# License: 5G-MAG Public License (v1.0)
# Author: Nils Duval (MotionSpell)
# Copyright: (C) 2026 MotionSpell
#
# For full license terms please see the LICENSE file distributed with this program. If this file is missing then the
# license can be retrieved from https://www.5g-mag.com/license.

# Builds the MAF libraries for the Linux x86_64 player (libmaf.so, libmaf_cs.so, libavpipeline.so) from rt-xr-maf-native,
# at the commit the C# bindings of Packages/rt.xr.maf were generated from (rt-xr-maf-native.version), and copies them to
# Packages/rt.xr.maf/bin/linux/x86_64/ (git-ignored, like the Android libraries).
#
#   tools/build-maf-linux.sh [--src <rt-xr-maf-native checkout>] [--commit <ref>]
#
#   --src <path>     rt-xr-maf-native git checkout (default: ../rt-xr-maf-native next to this repository)
#   --commit <ref>   commit to build (default: the one in Packages/rt.xr.maf/rt-xr-maf-native.version)
#
# Needs meson, ninja, a C++17 compiler and the FFmpeg development packages of the system
# (sudo apt install meson ninja-build libavformat-dev libavcodec-dev libavutil-dev libswscale-dev libswresample-dev).
# The libraries link to the system FFmpeg, so the player needs those FFmpeg libraries installed where it runs.
# The checkout is not modified: the commit is exported with git archive into a temporary folder.
set -euo pipefail

ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
SRC="$ROOT/../rt-xr-maf-native"
COMMIT="$(tr -d '[:space:]' < "$ROOT/Packages/rt.xr.maf/rt-xr-maf-native.version")"
DEST="$ROOT/Packages/rt.xr.maf/bin/linux/x86_64"

usage() { sed -n '9,21p' "$0" | sed 's/^# \{0,1\}//'; }
die() { echo "build-maf-linux: $*" >&2; exit 1; }

while [ $# -gt 0 ]; do
    case "$1" in
        --src) [ $# -ge 2 ] || die "--src needs a path"; SRC="$2"; shift 2 ;;
        --commit) [ $# -ge 2 ] || die "--commit needs a ref"; COMMIT="$2"; shift 2 ;;
        -h|--help) usage; exit 0 ;;
        *) usage >&2; die "unknown option: $1" ;;
    esac
done

[ -d "$SRC/.git" ] || die "not a git checkout: $SRC (use --src)"
for tool in meson ninja pkg-config c++; do command -v "$tool" >/dev/null || die "$tool not found"; done
pkg-config --exists libavformat libavcodec libavutil libswscale libswresample || die "FFmpeg development packages not found (see --help)"

WORK="$(mktemp -d)"
trap 'rm -rf "$WORK"' EXIT

echo "build-maf-linux: rt-xr-maf-native $COMMIT from $SRC"
mkdir -p "$WORK/src"
git -C "$SRC" archive "$COMMIT" | tar -x -C "$WORK/src"

# avpipeline looks for FFmpeg in <dir>/include and <dir>/lib: point them at the system's
ffinc="$(pkg-config --variable=includedir libavcodec)"
[ -f "$ffinc/libavcodec/avcodec.h" ] || ffinc="$(dirname "$(dirname "$(find /usr/include -path '*/libavcodec/avcodec.h' | head -n 1)")")"
fflib="$(pkg-config --variable=libdir libavcodec)"
mkdir -p "$WORK/ffmpeg"
ln -s "$ffinc" "$WORK/ffmpeg/include"
ln -s "$fflib" "$WORK/ffmpeg/lib"

# -include cstring: utils.cpp uses memcpy without <cstring> (an error with GCC 15)
# rpath $ORIGIN: the libraries find each other in the player's Plugins folder
(
    cd "$WORK/src"
    meson setup build -Davpipeline=true -Dinstall_subdir=linux/x86_64 -Dcpp_args='-include cstring' \
        "-Dcpp_link_args=-Wl,-rpath,\$ORIGIN" -Davpipeline:avcodec_dir="$WORK/ffmpeg" > "$WORK/setup.log" 2>&1 \
        || { tail -n 30 "$WORK/setup.log"; exit 1; }
    meson compile -C build > "$WORK/compile.log" 2>&1 || { grep -E 'error|FAILED' "$WORK/compile.log" | head -n 30; exit 1; }
    meson install -C build --destdir "$WORK/stage" > "$WORK/install.log" 2>&1 || { tail -n 30 "$WORK/install.log"; exit 1; }
)

mkdir -p "$DEST"
# libmaf.so is not installed by meson: take it from the build tree (its runpath is only $ORIGIN)
cp "$WORK/src/build/subprojects/maf/libmaf.so" "$DEST/"
for lib in libmaf_cs.so libavpipeline.so; do
    found="$(find "$WORK/stage" -name "$lib" -type f | head -n 1)"
    [ -n "$found" ] || die "$lib was not installed"
    cp "$found" "$DEST/"
done
for lib in libmaf.so libmaf_cs.so libavpipeline.so; do
    rp="$(readelf -d "$DEST/$lib" | grep -oE 'runpath: \[[^]]*\]' || true)"
    echo "build-maf-linux: $DEST/$lib ${rp:-no runpath}"
done
