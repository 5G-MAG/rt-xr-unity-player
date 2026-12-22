# MPEG-I Scene Description extensions: implementation status

Status of the glTF extensions of ISO/IEC 23090-14:2025 (second edition) in the player, property by property. Clause and table numbers follow the second edition. The code is the `rt.xr.gltfast` submodule of this repository (`Packages/rt.xr.gltfast`, from [rt-xr-gITFast](https://github.com/5G-MAG/rt-xr-gITFast)) at `df932c09` (2026-12-16), contained in `rt-xr/development`. The pin is the submodule commit: `Packages/packages-lock.json` records the package as a local path only. The pin, and the extension and property names of the tables, were checked against this checkout on 2026-12-21; the runtime notes, reference content and validator columns were revised on 2026-12-22.

## Legend

Status of an extension:

| Icon | Meaning |
|---|---|
| ✅ | Full: the player applies every property that needs processing |
| 🟡 | Partial: some properties are applied, others are not, or the pinned media pipeline cannot deliver the samples the extension needs (see the notes) |
| 🔵 | Fallback: the player only does the fallback that the specification describes |
| ❌ | Missing: not implemented |

Status in the **XR player (runtime)** column:

| Icon | Meaning |
|---|---|
| ✅ | Read and applied |
| 🟡 | Read and partly applied (see the notes) |
| ⚪ | Read but not applied |
| ❌ | Not read |

The **Usage** column copies the specification: M is mandatory, O is optional, CM is conditionally mandatory. n/a means the table of the specification gives no usage (Annex G.3).

- **rt-xr-content:** “Present” means the property is explicitly set in the linked fixture. Described scenarios identify behaviors the asset is designed to exercise. Neither is a passing runtime test. † marks a feature-branch asset.
- **glTF-Validator:** “JSON check” means the pinned validator reads and checks the field's JSON structure, type or allowed values. Specific reference or value checks are noted where reviewed. The validator does not exercise playback, tracking, rendering or decoded samples.
  - **[Upstream][validator-upstream-pr]**: the extension checks are present in the pinned 5G-MAG branch and in MPEGGroup/glTF-Validator PR 1 at head [`b1f6230`](https://github.com/gurdeepsbh/glTF-Validator/commit/b1f623083eda9352fc4686f04ee636d22ed06133). The six shared extension source files are identical at those pins. “Upstream” refers to the PR, not the upstream default branch.
  - **[5G-MAG only][validator-5gmag-branch]**: the pinned 5G-MAG branch has checks for the extension; PR 1 does not register it.
- **—** means no row-level evidence is recorded in that column. It does not imply lack of support.

**JSON write** says whether the player can write the extension back to glTF JSON: yes, partial, stub (the writer throws NotImplementedException) or no. The glTFast export of a Unity scene writes no MPEG extension.

## How this document is kept

- **Runtime and validator columns use separate pins.** The runtime column describes the player checkout above. The validator column describes the source at [`59e36b3`](https://github.com/5G-MAG/glTF-Validator/commit/59e36b3); each section links its checks.
- **When to update it:** when the submodule pin changes, when an extension's behaviour changes, when a scene is added to rt-xr-content, or when a board card changes state.
- **Reference content:** links in each section identify the properties or behavior an asset is intended to exercise. † marks content on a feature branch of [rt-xr-content](https://github.com/5G-MAG/rt-xr-content). A scene can exercise a fallback or expose a gap; its presence does not record a passing run.
- **Issue links:** link the specific gap that the issue tracks. Some open issues describe older pins; where the current code differs, the notes say so. Add [board 79](https://github.com/orgs/5G-MAG/projects/79) task links when they are filed.
- **Known discrepancies (KD):** IDs refer to MPEG's [public discrepancy list][mpeg-known-discrepancies]. Its resolutions are proposed. The tables record what the pinned tools do today.
- **Timed media:** this player embeds MAF at [`d592f5c`](https://github.com/5G-MAG/rt-xr-maf-native/commit/d592f5c) (`Packages/rt.xr.maf/rt-xr-maf-native.version`). A player-side controller can exist even when the pinned pipeline cannot deliver its samples. See [timed accessor carriage](https://github.com/5G-MAG/rt-xr-maf-native/issues/39) and the [MAF carriage change](https://github.com/5G-MAG/rt-xr-maf-native/pull/40).
- **glTF validator:** validate content with 5G-MAG's [`feature/scene-validator-extensions`][validator-5gmag-branch] branch; the Legend says how it compares with the MPEGGroup PR.
- **When this document and a card's audit disagree,** re-read the code at the pin and correct the one that is wrong.

## Index

| Extension | Clause | Status | JSON write |
|---|---|---|---|
| [`MPEG_media`](#mpeg_media) | 5.2.1 | 🟡 Partial | stub |
| [`MPEG_accessor_timed`](#mpeg_accessor_timed) | 5.2.2 | 🟡 Partial | stub |
| [`MPEG_buffer_circular`](#mpeg_buffer_circular) | 5.2.3 | 🟡 Partial | stub |
| [`MPEG_scene_dynamic`](#mpeg_scene_dynamic) | 5.2.4 | 🟡 Partial | no |
| [`MPEG_texture_video`](#mpeg_texture_video) | 5.3.1 | 🟡 Partial | stub |
| [`MPEG_mesh_linking`](#mpeg_mesh_linking) | 5.3.2 | 🟡 Partial | no |
| [`MPEG_audio_spatial`](#mpeg_audio_spatial) | 5.4.1 | 🟡 Partial | stub |
| [`MPEG_viewport_recommended`](#mpeg_viewport_recommended) | 5.5.1 | 🟡 Partial | no |
| [`MPEG_animation_timing`](#mpeg_animation_timing) | 5.5.2 | 🟡 Partial | no |
| [`MPEG_anchor`](#mpeg_anchor) | 8.1.1 | 🟡 Partial | partial |
| [`MPEG_scene_interactivity`](#mpeg_scene_interactivity) | 8.2 | 🟡 Partial | partial |
| [`MPEG_node_interactivity`](#mpeg_node_interactivity) | 8.2 | 🟡 Partial | partial |
| [`MPEG_node_avatar`](#mpeg_node_avatar) | 8.3 | 🔵 Fallback | no |
| [`MPEG_lights_texture_based`](#mpeg_lights_texture_based) | 8.4.2.1 | 🟡 Partial | no |
| [`MPEG_lights_punctual`](#mpeg_lights_punctual) | 8.4.2.2 | 🟡 Partial | no |
| [`MPEG_primitive_V3C`](#mpeg_primitive_v3c) | G.1 | 🔵 Fallback | no |
| [`MPEG_sampler_YCbCr`](#mpeg_sampler_ycbcr) | G.2 | 🟡 Partial | no |
| [`MPEG_haptic`](#mpeg_haptic) | G.3.2 | 🟡 Partial | stub |
| [`MPEG_haptic_material`](#mpeg_haptic_material) | G.3.3 | 🟡 Partial | stub |

---

## `MPEG_media`

Clause 5.2.1 · 🟡 Partial · JSON write: stub

[Validator checks](https://github.com/5G-MAG/glTF-Validator/blob/59e36b3/lib/src/ext/MPEG_media/mpeg_media.dart) for this extension.

Local files, HTTP, HLS and DASH sources play through the MAF media pipeline. DASH needs FFmpeg built with libxml2 (the default of rt-common-shared avcodec-build with `LIBXML2_SRC_DIR`, see [Packages/rt.xr.maf/README.md](../Packages/rt.xr.maf/README.md)).

**Reference checks:** [combined A/V][asset-main-video-scene-av-combined] exercises local MP4, explicit `tracks`, `autoplay` and `loop`; [independent A/V](https://github.com/5G-MAG/rt-xr-content/blob/main/video/scene-av-independant.gltf) uses separate media entries; [gravity][asset-main-gravity-gravity] starts audio from a collision action. The [media configuration matrix](https://github.com/5G-MAG/rt-xr-content/blob/main/test_content.md#media-configurations) lists the media, tracks and start behavior for each baseline scene. These examples do not exercise alternate-source selection, remote playback or nonzero offsets.

**Table 3: top-level object**

| Property | Usage | XR player (runtime) | rt-xr-content | glTF-Validator ([upstream][validator-upstream-pr]) |
|---|---|---|---|---|
| `media` | M | ✅ One media pipeline for each item. Haptic-only items (MIME type `haptics/*`) get no pipeline. | Present: [combined A/V][asset-main-video-scene-av-combined], [TV][asset-main-tv-scene] | JSON check. |

**Table 4: item of the media array**

| Property | Usage | XR player (runtime) | rt-xr-content | glTF-Validator ([upstream][validator-upstream-pr]) |
|---|---|---|---|---|
| `name` | O | ✅ Passed to the pipeline in MediaInfo. | Present: [Hello XR haptics][asset-feature-hello-xr-all-hello-xr-hello-xr-haptics]† | JSON check. |
| `startTime` | O | ✅ Rendering starts when the scene time reaches it. Ignored, with a warning, when `autoplay` is true. | — | Number; warns with `autoplay`. |
| `startTimeOffset` | O | ✅ Passed to the pipeline as the TimeInfo offset. | — | JSON check. |
| `endTimeOffset` | O | ⚪ The MAF API has no end offset, so the media plays to the end of the source. A warning is logged. | — | Number; checks ordering against `startTimeOffset`. |
| `autoplay` | O | ✅ | Present: [combined A/V][asset-main-video-scene-av-combined], [TV][asset-main-tv-scene] | JSON check. |
| `autoplayGroup` | O | ✅ The media of a group start in the same frame once all of them are ready. Ignored, with a warning, when `autoplay` is false. | — | Integer; requires `autoplay`. |
| `loop` | O | ✅ Passed to the pipeline in TimeInfo. | Present: [combined A/V][asset-main-video-scene-av-combined], [TV][asset-main-tv-scene] | JSON check. |
| `controls` | O | ⚪ No media controls are shown. | Present: [combined A/V][asset-main-video-scene-av-combined], [TV][asset-main-tv-scene] | JSON check. |
| `alternatives` | M | ✅ Every alternative is passed to the pipeline. Alternatives with a supported MIME type come first. | Present: [combined A/V][asset-main-video-scene-av-combined], [TV][asset-main-tv-scene] | JSON check. |

**Table 5: item of the alternatives array**

| Property | Usage | XR player (runtime) | rt-xr-content | glTF-Validator ([upstream][validator-upstream-pr]) |
|---|---|---|---|---|
| `mimeType` | M | ✅ Orders the alternatives (see above). | Present: [combined A/V][asset-main-video-scene-av-combined], [TV][asset-main-tv-scene] | JSON check. |
| `uri` | M | ✅ Resolved against the glTF file. File URIs become local paths. | Present: [combined A/V][asset-main-video-scene-av-combined], [TV][asset-main-tv-scene] | JSON check. |
| `tracks` | O | ✅ Each track goes to the buffers that list it in `MPEG_buffer_circular.tracks`. | Present: [combined A/V][asset-main-video-scene-av-combined], [TV][asset-main-tv-scene] | JSON check. |
| `extraParams` | O | ❌ | — | Recognized; value read without a type check. |

**Table 6: item of the tracks array**

| Property | Usage | XR player (runtime) | rt-xr-content | glTF-Validator ([upstream][validator-upstream-pr]) |
|---|---|---|---|---|
| `track` | M | ✅ Passed to the pipeline. | Present: [combined A/V][asset-main-video-scene-av-combined], [TV][asset-main-tv-scene] | JSON check. |
| `codecs` | M | ⚪ Not passed to the pipeline. | Present: [combined A/V][asset-main-video-scene-av-combined], [TV][asset-main-tv-scene] | Required string; no decode check. |

---

## `MPEG_accessor_timed`

Clause 5.2.2 · 🟡 Partial · JSON write: stub

[Validator checks](https://github.com/5G-MAG/glTF-Validator/blob/59e36b3/lib/src/ext/MPEG_accessor_timed/mpeg_accessor_timed.dart) for this extension.

The timed accessor information header is read when supplied. Timed consumers use the media clock; coverage also depends on which samples the installed pipeline can deliver.

**Reference checks:** compare [video without a header][asset-main-video-scene], [video with a header](https://github.com/5G-MAG/rt-xr-content/blob/main/video/scene-video-header.gltf) and [video with explicit alignment][asset-main-video-scene-video-header-aligned] for header presence and pixel offset. [Audio without a header](https://github.com/5G-MAG/rt-xr-content/blob/main/video/scene-av-audio-no-header.gltf) exercises the audio path without header data. Mutable accessors are not demonstrated by these scenes. See also the [headerless-asset issue](https://github.com/5G-MAG/rt-xr-content/issues/39).

**Table 7: extension**

| Property | Usage | XR player (runtime) | rt-xr-content | glTF-Validator ([upstream][validator-upstream-pr]) |
|---|---|---|---|---|
| `immutable` | O | 🟡 Only `true` is supported. With `false`, an error is logged and the accessor is read as immutable. | Present: [aligned video header][asset-main-video-scene-video-header-aligned], [headerless video][asset-main-video-scene] | Boolean; checks the headerless case. |
| `bufferView` | O | ✅ When present, each buffer frame starts with the header of Table 8. | Present: [aligned video header][asset-main-video-scene-video-header-aligned], [TV][asset-main-tv-scene] | Index; checks buffer linkage and header consistency. |
| `suggestedUpdateRate` | O | ⚪ Checked to be the same for all the accessors of a buffer. The buffers are polled every frame. | Present: [aligned video header][asset-main-video-scene-video-header-aligned], [headerless video][asset-main-video-scene] | JSON check. |

**Table 8: timed accessor information header**

| Field | XR player (runtime) | rt-xr-content | glTF-Validator ([upstream][validator-upstream-pr]) |
|---|---|---|---|
| `timestamp_delta` | ✅ Added to the frame timestamp of timed metadata samples. | — | Out of scope (binary samples). |
| `componentType`, `type`, `normalized` | ❌ These fields are only present when `immutable` is false. | — | Out of scope (binary samples). |
| `byteOffset` | 🟡 Video textures use it to find the pixels. Timed metadata is read right after the headers. | [aligned video header][asset-main-video-scene-video-header-aligned]: pixel alignment example. | Out of scope (binary samples). |
| `count` | ✅ The number of elements in a timed metadata sample. | — | Out of scope (binary samples). |
| `max`, `min` | ⚪ | — | Out of scope (binary samples). |
| `bufferViewByteOffset`, `bufferViewByteStride` | 🟡 Same as `byteOffset`: video textures only. | [aligned video header][asset-main-video-scene-video-header-aligned]: pixel alignment example. | Out of scope (binary samples). |
| `bufferViewByteLength` | ⚪ | — | Out of scope (binary samples). |

---

## `MPEG_buffer_circular`

Clause 5.2.3 · 🟡 Partial · JSON write: stub

[Validator checks](https://github.com/5G-MAG/glTF-Validator/blob/59e36b3/lib/src/ext/MPEG_buffer_circular/mpeg_buffer_circular.dart) for this extension.

Carries decoded frames and samples from the pipeline to textures, audio readers and timed metadata.

**Reference checks:** [the TV scene][asset-main-tv-scene] routes audio and video tracks from one MP4 to separate buffers; [geometry use case 1, variant 3][asset-main-geometry-usecase-01-variant3-geometry] sets `count` to 3.

**Table 9: extension**

| Property | Usage | XR player (runtime) | rt-xr-content | glTF-Validator ([upstream][validator-upstream-pr]) |
|---|---|---|---|---|
| `count` | O | ✅ The number of frames allocated. More than 255 is an error. | Present: [count=3 geometry][asset-main-geometry-usecase-01-variant3-geometry] | Minimum and buffer capacity checks. |
| `media` | M | ✅ | Present: [TV][asset-main-tv-scene], [count=3 geometry][asset-main-geometry-usecase-01-variant3-geometry] | Media index resolved. |
| `tracks` | O | 🟡 Maps tracks to buffers. Ignored when the alternatives list different numbers of tracks. The embedded pipeline cannot feed several tracks into one buffer ([MAF tracking issue](https://github.com/5G-MAG/rt-xr-maf-native/issues/25)). | Present: [TV][asset-main-tv-scene], [count=3 geometry][asset-main-geometry-usecase-01-variant3-geometry] | Track indices checked against alternatives. |

---

## `MPEG_scene_dynamic`

Clause 5.2.4 · 🟡 Partial · JSON write: no

[Validator checks](https://github.com/5G-MAG/glTF-Validator/blob/59e36b3/lib/src/ext/MPEG_scene_dynamic/mpeg_scene_dynamic.dart) for this extension.

JSON patches carried in a `mett` track move, add and remove nodes. The interactivity follows the updates (8.2.3, Figure 13): a running behavior that the update still defines keeps running, one that it no longer defines runs its `interruptAction`, and the rest is rebuilt from the new document.

**Reference checks:** [scene-update samples](https://github.com/5G-MAG/rt-xr-content/tree/feature/scene-dynamic/scene_dynamic)† exercise timed JSON patches; [Hello XR dynamic](https://github.com/5G-MAG/rt-xr-content/blob/feature/hello-xr-all/hello_xr/README.md#hello_xr_dynamic)† gives expected times for a proximity trigger, an interrupt action and node addition/removal.

**Table 10: extension**

| Property | Usage | XR player (runtime) | rt-xr-content | glTF-Validator ([5G-MAG only][validator-5gmag-branch]) |
|---|---|---|---|---|
| `media` | M | ✅ | Present: [Hello XR dynamic][asset-feature-hello-xr-all-hello-xr-hello-xr-dynamic]†, [scene update](https://github.com/5G-MAG/rt-xr-content/blob/feature/scene-dynamic/scene_dynamic/scene_dynamic.gltf)† | JSON check. |
| `track` | O | ✅ Only updates from this track are applied. | — | JSON check. |

Gaps in applying the updates ([#175](https://github.com/5G-MAG/rt-xr-unity-player/issues/175)):

- When an update changes materials, meshes, textures, animations, cameras, skins or media, the change is stored in the document but not rebuilt in the live scene.
- When an update changes the mesh, skin, camera or an extension of an existing node, those parts keep their loaded state.
- A node added by an update gets its transform, a mesh if it was already loaded and, with `MPEG_node_interactivity`, its colliders and rigid body. Its skin, camera and other extensions are not created.

---

## `MPEG_texture_video`

Clause 5.3.1 · 🟡 Partial · JSON write: stub

[Validator checks](https://github.com/5G-MAG/glTF-Validator/blob/59e36b3/lib/src/ext/MPEG_texture_video/mpeg_texture_video.dart) for this extension.

Shows video on a surface of the scene.

**Reference checks:** [the video plane](https://github.com/5G-MAG/rt-xr-content/blob/main/ar-video-plane/video-plane.gltf) exercises a decoded video on a surface; [the YCbCr TV][asset-main-tv-scene-ycbcr] exercises the planar format. See [`MPEG_sampler_YCbCr`](#mpeg_sampler_ycbcr) for sampler variants. [Hardware-decoded textures](https://github.com/5G-MAG/rt-xr-unity-player/issues/132) are tracked separately.

**Table 11: extension**

| Property | Usage | XR player (runtime) | rt-xr-content | glTF-Validator ([upstream][validator-upstream-pr]) |
|---|---|---|---|---|
| `accessor` | M | ✅ Must be a timed accessor with UNSIGNED_BYTE components. 16-bit and float components are rejected. | Present: [headerless video][asset-main-video-scene], [YCbCr TV][asset-main-tv-scene-ycbcr] | Index; checks timed accessor and component count. |
| `width` | M | ✅ The maximum picture width, passed to the pipeline. The texture takes the size of the decoded picture. | Present: [headerless video][asset-main-video-scene], [YCbCr TV][asset-main-tv-scene-ycbcr] | JSON check. |
| `height` | M | ✅ Same as `width`. | Present: [headerless video][asset-main-video-scene], [YCbCr TV][asset-main-tv-scene-ycbcr] | JSON check. |
| `format` | O | 🟡 Supported: RED, GREEN, BLUE, RG, RGB, RGBA, BGR, BGRA, DEPTH_COMPONENT (8-bit only), and the planar YCbCr 4:2:0 formats `VK_FORMAT_G8_B8_R8_3PLANE_420_UNORM` and `VK_FORMAT_G8_B8R8_2PLANE_420_UNORM_KHR`. Other Vulkan YCbCr formats are not converted. | Present: [headerless video][asset-main-video-scene], [YCbCr TV][asset-main-tv-scene-ycbcr] | Allowed format and component count; no pixel check. |

---

## `MPEG_mesh_linking`

Clause 5.3.2 · 🟡 Partial · JSON write: no

[Validator checks](https://github.com/5G-MAG/glTF-Validator/blob/59e36b3/lib/src/ext/MPEG_mesh_linking/mpeg_mesh_linking.dart) for this extension.

A dependent mesh follows an animated, skinned shadow mesh.

**Reference check:** [Hello XR mesh linking](https://github.com/5G-MAG/rt-xr-content/blob/feature/hello-xr-all/hello_xr/README.md#hello_xr_mesh_linking)† demonstrates `correspondence` and `pose` using `vcor` and `post`. It does not exercise morph `weights`. The embedded MAF does not publish those samples; see the [MAF carriage change](https://github.com/5G-MAG/rt-xr-maf-native/pull/40).

**Table 12: extension**

| Property | Usage | XR player (runtime) | rt-xr-content | glTF-Validator ([5G-MAG only][validator-5gmag-branch]) |
|---|---|---|---|---|
| `correspondence` | M | ✅ Must be SCALAR with UNSIGNED_BYTE, UNSIGNED_SHORT or UNSIGNED_INT components. | Present: [Hello XR mesh linking][asset-feature-hello-xr-all-hello-xr-hello-xr-mesh-linking]† | JSON check. |
| `mesh` | M | ✅ The shadow mesh must be readable. | Present: [Hello XR mesh linking][asset-feature-hello-xr-all-hello-xr-hello-xr-mesh-linking]† | JSON check. |
| `pose` | M | ✅ FLOAT MAT4, one matrix for each node listed in the sample entry. | Present: [Hello XR mesh linking][asset-feature-hello-xr-all-hello-xr-hello-xr-mesh-linking]† | JSON check. |
| `weights` | O | 🟡 Applied to the morph targets of the shadow mesh. | — | JSON check. |

---

## `MPEG_audio_spatial`

Clause 5.4.1 · 🟡 Partial · JSON write: stub

[Validator checks](https://github.com/5G-MAG/glTF-Validator/blob/59e36b3/lib/src/ext/MPEG_audio_spatial/mpeg_audio_spatial.dart) for this extension.

Object sources with the distance gain of Annex D, reverb units, `playbackSpeed` and `targetSampleRate` are supported. Spatialization needs a spatializer plugin (Steam Audio).

**Reference checks:** [the 44.1 kHz TV][asset-main-tv-scene-ycbcr-44k] sets `targetSampleRate`; [Hello XR audio](https://github.com/5G-MAG/rt-xr-content/blob/feature/hello-xr-all/hello_xr/README.md#hello_xr_audio)† exercises a mono object source, inverse-distance attenuation, a listener and a reverb tail. Neither asset exercises HOA or source clustering. The [audio enum issue](https://github.com/5G-MAG/rt-xr-content/issues/36) tracks existing scenes with older property values.

**Table 13: extension**

| Property | Usage | XR player (runtime) | rt-xr-content | glTF-Validator ([5G-MAG only][validator-5gmag-branch]) |
|---|---|---|---|---|
| `sources` | O | ✅ On a node. | Present: [Hello XR audio][asset-feature-hello-xr-all-hello-xr-hello-xr-audio]†, [44.1 kHz TV][asset-main-tv-scene-ycbcr-44k] | JSON check. |
| `listener` | O | ✅ On a node. Adds an audio listener. | Present: [Hello XR audio][asset-feature-hello-xr-all-hello-xr-hello-xr-audio]† | JSON check. |
| `reverbs` | O | ✅ At glTF file level. Reverbs on a node are ignored with a warning. | Present: [Hello XR audio][asset-feature-hello-xr-all-hello-xr-hello-xr-audio]† | JSON check. |

**Table 14: source**

| Property | Usage | XR player (runtime) | rt-xr-content | glTF-Validator ([5G-MAG only][validator-5gmag-branch]) |
|---|---|---|---|---|
| `id` | M | ⚪ | Present: [Hello XR audio][asset-feature-hello-xr-all-hello-xr-hello-xr-audio]†, [44.1 kHz TV][asset-main-tv-scene-ycbcr-44k] | JSON check. |
| `type` | M | 🟡 `Object` is rendered. `HOA` stays silent with a warning, because 3DoF rendering is not implemented. | Present: [Hello XR audio][asset-feature-hello-xr-all-hello-xr-hello-xr-audio]†, [44.1 kHz TV][asset-main-tv-scene-ycbcr-44k] | JSON check. |
| `targetSampleRate` | M | ✅ Requested from the pipeline. | Present: [Hello XR audio][asset-feature-hello-xr-all-hello-xr-hello-xr-audio]†, [44.1 kHz TV][asset-main-tv-scene-ycbcr-44k] | JSON check. |
| `pregain` | O | ✅ | — | JSON check. |
| `playbackSpeed` | O | ✅ Must be between 0.5 and 2.0. Applied by resampling. | — | JSON check. |
| `attenuation` | O | ✅ `noAttenuation`, `inverseDistance`, `linearDistance` and `exponentialDistance` (Annex D). `custom` is not attenuated, because custom functions are outside the scope of the specification. | Present: [Hello XR audio][asset-feature-hello-xr-all-hello-xr-hello-xr-audio]†, [44.1 kHz TV][asset-main-tv-scene-ycbcr-44k] | JSON check. |
| `attenuationParameters` | O | ✅ Maximum distance and roll factor. Without them the signal is not attenuated, and a warning is logged. | Present: [Hello XR audio][asset-feature-hello-xr-all-hello-xr-hello-xr-audio]†, [44.1 kHz TV][asset-main-tv-scene-ycbcr-44k] | JSON check. |
| `referenceDistance` | O | ✅ | Present: [Hello XR audio][asset-feature-hello-xr-all-hello-xr-hello-xr-audio]†, [44.1 kHz TV][asset-main-tv-scene-ycbcr-44k] | JSON check. |
| `accessors` | M | ✅ The buffer of the first accessor feeds the source. | Present: [Hello XR audio][asset-feature-hello-xr-all-hello-xr-hello-xr-audio]†, [44.1 kHz TV][asset-main-tv-scene-ycbcr-44k] | JSON check. |
| `reverbFeed` | O | ✅ | Present: [Hello XR audio][asset-feature-hello-xr-all-hello-xr-hello-xr-audio]† | JSON check. |
| `reverbFeedGain` | O | ✅ If its length differs from `reverbFeed`, the feed is ignored and an error is logged. | Present: [Hello XR audio][asset-feature-hello-xr-all-hello-xr-hello-xr-audio]† | JSON check. |
| `isCluster` | O | ❌ | — | JSON check. |
| `clusterProperties` | O | ❌ | — | JSON check. |

**Table 15: listener**

| Property | Usage | XR player (runtime) | rt-xr-content | glTF-Validator ([5G-MAG only][validator-5gmag-branch]) |
|---|---|---|---|---|
| `id` | M | ✅ The listener is created when `id` is present. | Present: [Hello XR audio][asset-feature-hello-xr-all-hello-xr-hello-xr-audio]† | JSON check. |

**Table 16: reverb**

| Property | Usage | XR player (runtime) | rt-xr-content | glTF-Validator ([5G-MAG only][validator-5gmag-branch]) |
|---|---|---|---|---|
| `id` | M | ✅ Referenced by `reverbFeed`. | Present: [Hello XR audio][asset-feature-hello-xr-all-hello-xr-hello-xr-audio]† | JSON check. |
| `bypass` | O | ⚪ The reverb is always rendered, so this property has no effect. | — | JSON check. |
| `properties` | M | ✅ | Present: [Hello XR audio][asset-feature-hello-xr-all-hello-xr-hello-xr-audio]† | JSON check. |
| `predelay` | O | ✅ | Present: [Hello XR audio][asset-feature-hello-xr-all-hello-xr-hello-xr-audio]† | JSON check. |

**Table 17: reverbProperty**

| Property | Usage | XR player (runtime) | rt-xr-content | glTF-Validator ([5G-MAG only][validator-5gmag-branch]) |
|---|---|---|---|---|
| `frequency` | M | ✅ | Present: [Hello XR audio][asset-feature-hello-xr-all-hello-xr-hello-xr-audio]† | JSON check. |
| `RT60` | M | ✅ | Present: [Hello XR audio][asset-feature-hello-xr-all-hello-xr-hello-xr-audio]† | JSON check. |
| `DSR` | M | ✅ | Present: [Hello XR audio][asset-feature-hello-xr-all-hello-xr-hello-xr-audio]† | JSON check. |

**Table 18: sourceClusterProperties**

| Property | Usage | XR player (runtime) | rt-xr-content | glTF-Validator ([5G-MAG only][validator-5gmag-branch]) |
|---|---|---|---|---|
| `sourceId` | M | ❌ | — | JSON check. |
| `radius` | O | ❌ | — | JSON check. |

---

## `MPEG_viewport_recommended`

Clause 5.5.1 · 🟡 Partial · JSON write: no

[Validator checks](https://github.com/5G-MAG/glTF-Validator/blob/59e36b3/lib/src/ext/MPEG_viewport_recommended/mpeg_viewport_recommended.dart) for this extension.

**[KD-06][mpeg-known-discrepancies] — Viewport structure:** the player accepts the flat object and the object with a `viewports` array on scenes and cameras. The pinned validator accepts both object forms on scenes only. [MPEG issue 62](https://github.com/MPEGGroup/Scene-Description/issues/62) also tracks which camera a scene-level extension should drive.

**Reference checks:** [viewport variants](https://github.com/5G-MAG/rt-xr-content/tree/feature/lights-texture-based/viewport_recommended)† cover perspective, orthographic, pose and camera-type mismatch. [Hello XR viewport](https://github.com/5G-MAG/rt-xr-content/blob/feature/hello-xr-all/hello_xr/README.md#hello_xr_viewport)† gives a timeline for `translation`, `rotation`, field of view and clipping. The controller applies those samples when available; the embedded MAF does not support the `tacc` carriage used by these assets ([MAF issue](https://github.com/5G-MAG/rt-xr-maf-native/issues/39)).

**Table 19: extension**

| Property | Usage | XR player (runtime) | rt-xr-content | glTF-Validator ([5G-MAG only][validator-5gmag-branch]) |
|---|---|---|---|---|
| `name` | O | ✅ Shown in the recommended viewport information. | Present: [ortho][asset-feature-lights-texture-based-viewport-recommended-viewport-recommended-ortho]†, [pose][asset-feature-lights-texture-based-viewport-recommended-viewport-recommended-pose]† | JSON check. |
| `translation` | O | ✅ FLOAT VEC3 timed accessor. | Present: [ortho][asset-feature-lights-texture-based-viewport-recommended-viewport-recommended-ortho]†, [pose][asset-feature-lights-texture-based-viewport-recommended-viewport-recommended-pose]† | JSON check. |
| `rotation` | O | ✅ FLOAT VEC4 timed accessor. | Present: [ortho][asset-feature-lights-texture-based-viewport-recommended-viewport-recommended-ortho]†, [pose][asset-feature-lights-texture-based-viewport-recommended-viewport-recommended-pose]† | JSON check. |
| `type` | O | ✅ If it differs from the type of the camera object, the camera object wins and a warning is logged. | Present: [ortho][asset-feature-lights-texture-based-viewport-recommended-viewport-recommended-ortho]†, [type mismatch](https://github.com/5G-MAG/rt-xr-content/blob/feature/lights-texture-based/viewport_recommended/viewport_recommended_type_mismatch.gltf)† | JSON check. |
| `parameters` | O | ✅ FLOAT VEC4 timed accessor, applied to the camera. The clip planes are left unchanged unless 0 < znear < zfar. | Present: [ortho][asset-feature-lights-texture-based-viewport-recommended-viewport-recommended-ortho]†, [type mismatch](https://github.com/5G-MAG/rt-xr-content/blob/feature/lights-texture-based/viewport_recommended/viewport_recommended_type_mismatch.gltf)† | JSON check. |

---

## `MPEG_animation_timing`

Clause 5.5.2 · 🟡 Partial · JSON write: no

[Validator checks](https://github.com/5G-MAG/glTF-Validator/blob/59e36b3/lib/src/ext/MPEG_animation_timing/mpeg_animation_timing.dart) for this extension.

Follows a `glat` track.

**Reference checks:** [Hello XR animation timing](https://github.com/5G-MAG/rt-xr-content/blob/feature/hello-xr-all/hello_xr/README.md#hello_xr_animation_timing)† exercises playback speed, pause, reversal and reset; [animation timing assets](https://github.com/5G-MAG/rt-xr-content/tree/feature/lights-texture-based/animation_timing)† include the sample timelines. The [player UI control conflict](https://github.com/5G-MAG/rt-xr-unity-player/issues/161) is tracked separately.

**Table 20: extension**

| Property | Usage | XR player (runtime) | rt-xr-content | glTF-Validator ([5G-MAG only][validator-5gmag-branch]) |
|---|---|---|---|---|
| `accessor` | M | ✅ Samples follow the syntax of 7.6.3.2. | Present: [Hello XR animation timing][asset-feature-hello-xr-all-hello-xr-hello-xr-animation-timing]† | Accessor checked; no `glat` playback check. |

**Table 26: state values of the animation sample**

| State | XR player (runtime) | rt-xr-content | glTF-Validator ([5G-MAG only][validator-5gmag-branch]) |
|---|---|---|---|
| 0 `play` | ✅ | — | Out of scope (binary samples). |
| 1 `stop_at_initial` | ✅ | [Hello XR animation timing][asset-feature-hello-xr-all-hello-xr-hello-xr-animation-timing]†: reset to initial pose. | Out of scope (binary samples). |
| 2 `stop_at_final` | ✅ | — | Out of scope (binary samples). |
| 3 `pause` | ✅ | [Hello XR animation timing][asset-feature-hello-xr-all-hello-xr-hello-xr-animation-timing]†: timed pause. | Out of scope (binary samples). |
| 4 `restart` | ✅ | — | Out of scope (binary samples). |
| 5 `update` | ✅ | — | Out of scope (binary samples). |
| 6 `loop` | ✅ | [Hello XR animation timing][asset-feature-hello-xr-all-hello-xr-hello-xr-animation-timing]†: forward and reverse loops. | Out of scope (binary samples). |
| 7 `loop_relative` | ✅ The controller loops the whole animation and accumulates the pose change across loops. The [playback report](https://github.com/5G-MAG/rt-xr-unity-player/issues/159) predates this code; the fix has not been verified here on a device. | — | Out of scope (binary samples). |
| 8..63 reserved | ✅ Ignored with a warning. | — | Out of scope (binary samples). |

Channel weights that differ between channels are applied as their mean to the whole animation. The same issue reports that the weight change was not visible in playback.

---

## `MPEG_anchor`

Clause 8.1.1 · 🟡 Partial · JSON write: partial

[Validator checks](https://github.com/5G-MAG/glTF-Validator/blob/59e36b3/lib/src/ext/MPEG_anchor/mpeg_anchor.dart) for this extension.

What works depends on the trackable type (see [Trackable types](#trackable-types)). The writer stores `coordinates` under the key `nodes`, and it writes every trackable property whatever the type.

**Reference checks:** [Hello XR anchors](https://github.com/5G-MAG/rt-xr-content/blob/feature/hello-xr-all/hello_xr/README.md#hello_xr_anchors)† exercises `minimumRequiredSpace` as a floor footprint, scaled and unscaled `aligned`, and `actions`. [Anchored awards and video-plane visibility](https://github.com/5G-MAG/rt-xr-content/issues/43) tracks examples where `requiresAnchoring` is false and the asset is visible before placement.

**Table 27: glTF file level**

| Property | Usage | XR player (runtime) | rt-xr-content | glTF-Validator ([5G-MAG only][validator-5gmag-branch]) |
|---|---|---|---|---|
| `trackables` | M | ✅ | Present: [Hello XR anchors][asset-feature-hello-xr-all-hello-xr-hello-xr-anchors]†, [floor][asset-main-anchoring-anchortest-floor-n] | JSON check. |
| `anchors` | M | ✅ | Present: [Hello XR anchors][asset-feature-hello-xr-all-hello-xr-hello-xr-anchors]†, [floor][asset-main-anchoring-anchortest-floor-n] | JSON check. |

**Table 28: Anchor object**

| Property | Usage | XR player (runtime) | rt-xr-content | glTF-Validator ([5G-MAG only][validator-5gmag-branch]) |
|---|---|---|---|---|
| `trackable` | M | ✅ | Present: [Hello XR anchors][asset-feature-hello-xr-all-hello-xr-hello-xr-anchors]†, [floor][asset-main-anchoring-anchortest-floor-n] | JSON check. |
| `requiresAnchoring` | M | ✅ When true, the nodes stay hidden until the trackable is tracked. | Present: [Hello XR anchors][asset-feature-hello-xr-all-hello-xr-hello-xr-anchors]†, [floor][asset-main-anchoring-anchortest-floor-n] | JSON check. |
| `minimumRequiredSpace` | O | 🟡 Floor and plane trackables only. It is checked as a width × depth footprint, while 8.1.2 compares a volume. | Present: [Hello XR anchors][asset-feature-hello-xr-all-hello-xr-hello-xr-anchors]† | JSON check. |
| `aligned` | O | 🟡 `ALIGNED_SCALED` scales the assets to the plane on floor and plane trackables only. With `ALIGNED_NOTSCALED`, the assets keep their scale in the anchor space. | Present: [Hello XR anchors][asset-feature-hello-xr-all-hello-xr-hello-xr-anchors]†, [plane](https://github.com/5G-MAG/rt-xr-content/blob/main/anchoring/anchorTest_geom_n.gltf) | JSON check. |
| `actions` | O | ✅ Run once, when the trackable is first tracked. | Present: [Hello XR anchors][asset-feature-hello-xr-all-hello-xr-hello-xr-anchors]† | JSON check. |
| `light` | O | ⚪ Not linked to `MPEG_lights_texture_based`. | — | JSON check. |

**Table 29: Trackable object**

| Property | Usage | XR player (runtime) | rt-xr-content | glTF-Validator ([5G-MAG only][validator-5gmag-branch]) |
|---|---|---|---|---|
| `type` | M | 🟡 All eight values are read; `TRACKABLE_MARKER_3D` and `TRACKABLE_APPLICATION` never track (see [Trackable types](#trackable-types)). | Present: [Hello XR anchors][asset-feature-hello-xr-all-hello-xr-hello-xr-anchors]†, [floor][asset-main-anchoring-anchortest-floor-n] | Trackable type and type-dependent fields checked. |
| `path` | M (controller) | 🟡 Selects the left or right controller. The aim and palm subpaths use the grip pose. | Present: [Hello XR anchors][asset-feature-hello-xr-all-hello-xr-hello-xr-anchors]†, [controller](https://github.com/5G-MAG/rt-xr-content/blob/main/anchoring/anchorTest_ctrl_n.gltf) | JSON check. |
| `geometricConstraint` | M (plane) | ✅ `HORIZONTAL_PLANE` or `VERTICAL_PLANE`. | Present: [Hello XR anchors][asset-feature-hello-xr-all-hello-xr-hello-xr-anchors]†, [plane](https://github.com/5G-MAG/rt-xr-content/blob/main/anchoring/anchorTest_geom_n.gltf) | JSON check. |
| `markerNode` | M (marker 2D/3D) | 🟡 A 2D marker uses the image of the node. A 3D marker is never searched for. | Present: [2D marker](https://github.com/5G-MAG/rt-xr-content/blob/main/anchoring/anchorTest_m2D_n.gltf), [3D marker](https://github.com/5G-MAG/rt-xr-content/blob/main/anchoring/anchorTest_m3D_n.gltf) | JSON check. |
| `coordinates` | M (geo) | ✅ Reads longitude, latitude and elevation from `coordinates`. | [Geospatial fixture](https://github.com/5G-MAG/rt-xr-content/blob/main/anchoring/anchorTest_geoSpatial_n_cs.gltf) uses `coordinates`; see the separate [coordinate-order issue](https://github.com/5G-MAG/rt-xr-content/issues/35). | Checks coordinate ranges; accepts `coordinate` with a warning. [KD-05][mpeg-known-discrepancies] tracks the property-name mismatch in the published guidance. |
| `trackableId` | M (application) | 🟡 Resolved as a cloud anchor. Cloud authentication is not set up, so it never resolves. | Present: [application anchor](https://github.com/5G-MAG/rt-xr-content/blob/main/anchoring/anchorTest_app_n.gltf) | JSON check. |

**Table 31: instantiation at node or scene level**

| Property | Usage | XR player (runtime) | rt-xr-content | glTF-Validator ([5G-MAG only][validator-5gmag-branch]) |
|---|---|---|---|---|
| `anchor` | M | ✅ Works on both nodes and scenes. | Present: [Hello XR anchors][asset-feature-hello-xr-all-hello-xr-hello-xr-anchors]†, [floor][asset-main-anchoring-anchortest-floor-n] | JSON check. |

### Trackable types

| Trackable (Table 30) | XR player (runtime) | rt-xr-content | glTF-Validator ([5G-MAG only][validator-5gmag-branch]) |
|---|---|---|---|
| `TRACKABLE_FLOOR` | ✅ Smartphones: tap to place, resize, fix, unlock and rescan. OpenXR devices: use the scene panel's **Place** button with the controller. | [Floor scene][asset-main-anchoring-anchortest-floor-n] | Type and related JSON fields; no tracking check. |
| `TRACKABLE_VIEWER` | ✅ The content is locked to the head. | [Viewer scene](https://github.com/5G-MAG/rt-xr-content/blob/main/anchoring/anchorTest_viewer_n.gltf) | Type and related JSON fields; no tracking check. |
| `TRACKABLE_CONTROLLER` | 🟡 Uses the left or right grip pose on Quest. Aim and palm paths also use grip. [Earlier controller and alignment report](https://github.com/5G-MAG/rt-xr-unity-player/issues/113). | [Controller scene](https://github.com/5G-MAG/rt-xr-content/blob/main/anchoring/anchorTest_ctrl_n.gltf) | Type and related JSON fields; no tracking check. |
| `TRACKABLE_PLANE` | 🟡 `geometricConstraint` picks a horizontal or vertical surface. Headset placement is limited to the floor. [OpenXR anchoring work](https://github.com/5G-MAG/rt-xr-unity-player/issues/178). | [Plane scene](https://github.com/5G-MAG/rt-xr-content/blob/main/anchoring/anchorTest_geom_n.gltf) | Type and related JSON fields; no tracking check. |
| `TRACKABLE_MARKER_2D` | ✅ Tracks the image of `markerNode`. | [2D marker scene](https://github.com/5G-MAG/rt-xr-content/blob/main/anchoring/anchorTest_m2D_n.gltf) | Type and related JSON fields; no tracking check. |
| `TRACKABLE_MARKER_3D` | ❌ The object is never searched for. [Implementation issue](https://github.com/5G-MAG/rt-xr-unity-player/issues/74). | [3D marker fixture](https://github.com/5G-MAG/rt-xr-content/blob/main/anchoring/anchorTest_m3D_n.gltf) | Type and related JSON fields; no tracking check. |
| `TRACKABLE_MARKER_GEO` | ✅ Needs geospatial services and an outdoor position. | [Geospatial fixture](https://github.com/5G-MAG/rt-xr-content/blob/main/anchoring/anchorTest_geoSpatial_n_cs.gltf); see the [coordinate-order issue](https://github.com/5G-MAG/rt-xr-content/issues/35). | Type and related JSON fields; no tracking check. |
| `TRACKABLE_APPLICATION` | ❌ Cloud anchors need cloud authentication, which is not set up. | [Application anchor fixture](https://github.com/5G-MAG/rt-xr-content/blob/main/anchoring/anchorTest_app_n.gltf) | Type and related JSON fields; no tracking check. |

---

## `MPEG_scene_interactivity`

Clause 8.2 · 🟡 Partial · JSON write: partial

[Validator checks](https://github.com/5G-MAG/glTF-Validator/blob/59e36b3/lib/src/ext/MPEG_interactivity/mpeg_interactivity.dart) for this extension.

The portable examples use controller input. The player also maps mouse, keyboard and touch input paths; their use in scenes is tracked in the [non-standard input paths issue](https://github.com/5G-MAG/rt-xr-unity-player/issues/180).

**Reference checks:** [Hello XR inputs](https://github.com/5G-MAG/rt-xr-content/blob/feature/hello-xr-all/hello_xr/README.md#hello_xr_inputs)† covers trigger activation modes, Boolean combinations, priority and delay. [Hello XR triggers](https://github.com/5G-MAG/rt-xr-content/blob/feature/hello-xr-all/hello_xr/README.md#hello_xr_triggers)† gives expected behavior for spatial triggers, material changes and manipulation. [Gravity][asset-main-gravity-gravity] exercises collision-triggered media playback.

The writer has these gaps:

- Triggers are written with `type`, `userInputDescription` and `nodes` only.
- Actions are written as empty objects.
- Behaviors are written without `interruptAction` or `priority`.
- The physics properties are not written.

**Table 32: extension**

| Property | Usage | XR player (runtime) | rt-xr-content | glTF-Validator ([5G-MAG only][validator-5gmag-branch]) |
|---|---|---|---|---|
| `triggers` | M | ✅ | Present: [Hello XR inputs][asset-feature-hello-xr-all-hello-xr-hello-xr-inputs]†, [Hello XR triggers][asset-feature-hello-xr-all-hello-xr-hello-xr-triggers]† | JSON check. |
| `actions` | M | ✅ | Present: [Hello XR inputs][asset-feature-hello-xr-all-hello-xr-hello-xr-inputs]†, [Hello XR triggers][asset-feature-hello-xr-all-hello-xr-hello-xr-triggers]† | JSON check. |
| `behaviors` | M | ✅ | Present: [Hello XR inputs][asset-feature-hello-xr-all-hello-xr-hello-xr-inputs]†, [Hello XR triggers][asset-feature-hello-xr-all-hello-xr-hello-xr-triggers]† | JSON check. |
| `recommendedPhysicsHighPrecision` | O | ✅ Raises the solver iterations to 16 position and 4 velocity. | — | JSON check. |
| `gravity` | O | ✅ | — | JSON check. |
| `recommendedPhysicsFrameRate` | O | ✅ Sets the fixed time step. | — | JSON check. |
| `bounceThreshold` | O | ✅ | — | JSON check. |

**Table 33: trigger**

| Property | Usage | XR player (runtime) | rt-xr-content | glTF-Validator ([5G-MAG only][validator-5gmag-branch]) |
|---|---|---|---|---|
| `type` | M | ✅ All four types (Table 34). | Present: [Hello XR inputs][asset-feature-hello-xr-all-hello-xr-hello-xr-inputs]†, [Hello XR triggers][asset-feature-hello-xr-all-hello-xr-hello-xr-triggers]† | JSON check. |
| `nodes` (collision) | M | ✅ Each pair of nodes is checked for collision. | — | JSON check. |
| `primitives` (collision) | O | ✅ Primitive *i* is a trigger volume for node *i*. | — | JSON check. |
| `referenceNode` (proximity) | O | ✅ The active camera is used when it is absent. | Present: [Hello XR triggers][asset-feature-hello-xr-all-hello-xr-hello-xr-triggers]†, [Hello XR dynamic][asset-feature-hello-xr-all-hello-xr-hello-xr-dynamic]† | JSON check. |
| `distanceLowerLimit` (proximity) | O | ✅ | Present: [gravity][asset-main-gravity-gravity] | JSON check. |
| `distanceUpperLimit` (proximity) | M | ✅ | Present: [Hello XR triggers][asset-feature-hello-xr-all-hello-xr-hello-xr-triggers]†, [Hello XR dynamic][asset-feature-hello-xr-all-hello-xr-hello-xr-dynamic]† | JSON check. |
| `nodes` (proximity) | M | ✅ | — | JSON check. |
| `primitives` (proximity) | O | ✅ Primitive *i* replaces node *i*. | — | JSON check. |
| `userInputDescription` (user input) | M | ✅ The OpenXR path is mapped to an Input System binding. | Present: [Hello XR inputs][asset-feature-hello-xr-all-hello-xr-hello-xr-inputs]†, [Hello XR triggers][asset-feature-hello-xr-all-hello-xr-hello-xr-triggers]† | JSON check. |
| `nodes` (user input) | O | ✅ | — | JSON check. |
| `cameraNode` (visibility) | M | ✅ | Present: [Hello XR triggers][asset-feature-hello-xr-all-hello-xr-hello-xr-triggers]†, [Hello XR haptics][asset-feature-hello-xr-all-hello-xr-hello-xr-haptics]† | JSON check. |
| `nodes` (visibility) | M | ✅ | — | JSON check. |

**Table 35: primitive**

| Property | Usage | XR player (runtime) | rt-xr-content | glTF-Validator ([5G-MAG only][validator-5gmag-branch]) |
|---|---|---|---|---|
| `type` | O | ✅ All five shapes. | Present: [Hello XR triggers][asset-feature-hello-xr-all-hello-xr-hello-xr-triggers]† | JSON check. |
| `boundary` | O | ⚪ Read as an integer and not applied. See the [interactivity data issue](https://github.com/5G-MAG/rt-xr-unity-player/issues/108). | — | JSON check. |
| `transformationMatrix` | O | ✅ Translation, rotation and scale. | Present: [Hello XR triggers][asset-feature-hello-xr-all-hello-xr-hello-xr-triggers]† | JSON check. |

**Table 36: primitive regions**

| Property | Usage | XR player (runtime) | rt-xr-content | glTF-Validator ([5G-MAG only][validator-5gmag-branch]) |
|---|---|---|---|---|
| `width`, `height`, `length`, `centroid`, `radius`, `baseCentroid`, `topCentroid` | M | ✅ For every shape. | — | JSON check. |

**Table 37: action**

| Property | Usage | XR player (runtime) | rt-xr-content | glTF-Validator ([5G-MAG only][validator-5gmag-branch]) |
|---|---|---|---|---|
| `type` | M | 🟡 Every type of Table 38 except `ACTION_SET_AVATAR`, which is ignored with a warning. See the [avatar support issue](https://github.com/5G-MAG/rt-xr-unity-player/issues/76). | Present: [Hello XR inputs][asset-feature-hello-xr-all-hello-xr-hello-xr-inputs]†, [Hello XR triggers][asset-feature-hello-xr-all-hello-xr-hello-xr-triggers]† | JSON check. |
| `delay` | O | ✅ | Present: [Hello XR inputs][asset-feature-hello-xr-all-hello-xr-hello-xr-inputs]† | JSON check. |
| `activationStatus`, `nodes` (activate) | M | ✅ | Present: [Hello XR triggers][asset-feature-hello-xr-all-hello-xr-hello-xr-triggers]†, [gravity][asset-main-gravity-gravity] | JSON check. |
| `transform`, `nodes` (transform) | M | ✅ | Present: [Hello XR inputs][asset-feature-hello-xr-all-hello-xr-hello-xr-inputs]†, [Hello XR triggers][asset-feature-hello-xr-all-hello-xr-hello-xr-triggers]† | JSON check. |
| `nodes` (block) | M | ✅ | — | JSON check. |
| `animation`, `animationControl` (animation) | M | ✅ All four controls of Table 39. | Present: [Hello XR triggers][asset-feature-hello-xr-all-hello-xr-hello-xr-triggers]† | JSON check. |
| `media`, `mediaControl` (media) | M | ✅ All four controls of Table 40. | Present: [Hello XR inputs][asset-feature-hello-xr-all-hello-xr-hello-xr-inputs]†, [Hello XR triggers][asset-feature-hello-xr-all-hello-xr-hello-xr-triggers]† | JSON check. |
| `manipulateActionType` (manipulate) | M | ✅ All five types of Table 41. | Present: [Hello XR triggers][asset-feature-hello-xr-all-hello-xr-hello-xr-triggers]† | JSON check. |
| `axis` (manipulate) | O | ✅ | — | JSON check. |
| `userInputDescription`, `nodes` (manipulate) | M | ✅ | Present: [Hello XR triggers][asset-feature-hello-xr-all-hello-xr-hello-xr-triggers]† | JSON check. |
| `material`, `nodes` (set material) | M | ✅ | Present: [Hello XR inputs][asset-feature-hello-xr-all-hello-xr-hello-xr-inputs]†, [Hello XR triggers][asset-feature-hello-xr-all-hello-xr-hello-xr-triggers]† | JSON check. |
| `hapticActionNodes` (haptic) | M | 🟡 See the haptic action node table below. | Present: [Hello XR inputs][asset-feature-hello-xr-all-hello-xr-hello-xr-inputs]†, [Hello XR triggers][asset-feature-hello-xr-all-hello-xr-hello-xr-triggers]† | JSON check. |
| `avatarAction`, `nodes` (set avatar) | M | ⚪ | — | JSON check. |

**Table 42: behavior**

| Property | Usage | XR player (runtime) | rt-xr-content | glTF-Validator ([5G-MAG only][validator-5gmag-branch]) |
|---|---|---|---|---|
| `triggers` | M | ✅ | Present: [Hello XR inputs][asset-feature-hello-xr-all-hello-xr-hello-xr-inputs]†, [Hello XR triggers][asset-feature-hello-xr-all-hello-xr-hello-xr-triggers]† | JSON check. |
| `actions` | M | ✅ | Present: [Hello XR inputs][asset-feature-hello-xr-all-hello-xr-hello-xr-inputs]†, [Hello XR triggers][asset-feature-hello-xr-all-hello-xr-hello-xr-triggers]† | JSON check. |
| `triggersCombinationControl` | M | ✅ Supports `#`, `&`, `\|`, `~` and parentheses. An empty string is an OR of all triggers. | Present: [Hello XR inputs][asset-feature-hello-xr-all-hello-xr-hello-xr-inputs]†, [Hello XR triggers][asset-feature-hello-xr-all-hello-xr-hello-xr-triggers]† | JSON check. |
| `triggersActivationControl` | M | ✅ All six values of Table 43. | Present: [Hello XR inputs][asset-feature-hello-xr-all-hello-xr-hello-xr-inputs]†, [Hello XR triggers][asset-feature-hello-xr-all-hello-xr-hello-xr-triggers]† | JSON check. |
| `actionsControl` | M | ✅ `SEQUENTIAL` and `PARALLEL`. | Present: [Hello XR inputs][asset-feature-hello-xr-all-hello-xr-hello-xr-inputs]†, [Hello XR triggers][asset-feature-hello-xr-all-hello-xr-hello-xr-triggers]† | JSON check. |
| `interruptAction` | O | ✅ Run when a scene update removes a behavior that is still running. | Present: [Hello XR triggers][asset-feature-hello-xr-all-hello-xr-hello-xr-triggers]†, [Hello XR dynamic][asset-feature-hello-xr-all-hello-xr-hello-xr-dynamic]† | JSON check. |
| `priority` | O | ✅ Decides between behaviors that affect the same nodes. | Present: [Hello XR inputs][asset-feature-hello-xr-all-hello-xr-hello-xr-inputs]†, [Hello XR triggers][asset-feature-hello-xr-all-hello-xr-hello-xr-triggers]† | JSON check. |

**Table 44: HapticActionNode**

**[KD-04][mpeg-known-discrepancies] — Schema references:** the published interactivity schema references haptic schema filenames that do not match the files provided. The camelCase versus snake_case checks in Tables 44–45 are a separate discrepancy tracked in [MPEG issue 59](https://github.com/MPEGGroup/Scene-Description/issues/59).

| Property | Usage | XR player (runtime) | rt-xr-content | glTF-Validator ([5G-MAG only][validator-5gmag-branch]) |
|---|---|---|---|---|
| `node` | M | ✅ | Present: [Hello XR haptics][asset-feature-hello-xr-all-hello-xr-hello-xr-haptics]† | JSON check. |
| `hapticObject` | O | ✅ Checked against `MPEG_haptic.hapticObjects`. | Present: [Hello XR haptics][asset-feature-hello-xr-all-hello-xr-hello-xr-haptics]† | — |
| `actionLocation` | O | 🟡 On a headset, it selects the left or right controller. A phone has no body location. | Present: [Hello XR haptics][asset-feature-hello-xr-all-hello-xr-hello-xr-haptics]† | JSON check. |
| `washout` | O | ✅ Stops the output. | Present: [Hello XR haptics][asset-feature-hello-xr-all-hello-xr-hello-xr-haptics]† | JSON check. |
| `useCollider` | O | ⚪ A warning is logged. | — | JSON check. |
| `materialHapticModality` | O | 🟡 Plays a default vibration. The haptic material textures are not sampled. | Present: [Hello XR haptics][asset-feature-hello-xr-all-hello-xr-hello-xr-haptics]† | Checks `material_haptic_modality`; [snake_case check](https://github.com/5G-MAG/glTF-Validator/issues/10). |
| `hapticActionMedias` | M | ✅ | Present: [Hello XR haptics][asset-feature-hello-xr-all-hello-xr-hello-xr-haptics]† | Requires `haptic_action_medias`; [snake_case check](https://github.com/5G-MAG/glTF-Validator/issues/10). |

**Table 45: HapticActionMedia**

| Property | Usage | XR player (runtime) | rt-xr-content | glTF-Validator ([5G-MAG only][validator-5gmag-branch]) |
|---|---|---|---|---|
| `mediaIndex` | M | 🟡 Checked, but the payload (ISO/IEC 23090-31) is not decoded. A default vibration is played. | Present: [Hello XR haptics][asset-feature-hello-xr-all-hello-xr-hello-xr-haptics]† | JSON check. |
| `perceptionIndices` | M | ⚪ | Present: [Hello XR haptics][asset-feature-hello-xr-all-hello-xr-hello-xr-haptics]† | JSON check. |
| `hapticModality` | O | ⚪ | Present: [Hello XR haptics][asset-feature-hello-xr-all-hello-xr-hello-xr-haptics]† | Checks `haptic_modality`; [snake_case check](https://github.com/5G-MAG/glTF-Validator/issues/10). |
| `hapticControl` | O | ✅ All four controls of Table 50. | Present: [Hello XR haptics][asset-feature-hello-xr-all-hello-xr-hello-xr-haptics]† | Checks `haptic_control`; [snake_case check](https://github.com/5G-MAG/glTF-Validator/issues/10). |
| `loop` | O | ✅ | Present: [Hello XR haptics][asset-feature-hello-xr-all-hello-xr-hello-xr-haptics]† | JSON check. |

---

## `MPEG_node_interactivity`

Clause 8.2 · 🟡 Partial · JSON write: partial

[Validator checks](https://github.com/5G-MAG/glTF-Validator/blob/59e36b3/lib/src/ext/MPEG_interactivity/mpeg_interactivity.dart) for this extension.

**Reference checks:** [gravity][asset-main-gravity-gravity] exercises node colliders and rigid bodies, and [geometry use case 2, variant 3][asset-main-geometry-usecase-02-variant3-geometry] includes node visibility settings. See the [interactivity data issue](https://github.com/5G-MAG/rt-xr-unity-player/issues/108) for unapplied options and the [visibility issue](https://github.com/5G-MAG/rt-xr-unity-player/issues/105) for the earlier occluder-list behavior.

The writer has these defects:

- It writes the properties of all triggers flat into one object, without `type`.
- It writes `isStatic` as `static`.
- It writes the primitives as text.

**Table 51: extension**

| Property | Usage | XR player (runtime) | rt-xr-content | glTF-Validator ([5G-MAG only][validator-5gmag-branch]) |
|---|---|---|---|---|
| `triggers` | M | ✅ | Present: [gravity][asset-main-gravity-gravity], [geometry use case 2, variant 3][asset-main-geometry-usecase-02-variant3-geometry] | JSON check. |

**Table 52: node trigger**

| Property | Usage | XR player (runtime) | rt-xr-content | glTF-Validator ([5G-MAG only][validator-5gmag-branch]) |
|---|---|---|---|---|
| `type` | M | ✅ | Present: [gravity][asset-main-gravity-gravity], [geometry use case 2, variant 3][asset-main-geometry-usecase-02-variant3-geometry] | JSON check. |
| `collider` (collision) | M | ✅ | Present: [gravity][asset-main-gravity-gravity], [Hello XR triggers][asset-feature-hello-xr-all-hello-xr-hello-xr-triggers]† | JSON check. |
| `isStatic` (collision) | M | ✅ | Present: [gravity][asset-main-gravity-gravity], [Hello XR triggers][asset-feature-hello-xr-all-hello-xr-hello-xr-triggers]† | JSON check. |
| `usePhysics` (collision) | M | ✅ | Present: [gravity][asset-main-gravity-gravity], [Hello XR triggers][asset-feature-hello-xr-all-hello-xr-hello-xr-triggers]† | JSON check. |
| `needPreciseCollisionDetection` (collision) | O | ✅ | — | JSON check. |
| `linearDamping`, `angularDamping` (collision) | O | ✅ | — | JSON check. |
| `useGravity`, `mass`, `restitution`, `staticFriction`, `dynamicFriction` (collision) | M | ✅ | Present: [gravity][asset-main-gravity-gravity] | JSON check. |
| `primitives` (collision) | O | ⚪ | — | JSON check. |
| `allowOcclusion` (proximity) | M | ⚪ | Present: [geometry use case 2, variant 3][asset-main-geometry-usecase-02-variant3-geometry] | JSON check. |
| `upperDistanceWeight`, `lowerDistanceWeight` (proximity) | O | ✅ Applied to the limits set at scene level. | Present: [geometry use case 2, variant 3][asset-main-geometry-usecase-02-variant3-geometry], [Hello XR triggers][asset-feature-hello-xr-all-hello-xr-hello-xr-triggers]† | JSON check. |
| `primitives` (proximity) | O | ⚪ | — | JSON check. |
| `userInputParameters` (user input) | M | ⚪ Split into key=value pairs but not used. | — | JSON check. |
| `allowsPartialOcclusion` (visibility) | M | ✅ | Present: [geometry use case 2, variant 3][asset-main-geometry-usecase-02-variant3-geometry], [Hello XR triggers][asset-feature-hello-xr-all-hello-xr-hello-xr-triggers]† | JSON check. |
| `nodes` (visibility) | O | ✅ These nodes are ignored when checking occlusion. | — | JSON check. |
| `mesh` (visibility) | O | ✅ | Present: [geometry use case 2, variant 3][asset-main-geometry-usecase-02-variant3-geometry], [Hello XR triggers][asset-feature-hello-xr-all-hello-xr-hello-xr-triggers]† | JSON check. |

---

## `MPEG_node_avatar`

Clause 8.3 · 🔵 Fallback · JSON write: no

[Validator checks](https://github.com/5G-MAG/glTF-Validator/blob/59e36b3/lib/src/ext/MPEG_node_avatar/mpeg_node_avatar.dart) for this extension.

The meshes render as ordinary glTF. Reconstruction is defined by the avatar representation scheme, not by this document, and it is not implemented.

**Tracking:** [avatar support](https://github.com/5G-MAG/rt-xr-unity-player/issues/76). No reference scene for reconstruction was identified in the reviewed content branches.

**Table 53: extension**

| Property | Usage | XR player (runtime) | rt-xr-content | glTF-Validator ([5G-MAG only][validator-5gmag-branch]) |
|---|---|---|---|---|
| `type` | M | ⚪ Checked. A type other than the MPEG reference avatar logs a warning. | — | JSON check. |
| `mappings` | M | ✅ | — | JSON check. |

**Table 54: Mapping object**

| Property | Usage | XR player (runtime) | rt-xr-content | glTF-Validator ([5G-MAG only][validator-5gmag-branch]) |
|---|---|---|---|---|
| `path` | M | ✅ Recorded for each node. The player checks that the path of a parent node is a prefix of its children's paths. | — | Mapping path shape; no avatar reconstruction. |
| `node` | M | ✅ | — | JSON check. |

---

## `MPEG_lights_texture_based`

Clause 8.4.2.1 · 🟡 Partial · JSON write: no

[Validator checks](https://github.com/5G-MAG/glTF-Validator/blob/59e36b3/lib/src/ext/MPEG_lights/mpeg_lights.dart) for this extension.

An equirectangular specular image becomes the environment and supplies reflections, with its intensity and yaw rotation applied. The [older ambient-only report](https://github.com/5G-MAG/rt-xr-unity-player/issues/143) predates the [environment reflection change](https://github.com/5G-MAG/rt-xr-gITFast/commit/df932c09d8084b873eb194024dd9067465f83080) in this pin.

**[KD-03][mpeg-known-discrepancies] — Schema coverage:** the second-edition electronic insert ships an empty `MPEG_lights_texture_based.schema.json`. The validator column describes the checks implemented in the pinned 5G-MAG fork; it does not report validation against that schema.

**Reference checks:** [texture-based lighting scenes](https://github.com/5G-MAG/rt-xr-content/tree/feature/lights-texture-based/lights_texture_based)† include a still image and a video-driven environment with orientation markers. [Hello XR lights](https://github.com/5G-MAG/rt-xr-content/blob/feature/hello-xr-all/hello_xr/README.md#hello_xr_lights)† specifies expected yaw, intensity and reflections. Timed light accessors in these examples need the [MAF carriage change](https://github.com/5G-MAG/rt-xr-maf-native/pull/40); they do not demonstrate cube maps or default irradiance application.

**Table 55: glTF file level**

| Property | Usage | XR player (runtime) | rt-xr-content | glTF-Validator ([5G-MAG only][validator-5gmag-branch]) |
|---|---|---|---|---|
| `lights` | M | ✅ | Present: [still environment][asset-feature-lights-texture-based-lights-texture-based-lights-texture-based-still]†, [video environment][asset-feature-lights-texture-based-lights-texture-based-lights-texture-based]† | JSON check. |

**Table 56: item of the lights array**

| Property | Usage | XR player (runtime) | rt-xr-content | glTF-Validator ([5G-MAG only][validator-5gmag-branch]) |
|---|---|---|---|---|
| `name` | O | ⚪ | Present: [video environment][asset-feature-lights-texture-based-lights-texture-based-lights-texture-based]†, [still environment][asset-feature-lights-texture-based-lights-texture-based-lights-texture-based-still]† | JSON check. |
| `nature` | O | ⚪ | Present: [video environment][asset-feature-lights-texture-based-lights-texture-based-lights-texture-based]†, [still environment][asset-feature-lights-texture-based-lights-texture-based-lights-texture-based-still]† | JSON check. |
| `position` | O | ⚪ | — | JSON check. |
| `projection` | O | 🟡 `EQUIRECTANGULAR` only. The text defines no mapping: the image is mapped as the glTF Sample Renderer and three.js do. Cube maps are not implemented, because the face order is TBD in Table 56. | Present: [Hello XR lights][asset-feature-hello-xr-all-hello-xr-hello-xr-lights]† | JSON check. |
| `rotationAccessor` | O | 🟡 Only the yaw is applied. | Present: [video environment][asset-feature-lights-texture-based-lights-texture-based-lights-texture-based]†, [Hello XR lights][asset-feature-hello-xr-all-hello-xr-hello-xr-lights]† | JSON check. |
| `intensityAccessor` | O | ✅ | Present: [video environment][asset-feature-lights-texture-based-lights-texture-based-lights-texture-based]†, [Hello XR lights][asset-feature-hello-xr-all-hello-xr-hello-xr-lights]† | JSON check. |
| `irradianceAccessor` | M | 🟡 The coefficients are read but not applied by default (ApplyIrradianceCoefficients). | Present: [video environment][asset-feature-lights-texture-based-lights-texture-based-lights-texture-based]†, [still environment][asset-feature-lights-texture-based-lights-texture-based-lights-texture-based-still]† | JSON check. |
| `specularImages` | M | 🟡 One image. Six images (a cube map) are ignored. | Present: [video environment][asset-feature-lights-texture-based-lights-texture-based-lights-texture-based]†, [still environment][asset-feature-lights-texture-based-lights-texture-based-lights-texture-based-still]† | JSON check. |

**Table 57: scene level**

| Property | Usage | XR player (runtime) | rt-xr-content | glTF-Validator ([5G-MAG only][validator-5gmag-branch]) |
|---|---|---|---|---|
| `light` | M | 🟡 Only the first listed light is used. | Present: [still environment][asset-feature-lights-texture-based-lights-texture-based-lights-texture-based-still]†, [video environment][asset-feature-lights-texture-based-lights-texture-based-lights-texture-based]† | JSON check. |

---

## `MPEG_lights_punctual`

Clause 8.4.2.2 · 🟡 Partial · JSON write: no

[Validator checks](https://github.com/5G-MAG/glTF-Validator/blob/59e36b3/lib/src/ext/MPEG_lights/mpeg_lights.dart) for this extension.

The controller can apply timed color, intensity and range to a referenced KHR light. The importer reads the flat Table 58 form; the schema's `lights` array is ignored ([player issue](https://github.com/5G-MAG/rt-xr-unity-player/issues/160)). The timed samples in the reference scenes need the [MAF carriage change](https://github.com/5G-MAG/rt-xr-maf-native/pull/40).

**Reference checks:** [punctual light variants](https://github.com/5G-MAG/rt-xr-content/tree/feature/lights-texture-based/lights_punctual)† include flat, array and static forms. Use the flat variant for the player path and the array variant to reproduce the tracked gap. [Hello XR lights](https://github.com/5G-MAG/rt-xr-content/blob/feature/hello-xr-all/hello_xr/README.md#hello_xr_lights)† lists the expected color, brightness and reach changes.

**Table 58: extension**

| Property | Usage | XR player (runtime) | rt-xr-content | glTF-Validator ([5G-MAG only][validator-5gmag-branch]) |
|---|---|---|---|---|
| `light` | M | ✅ An index into `KHR_lights_punctual`. | Present: [flat punctual lights][asset-feature-lights-texture-based-lights-punctual-lights-punctual-flat]†, [Hello XR lights][asset-feature-hello-xr-all-hello-xr-hello-xr-lights]† | Flat form; KHR light index checked. |
| `nature` | M | ⚪ Informative. The player does not link a physical light to an anchor. | `VIRTUAL` in [flat punctual lights][asset-feature-lights-texture-based-lights-punctual-lights-punctual-flat]†. | Checks a string enum. |
| `color_accessor` | O | ✅ FLOAT VEC3. | Present: [flat punctual lights][asset-feature-lights-texture-based-lights-punctual-lights-punctual-flat]†, [Hello XR lights][asset-feature-hello-xr-all-hello-xr-hello-xr-lights]† | JSON check. |
| `intensity_accessor` | O | ✅ FLOAT SCALAR. | Present: [Hello XR lights][asset-feature-hello-xr-all-hello-xr-hello-xr-lights]† | JSON check. |
| `range_accessor` | O | ✅ FLOAT SCALAR. | Present: [Hello XR lights][asset-feature-hello-xr-all-hello-xr-hello-xr-lights]† | JSON check. |

---

## `MPEG_primitive_V3C`

Annex G.1 · 🔵 Fallback · JSON write: no

[Validator checks](https://github.com/5G-MAG/glTF-Validator/blob/59e36b3/lib/src/ext/MPEG_primitive_v3c/mpeg_primitive_v3c.dart) for this extension.

V3C decoding and reconstruction are not implemented. The primitive is shown as it is, which is the fallback the specification describes. The player checks that the mandatory components are present and that the extension is listed in `extensionsUsed`.

**Reference coverage:** rt-xr-content has no V3C scene; see [extensions without a test scene](https://github.com/5G-MAG/rt-xr-content/issues/53).

**Table G.1: components**

| Property | Usage | XR player (runtime) | rt-xr-content | glTF-Validator ([upstream][validator-upstream-pr]) |
|---|---|---|---|---|
| `_MPEG_V3C_CONFIG` | M | ⚪ | — | JSON check. |
| `_MPEG_V3C_AD` | M | ⚪ | — | JSON check. |
| `_MPEG_V3C_GVD_MAPS` | M | ⚪ | — | JSON check. |
| `_MPEG_V3C_OVD_MAP` | O | ⚪ | — | JSON check. |
| `_MPEG_V3C_AVD` | O | ⚪ | — | JSON check. |
| `_MPEG_V3C_CAD` | CM | ❌ | — | JSON check. |

**Table G.2: `_MPEG_V3C_AD`**

| Property | Usage | XR player (runtime) | rt-xr-content | glTF-Validator ([upstream][validator-upstream-pr]) |
|---|---|---|---|---|
| `buffer_format` | O | ⚪ | — | JSON check. |
| `accessor` | M | ⚪ | — | JSON check. |

**Table G.3: `_MPEG_V3C_AVD`**

| Property | Usage | XR player (runtime) | rt-xr-content | glTF-Validator ([upstream][validator-upstream-pr]) |
|---|---|---|---|---|
| `type` | O | ⚪ | — | JSON check. |
| `maps` | M | ⚪ | — | JSON check. |

**Table G.9: `_MPEG_V3C_CAD`**

| Property | Usage | XR player (runtime) | rt-xr-content | glTF-Validator ([upstream][validator-upstream-pr]) |
|---|---|---|---|---|
| `MIV_view_parameters` | O | ❌ | — | JSON check. |

---

## `MPEG_sampler_YCbCr`

Annex G.2 · 🟡 Partial · JSON write: no

[Validator checks](https://github.com/5G-MAG/glTF-Validator/blob/59e36b3/lib/src/ext/MPEG_sampler_ycbcr/mpeg_sampler_ycbcr.dart) for this extension.

Supports planar YCbCr 4:2:0 (the 3-plane and 2-plane formats of `MPEG_texture_video`). Without this extension on the sampler, BT.709 narrow range is assumed and a warning is logged.

**[KD-01][mpeg-known-discrepancies] — Validator identifier:** the published Part 24 validator 1.1.1 misspells the extension name and misses the sampler checks for correctly named assets. Both validator pins compared here register `MPEG_sampler_YCbCr`.

**Reference checks:** [the YCbCr TV][asset-main-tv-scene-ycbcr] exercises three-plane BT.709 narrow range. Hello XR adds [two-plane NV12](https://github.com/5G-MAG/rt-xr-content/blob/feature/hello-xr-all/hello_xr/README.md#hello_xr_ycbcr_nv12)† and [three-plane BT.601 full range](https://github.com/5G-MAG/rt-xr-content/blob/feature/hello-xr-all/hello_xr/README.md#hello_xr_ycbcr_bt601)†. See [sampler implementation](https://github.com/5G-MAG/rt-xr-unity-player/issues/89) and [coverage on the content baseline](https://github.com/5G-MAG/rt-xr-content/issues/64).

**Table G.11: extension**

| Property | Usage | XR player (runtime) | rt-xr-content | glTF-Validator ([upstream][validator-upstream-pr]) |
|---|---|---|---|---|
| `ycbcrModel` | O | ✅ RGB identity, YCbCr identity, BT.709, BT.601 and BT.2020. | Present: [YCbCr TV][asset-main-tv-scene-ycbcr], [Hello XR ycbcr bt601](https://github.com/5G-MAG/rt-xr-content/blob/feature/hello-xr-all/hello_xr/hello_xr_ycbcr_bt601.gltf)† | JSON check. |
| `ycbcrRange` | O | ✅ Full and narrow. | Present: [YCbCr TV][asset-main-tv-scene-ycbcr], [Hello XR ycbcr bt601](https://github.com/5G-MAG/rt-xr-content/blob/feature/hello-xr-all/hello_xr/hello_xr_ycbcr_bt601.gltf)† | JSON check. |
| `chromaFilter` | O | ⚪ The nearest chroma sample is used, and a warning is logged. | Present: [YCbCr TV][asset-main-tv-scene-ycbcr] | JSON check. |
| `components` | O | ⚪ Same as `chromaFilter`. | — | Four swizzle entries checked. |
| `xChromaOffset` | O | ⚪ Same as `chromaFilter`. | Present: [YCbCr TV][asset-main-tv-scene-ycbcr] | JSON check. |
| `yChromaOffset` | O | ⚪ Same as `chromaFilter`. | Present: [YCbCr TV][asset-main-tv-scene-ycbcr] | JSON check. |

---

## `MPEG_haptic`

Annex G.3.2 · 🟡 Partial · JSON write: stub

[Validator checks](https://github.com/5G-MAG/glTF-Validator/blob/59e36b3/lib/src/ext/MPEG_haptic/mpeg_haptic.dart) for this extension.

The player plays a default pulse through HapticOutput: the phone vibrator, or on a headset the controller of the hand given in `actionLocation`. The haptic payload (ISO/IEC 23090-31) is not decoded, and perceptions and modalities are not rendered. Haptic-only media (`haptics/*`) get no media pipeline. Haptic media with `autoplay` or a `startTime` start the default pulse on their own. The haptic action is described in the [`MPEG_scene_interactivity`](#mpeg_scene_interactivity) tables 44 and 45.

**Reference checks:** [Hello XR](https://github.com/5G-MAG/rt-xr-content/blob/main/hello_xr/hello_xr.gltf) triggers a pulse on grip input. [Hello XR haptics](https://github.com/5G-MAG/rt-xr-content/blob/feature/hello-xr-all/hello_xr/README.md#hello_xr_haptics)† adds autoplay, spatial triggers and a second haptic object. It checks pulse routing rather than whether the encoded waveform is rendered. See the [baseline content coverage issue](https://github.com/5G-MAG/rt-xr-content/issues/63).

**Table G.13: glTF file level**

| Property | Usage | XR player (runtime) | rt-xr-content | glTF-Validator ([5G-MAG only][validator-5gmag-branch]) |
|---|---|---|---|---|
| `hapticObjects` | n/a | ✅ | Present: [Hello XR haptics][asset-feature-hello-xr-all-hello-xr-hello-xr-haptics]† | JSON check. |

**Table G.14: hapticObject**

| Property | Usage | XR player (runtime) | rt-xr-content | glTF-Validator ([5G-MAG only][validator-5gmag-branch]) |
|---|---|---|---|---|
| `accessors` | n/a | 🟡 The referenced media are found and started, but their payload is not decoded. | Present: [Hello XR haptics][asset-feature-hello-xr-all-hello-xr-hello-xr-haptics]† | JSON check. |

---

## `MPEG_haptic_material`

Annex G.3.3 · 🟡 Partial · JSON write: stub

[Validator checks](https://github.com/5G-MAG/glTF-Validator/blob/59e36b3/lib/src/ext/MPEG_haptic/mpeg_haptic.dart) for this extension.

The haptic action reads the material table and plays the same default vibration as `MPEG_haptic`.

**Reference check:** the haptic-material cube in [Hello XR haptics](https://github.com/5G-MAG/rt-xr-content/blob/feature/hello-xr-all/hello_xr/README.md#hello_xr_haptics)† exercises the `hapticMaterialIndex` binding and the default pulse. Texture-driven feedback is not implemented.

**Table G.17: glTF file level**

| Property | Usage | XR player (runtime) | rt-xr-content | glTF-Validator ([5G-MAG only][validator-5gmag-branch]) |
|---|---|---|---|---|
| `materials` | n/a | ✅ | Present: [Hello XR haptics][asset-feature-hello-xr-all-hello-xr-hello-xr-haptics]† | JSON check. |

**Table G.18: material**

| Property | Usage | XR player (runtime) | rt-xr-content | glTF-Validator ([5G-MAG only][validator-5gmag-branch]) |
|---|---|---|---|---|
| `haptic` | n/a | ⚪ | — | JSON check. |
| `stiffness`, `friction`, `vibrotactileTexture`, `temperature`, `vibration`, `custom` | n/a | ⚪ The textures are not sampled. | — | JSON check. |

**Table G.19: mesh level**

| Property | Usage | XR player (runtime) | rt-xr-content | glTF-Validator ([5G-MAG only][validator-5gmag-branch]) |
|---|---|---|---|---|
| `hapticMaterialIndex` | n/a | ✅ Checked by the haptic action when `materialHapticModality` is set. | Present: [Hello XR haptics][asset-feature-hello-xr-all-hello-xr-hello-xr-haptics]† | JSON check. |

[asset-main-video-scene-av-combined]: https://github.com/5G-MAG/rt-xr-content/blob/main/video/scene-av-combined.gltf
[asset-main-gravity-gravity]: https://github.com/5G-MAG/rt-xr-content/blob/main/gravity/gravity.gltf
[asset-main-tv-scene]: https://github.com/5G-MAG/rt-xr-content/blob/main/TV/scene.gltf
[asset-feature-hello-xr-all-hello-xr-hello-xr-haptics]: https://github.com/5G-MAG/rt-xr-content/blob/feature/hello-xr-all/hello_xr/hello_xr_haptics.gltf
[asset-main-video-scene-video-header-aligned]: https://github.com/5G-MAG/rt-xr-content/blob/main/video/scene-video-header-aligned.gltf
[asset-main-video-scene]: https://github.com/5G-MAG/rt-xr-content/blob/main/video/scene.gltf
[asset-main-geometry-usecase-01-variant3-geometry]: https://github.com/5G-MAG/rt-xr-content/blob/main/geometry/UseCase_01-variant3-geometry.gltf
[asset-feature-hello-xr-all-hello-xr-hello-xr-dynamic]: https://github.com/5G-MAG/rt-xr-content/blob/feature/hello-xr-all/hello_xr/hello_xr_dynamic.gltf
[asset-main-tv-scene-ycbcr]: https://github.com/5G-MAG/rt-xr-content/blob/main/TV/scene_ycbcr.gltf
[asset-feature-hello-xr-all-hello-xr-hello-xr-mesh-linking]: https://github.com/5G-MAG/rt-xr-content/blob/feature/hello-xr-all/hello_xr/hello_xr_mesh_linking.gltf
[asset-feature-hello-xr-all-hello-xr-hello-xr-audio]: https://github.com/5G-MAG/rt-xr-content/blob/feature/hello-xr-all/hello_xr/hello_xr_audio.gltf
[asset-main-tv-scene-ycbcr-44k]: https://github.com/5G-MAG/rt-xr-content/blob/main/TV/scene_ycbcr_44k.gltf
[asset-feature-lights-texture-based-viewport-recommended-viewport-recommended-ortho]: https://github.com/5G-MAG/rt-xr-content/blob/feature/lights-texture-based/viewport_recommended/viewport_recommended_ortho.gltf
[asset-feature-lights-texture-based-viewport-recommended-viewport-recommended-pose]: https://github.com/5G-MAG/rt-xr-content/blob/feature/lights-texture-based/viewport_recommended/viewport_recommended_pose.gltf
[asset-feature-hello-xr-all-hello-xr-hello-xr-animation-timing]: https://github.com/5G-MAG/rt-xr-content/blob/feature/hello-xr-all/hello_xr/hello_xr_animation_timing.gltf
[asset-feature-hello-xr-all-hello-xr-hello-xr-anchors]: https://github.com/5G-MAG/rt-xr-content/blob/feature/hello-xr-all/hello_xr/hello_xr_anchors.gltf
[asset-main-anchoring-anchortest-floor-n]: https://github.com/5G-MAG/rt-xr-content/blob/main/anchoring/anchorTest_floor_n.gltf
[asset-feature-hello-xr-all-hello-xr-hello-xr-inputs]: https://github.com/5G-MAG/rt-xr-content/blob/feature/hello-xr-all/hello_xr/hello_xr_inputs.gltf
[asset-feature-hello-xr-all-hello-xr-hello-xr-triggers]: https://github.com/5G-MAG/rt-xr-content/blob/feature/hello-xr-all/hello_xr/hello_xr_triggers.gltf
[asset-main-geometry-usecase-02-variant3-geometry]: https://github.com/5G-MAG/rt-xr-content/blob/main/geometry/UseCase_02-variant3-geometry.gltf
[asset-feature-lights-texture-based-lights-texture-based-lights-texture-based-still]: https://github.com/5G-MAG/rt-xr-content/blob/feature/lights-texture-based/lights_texture_based/lights_texture_based_still.gltf
[asset-feature-lights-texture-based-lights-texture-based-lights-texture-based]: https://github.com/5G-MAG/rt-xr-content/blob/feature/lights-texture-based/lights_texture_based/lights_texture_based.gltf
[asset-feature-hello-xr-all-hello-xr-hello-xr-lights]: https://github.com/5G-MAG/rt-xr-content/blob/feature/hello-xr-all/hello_xr/hello_xr_lights.gltf
[asset-feature-lights-texture-based-lights-punctual-lights-punctual-flat]: https://github.com/5G-MAG/rt-xr-content/blob/feature/lights-texture-based/lights_punctual/lights_punctual_flat.gltf
[validator-upstream-pr]: https://github.com/MPEGGroup/glTF-Validator/pull/1
[validator-5gmag-branch]: https://github.com/5G-MAG/glTF-Validator/tree/feature/scene-validator-extensions
[mpeg-known-discrepancies]: https://mpeggroup.github.io/Scene-Description/docs/known-discrepancies.html
