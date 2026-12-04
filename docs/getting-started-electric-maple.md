# Getting started: the XR Scene Player on a Linux server, streamed to a Quest 3 with electric-maple

This guide takes a Linux machine from nothing to a Quest 3 showing a 5G-MAG scene rendered by the XR Scene Player on
the server. The player runs headless as the OpenXR application of [electric-maple](https://gitlab.freedesktop.org/monado/electric-maple)
(a Monado based streaming server), in place of `hello_xr`; the Quest runs electric-maple's client app.

```
 Linux server (NVIDIA GPU)                                        Quest 3 (same network)
 ┌────────────────────────────────────────────────────┐          ┌──────────────────────────┐
 │ XRScenePlayer.x86_64 ──OpenXR──▶ electric_maple_server ──WebRTC──▶ electric-maple client │
 │ (unity-openxr-linux)   (Monado)   encodes the frames  ◀──poses, controllers──           │
 └────────────────────────────────────────────────────┘          └──────────────────────────┘
```

It is written so that a person or a Claude Code session can follow it step by step: each step ends with a **Check**.
Steps marked **[human]** need someone at a desktop, at the Quest or with `sudo`. Background and options are in
[linux-server.md](linux-server.md); the design and test results in [linux-openxr-provider-plan.md](linux-openxr-provider-plan.md).

## 0. What you need

- **Server:** Linux x86_64 with an NVIDIA GPU and its proprietary driver (tested: Ubuntu 26.04, RTX 3070 8 GB,
  driver 595). The player and the server share the GPU: stop other large GPU jobs while testing.
- **Headset:** a Meta Quest 3 with developer mode on, on the same network as the server, reachable with `adb`.
- **Accounts:** a Unity ID (a Unity Personal license is enough).
- About 30 GB of disk (Unity, Android SDK, the repositories and their builds).

Tested versions: Unity 6000.3.23f1, electric-maple `main` (Monado v25.0.0-187), FFmpeg 8, GStreamer 1.28.

## 1. Folder layout

Put the four repositories side by side; the scripts expect `rt-xr-maf-native` next to `rt-xr-unity-player`.

```bash
mkdir -p ~/xr && cd ~/xr
git clone --recursive -b feature/linux-split-rendering https://github.com/5G-MAG/rt-xr-unity-player.git
git clone https://github.com/5G-MAG/rt-xr-maf-native.git
git clone https://github.com/5G-MAG/rt-xr-content.git          # needs git-lfs, see step 5
git clone --recursive https://gitlab.freedesktop.org/monado/electric-maple.git
```

`rt-xr-unity-player` brings the `rt.xr.gltfast` submodule. The Linux XR provider,
[unity-openxr-linux](https://github.com/nlsdvl/unity-openxr-linux), is a git package that Unity downloads by itself
(`Packages/manifest.json`).

**Check:** `git -C rt-xr-unity-player submodule status` shows a commit for `Packages/rt.xr.gltfast` (no leading `-`).

## 2. System packages [human: sudo]

```bash
sudo apt install git git-lfs build-essential cmake ninja-build meson pkg-config python3 xvfb adb \
    libavformat-dev libavcodec-dev libavutil-dev libswscale-dev libswresample-dev \
    libeigen3-dev gstreamer1.0-plugins-good gstreamer1.0-plugins-bad gstreamer1.0-plugins-ugly gstreamer1.0-nice \
    libgstreamer-plugins-bad1.0-dev libgstreamer-plugins-base1.0-dev libgstreamer1.0-dev libjson-glib-dev \
    glslang-tools libbsd-dev libgl1-dev libsystemd-dev libvulkan-dev libx11-dev libx11-xcb-dev libxxf86vm-dev \
    vulkan-tools
```

- `xvfb`: the Unity player needs an X display even when its images go to OpenXR; the launcher gives it a private one.
- FFmpeg (`libav*`): the player's MPEG media pipeline links to the system FFmpeg.
- The rest is electric-maple's server (its `server/README.md`). `gstreamer1.0-plugins-ugly` brings x264.

**Check:** `vulkaninfo --summary` lists the NVIDIA GPU (not only `llvmpipe`).

## 3. electric-maple server

```bash
cd ~/xr/electric-maple/server
cmake -S . -B build -G Ninja -DCMAKE_BUILD_TYPE=RelWithDebInfo
ninja -C build
```

**Check:** `build/src/ems/electric_maple_server --help` prints the options, and `build/openxr_electricmaple-dev.json`
exists (the OpenXR runtime manifest the player will use).

## 4. electric-maple client on the Quest

The client is an Android app built from `electric-maple/client` (Gradle and CMake). Follow `client/README.md`; in short:

1. Android SDK with NDK 26.1.10909125, platform 33, build-tools 34.0.0 and CMake 3.22.1
   (`scripts/android-setup.sh` installs them in `/opt/android-sdk`; Android Studio works too). Put `sdk.dir=<sdk path>`
   in `client/local.properties`.
2. GStreamer for Android: `cd client && ./download_gst.sh` (extracts to `client/deps/gstreamer_android`).
3. **[human]** On the Quest: developer mode on, USB debugging allowed. Connect it once with USB, then switch adb to
   Wi-Fi so the headset can be worn without a cable:
   ```bash
   adb tcpip 5555
   adb connect <quest-ip>:5555
   ```
4. Build and install: `cd client && ./gradlew installDebug`.
5. Tell the client where the server is (its signaling server listens on port 9240):
   ```bash
   adb shell setprop debug.electric_maple.websocket_uri "ws://<server-ip>:9240/ws"
   ```
   The property is lost when the Quest reboots: set it again after a reboot.

**Check:** `adb shell pm list packages | grep electricmaple` shows `org.freedesktop.electricmaple.client`.

## 5. Test content

```bash
cd ~/xr/rt-xr-content
git lfs install
git lfs pull --include="video/**"        # or plain `git lfs pull` for every scene (several GB)
```

The player reads its scene list from `~/.config/unity3d/fivegmag/XR Scene Player/Paths`, one glTF path per line.
The first test scene is **`hello_xr`**, the glTF scene that electric-maple uses for its `hello_xr` test. It is in the
`rt-xr-content` repository (`hello_xr/`), so the clone from step 1 already has it. Copy the folder next to `Paths`,
then list it:

```bash
dir=~/.config/unity3d/fivegmag/XR\ Scene\ Player
mkdir -p "$dir"
cp -r ~/xr/rt-xr-content/hello_xr "$dir/"
echo "hello_xr/hello_xr.gltf" > "$dir/Paths"
echo "$HOME/xr/rt-xr-content/video/scene-av-independant.gltf" >> "$dir/Paths"   # optional, for the video test later
```

Its files: `hello_xr.gltf`, `hello_xr_pulse.hjif`, `hello_xr_pulse.hmpg`, `hello_xr_screen.mp4`,
`hello_xr_screen_poster.png`, and `make_hello_xr_gltf.py`, which generates the glTF (see `hello_xr/README.md`).

Scenes tested on Linux: `hello_xr/hello_xr.gltf` (the test scene: stereo, head and both controllers, panel and
ray), and `video/scene-av-independant.gltf` (video and audio). `video/scene-av-combined.gltf` and `TV/scene.gltf` do not
play their media on any platform (a track reference problem in the content). Other scenes should load but have not
been tried through electric-maple.

**Check:** `head -c 100 ~/xr/rt-xr-content/video/bbb.avc.mp4 | file -` says MP4/ISO media, not ASCII text (an ASCII
file is a Git LFS pointer: the pull did not happen).

## 6. Unity [human: desktop session]

1. Install Unity Hub, sign in, activate a license (Personal is fine).
2. Install the editor **6000.3.23f1** with the **Linux Build Support (Mono)** module.
3. Steam Audio, once per checkout: download `steamaudio_unity_<version>.zip` from the
   [Steam Audio releases](https://github.com/ValveSoftware/steam-audio/releases), open the project in the editor,
   *Assets > Import Package > Custom Package* → `steamaudio_unity/unity/SteamAudio.unitypackage`, import everything.
   Let the editor finish importing (this creates `Assets/Plugins/SteamAudio/Resources/SteamAudioSettings.asset`; a
   batch-mode import does not), then **close the editor**: the command-line builds cannot run while it has the
   project open. Details: [audio-spatializer.md](audio-spatializer.md).

**Check:** `ls ~/xr/rt-xr-unity-player/Assets/Plugins/SteamAudio/Resources/SteamAudioSettings.asset` exists.

## 7. Build the player

```bash
cd ~/xr/rt-xr-unity-player
tools/build-maf-linux.sh        # MPEG media libraries → Packages/rt.xr.maf/bin/linux/x86_64/ (once)
tools/build-linux.sh --dev      # → Build/linux/XRScenePlayer.x86_64, log in Build/build-linux.log
```

The first build imports the whole project and takes a while. It may change
`ProjectSettings/ProjectSettings.asset` (the `preloadedAssets` list is emptied): that is Unity's XR build processing,
not something to commit.

**Check:** both scripts exit 0, and the player's plugins include the XR provider and the media libraries:

```bash
ls Build/linux/XRScenePlayer_Data/Plugins/x86_64/
# libOpenXRLinux.so  libavpipeline.so  libmaf.so  libmaf_cs.so  (and Steam Audio, XR simulation)
```

## 8. Run

Three terminals (or background jobs). Order: server, player, then the client.

```bash
# 1. the server (XRT_NO_STDIN=1: it does not wait for keyboard input when started in the background)
cd ~/xr/electric-maple/server
XRT_NO_STDIN=1 build/src/ems/electric_maple_server -e x264 2>&1 | tee ~/xr/ems-server.log

# 2. the player, headless; --restart starts it again when the server restarts
cd ~/xr/rt-xr-unity-player
tools/run-linux.sh --restart --scene hello_xr \
    --runtime ~/xr/electric-maple/server/build/openxr_electricmaple-dev.json

# 3. the client, on the Quest
adb shell am start-activity -S -n org.freedesktop.electricmaple.client/org.freedesktop.electricmaple.client.StreamingActivity
```

`--scene` opens the first scene of `Paths` whose file name contains the text, and plays it. Ctrl-C stops the player
cleanly.

**Check (server side, no headset needed):** the player log shows the session focused and frames at the runtime's rate:

```bash
grep -E 'OXRL (session state|frames)' Build/player.log | tail -n 4
# OXRL session state VISIBLE -> FOCUSED
# OXRL frames: 72.0/s begun, 72.0/s rendered (runtime period 13.89 ms = 72.0 Hz); frame 1.1 ms avg, ...
```

**Check [human: wear the headset], `hello_xr` scene:**
- the scene appears in stereo around you, and follows your head without flipping;
- the thumbstick walks and turns;
- the **X** button shows and hides the panel;
- the ray comes from each controller, and the trigger clicks on the panel.

Expected and not bugs: no cube drawn at the controllers, and no haptic feedback (the player draws and vibrates
nothing; the native `hello_xr` does). Images are slightly soft, and a very fast head turn can judder: the same as the
native `hello_xr` through electric-maple (measured at 72 fps).

For the video scene, change `--scene hello_xr` to `--scene scene-av-independant` and restart the player (the video
needs `git lfs pull` from step 5).

## 9. Troubleshooting

| Symptom | Cause and fix |
|---|---|
| Client shows a black screen; server log says `Out of readback frames` | electric-maple stalls after several client reconnections. Restart the server; the player follows by itself with `--restart`. |
| Client cannot connect | `debug.electric_maple.websocket_uri` not set (or lost after a Quest reboot), wrong IP, or a firewall: open TCP 9240 and the UDP ports WebRTC uses, or try with the firewall off. |
| `run-linux: the runtime does not answer on .../em_comp_ipc` | the server is not running, or runs as another user (the socket is `$XDG_RUNTIME_DIR/em_comp_ipc`). |
| Player log: `DllNotFoundException: avpipeline` | the MAF libraries are missing: run `tools/build-maf-linux.sh`, then rebuild the player. |
| Player log: `NullReferenceException` in `SteamAudioManager` | Steam Audio was not imported in the editor (step 6.3). |
| Scene fails to load, `GetBufferViewSlice` assertion | the content files are Git LFS pointers: `git lfs pull` (step 5). |
| Build: Unity refuses to start, licensing errors | no active Unity license on this machine (step 6.1). |
| Build: "It looks like another Unity instance is running with this project open" | close the editor. |
| `libOpenXRLinux.so` missing from `Plugins/x86_64`, the player runs flat (no `OXRL` lines) | an old version of the provider: Unity's OpenXR package leaves plugins named `*UnityOpenXR*` out of Linux builds. Check that `Packages/packages-lock.json` pins the commit of this branch, delete `Build/linux` and build again. |
| Black image only with `OXRL_SINGLEPASS=1` | single-pass is experimental: leave the variable unset (multi-pass is the default). |
| No sound in the headset | expected: electric-maple streams video only; the player's audio plays on the server. |

Logs: the player in `Build/player.log` (`--log` to change), the provider's lines start with `OXRL`; the server in the
file you redirected it to.

## For a Claude Code session

Give the session this guide ("Follow docs/getting-started-electric-maple.md to set up and run the player with
electric-maple") and these rules:

- **Work in order** and run each **Check** before going on; report a failing check with the command output instead of
  guessing past it.
- **Ask the human** for every **[human]** step: `sudo apt install`, the Unity license and editor install, the Steam
  Audio import in the editor GUI, the Quest's developer mode and USB authorization, and wearing the headset. Do not try
  to automate the Unity GUI or work around `sudo`.
- **Paths:** this guide assumes `~/xr`; if the repositories are elsewhere, keep them side by side and adapt the paths.
- **Long-running processes:** start the server and the player in the background with their output in files, and stop
  them when done (`pkill -f '[e]lectric_maple_server'`, `pkill -f '[X]RScenePlayer.x86_64'`: the brackets keep `pkill`
  from matching its own shell).
- **Without the headset**, the server side can still be checked: the session reaches `FOCUSED` and frames run at
  72/s with no client connected. To see what the player renders, `tools/run-linux.sh --size 960x540 ...` makes the
  virtual screen larger, and `ffmpeg -f x11grab -video_size 960x540 -i :<display> -frames:v 1 shot.png` captures it
  (the display number is in the launcher's output).
- **Do not commit** build side effects (`ProjectSettings/ProjectSettings.asset` `preloadedAssets`, deleted `.meta`
  files of libraries that are absent on Linux), and do not push anything unless asked.
- The XR provider is a separate project (`unity-openxr-linux`); to change it, clone it, point `Packages/manifest.json`
  at the clone with `"file:<path>"` for testing, and do not commit that manifest change.
