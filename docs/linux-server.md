# Running the XR Scene Player on a Linux server

The Linux x86_64 player can replace `hello_xr` as the OpenXR application of a Monado based streaming server such as
[electric-maple](https://gitlab.freedesktop.org/monado/electric-maple): the server renders nothing itself, it encodes the
images the player submits and streams them to a headset client (Quest 3 tested). The player runs **headless**: no desktop
session is needed.

XR on Linux comes from the `com.fivegmag.rt.xr.openxr-linux` package (repository `rt.xr.openxr-linux`, next to this one),
a native Unity XR provider: Unity's OpenXR package has no Linux support. The design and the progress are in
[linux-openxr-provider-plan.md](linux-openxr-provider-plan.md).

## Requirements

- Linux x86_64 with a Vulkan GPU (tested: Ubuntu 26.04, NVIDIA RTX 3070, driver 595). Software Vulkan (llvmpipe) is refused
  by Unity.
- `xvfb` (`sudo apt install xvfb`): the Unity player needs an X display even when all its images go to OpenXR, so the
  launcher gives it a private 64×64 virtual screen.
- Unity 6000.3.23f1 with the Linux Build Support (Mono) module, to build.
- The `rt.xr.openxr-linux` repository checked out next to this one (`Packages/manifest.json` refers to
  `file:../../rt.xr.openxr-linux`). Its `native~/build.sh` rebuilds `libRtXrOpenXR.so`; the built library is committed.
- A running OpenXR runtime: for electric-maple, `electric_maple_server` (its runtime manifest is
  `server/build/openxr_electricmaple-dev.json`).

## Build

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

## Run

Start the server, then the player with the launcher:

```bash
tools/run-linux.sh --restart --scene hello_xr
```

- `--scene <name>` opens the scene and plays it (the same as `-- -xrtest "<name>|autoplay"`).
- The launcher waits for the runtime's socket (`$XDG_RUNTIME_DIR/em_comp_ipc`, up to 30 s, `--wait`/`--socket`), starts
  Xvfb and the player, and stops Xvfb after the player.
- The player quits by itself when the runtime ends its session or stops; with `--restart` the launcher waits for the
  runtime again and starts a new player, so a server restart needs no manual step. Ctrl-C (or `SIGTERM`) stops the player
  cleanly and ends the launcher.
- `--runtime <json>` (or `XR_RUNTIME_JSON`) chooses another runtime manifest; `--log <file>` the player log
  (default `Build/player.log`).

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
- After several client reconnections within a few minutes, electric-maple may stop encoding ("Out of readback frames" in
  its log, black screen in the client): restart the server (the player, with `--restart`, follows).
