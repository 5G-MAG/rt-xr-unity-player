# Running the XR Scene Player on a Linux server

The Linux x86_64 player can replace `hello_xr` as the OpenXR application of a Monado based streaming server such as
[electric-maple](https://gitlab.freedesktop.org/monado/electric-maple): the server renders nothing itself, it encodes the
images the player submits and streams them to a headset client (Quest 3 tested). The player runs **headless**: no desktop
session is needed.

XR on Linux comes from the [unity-openxr-linux](https://github.com/nlsdvl/unity-openxr-linux) package (a separate project),
a native Unity XR provider: Unity's OpenXR package has no Linux support. The design and the progress are in
[linux-openxr-provider-plan.md](linux-openxr-provider-plan.md).

To set everything up from scratch (server, Quest client, content, Unity, build, run), follow
[getting-started-electric-maple.md](getting-started-electric-maple.md).

## Requirements

- Linux x86_64 with a Vulkan GPU (tested: Ubuntu 26.04, NVIDIA RTX 3070, driver 595). Software Vulkan (llvmpipe) is refused
  by Unity.
- `xvfb` (`sudo apt install xvfb`): the Unity player needs an X display even when all its images go to OpenXR, so the
  launcher gives it a private 64×64 virtual screen.
- Unity 6000.3.23f1 with the Linux Build Support (Mono) module, to build.
- The `unity-openxr-linux` package comes from its git repository (`Packages/manifest.json`), at the commit pinned in
  `Packages/packages-lock.json`; Unity fetches it, so `git` must be installed. Its built library is committed in that
  repository. To work on the provider, point the manifest at a local checkout instead
  (`"unity-openxr-linux": "file:/path/to/unity-openxr-linux"`) and do not commit that change.
- A running OpenXR runtime: for electric-maple, `electric_maple_server` (its runtime manifest is
  `server/build/openxr_electricmaple-dev.json`).

## Build

The MPEG media pipeline (MAF: `libmaf.so`, `libmaf_cs.so`, `libavpipeline.so`) is not in the repository (`bin/` is
git-ignored). Build it once from [rt-xr-maf-native](https://github.com/5G-MAG/rt-xr-maf-native), checked out next to this
repository, at the commit the package's C# bindings come from:

```bash
sudo apt install meson ninja-build libavformat-dev libavcodec-dev libavutil-dev libswscale-dev libswresample-dev
tools/build-maf-linux.sh          # Packages/rt.xr.maf/bin/linux/x86_64/
```

The libraries link to the system FFmpeg (tested with FFmpeg 8). Without them, scenes still open but their media fail
(`DllNotFoundException: avpipeline`).

Close the project in the editor first (batch mode cannot share it), then:

```bash
tools/build-linux.sh --dev        # Build/linux/XRScenePlayer.x86_64, log in Build/build-linux.log
```

The build uses Vulkan only and swaps the Standalone XR loader list for `OpenXRLinuxLoader` during the build (the project
keeps Unity's OpenXR loader for Windows). `--no-xr` builds a flat player.

## Scenes

The player reads its scene list from `~/.config/unity3d/fivegmag/XR Scene Player/Paths` (one glTF URI per line, relative
paths are relative to the `Paths` file; see [player-configuration.md](player-configuration.md)). For the hello_xr test scene:

```bash
dir=~/.config/unity3d/fivegmag/XR\ Scene\ Player
mkdir -p "$dir" && cp -r /path/to/electric-maple/scenes/hello_xr "$dir/"
echo hello_xr/hello_xr.gltf > "$dir/Paths"
```

The 5G-MAG test content ([rt-xr-content](https://github.com/5G-MAG/rt-xr-content)) keeps its binaries in Git LFS: run
`git lfs pull` (or `git lfs pull --include="video/**"`) in the checkout, otherwise the scenes fail to load
(`GetBufferViewSlice` assertion: the `.bin` files are LFS pointers).

## Run

Start the server, then the player with the launcher:

```bash
tools/run-linux.sh --restart --scene hello_xr --runtime /path/to/electric-maple/server/build/openxr_electricmaple-dev.json
```

- `--scene <name>` opens the scene and plays it (the same as `-- -xrtest "<name>|autoplay"`).
- The launcher waits for the runtime's socket (`$XDG_RUNTIME_DIR/em_comp_ipc`, up to 30 s, `--wait`/`--socket`), starts
  Xvfb and the player, and stops Xvfb after the player.
- The player quits by itself when the runtime ends its session or stops; with `--restart` the launcher waits for the
  runtime again and starts a new player, so a server restart needs no manual step. Ctrl-C (or `SIGTERM`) stops the player
  cleanly and ends the launcher.
- `--runtime <json>` (or `XR_RUNTIME_JSON`) chooses the runtime manifest; without it, the OpenXR loader uses the
  system's active runtime. `--log <file>` sets the player log (default `Build/player.log`).

The client (Quest) connects to the server as with `hello_xr`; it can be started before or after the player.

## Checking a run

The provider logs with an `OXRL` prefix in the player log:

```bash
grep -E 'OXRL (session state|multi-pass|frames|interaction profile|input)' Build/player.log
```

- the session goes `IDLE → READY → SYNCHRONIZED → VISIBLE → FOCUSED` (also with no client connected);
- `frames: 72.0/s` against the runtime's period, every 5 s;
- `interaction profile ... oculus/touch_controller`, then each button press and thumbstick push.

To look at what the player renders, `--size 960x540` makes the virtual screen larger (the window shows the left eye) and
`ffmpeg -f x11grab -video_size 960x540 -i :<display> -frames:v 1 shot.png` takes a picture of it. Vulkan validation:
`VK_LOADER_LAYERS_ENABLE='*validation' tools/run-linux.sh ...` (package `vulkan-validationlayers`).

## Known limitations

- **Multi-pass only.** Single-pass instanced (`OXRL_SINGLEPASS=1`) renders a black image with the built-in render
  pipeline; not yet understood.
- No depth layer: electric-maple encodes the color images only.
- No haptics, no controller models (the app draws none).
- **No sound in the headset:** electric-maple streams video only, so the player's audio plays on the server's sound
  output.
- MPEG media: `video/scene-av-independant.gltf` plays (video and audio). `video/scene-av-combined.gltf` and
  `TV/scene.gltf` fail in avpipeline ("unsupported metadata sample entry type"): they reference `#track_ID=1` and `2`,
  which in `bbb_360p_48k.mp4` are GPAC's object descriptor and scene description data tracks (video is track 201, audio
  101). Not specific to Linux.
- After several client reconnections within a few minutes, electric-maple may stop encoding ("Out of readback frames" in
  its log, black screen in the client): restart the server (the player, with `--restart`, follows).
