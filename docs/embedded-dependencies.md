# Working on rt.xr.gltfast and rt.xr.maf

The project has two dependencies that aren't supplied through UPM and are maintained on the 5G-MAG GitHub organization:

- `Packages/rt.xr.gltfast`: [rt-xr-gITFast](https://github.com/5G-MAG/rt-xr-gITFast), a fork of Unity's glTF package (glTFast)
  that adds the MPEG extensions. It is a git submodule.
- `Packages/rt.xr.maf`: the C# bindings of [rt-xr-maf-native](https://github.com/5G-MAG/rt-xr-maf-native), the C++ media
  pipelines. Its native libraries are built in that repository and copied into the package (see its
  [README](../Packages/rt.xr.maf/README.md)); `rt-xr-maf-native.version` names the commit they come from.

Both are [embedded packages](https://docs.unity3d.com/Manual/upm-embed.html): their source is in the project, so they can be
edited in place. The [project page](https://www.5g-mag.com/reference-tools/xr/) gives an overview of how they fit together.

## Keeping the submodule up to date

When updating the `rt-xr-unity-player` repository, the submodule should be explicitly fetched as an extra step:

```
git submodule update --init --recursive
```

To have submodules updated automatically when pulling:

```
git config --global submodule.recurse true
```

A clone made before v1.2 has the glTFast submodule at `Packages/com.atteneder.gltfast`. Run
`git submodule sync && git submodule update --init` and delete the old package folder.

## Working on rt.xr.gltfast

Because the package is a git submodule, it can be changed directly within the project. Create a branch to commit your changes:

```
cd Packages/rt.xr.gltfast
git checkout -b rt-xr/dev/contribution
```

Checking out a specific commit or branch works the same way. To contribute your changes, push your branch and open a pull
request on the submodule repository. The fork follows Unity's glTFast; contributors must keep up to date with its upstream
changes.

ISO/IEC 23090-14 specifies a set of extensions to the glTF format; the fork implements them under
`Packages/com.unity.cloud.gltfast/Runtime/Scripts/Mpeg`.

### Shader contributions

If a contribution to glTFast contains shaders, these shaders must currently be imported manually into the Unity project's
directory: `rt-xr-unity-player/Assets/Resources`.

## rt.xr.maf: the media pipelines

The player decodes media with a **MediaPlayer** component (in the glTFast fork) that uses the **Media Access Functions (MAF)
API** specified in ISO/IEC 23090-14.

The MAF API decouples the **Presentation Engine** layer from **Media Pipeline** management. It lets the presentation engine:

- initialize media pipelines and their buffers
- pass view information to the media pipelines (e.g. to optimize fetching media)
- read media and use buffers updated by the media pipelines

The MAF API implementation is used as a [Unity Native Plugin](https://docs.unity3d.com/Manual/NativePlugins.html). To build
your own media pipelines, see the [MAF library C++ source](https://github.com/5G-MAG/rt-xr-maf-native).

The sample media pipeline implements audio/video decoding using libav and supports **CPU decoding and buffers** only.

### Updating the MAF media pipeline factory and plugins

When updating native plugins such as the MAF factory and its media pipeline plugins, **you must restart the Unity Editor**.

After restarting, review the native plugin configuration:

![unity dll config](images/unity-dll-config.jpeg)

1. Review the platform settings for the updated native plugin
2. **Make sure the library is checked for load at startup**, otherwise the project will compile, but media pipelines will not
   load properly
3. Apply changes
4. Changes can not be undone without restarting the Unity editor

The same applies to the libraries the media pipelines depend on, such as *libav* (FFmpeg).
