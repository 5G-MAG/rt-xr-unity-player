# Linux OpenXR provider for the XR Scene Player: plan

This file is self-contained: it holds the goal, the facts about the project that the work depends on, the research done so
far, the options that were ruled out and why, the design, and the steps. It was written on 2026-12-02 on macOS, to start
the work in a new session on a Linux machine. Keep the **Progress log** at the end up to date as the work goes on.

---

## 1. Goal

Run the XR Scene Player (`rt-xr-unity-player`, this repository) as a **Linux x86_64 standalone player** against the
**Monado** OpenXR runtime, on a **split rendering server**.

- The server is ready and the split rendering client works. The headset is the client: Monado receives its head and
  controller poses and its input, and sends the frames the player renders back to it.
- What is missing is the player side: Unity cannot run OpenXR on a Linux player (section 3).
- The work is a Unity XR provider of our own that drives OpenXR on Linux, so the existing player code runs unchanged.

**Test content:** Khronos `hello_xr` has been converted to a glTF scene with MPEG extensions. It is the reference scene for
this work: the same scene as the native `hello_xr` sample, so the player and the sample can be compared side by side on
the same server and client.

---

## 2. Project facts the work depends on

Checked in the repository on 2026-12-02 (branch `development`).

| Item | Value |
|---|---|
| Unity editor | `6000.3.23f1` (`ProjectSettings/ProjectVersion.txt`) |
| Render pipeline | Built-in (no `customRenderPipeline` in `QualitySettings.asset`) |
| OpenXR package | `com.unity.xr.openxr` 1.16.1; stereo mode in `Assets/XR/Settings/OpenXR Package Settings.asset` is `m_renderMode: 1` (single-pass instanced) |
| Other XR packages | `com.unity.xr.management` 4.6.1, `com.unity.xr.arfoundation` / `arcore` 6.3.5, `com.unity.xr.meta-openxr` 2.3.2, `com.unity.xr.interaction.toolkit` 3.3.2 (no script uses XRI), `com.unity.xr.legacyinputhelpers` 2.1.13 (provides `TrackedPoseDriver`) |
| glTF loader | `rt.xr.gltfast`, a git submodule at `Packages/rt.xr.gltfast` (`https://github.com/5G-MAG/rt-xr-gITFast.git`), used as `file:rt.xr.gltfast/Packages/com.unity.cloud.gltfast` |
| Scenes in the build | `Assets/Scenes/MobileXR.unity` (enabled), `Assets/Scenes/MetaQuestARF.unity` (disabled) |
| Product | company `fivegmag`, product `XR Scene Player`, version 1.2.0 |
| XR loaders | `Assets/XR/XRGeneralSettingsPerBuildTarget.asset`: Standalone → `OpenXRLoader` (guid `4b5d84ebc7102a04ba2e0867210a804f`), Android → ARCore loader (guid `301a0415dc41bde47a82265311d8b2e1`) |
| Android graphics API | Vulkan; Linux has no explicit setting yet (automatic) |
| Command line build | `Assets/Editor/BuildCli.cs` (`BuildCli.BuildAndroid`), wrapped by `tools/build-android.sh` |
| Spatial audio | Steam Audio in `Assets/Plugins/SteamAudio/`, **ignored by git**: import it again on the Linux machine (`docs/audio-spatializer.md`). It ships Linux x86_64 binaries. |

**Android-only code, already behind `#if UNITY_ANDROID && !UNITY_EDITOR`:**

- `Assets/Scripts/App/App.cs`: `ReadIntentCommand()` (reads the `xrtest` intent extra) and the camera permission request.
- `Assets/Scripts/App/App.Player.cs` around line 1111.
- `Packages/rt.xr.gltfast/.../Runtime/Scripts/HapticRuntime.cs`: phone vibrator.
- `Assets/Scripts/Runtime/Utils.cs`: `IsInXrMode()` checks the display subsystem on Android only (no callers today).

**Where the player reads its scenes on Linux:** the `Paths` file and `autoopen.txt` live in
`Application.persistentDataPath`, which on a Linux player is `~/.config/unity3d/fivegmag/XR Scene Player/`.
`Paths` lists one glTF URI per line, relative paths being relative to `Paths` itself (`docs/player-configuration.md`).
`autoopen.txt` holds a test command (`<part of a scene file name>|flag|flag...`), is read once after the library has loaded
and is then deleted (`docs/testing.md`, `App.AutoOpenRoutine`).

---

## 3. Research: Unity OpenXR on Linux

### 3.1 Why Unity's OpenXR package cannot be used

- The package's native layer, `UnityOpenXR`, ships only for Windows x64, UWP (x64, arm32, arm64), macOS and Android
  (arm64, x64). Checked in `Library/PackageCache/com.unity.xr.openxr@*/Runtime/`. There is **no Linux `.so`** and no Linux
  OpenXR loader in `RuntimeLoaders/`.
- The native layer is closed source: it cannot be rebuilt for Linux.
- The Windows `UnityOpenXR.dll.meta` has `Linux64` enabled, which is misleading: a Windows DLL does not load on Linux.
- Build validation rejects Linux: *"The only standalone targets supported are Windows x64 and OSX with OpenXR."*
- Windows, macOS and Linux share the **Standalone** loader list in XR Plug-in Management, so OpenXR cannot be on for
  Windows and off for Linux in the same settings.
- The only Unity staff statement found is from 2023-05-16: *"We're currently investigating to what's required to support
  building for Linux with OpenXR."* Nothing since, in several forum threads active up to 2026-11-30.
- The changelogs up to 1.17.0 (2026-04-09) do not mention Linux; 1.18 is in pre-release, with no Linux mention found.

### 3.2 Why the gap is still open

Desktop VR on Linux is a small market, Unity's native OpenXR layer is closed, and a provider is native graphics work
(Vulkan device creation, swapchains, frame timing) that most teams avoid by building for Windows. Most open source Linux
XR developers use Godot, whose OpenXR support works with Monado.

### 3.3 Options considered

