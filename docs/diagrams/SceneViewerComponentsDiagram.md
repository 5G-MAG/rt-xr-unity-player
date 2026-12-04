```mermaid
---
title: SceneViewer components
---
flowchart TB

gltf("glTF document") -- "LoadGltfAsync()" --> mpegImport

subgraph player ["rt-xr-unity-player (Assets/Scripts/Runtime)"]
    sceneViewer("`
**rt.xr.unity.SceneViewer**
[C# MonoBehaviour]
Loads a scene, instantiates it, sets up the camera and the AR session
`")
end

subgraph gltfast ["rt.xr.gltfast (Runtime/Scripts/Mpeg)"]
    mpegImport("`
**GLTFast.MpegGltfImport**
[C#]
Loads .gltf/.glb content with the MPEG extensions, wraps GLTFast.GltfImport
`")
    mediaPlayer("`
**GLTFast.MediaPlayer**
[C# MonoBehaviour]
One per MPEG_media item. Controls its pipeline, reads its buffers, updates textures and audio sources
`")
    bufferHandler("`
**GLTFast.MediaBufferHandler**
[C#]
Reads the circular buffers of a pipeline
`")
    videoTexture("`
**GLTFast.VideoTexture**
[C#]
Updates a texture from video frames
`")
    audioSource("`
**GLTFast.SpatialAudioSource**
[C# MonoBehaviour]
Wraps a Unity AudioSource, reads audio samples from pipeline buffers
`")
end

subgraph maf ["rt.xr.maf (C# bindings of rt-xr-maf-native)"]
    factory("`
**maf.MediaPipelineFactory**
[C#/C++]
Loads media pipeline plugins, creates a pipeline from its initialization parameters
`")
    mediaPipeline("`
**maf.IMediaPipeline**
[C#/C++]
A MAF media pipeline implementation
`")
    mafBuffer("`
**maf.BufferHandler**
[C#/C++]
`")
end

sceneViewer -- creates --> mpegImport
mpegImport -- creates --> mediaPlayer
mpegImport -- creates --> videoTexture
mpegImport -- adds to nodes --> audioSource
mediaPlayer -- uses --> factory
factory -- creates --> mediaPipeline
mediaPlayer -. controls .-> mediaPipeline
mediaPipeline -- writes frames to --> mafBuffer
mediaPlayer -- creates --> bufferHandler
bufferHandler -- reads --> mafBuffer
mediaPlayer -. updates .-> videoTexture
mediaPlayer -. updates .-> audioSource

clock("Unity.Time") -.-> mediaPlayer
```
