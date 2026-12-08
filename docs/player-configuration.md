## Configuration file

`rt-xr-unity-player` expects a configuration file providing a list of gltf documents to populate the main application menu.

The configuration file is a simple text file with each line providing the URI of a gltf document. It can be modified without recompiling the player.

The URIs can point to local files or http ressources. When a relative path is used, the gltf document location is relative to the configuration file itself.


## Configuration file location

By default the application will look for this file in the platform specific. 

### Default location

**Android**

On Android, the path would typically be: `/storage/emulated/0/Android/data/com.fivegmag.rtxrplayer/files/Paths`.

It can be confirmed by [inspecting the application's log](https://docs.unity3d.com/Manual/com.unity.mobile.android-logcat.html):
![logcat player config](images/android-logcat-player-config.png).

**Unity editor**

When running the application in Unity Editor while developing, the file is `Paths` in
[Application.persistentDataPath](https://docs.unity3d.com/ScriptReference/Application-persistentDataPath.html), which is built
from the company name (`fivegmag`) and the product name (`XR Scene Player`) of the player settings:

- macOS: `~/Library/Application Support/fivegmag/XR Scene Player/Paths`
- Windows: `%userprofile%\AppData\LocalLow\fivegmag\XR Scene Player\Paths`

For other platforms, see Unity's documentation for [Application.persistentDataPath](https://docs.unity3d.com/ScriptReference/Application-persistentDataPath.html).

### Custom location

In the editor only, another file can be used: set its path in *Config File Location*, on the `PlayerApplication` component
of the `Application` object in the `XRScenePlayer` scene. Devices always read `Paths` from the default location.



## Push gltf content and configuration file to an Android device

Install the app and start it once: Android creates its data folder (`/storage/emulated/0/Android/data/com.fivegmag.rtxrplayer/files`)
when the app starts.

**1. Push gltf content to the device**

Use the helper script of [rt-xr-content](https://github.com/5G-MAG/rt-xr-content) (set up as its
[scripts.md](https://github.com/5G-MAG/rt-xr-content/blob/main/scripts.md) describes). It sends each folder as one archive and
unpacks it in the app's data folder:

```
cd rt-xr-content
./rtxrcontent.py push awards furnitures studio_apartment
```

A plain `adb push ./awards <data folder>/awards` fails on some phones (`secure_mkdirs failed`): adb cannot create the
sub-folders of a folder it copies into the app's data folder.

**2. Create corresponding configuration file**

`./rtxrcontent.py config awards furnitures studio_apartment` writes and pushes a `Paths` file that lists every scene of these
folders. Written by hand, the file lists the gltf documents one per line, for example:
```
awards/awards.gltf
awards/awards_plane_anchoring.gltf
furnitures/sofa_floor_anchoring.gltf
studio_apartment/studio_apartment.gltf
```

The paths in this example are relative: they are interpreted as relative to the `Paths` configuration file.

**3. Push the `Paths` configuration file to the device** (not needed after `rtxrcontent.py config`):
```
adb push ./Paths /storage/emulated/0/Android/data/com.fivegmag.rtxrplayer/files/Paths
```

The device's `/storage/emulated/0/Android/data/com.fivegmag.rtxrplayer/files` now holds the `Paths` configuration file and the
content folders:
```
adb shell ls /storage/emulated/0/Android/data/com.fivegmag.rtxrplayer/files
Paths
awards
furnitures
il2cpp
studio_apartment
```

Content pushed to this location on the android device persists until the application is uninstalled.


## Serving gltf document from an http server

Example of `Paths` configuration file to serve content of the [rt-xr-content](https://github.com/5G-MAG/rt-xr-content) repository from an http server on a local network:

```
http://192.168.1.234/rt-xr-content/awards/awards.gltf
http://192.168.1.234/rt-xr-content/awards/awards_plane_anchoring.gltf
http://192.168.1.234/rt-xr-content/furnitures/sofa_floor_anchoring.gltf
http://192.168.1.234/rt-xr-content/studio_apartment/studio_apartment.gltf
```