| # | Option | Verdict | Reason |
|---|---|---|---|
| A | Unity's OpenXR package on Linux | **Ruled out** | No Linux native library, closed source (3.1). |
| B | Patch out OpenXR's build validation | **Ruled out** | Builds, but the native library is still missing at run time (`DllNotFoundException: UnityOpenXR`). Suggested on the Unity forum and answered the same way there. |
| C | [Stridemann/Unity-XR-on-Linux-for-Meta-Quest](https://github.com/Stridemann/Unity-XR-on-Linux-for-Meta-Quest): load Unity's **Android** x86_64 `libUnityOpenXR.so` on Linux | **Ruled out** | Needs bionic-to-glibc shims (`libc`/`libm`/`libdl`), an `LD_PRELOAD` fake JVM to call `JNI_OnLoad`, an OpenXR API layer that strips `XR_KHR_android_create_instance`, a Vulkan layer forcing timeline semaphores, and edits of `OpenXRLoader.cs` and `.meta` files. Vulkan only (the Android OpenGL path is EGL). Tested in **editor play mode** only, with SteamVR + ALVR, not Monado, no Linux player build. MIT, proof of concept "with no support", last commit 2026-03-22. Too fragile for a server. |
| D | [DisplayXR/displayxr-unity](https://github.com/DisplayXR/displayxr-unity): its own `IUnityXRDisplay` provider driving OpenXR, Linux x86_64 Vulkan supported | **Ruled out as is; kept as a code reference** | Made for light field displays: needs the DisplayXR runtime and its `XR_DXR_*` extensions (no stereo without `XR_DXR_view_rig`), binds only `khr/simple_controller` and a stylus profile, never mentions Monado or HMDs. Built-in pipeline is multi-pass only there. Apache-2.0, very active (v2.38.2, 2026-11-23). Useful to see how a Linux Vulkan display provider is done (`native~/`, `docs~/architecture/xr-display-provider.md`). |
| E | [ValveSoftware/unity-xr-plugin](https://github.com/ValveSoftware/unity-xr-plugin) (OpenVR provider, builds on Linux) + [xrizer](https://lvra.gitlab.io/docs/fossvr/xrizer) (OpenVR on top of OpenXR) to reach Monado | **Fallback only; kept as a code reference** | Two translation layers between the player and Monado on the frame path, input bindings to redo for OpenVR, plugin barely maintained (Valve now favours OpenXR). Its source is the best example of a native Unity XR provider (BSD-3-Clause; Unity headers under the Unity Companion License in `CommonHeaders/ProviderInterface`). |
| F | Windows build under Proton, whose `wineopenxr` forwards OpenXR calls to the Linux runtime (Monado), started with `umu-launcher` and `PRESSURE_VESSEL_IMPORT_OPENXR_1_RUNTIMES=1` | **Ruled out for the server** | Works for some games, not others (freezes at start reported). Adds Wine, DXVK (D3D11 → Vulkan) and the Steam runtime container on the frame path of a server. No code change, so a possible quick demo, not a base. |
| G | [cwi-dis/VR2Gather #366](https://github.com/cwi-dis/VR2Gather/issues/366): Linux player with XR off | **Ruled out** | No VR on Linux. Same loader swap trick is reused here for the build (step 4). |
| H | [PortXR](https://github.com/EncidXVII/PortXR) (VR mod for flat games, experimental Linux) | **Ruled out** | Injects VR into flat games; not a provider to build with. GPL-3.0. |
| I | "Experimental build of Unity OpenXR support on the Monado Discord" (mentioned once on the Unity forum) | **Not verified** | Could not be checked from the web. Worth one question on the Monado Discord before step 1. |
| J | **Our own native Unity XR provider (display + input) driving OpenXR with Vulkan** | **Chosen** | Native Linux player, one layer (Unity → OpenXR loader → Monado), no change to the player code, under our control. Cost: native graphics work, about 4 to 6 weeks. |

---

## 4. What the player needs from a provider

The headset code uses **only Unity's generic XR interfaces**, never the OpenXR package
(no script references `UnityEngine.XR.OpenXR` or composition layers):

- `Assets/Scripts/Quest/QuestRig.cs`
  - waits for `XRSettings.isDeviceActive`, then logs `XRSettings.loadedDeviceName`, `eyeTextureWidth`, `eyeTextureHeight`;
  - adds `TrackedPoseDriver(GenericXRDevice, Center)` to the main camera, `UpdateAndBeforeRender`;
  - calls `XRInputSubsystem.TrySetTrackingOriginMode(TrackingOriginModeFlags.Floor)`;
  - reads `XRDisplaySubsystem.TryGetDisplayRefreshRate`;
  - left stick walks, right stick turns: `InputDevices.GetDeviceAtXRNode(LeftHand/RightHand)` with
    `CommonUsages.primary2DAxis`.
- `Assets/Scripts/App/App.Xr.cs`: `primaryButton` (left), `triggerButton` (right), `devicePosition`, `deviceRotation`,
  `isTracked` on the right hand.
- The AR path (AR Foundation in `SceneViewer.cs`, `App.Player.cs`, `App.Playground.cs`) is phone only. With no AR
  provider, `ARSession.state` is `Unsupported`, which the app already handles. The server never starts the AR session.

**Consequence:** a provider that registers a display subsystem and an input subsystem through XR Plug-in Management, and
fills the usages above, runs the existing code unchanged.

---

## 5. Design

### 5.1 Package

A Unity package in its own repository, `unity-openxr-linux` (now <https://github.com/nlsdvl/unity-openxr-linux>, referenced as a
git package in `Packages/manifest.json`; the plan first meant a submodule like `rt.xr.gltfast`):

```
unity-openxr-linux/
  package.json                    name, unity "6000.3", dependency on com.unity.xr.management
  Runtime/
    unity-openxr-linux.asmdef     includePlatforms: LinuxStandalone64 (+ Editor for the settings)
    OpenXRLinuxLoader.cs          XRLoaderHelper: CreateSubsystem / Start / Stop / Destroy for display and input
    OpenXRLinuxSettings.cs        settings asset: interaction profile, stereo mode, depth on/off, log level
    UnitySubsystemsManifest.json  names the native library and the subsystem ids it registers
    Plugins/Linux/x86_64/libOpenXRLinux.so   (+ .meta: Linux64 only, load on startup)
  Editor/
    OpenXRLinuxLoaderMetadata.cs  shows the loader in XR Plug-in Management for Standalone
    OpenXRLinuxBuildProcessor.cs  checks graphics API = Vulkan for Linux builds
  native~/                        C++17, CMake, built on Linux (native~ is ignored by Unity's importer)
    CMakeLists.txt
    build-linux.sh                builds and copies the .so into Runtime/Plugins/Linux/x86_64
    src/plugin.cpp                UnityPluginLoad / UnityPluginUnload, registration of both providers
    src/xr_instance.cpp           xrCreateInstance, xrGetSystem, session, event loop, reference spaces
    src/vulkan_hook.cpp           Vulkan device creation through OpenXR
    src/display_provider.cpp      IUnityXRDisplay: frame loop, render passes, layers
    src/input_provider.cpp        IUnityXRInput: head, controllers, actions
    src/convert.h                 OpenXR ↔ Unity pose and projection conversion
    src/log.cpp                   logging to Unity's log (IUnityLog) with an "OXRL" prefix
    third_party/openxr/           Khronos OpenXR SDK headers (Apache-2.0)
    third_party/unity/            Unity XR provider and graphics headers (Unity Companion License)
```

Code references while writing it: Valve's `unity-xr-plugin` (provider structure, both subsystems, Linux build), Google
Cardboard's `sdk/unity/xr_provider` (small, readable display provider), DisplayXR's `native~` (OpenXR + Vulkan on Linux).
The Unity headers (`IUnityXRTrace.h`, `IUnityXRDisplay.h`, `IUnityXRInput.h`, `UnitySubsystemTypes.h`,
`IUnityGraphicsVulkan.h`, `IUnityInterface.h`, `IUnityLog.h`) come from the editor install
(`Editor/Data/PluginAPI/` for the graphics ones) or from Valve's plugin for the XR ones. **Check every callback name and
signature below against the headers actually used**; they are written from memory of those projects.

### 5.2 Loading and registration

- The `.meta` of `libOpenXRLinux.so` enables it for Linux64 only. The library must be loaded **before Unity creates its
  Vulkan device** (5.3). Subsystem libraries named in `UnitySubsystemsManifest.json` are loaded at engine start, which is
  what other providers rely on: confirm it in step 1.
- `UnityPluginLoad(IUnityInterfaces*)`: get `IUnityXRDisplayInterface`, `IUnityXRInputInterface`, `IUnityGraphicsVulkanV2`,
  `IUnityLog`; register the Vulkan intercept; register a lifecycle provider for each subsystem
  (`RegisterLifecycleProvider("unity-openxr-linux", "<subsystem id>", &lifecycle)`).
- Lifecycle `Initialize` registers the provider callbacks; `Start` starts the session; `Stop` ends it; `Shutdown` frees
  everything.
- C#: `OpenXRLinuxLoader.Initialize()` calls `CreateSubsystem<XRDisplaySubsystemDescriptor, XRDisplaySubsystem>` and the
  input equivalent with the ids from the manifest.

### 5.3 Vulkan

Vulkan only: Monado's compositor is Vulkan, and Unity's OpenGL path would need `XR_KHR_opengl_enable` with GLX/EGL
interop for no gain. Set **Player Settings → Linux → Graphics APIs** to Vulkan only.

Preferred path, `XR_KHR_vulkan_enable2`:

1. `UnityPluginLoad` registers an intercept with `IUnityGraphicsVulkanV2::AddInterceptInitialization` (or
   `InterceptInitialization` on the V1 interface).
2. In the intercept: create the OpenXR instance with `XR_KHR_vulkan_enable2` (+ optional extensions, 5.6), get the system
   (`XR_FORM_FACTOR_HEAD_MOUNTED_DISPLAY`), check `xrGetVulkanGraphicsRequirements2KHR`.
3. Return a `vkGetInstanceProcAddr` whose `vkCreateInstance` calls `xrCreateVulkanInstanceKHR` and whose `vkCreateDevice`
   calls `xrCreateVulkanDeviceKHR`, on the physical device from `xrGetVulkanGraphicsDevice2KHR`. Unity must not pick
   another GPU.
4. After the device exists, `IUnityGraphicsVulkan::Instance()` gives `VkInstance`, `VkPhysicalDevice`, `VkDevice`,
   `VkQueue`, queue family index: fill `XrGraphicsBindingVulkan2KHR` and create the session.

Fallback, `XR_KHR_vulkan_enable` (version 1): `xrGetVulkanInstanceExtensionsKHR` / `xrGetVulkanDeviceExtensionsKHR`
give extension strings to add in the intercept, `xrGetVulkanGraphicsDeviceKHR` gives the GPU; Unity still creates the
objects itself.

### 5.4 Display provider

- **Views:** `xrEnumerateViewConfigurationViews` with `XR_VIEW_CONFIGURATION_TYPE_PRIMARY_STEREO` gives the recommended
  eye size; this is what `XRSettings.eyeTextureWidth/Height` report.
- **Swapchains:** format from `xrEnumerateSwapchainFormats`, preferring `VK_FORMAT_R8G8B8A8_SRGB`.
  - Multi-pass (first): one color swapchain per eye, `arraySize = 1`.
  - Single-pass instanced (second): one color swapchain with `arraySize = 2`.
  - Depth (third, if `XR_KHR_composition_layer_depth`): matching depth swapchain(s), `VK_FORMAT_D32_SFLOAT` or
    `D24_UNORM_S8_UINT`.
  - Each `VkImage` from `xrEnumerateSwapchainImages` becomes a Unity render texture
    (`UnityXRRenderTextureDesc`, native color/depth pointer, array length for single-pass). Create them all once, after
    the session is created; reuse by index.
- **Frame loop:**
  - `xrWaitFrame` → predicted display time and period. Call it where the provider waits for the next frame
    (`PopulateNextFrameDesc` / the graphics thread "wait" callback), so Unity's frame pacing follows the runtime.
  - `xrBeginFrame`.
  - `xrLocateViews` in the app space at the predicted display time → per eye pose and FOV.
  - `xrAcquireSwapchainImage` + `xrWaitSwapchainImage` → image index → fill the frame description: render passes (1 with
    2 render params for single-pass, 2 with 1 each for multi-pass), texture id, pose, projection, viewport.
  - After Unity renders (`SubmitCurrentFrame`): `xrReleaseSwapchainImage`, then `xrEndFrame` with one
    `XrCompositionLayerProjection` in the app space, the **same** poses and FOVs used for rendering, the same predicted
    display time, and the depth info chained if enabled.
  - If `shouldRender` is false: still `xrBeginFrame` / `xrEndFrame` with no layer, and tell Unity to skip rendering.
- **App space:** STAGE when available (Floor), otherwise LOCAL. Recreate it on `XR_TYPE_EVENT_DATA_REFERENCE_SPACE_CHANGE_PENDING`.
- **Mirror view:** the desktop window shows the left eye (blit description), or nothing on the server.
- **Refresh rate:** `XR_FB_display_refresh_rate` if present, otherwise `1 / predictedDisplayPeriod`.

### 5.5 Coordinate and projection conversion (`convert.h`)

- OpenXR is right-handed (+Y up, −Z forward), Unity is left-handed (+Y up, +Z forward):
  position `(x, y, z)` → `(x, y, −z)`; orientation `(x, y, z, w)` → `(−x, −y, z, w)`.
- Projection: from `XrFovf` (radians, `angleLeft` and `angleDown` negative) to Unity's half-angle projection
  (tangents of each angle). Check the sign convention against the header and Valve's plugin; a wrong sign shows as a
  mirrored or squashed image in step 2.
- Vulkan render textures may need a vertical flip flag; check with the reference scene (text and asymmetric objects).

### 5.6 OpenXR extensions

| Extension | Use | Required |
|---|---|---|
| `XR_KHR_vulkan_enable2` (or `XR_KHR_vulkan_enable`) | graphics binding | yes |
| `XR_KHR_composition_layer_depth` | depth for the client's reprojection | if the split rendering uses it (question 2) |
| `XR_FB_display_refresh_rate` | refresh rate | optional |
| `XR_EXT_debug_utils` | runtime messages in the log | optional, debug builds |
| `XR_EXT_hand_tracking` | hand tracking | not needed now |

### 5.7 Session states

| State | Action |
|---|---|
| `READY` | `xrBeginSession(PRIMARY_STEREO)`, start the frame loop |
| `SYNCHRONIZED` / `VISIBLE` | keep the frame loop |
| `FOCUSED` | device active (`XRSettings.isDeviceActive` true; `QuestRig` starts), input active |
| `STOPPING` | `xrEndSession`, device inactive |
| `LOSS_PENDING` | destroy the session, try to create it again (client reconnects) |
| `EXITING` | quit the player (`Application.Quit`, through a flag polled from C#) |

Events are polled once per frame with `xrPollEvent`, before `xrWaitFrame`.

### 5.8 Input provider

- **Action set** `gameplay` with actions: `grip_pose`, `aim_pose` (pose), `thumbstick` (vector2), `trigger`, `squeeze`
  (float), `primary`, `secondary`, `menu`, `thumbstick_click` (boolean), `haptic` (vibration), for `/user/hand/left` and
  `/user/hand/right`. Suggested bindings for `/interaction_profiles/oculus/touch_controller` and
  `/interaction_profiles/khr/simple_controller`, to adjust to the profile the client reports (question 1).
  `xrSyncActions` once per frame.
- **Devices:**

  | Device | Characteristics | Usages |
  |---|---|---|
  | Head | `HeadMounted`, `TrackedDevice` | `isTracked`, `trackingState`, `devicePosition`, `deviceRotation`, `centerEyePosition`, `centerEyeRotation`, `leftEyePosition/Rotation`, `rightEyePosition/Rotation` (VIEW space and `xrLocateViews`) |
  | Left / right controller | `HeldInHand`, `TrackedDevice`, `Controller`, `Left` / `Right` | `isTracked`, `trackingState`, `devicePosition`, `deviceRotation` (grip), `pointerPosition`, `pointerRotation` (aim), `primary2DAxis`, `primary2DAxisClick`, `trigger`, `triggerButton` (trigger > 0.5), `grip`, `gripButton`, `primaryButton`, `secondaryButton`, `menuButton` |

- Head and controller poses for input are located at the **predicted display time** of the current frame, as for rendering.
- **Tracking origin:** supported modes Floor (STAGE) and Device (LOCAL); `TrySetTrackingOriginMode` switches the app space.
- Controllers are connected when the session is focused and the profile is active
  (`XR_TYPE_EVENT_DATA_INTERACTION_PROFILE_CHANGED`), disconnected otherwise.
- **Haptics:** `xrApplyHapticFeedback` from Unity's haptic event, later.

---

## 6. Changes in this repository

1. **`BuildCli.BuildLinux`** in `Assets/Editor/BuildCli.cs`, modelled on `BuildAndroid`:
   - switch to `StandaloneLinux64`, Vulkan only;
   - put only `OpenXRLinuxLoader` in the Standalone loader list for the build and restore the list afterwards (in a
     `finally`), so a Windows build keeps Unity's OpenXR loader;
   - option `-noXR` for step 0 (empty loader list);
   - output `Build/linux/XRScenePlayer.x86_64`.
2. **`tools/build-linux.sh`**, modelled on `tools/build-android.sh` (finds the editor from `ProjectVersion.txt`, writes
   `Build/build-linux.log`), with `--dev`, `--no-xr`, `--run`.
3. **Command line test command** in `App.ReadIntentCommand()` (`App.cs`): on non-Android players, read
   `-xrtest "<command>"` from `Environment.GetCommandLineArgs()`, so the server can start the player on a scene:
   `./XRScenePlayer.x86_64 -xrtest "hello_xr|autoplay"`. `autoopen.txt` already works on Linux.
4. **`Utils.IsInXrMode()`** (`Assets/Scripts/Runtime/Utils.cs`): check the display subsystem on Linux too.
5. **Headset mode on Linux:** the player must start in headset mode (`QuestRig`) and never start the AR session; check the
   start path in `App.Player.cs` (`!ar && !QuestRig.Active` around line 241) once the provider runs.
6. **Docs:** a `docs/linux-server.md` page (build, install, `Paths` location, run against Monado), and a line in
   `README.md` (which still says Unity 2022.3.34f1).

---

## 7. Steps

Estimates are for one developer who knows Vulkan, and stay rough until step 1 is done.

### Step 0: baseline (2 to 3 days)

Prove everything except the provider.

- [ ] Clone with submodules (`git clone --recurse-submodules`, or `git submodule update --init`).
- [ ] Install Unity `6000.3.23f1` with **Linux Build Support (Mono and IL2CPP)**; open the project once.
- [ ] Import Steam Audio again (`docs/audio-spatializer.md`), open the editor once so it creates its settings asset.
- [ ] Install the OpenXR SDK (loader and headers: `libopenxr-dev`/`openxr-devel` or build `OpenXR-SDK-Source`), Vulkan SDK
      and validation layers, CMake, a C++17 compiler.
- [ ] Note the server facts: distribution, GPU and driver, display server (X11, Wayland, none), Monado version, the runtime
      manifest in use (`XR_RUNTIME_JSON` or `/etc/xdg/openxr/1/active_runtime.json`).
- [ ] Run native **`hello_xr -g Vulkan2`** against Monado through the split rendering client. Note frame rate and the
      latency the client reports: this is the target for the player.
- [ ] Add `BuildCli.BuildLinux` with `-noXR` and `tools/build-linux.sh --no-xr`; build the player with no XR loader.
- [ ] Run it on the server: library shows, the **hello_xr glTF scene** opens and plays (flat, on the desktop window),
      audio works. If the server has no display, find what Unity needs (Xvfb or a headless Wayland compositor with the
      right Vulkan GPU) and note it.
- [ ] Ask on the Monado Discord about the Unity OpenXR experimental build mentioned on the Unity forum (option I).

**Done when** the player shows the hello_xr glTF scene on the server without XR, and native `hello_xr` runs on the
headset through the client.

### Step 1: package skeleton and Vulkan spike (about 1 week)

- [ ] Create the `unity-openxr-linux` repository with the layout of 5.1; add it to the project as a submodule and to
      `Packages/manifest.json` as `file:`.
- [ ] Native library: `UnityPluginLoad`, logging through `IUnityLog`, both lifecycle providers registered, empty
      callbacks.
- [ ] `UnitySubsystemsManifest.json` and `OpenXRLinuxLoader`; the loader shows in XR Plug-in Management (Standalone).
- [ ] Confirm the library is loaded before the Vulkan device is created (log in `UnityPluginLoad` and in the intercept).
      **If not, stop and choose between:** loading it earlier (plugin "load on startup", `-force-vulkan` order) or the
      `XR_KHR_vulkan_enable` fallback (5.3).
- [ ] Vulkan intercept (5.3), OpenXR instance, system, session with `XrGraphicsBindingVulkan2KHR`, event loop,
      session states (5.7) up to `FOCUSED`.

**Done when** the Linux player started on the server logs the session reaching `FOCUSED` and `XRSettings.isDeviceActive`
is true (`QuestRig` logs `device=... eye=WxH refresh=...`).

### Step 2: display (1 to 2 weeks)

- [ ] Swapchains, render textures, frame loop, `xrLocateViews`, projection layer, **multi-pass** (5.4).
- [ ] Conversion (5.5): check orientation, handedness, FOV and flip with the hello_xr glTF scene against native `hello_xr`
      (same cubes in the same places, same scale, no mirror).
- [ ] Head tracking: turn and move the head, the scene stays still; no judder at the client's refresh rate.
- [ ] **Single-pass instanced** (`arraySize = 2`); check the glTFast and project shaders render in both eyes.
- [ ] Depth swapchain and `XrCompositionLayerDepthInfoKHR`, if the client uses depth (question 2).
- [ ] Vulkan validation layers on: no error.

**Done when** the hello_xr glTF scene is seen in stereo on the headset, matches native `hello_xr`, and runs at the
client's refresh rate.

### Step 3: input (3 to 5 days)

- [ ] Action set, bindings for the client's profile, `xrSyncActions` (5.8).
- [ ] Head device and both controllers with the usages of 5.8; tracking origin Floor/Device.
- [ ] `QuestRig`: left stick walks, right stick turns. `App.Xr`: left primary button and right trigger work.
- [ ] Controllers disconnect and reconnect with the client.

**Done when** the player can be driven from the headset's controllers.

### Step 4: integration (2 to 3 days)

- [ ] `BuildCli.BuildLinux` with the loader swap; `tools/build-linux.sh` builds the XR player in one command.
- [ ] `-xrtest` command line (section 6, item 3); the server starts the player on the hello_xr scene without any manual
      step.
- [ ] `EXITING` quits the player; the `Paths` file and scenes are found in `~/.config/unity3d/fivegmag/XR Scene Player/`.
- [ ] Headset mode on Linux, no AR session (section 6, item 5).

**Done when** one command builds the player and one command on the server runs it on a scene with the client.

### Step 5: hardening (about 1 week)

- [ ] Latency: render and submit at the predicted display time; compare with native `hello_xr` (step 0 numbers).
- [ ] Client disconnect and reconnect (`LOSS_PENDING`, session restart) without restarting the player.
- [ ] Runs of several hours: no memory or GPU memory growth, no validation error.
- [ ] Other MPEG scenes from the test content, with video and spatial audio.
- [ ] Documentation (section 6, item 6).

**Done when** the player runs several hours with client reconnects and matches `hello_xr`'s latency.

**Total:** about 4 to 6 weeks.

---

## 8. Testing with the hello_xr glTF scene

- Put the scene and its resources next to the `Paths` file, add its relative path to `Paths`.
- Start: `./XRScenePlayer.x86_64 -xrtest "hello_xr|autoplay"` (after section 6 item 3), or write
  `hello_xr|autoplay` to `autoopen.txt` in the data folder before starting.
- Logs: `~/.config/unity3d/fivegmag/XR Scene Player/Player.log`; the provider's lines start with `OXRL`, the test run's
  with `XRTEST` (`docs/testing.md`). Monado logs: `XRT_LOG=debug`.
- Compare with native `hello_xr -g Vulkan2` on the same server and client: positions, scale, orientation of the cubes,
  frame rate, latency.

---

## 9. Risks and fallbacks

| Risk | Effect | Check / fallback |
|---|---|---|
| The provider library is not loaded before Unity's Vulkan device is created | Cannot create the device through OpenXR | Step 1 tests it first. Fallback: `XR_KHR_vulkan_enable` (version 1), extensions added in the intercept, Unity creates the objects. |
| No display on the server | The Unity player does not start or Vulkan picks a software device | Step 0. Xvfb or a headless Wayland compositor, with the right GPU. |
| Several GPUs | Unity and Monado on different GPUs | `xrGetVulkanGraphicsDevice2KHR` decides; log the device name on both sides. |
| Frame timing | Judder or extra latency on the client's reprojection | Render and submit at the predicted display time; depth layer if used. Compare with `hello_xr`. |
| Projection or handedness wrong | Mirrored, squashed or swimming image | Step 2 comparison with `hello_xr`. |
| Single-pass instanced shader issues | One eye black or wrong | Multi-pass stays available in the settings. |
| Unity upgrades | Provider interfaces change | Test on each Unity upgrade; the interfaces have been stable across versions. |
| Unity headers license | Unity Companion License | Allowed for a Unity-dependent package; keep them in `third_party/unity` with their notice. |
| Blocked in steps 1–2 | Schedule | Option E (OpenVR plugin + xrizer) or F (Proton) for a demo while the provider is finished. |

---

## 10. Open questions

1. Which interaction profile does the split rendering client report to Monado?
2. Does the split rendering use a depth layer (`XR_KHR_composition_layer_depth`) or other layer types?
3. Server: distribution (Unity supports Ubuntu officially), GPU and driver, display server.
4. Must the same build also run on a Linux desktop with a local headset, or only on the server?
5. Where does the provider repository live (5G-MAG organisation?), and under which license (the Unity headers stay under
   the Unity Companion License)?

---

## 11. References

Unity and status:

- [Unity Discussions: Linux support with OpenXR](https://discussions.unity.com/t/linux-support-with-openxr/916945)
- [Unity Discussions: OpenXR Linux Support](https://discussions.unity.com/t/openxr-linux-support/909788)
- [Unity Discussions: OpenXR support for Linux](https://discussions.unity.com/t/openxr-support-for-linux/1693991)
- [Unity Discussions: Is Linux support planned for the Unity OpenXR plugin?](https://discussions.unity.com/t/is-support-for-the-linux-platform-included-in-the-plans-for-the-unity-openxr-plugin/1737135)
- [Unity OpenXR 1.17 changelog](https://docs.unity3d.com/Packages/com.unity.xr.openxr@1.17/changelog/CHANGELOG.html)
- [VR2Gather issue #366](https://github.com/cwi-dis/VR2Gather/issues/366)

Code references for the provider:

- [ValveSoftware/unity-xr-plugin](https://github.com/ValveSoftware/unity-xr-plugin) (OpenVR provider, Linux, both subsystems)
- [googlevr/cardboard `sdk/unity/xr_provider`](https://github.com/googlevr/cardboard/tree/master/sdk/unity/xr_provider) (small display provider)
- [DisplayXR/displayxr-unity](https://github.com/DisplayXR/displayxr-unity) (OpenXR + Vulkan display provider on Linux)
- [StephenHodgson/Native-Unity-API](https://github.com/StephenHodgson/Native-Unity-API) (Unity native headers mirror)
- [KhronosGroup/OpenXR-SDK-Source](https://github.com/KhronosGroup/OpenXR-SDK-Source) (loader, `hello_xr`)
- [OpenXR specification](https://registry.khronos.org/OpenXR/specs/1.1/html/xrspec.html)

Ruled out options:

- [Stridemann/Unity-XR-on-Linux-for-Meta-Quest](https://github.com/Stridemann/Unity-XR-on-Linux-for-Meta-Quest)
- [xrizer](https://lvra.gitlab.io/docs/fossvr/xrizer)
- [Run VR games with Proton without Steam on Monado](https://lvra.gitlab.io/docs/games/vr-no-steam)
- [PortXR](https://github.com/EncidXVII/PortXR)

Linux VR:

- [Monado](https://monado.freedesktop.org/)
- [Arch Wiki: Virtual reality](https://wiki.archlinux.org/title/Virtual_reality)

---

## 12. Progress log

| Date | Step | What was done / found | Next |
|---|---|---|---|
| 2026-12-02 | research | Unity OpenXR has no Linux support; options A–I reviewed and ruled out (section 3.3); own provider chosen; plan written. Test scene: hello_xr converted to glTF with MPEG extensions. | Step 0 on the Linux machine. |
| 2026-12-02 | 0, 1 (Linux machine) | **Machine:** Ubuntu 26.04, RTX 3070 Laptop 8 GB (NVIDIA 595.99, also Mesa llvmpipe), Unity 6000.3.23f1 with the Linux **Mono** player only (no IL2CPP module), xrdp Xorg session on `:10`. Monado is electric-maple's server (`/mnt/shared/code/electric-maple/server/build`, runtime manifest `openxr_electricmaple-dev.json`); test scene `electric-maple/scenes/hello_xr/hello_xr.gltf`, copied to the player data folder with a `Paths` file. **Toolchain:** OpenXR-SDK-Source `release-1.1.65` in `/mnt/shared/code/OpenXR-SDK-Source` (`build/linux_release`: loader + `hello_xr`; `build/linux_static`: static PIC loader for the provider). Unity no longer ships the XR provider headers (`IUnityXRDisplay.h`, `IUnityXRInput.h`, `IUnityXRPreInit.h`, ...): taken from Valve's `unity-xr-plugin` `CommonHeaders/ProviderInterface`. **Load order (5.2, risk 1):** the official path is `IXRLoaderPreInit` on the C# loader (`GetPreInitLibraryName`) + an exported `XRSDKPreInit`, which the engine calls before it creates its graphics device (Valve's provider has it); the provider creates the OpenXR instance and adds the Vulkan intercept there. **Code:** this repo: `BuildCli.BuildLinux` (Vulkan only, Standalone loader list swapped for the build and restored, `-noXR`), `tools/build-linux.sh`, `-xrtest` command line on desktop players, `Utils.IsInXrMode` on Linux; `Packages/manifest.json` has `unity-openxr-linux` as `file:../../../unity-openxr-linux` (local repo next to this one). Provider: package skeleton, loader + metadata + build check, native `libOpenXRLinux.so` (OpenXR loader linked statically, only `libc`/`libm` needed): pre-init, Vulkan instance/device through `XR_KHR_vulkan_enable2` (and `vkEnumeratePhysicalDevices` limited to the runtime's GPU), session, STAGE/LOCAL space, event loop, frame loop with no layer, focus reported to Unity. Nothing run yet in Unity. | User: activate the Unity license, open the project once, import Steam Audio. Then: no-XR build and run (0.5), hello_xr baseline (0.3), then the XR build for the load-order gate (1.3) and `FOCUSED` (1.4). |
| 2026-12-03 | 0, 1 (Linux machine) | **Goal stated:** the player replaces `hello_xr` as the app electric-maple streams, and runs headless (no desktop session). **Headless:** the Unity player crashes in `DisplayManagerVK::Initialize` with no display server, even with `-batchmode`; it runs on a private **Xvfb** (NVIDIA Vulkan, 64×64 full screen swapchain). New `tools/run-linux.sh` starts Xvfb (own session, `-displayfd`), the player with `XR_RUNTIME_JSON` (default: electric-maple dev manifest), forwards stop signals and stops Xvfb after the player. Unity refuses llvmpipe ("No supported renderers found"). **Build fixes:** glTFast `AnchorPlacement` compiled on all platforms and `IPlaceableTrackable` on Android only (rt.xr.gltfast working tree); `AppIconSetup.cs` under `#if UNITY_ANDROID`; `Handheld.Vibrate` mobile only; `BuildCli.BuildLinux` restores the Standalone loaders by asset path (objects are stale after `BuildPlayer`); `build-linux.sh` adds `-nographics` without a display; Steam Audio settings asset created with `-executeMethod SteamAudio.SteamAudioManager.EditSettings`. Linux graphics API: Vulkan only (kept in ProjectSettings, agreed). **Provider:** Unity copies `UnitySubsystemsManifest.json` only from `Assets/` and `Library/PackageCache/`, so the package's build processor copies it to `<player>_Data/UnitySubsystems/OpenXRLinux/`. **Load order (gate 1.3, passed):** `UnityPluginLoad` (preloaded library) → OpenXR instance → `AddInterceptInitialization ok` → intercept at Unity's Vulkan detection → `XRSDKPreInit` → `vkCreateInstance`/`vkCreateDevice` through OpenXR on the RTX 3070 → display/input Initialize, Start → session `IDLE → READY → SYNCHRONIZED → VISIBLE → FOCUSED` **with no client connected** → `QuestRig: device=OpenXRLinux-Display eye=0x0` (no render pass yet) → clean Stop/session destroyed/Shutdown; electric-maple logs client `XR Scene Player`. Runtime: depth layer extension yes, refresh rate no; display period 13.9–16 ms. Lifecycle registrations in `UnityPluginLoad` return 1 (manifests read later) and still work. **Validation:** `VK_LOADER_LAYERS_ENABLE='*validation'` (the loader log confirms `VK_LAYER_KHRONOS_validation` inserted at instance and device level, through OpenXR's instance and device creation): no error or warning up to FOCUSED and shutdown (no render pass yet, so little GPU work is checked). **Open:** glTFast `ArgumentOutOfRangeException` in `VirtualSceneGraph.GetAnchorFromIndex` on Linux; native `hello_xr` metrics (FPS, latency, interaction profile) with a client not recorded yet. | Step 2 (swapchains, projection layer); validation run again with rendering. |
| 2026-12-03 | 2 (multi-pass) | **Rendering:** one swapchain per eye, 1680×1760 (max 2048×2048), `VK_FORMAT_R8G8B8A8_SRGB`, 3 images; each swapchain `VkImage` is passed to Unity as the `nativePtr` of an XR render texture (Unity allocates depth), so Unity renders straight into the runtime's images, no copy. `PopulateNextFrameDesc`: `xrWaitFrame`/`xrBeginFrame`, `xrLocateViews` in the app space (STAGE) + VIEW space located for the head, acquire/wait both images, 2 render passes with the eye-in-head pose and half-angle tangents. `SubmitCurrentFrame`: release, `xrEndFrame` with an `XrCompositionLayerProjection` using the same poses and FOVs. Conversion OpenXR→Unity: position `(x,y,-z)`, rotation `(-x,-y,z,w)`, tangents of the FOV angles. **Input:** new HMD device (Is Tracked, Tracking State, Device/Center/Left/Right eye pose) fed with the head of the current frame; tracking origin Floor on STAGE (Device on LOCAL). Mirror view = left eye (`tools/run-linux.sh --size WxH` to look at it with `ffmpeg -f x11grab`). **Results (no client):** `QuestRig eye=1680x1760`; first rendered frame 2; Monado's default view: eyes at ±0.0315 m, head at 1.6 m, FOV L-54 R40 U44 D-55°; 72.0 frames/s submitted for a 72 Hz runtime period; mirror shows the hello_xr scene. **Validation:** Unity clears the eye textures with `vkCmdClearColorImage`, so the swapchains need `XR_SWAPCHAIN_USAGE_TRANSFER_DST_BIT`; with it, 0 errors/warnings with rendering. | Visual checks with the client (orientation, handedness, FOV, stereo, flip); then single-pass instanced; depth layer if the client uses it. |
| 2026-12-03 | 2 (headset check) | Quest 3 client (`org.freedesktop.electricmaple.client`, started over adb Wi-Fi with `am start-activity -S -n …/.StreamingActivity`) connected to electric-maple streaming the Linux player (multi-pass). **User check:** head orientation ok; image not flipped or mirrored; stereo depth perceived; scale and height ok (seated). **Not sharp:** the panel text was not readable (the user may already have a fix in the Unity project; also to compare with native `hello_xr` through the same x264 stream). Smoothness: to check again. Player held 72 frames/s; server logged ~50 "Frame late by 13.89 ms" in the first minutes. | Smoothness recheck; sharpness against `hello_xr`; single-pass instanced. |
| 2026-12-03 | 2 (hello_xr baseline) | Native `hello_xr -G Vulkan2` through the same server and client: also 1680×1760 per eye, submits a depth layer; **cubes a bit soft** and **slight judder on very fast head turns**, the same as the Unity player, so both come from the stream/server, not the provider. The server logs "Dropping old missed frame" with `hello_xr` too. **Server stall:** after several client restarts within minutes, electric-maple stopped consuming frames ("Out of readback frames", black screen in the client) until the server was restarted. | Single-pass instanced. |
| 2026-12-03 | 2 (single-pass instanced) | Implemented (`OXRL_SINGLEPASS=1`, experimental; **multi-pass stays the default**): one swapchain with 2 array layers, one Unity texture per image with `textureArrayLength` 2, one render pass with 2 render params (slice 0 left, 1 right), one culling pass covering both eyes, projection views with `imageArrayIndex` 0/1. Runs at 72 frames/s, validation clean, `QueryTextureDesc` confirms Unity wraps the swapchain `VkImage`s (both modes). **But the headset shows black**, while multi-pass on the same server and client shows the scene. Mirror view (slice 0): multi-pass draws ~34 % of the view on the camera clear color (18,18,20); single-pass ~8 % on pure black, only an untextured gray shape, no cubes or panel. Built-in render pipeline; Unity enabled `VK_KHR_multiview` and `VK_EXT_shader_viewport_index_layer`; setting `PlayerSettings.stereoRenderingPath = Instancing` for the build changed nothing (same 1272 shader variants). Valve's OpenVR provider declares single-pass on Vulkan the same way. Cause not found; next: RenderDoc capture of a single-pass frame (not installed), or try URP. Also: the player loads its plugin from `XRScenePlayer_Data/Plugins/x86_64/` (copying a rebuilt `.so` there avoids a Unity build). | Depth layer (does the client use it?); single-pass investigation later. |
| 2026-12-03 | 2 (depth), 3 (input) | **Depth layer: skipped.** electric-maple's compositor (`ems_compositor.cpp`) encodes `XRT_LAYER_PROJECTION_DEPTH` exactly like a projection layer, from the color swapchains only, so a depth layer changes nothing in this setup (it does read `imageArrayIndex`, so the single-pass black screen is on the Unity side). **Step 3:** action set `gameplay` (grip/aim poses, thumbstick, trigger, squeeze, primary, secondary, menu, thumbstick click), bindings for `oculus/touch_controller` (what electric-maple reports for both hands) and `khr/simple_controller`, attached with the session, `xrSyncActions` + controller spaces located in `BeginFrame` at the predicted display time. Input provider: left/right controller devices (`HeldInHand`, `TrackedDevice`, `Controller`, `Left`/`Right`; device = grip, `PointerPosition/Rotation` = aim, `Primary2DAxis`, `Trigger`/`TriggerButton` > 0.5, `Grip`/`GripButton`, `PrimaryButton`, `SecondaryButton`, `MenuButton`, `Primary2DAxisClick`), connected while focused with a profile (grip pose activity flickers, so it only gates tracking). **User check (Quest 3):** walking, turning, X toggles the panel, ray from the right controller, trigger clicks, all good. No controller models and no haptics: expected (hello_xr draws its own cubes and vibrates; the app draws no controllers and asks for no haptics; provider haptics not implemented). Grip poses flipped tracked/lost ~30 times per hand during the test (source unknown: client, server or controller visibility). Validation clean. | Haptics (`HandleHapticImpulse` → `xrApplyHapticFeedback`) if the app needs them; Step 4; single-pass last. |
| 2026-12-03 | 4 (integration) | **Exit:** the provider sets an exit flag on `EXITING`, `LOSS_PENDING`, instance loss and on `XR_ERROR_SESSION_LOST`/`INSTANCE_LOST`/`RUNTIME_FAILURE` from the frame calls (then stops the frame loop); `OpenXRLinuxExitWatcher` (created by the loader's `Start`) polls the exported `OpenXRLinux_ExitRequested` and calls `Application.Quit`. Test: server stopped under a focused player → `xrWaitFrame: XR_ERROR_INSTANCE_LOST` → clean quit in 4 s, exit 0 (session `LOSS_PENDING` recreation is left for step 5: the player quits and the launcher starts a new one). **Launcher:** `tools/run-linux.sh --scene <name>` (= `-xrtest "<name>|autoplay"`), waits for the runtime socket (`$XDG_RUNTIME_DIR/em_comp_ipc`, 30 s, connect test, not just the file), `--restart` starts a new player after it quits by itself. Test: server stopped → player quits → launcher waits → server restarted → new player FOCUSED, scene opened → `SIGTERM` → clean stop, no restart, no Xvfb left. **Headset mode:** the scene opens with `ar=False` and `QuestRig` active (no AR session on Linux). `Paths` and scenes in `~/.config/unity3d/fivegmag/XR Scene Player/` (already used since step 0). **Docs:** `docs/linux-server.md`; README: Unity 6000.3.23f1 and a link. **Step 4 done:** `tools/build-linux.sh --dev` builds, `tools/run-linux.sh --restart --scene hello_xr` runs it on the server. | Step 5 hardening (session recreation on `LOSS_PENDING`, client reconnects, long runs, grip tracking flicker); haptics if needed; single-pass last. |
| 2026-12-04 | 5 (hardening) | **MPEG media:** the MAF libraries built for Linux (`tools/build-maf-linux.sh`, rt-xr-maf-native at the commit of the C# bindings, system FFmpeg 8); rt-xr-content `video/scene-av-independant.gltf` plays video and audio. `video/scene-av-combined.gltf` and `TV/scene.gltf` fail on every platform ("unsupported metadata sample entry type": their `#track_ID=1`/`2` are GPAC's OD and scene description data tracks; video is track 201, audio 101). electric-maple streams no audio: the player's sound plays on the server. **Timing:** frames are submitted 10.5 ms (avg) before the predicted display time, render-thread frame time about 1 ms (`XR_KHR_convert_timespec_time`, logged every 5 s). **2-hour run** (video scene, no client): 70.4–72 fps throughout; after warm-up RSS 881 → 901 MB (about 0.2 MB/min), 106 threads and 83 fds stable; no exception; clean exit (one `XR_ERROR_SESSION_NOT_STOPPING` from `xrEndSession` at `SIGTERM`, harmless). **Controller flicker:** the client leaves a controller out of some tracking messages; the provider keeps the last pose for 100 ms and logs longer dropouts (not yet checked in the headset). **Provider:** now its own project, <https://github.com/nlsdvl/unity-openxr-linux> (namespace `OpenXRLinux`, library `libOpenXRLinux.so`), a git package. Gotcha: com.unity.xr.openxr leaves any plugin whose path contains `UnityOpenXR` out of builds where its loader is inactive, so the library must not be named `libUnityOpenXRLinux.so`. | Headset: tracking dropouts, client reconnects, latency against `hello_xr`; session recreation on `LOSS_PENDING`; haptics if needed; single-pass last. |
