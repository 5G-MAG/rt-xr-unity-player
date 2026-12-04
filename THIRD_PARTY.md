# Third-party software

The XR Unity Player is distributed under the [5G-MAG Public License v1.0](LICENSE). It uses the software listed below,
under their own licenses. Versions are those the project is saved with.

## In this repository

| Component | Where | License |
|---|---|---|
| rt-xr-gITFast, a fork of [Unity glTFast](https://github.com/Unity-Technologies/com.unity.cloud.gltfast) 6.10.3 | `Packages/rt.xr.gltfast` (git submodule) | [Apache License 2.0](Packages/rt.xr.gltfast/LICENSE.md) for the glTFast code; [5G-MAG Public License v1.0](LICENSE) for the files of the MPEG-I Scene Description extensions, as their headers state (copyright InterDigital, MotionSpell and 5G-MAG) |
| rt.xr.maf, the C# side of the Media Access Function | `Packages/rt.xr.maf` | [5G-MAG Public License v1.0](Packages/rt.xr.maf/LICENSE.md) |
| AR Foundation samples: `ARFeatheredPlaneMeshVisualizer.cs`, `ARPlaneDebugVisualizer.cs`, `FeatheredPlaneShader.shader` | `Assets/Scripts/Runtime`, `Assets/Shaders` | [Unity Companion License](https://unity.com/legal/licenses/unity-companion-license), from [Unity's AR Foundation samples](https://github.com/Unity-Technologies/arfoundation-samples) |
| TextMesh Pro resources | `Assets/TextMesh Pro` | [Unity Companion License](https://unity.com/legal/licenses/unity-companion-license) |
| Ubuntu font family (Regular, Medium, Bold), the type of the XR Scene Player interface | `Assets/Resources/App/Fonts` | [Ubuntu Font Licence 1.0](Assets/Resources/App/Fonts/UFL.txt) |
| Liberation Sans, the default font of TextMesh Pro | `Assets/TextMesh Pro/Fonts` | [SIL Open Font License 1.1](<Assets/TextMesh Pro/Fonts/LiberationSans - OFL.txt>) |

## Added when the project is built

These are not in the repository. They are fetched by Unity, built from source, or installed by hand, and end up in the
application.

| Component | Version | How it gets in | License |
|---|---|---|---|
| Unity engine | 6000.3.23f1 | Unity Hub | [Unity Terms of Service](https://unity.com/legal/terms-of-service) |
| Unity packages: AR Foundation, Google ARCore XR Plug-in, OpenXR Plug-in, Unity OpenXR: Meta, XR Interaction Toolkit, XR Plug-in Management and their dependencies | AR Foundation and ARCore 6.3.5, OpenXR 1.16.1, Meta OpenXR 2.3.2, XR Interaction Toolkit 3.3.2 | Unity Package Manager (`Packages/manifest.json`) | [Unity Companion License](https://unity.com/legal/licenses/unity-companion-license); some packages bundle third-party code listed in their own `Third Party Notices.md`, for example the Khronos OpenXR loader (Apache License 2.0) |
| Google ARCore SDK | through the ARCore XR Plug-in 6.3.5 | Unity Package Manager | [Google APIs Terms of Service](https://developers.google.com/terms) and [ARCore Additional Terms of Service](https://developers.google.com/ar/develop/terms) |
| MAF native libraries (`libmaf`, `libavpipeline`, `libmaf_cs`) | rt-xr-maf-native, commit in `Packages/rt.xr.maf/rt-xr-maf-native.version` | built from [rt-xr-maf-native](https://github.com/5G-MAG/rt-xr-maf-native) | [5G-MAG Public License v1.0](https://www.5g-mag.com/license) |
| FFmpeg (`libavcodec`, `libavformat`, `libavutil`, `libavfilter`, `libavdevice`, `libswresample`, `libswscale`) | 7.1 (7.1.4 in the Android build), built without the GPL and nonfree options | built with rt-xr-maf-native | [GNU Lesser General Public License 2.1 or later](https://www.ffmpeg.org/legal.html) |
| LLVM libc++ (`libc++_shared.so`, Android) | Android NDK 27.2 | Android NDK | [Apache License 2.0 with LLVM exception](https://llvm.org/LICENSE.txt) |
| Steam Audio (`libphonon`, `libaudioplugin_phonon`) | 4.8.1 | installed by hand, see [docs/audio-spatializer.md](docs/audio-spatializer.md) | [Apache License 2.0](https://github.com/ValveSoftware/steam-audio/blob/master/LICENSE.md) |

## Distributing a build

The project is distributed as source. Whoever distributes an application built from it takes on the obligations of the
components above that it contains, among them:

- FFmpeg (LGPL 2.1 or later): ship the license text and a notice that FFmpeg is used, and provide the corresponding FFmpeg
  source with its build configuration, or a written offer for it. The libraries are linked dynamically.
- Apache License 2.0 (glTFast, Steam Audio, the OpenXR loader): ship a copy of the license and the NOTICE files of these
  components, when they have one.
- 5G-MAG Public License: ship a copy of the license.
- Fonts: the Ubuntu fonts and Liberation Sans are packed into the application; ship the Ubuntu Font Licence and the
  SIL Open Font License with it.
- ARCore: the application must tell its users that it runs on Google Play Services for AR (ARCore), with a link to Google's
  privacy policy, as the ARCore terms require.
