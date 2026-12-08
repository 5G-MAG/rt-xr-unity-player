<p align="center">
  <img src=".github/banner.svg" width="100%" alt="Reference Tools · XR/3D Scenes with MPEG-I Scene Description: XR Unity Player">
</p>

<p align="center">
  An interactive, XR-capable glTF scene viewer built in Unity, supporting the glTF extensions of
  MPEG-I Scene Description (ISO/IEC 23090-14).
</p>

<p align="center">
  <img alt="Status" src="https://img.shields.io/endpoint?url=https%3A%2F%2Fwww.5g-mag.com%2Fbadges%2Fstatus%2Frt-xr-unity-player.json">
  <a href="https://github.com/5G-MAG/rt-xr-unity-player/releases"><img alt="Version"
    src="https://img.shields.io/github/v/release/5G-MAG/rt-xr-unity-player?label=Version"></a>
  <a href="LICENSE"><img alt="License: 5G-MAG Public License v1.0"
    src="https://img.shields.io/badge/License-5G--MAG%20PL%20v1.0-blue"></a>
</p>

<p align="center">
  <a href="https://www.5g-mag.com/reference-tools/xr/">Project page</a> &nbsp;&middot;&nbsp;
  <a href="docs/xr-scene-player.md">Documentation</a> &nbsp;&middot;&nbsp;
  <a href="https://github.com/5G-MAG/rt-xr-unity-player/issues">Issues</a> &nbsp;&middot;&nbsp;
  <a href="https://www.5g-mag.com/contributing">Contributing</a>
</p>

---

## At a glance

