# Adding pre-compiled native dependencies to Unity project

Native dependencies go in `<name>/<version>/<platform>/<arch>/` (`android/arm64`, `osx/arm64`, `win/x86_64`). Their [import settings](https://docs.unity3d.com/6000.0/Documentation/Manual/plug-in-inspector.html) are set by [../Editor/NativeLibraryImport.cs](../Editor/NativeLibraryImport.cs) from that folder; a new platform or dependency folder is added there, with a test in `Assets/Tests/Editor/NativeLibraryImportTests.cs`.

If a shared library fails loading despite proper configuration, **it is very likely that one of its dependencies is not loaded as expected**.

## FFmpeg dependency

`avpipeline` has a dependency on *FFmpeg * to provide a baseline for various protocols, formats, and codecs.

Add the ffmpeg libraries to the relevant sub-directory for your target platform.

## libc++

See: https://developer.android.com/ndk/guides/cpp-support#libc

> libc++ is not a system library. If you use libc++_shared.so, it must be included in your app. If you're building your application with Gradle this is handled automatically.