|  |  |
|---|---|
| **Implements** | glTF extensions of MPEG-I Scene Description, [ISO/IEC 23090-14:2025](https://www.iso.org/standard/86439.html) (second edition); see the [implementation status](docs/mpeg-extensions-status.md) |
| **Part of** | [XR/3D Scenes with MPEG-I Scene Description](https://www.5g-mag.com/reference-tools/xr/), alongside [rt-xr-blender-exporter](https://github.com/5G-MAG/rt-xr-blender-exporter), [rt-xr-content](https://github.com/5G-MAG/rt-xr-content), [rt-xr-gITFast](https://github.com/5G-MAG/rt-xr-gITFast), [rt-xr-maf-native](https://github.com/5G-MAG/rt-xr-maf-native) |

## Introduction

The XR Unity Player loads glTF scenes that use the MPEG-I Scene Description extensions, for
features such as video textures, spatial audio sources, interactivity behaviours and XR anchors. It
reads those extensions through [rt-xr-gITFast](https://github.com/5G-MAG/rt-xr-gITFast) and decodes
media through the plugins built in [rt-xr-maf-native](https://github.com/5G-MAG/rt-xr-maf-native);
test scenes come from [rt-xr-content](https://github.com/5G-MAG/rt-xr-content).

Both dependencies are [Unity embedded packages](https://docs.unity3d.com/Manual/upm-embed.html):

- **rt-xr-gITFast**: supports the MPEG-I glTF extensions. It is installed as a git submodule, from
  [github.com/5G-MAG/rt-xr-gITFast](https://github.com/5G-MAG/rt-xr-gITFast).
- **rt-xr-maf-native**: supports the media pipeline plugins; see the package's
  [README](./Packages/rt.xr.maf/README.md). Its native libraries are not in git: build them from
  [github.com/5G-MAG/rt-xr-maf-native](https://github.com/5G-MAG/rt-xr-maf-native), at the commit named in
  `Packages/rt.xr.maf/rt-xr-maf-native.version`, as described in
  [Building the native libraries](./Packages/rt.xr.maf/README.md#building-the-native-libraries) (Android, macOS, Windows).

Working on the two packages is described in [docs/embedded-dependencies.md](docs/embedded-dependencies.md).

More documentation is on the [project page](https://www.5g-mag.com/reference-tools/xr/).

## Specification

The player supports glTF extensions of ISO/IEC 23090-14:2025 (MPEG-I Scene Description, second
edition).

[docs/mpeg-extensions-status.md](docs/mpeg-extensions-status.md) starts with an index of the
extensions (status, JSON write, reference content in rt-xr-content), followed by a
section for each extension giving the implementation status of every property of its semantics tables.

## Downloading

Clone the project and its submodules:
```
git clone --recurse-submodules https://github.com/5G-MAG/rt-xr-unity-player.git rt-xr-unity-player
cd rt-xr-unity-player
git config submodule.recurse true
```

> [!NOTE]
> Submodules are not updated by default when pulling changes. Request it explicitly, for example with `git pull --recurse-submodules`.

## Building

### Supported platforms

The project is developed for and tested mainly on Android devices, but it can be compiled on
Windows, macOS and Linux. It is saved with Unity 6000.3.23f1.

**By default, the project is compiled for Android 10 (API level 29), targeting the arm64 architecture.**

This can be changed in Unity's *"Player settings"* panel, under the *"Settings for Android"* tab, in the *"Other settings"* section.

Mobile XR scenarios using the *MPEG_anchor* glTF extension are supported on **Android** through the
[Google ARCore](https://docs.unity3d.com/Packages/com.unity.xr.arcore@6.3/manual/index.html) plugin.
When you enable the Google ARCore XR Plug-in in Project Settings > XR Plug-in Management, Unity
installs the package if necessary. Google maintains a
[list of compatible XR devices](https://developers.google.com/ar/devices?hl=fr).

#### Spatial audio

Spatial audio needs an audio spatializer SDK, which is not part of this repository and must be installed in the Unity project. The project settings select [Steam Audio](https://github.com/ValveSoftware/steam-audio/releases). Without an SDK, audio plays but is not spatialised.
See the [audio spatializer documentation](./docs/audio-spatializer.md) for the installation steps.

### Requirements for an Android build

- Unity 6000.3.23f1 installed through Unity Hub with the *Android Build Support* module and its two sub-modules, *OpenJDK* and
  *Android SDK & NDK Tools*. Without them the build stops with "Android SDK not found"; an SDK, NDK and JDK installed elsewhere
  can be set in *Edit > Preferences > External Tools*.
- An active Unity licence (Unity Hub, *Preferences > Licenses*). Batch-mode builds fail without one.
- The native libraries of [rt-xr-maf-native](https://github.com/5G-MAG/rt-xr-maf-native), built for Android and installed into
  `Packages/rt.xr.maf` as its README describes (they are not in this repository).
- The Steam Audio SDK for spatial audio (see above).
- `adb` on the PATH to install the app and push content.

### Compiling

**Android handheld devices**

Follow [this tutorial](https://www.5g-mag.com/reference-tools/xr/tutorials/xr-player-android) to compile the project and its native plugins for Android handheld devices.

**Meta Quest 3**

Follow [this tutorial](https://www.5g-mag.com/reference-tools/xr/tutorials/xr-player-metaquest3) to compile and deploy to the Meta Quest 3.
The XR Scene Player runs on the Quest from the `XRScenePlayer` scene with the OpenXR loader: `tools/build-android.sh --quest` builds it
(see [DEVICES.md](DEVICES.md)).

**Other platforms**

The native plugins are built in [rt-xr-maf-native](https://github.com/5G-MAG/rt-xr-maf-native); the
[rt.xr.maf README](./Packages/rt.xr.maf/README.md#building-the-native-libraries) gives the steps per platform.
Configure the Unity project for your target platform.
Most features are implemented with Unity's own framework, so they do not depend on a particular XR
runtime.

### Building and running the Unity project

With Android as the active platform (*File > Build Profiles*), connect the phone or the headset over USB, then:

1. In the *XR Scene Player* menu, choose *Android Phone (ARCore)* or *Meta Quest 3 (OpenXR)*. It sets the XR loader, puts
   the `XRScenePlayer` scene alone in *Scenes In Build* and sets the package name (see [DEVICES.md](DEVICES.md)). The checked
   item is the current choice; it stays until you choose the other one.
2. *File > Build And Run*.

### Command-line build (Android phone)

`tools/build-android.sh` builds the phone app (the `XRScenePlayer` scene, ARCore) without opening the editor, and can install and
start it over adb. Close the Unity editor first: batch mode cannot use a project that is open.

```sh
tools/build-android.sh                 # build Build/phone/rt-xr-unity-player.apk
tools/build-android.sh --run           # build, install on the connected device and start the app
tools/build-android.sh --no-build --run -s <serial>   # install and start the existing APK on one device
```

Other options: `--dev` for a development build, `--output <apk>` for another path. The script finds the Unity version named in
`ProjectSettings/ProjectVersion.txt` in the Unity Hub folder (macOS or Linux); set `UNITY` to use another editor executable. The
Unity log is written to `Build/build-android.log`. A build rewrites some tracked files (Player and XR settings) and deletes the
tracked `.meta` files of the macOS and Windows libraries, which an Android checkout does not hold; the script puts back the files
that had no local change before the build and lists them. An app built on another computer is signed with another key: Android
refuses to update it (`INSTALL_FAILED_UPDATE_INCOMPATIBLE`), so uninstall it first with
`adb uninstall com.fivegmag.rtxrplayer`, which also deletes its data folder and the content in it. `--quest` builds the Meta Quest 3 app instead
(`Build/quest/rt-xr-unity-player-quest.apk`): the same scene with the OpenXR loader, set for that build only (see [DEVICES.md](DEVICES.md)).

## Running

### Upload content to an Android device and configure the player

This assumes adb is installed on the machine and an Android phone is connected, with *developer
mode* enabled.

Install the app first (see above) and start it once: Android creates its data folder
(`/storage/emulated/0/Android/data/com.fivegmag.rtxrplayer/files`) when the app starts.

Clone the `rt-xr-content` repository and set up its helper script
([scripts.md](https://github.com/5G-MAG/rt-xr-content/blob/main/scripts.md)):
```
git clone https://github.com/5G-MAG/rt-xr-content.git
cd rt-xr-content
python3 -m venv .venv
source .venv/bin/activate
pip install click
```

Push glTF content to the phone, then write and push the *'Paths'* file that lists the glTF documents the player shows:
```
./rtxrcontent.py push awards
./rtxrcontent.py config awards
```

`push` sends each folder as one archive and unpacks it on the phone. A plain `adb push ./awards <data folder>/awards` fails on
some phones (`secure_mkdirs failed`) because adb cannot create the sub-folders of the folder inside the app's data folder.
List several folders to push several (`./rtxrcontent.py push awards ar-video-plane furnitures`); `config` without folder names lists the scenes of every content folder.

[docs/player-configuration.md](docs/player-configuration.md) describes the `Paths` file in more detail (relative paths, HTTP
sources, its location in the editor). [docs/testing.md](docs/testing.md) describes test runs driven over adb.

## Contributing

Contributions are welcome. How to raise an issue, fork the repository and open a pull request, and
the Contributor License Agreement required before code can be merged, are described at
<https://www.5g-mag.com/contributing>.

## License

Distributed under the 5G-MAG Public License v1.0. See [LICENSE](LICENSE).

The project uses third-party software under its own licenses: [THIRD_PARTY.md](THIRD_PARTY.md) lists each component, its
version and license, and what distributing a build involves.
