# MPEG-I Scene Description extensions: implementation status

Status of the glTF extensions of ISO/IEC 23090-14:2025 (second edition) in the player, property by property. Clause and table numbers follow the second edition. The code is the `rt.xr.gltfast` submodule of this repository (`Packages/rt.xr.gltfast`, from [rt-xr-gITFast](https://github.com/5G-MAG/rt-xr-gITFast)) at `df932c09` (2026-12-16), contained in `rt-xr/development`. The pin is the submodule commit: `Packages/packages-lock.json` records the package as a local path only. The pin, and the extension and property names of the tables, were checked against this checkout on 2026-12-21.

## Legend

Status of an extension:

| Icon | Meaning |
|---|---|
| ✅ | Full: the player applies every property that needs processing |
| 🟡 | Partial: some properties are applied, others are not |
| 🔵 | Fallback: the player only does the fallback that the specification describes |
| ❌ | Missing: not implemented |

Status of a property:

| Icon | Meaning |
|---|---|
| ✅ | Read and applied |
| 🟡 | Read and partly applied (see the notes) |
| ⚪ | Read but not applied |
| ❌ | Not read |

The **Usage** column copies the specification: M is mandatory, O is optional, CM is conditionally mandatory.

**JSON write** says whether the player can write the extension back to glTF JSON: yes, partial, stub (the writer throws NotImplementedException) or no. The glTFast export of a Unity scene writes no MPEG extension.

## How this document is kept

- **It describes the code at the pin above.** Each row is a claim about that checkout, not about the specification; the clause numbers point into the specification.
- **When to update it:** when the submodule pin changes, when an extension's behaviour changes, when a scene is added to rt-xr-content, or when a board card changes state.
- **Reference content:** the Index lists the folders of [rt-xr-content](https://github.com/5G-MAG/rt-xr-content) whose scenes declare the extension in `extensionsUsed`. † marks a folder that is not on `main` yet: it is linked on `feature/lights-texture-based` until the content is merged.
- **Issue links:** a section links the open player issues of its extension and, once filed, its card on [board 79](https://github.com/orgs/5G-MAG/projects/79). No card is linked yet: the first batch of cards is still a dry run, prepared in [Standards2Deployments](https://github.com/5G-MAG/Standards2Deployments/tree/mpeg-toolkit/mpeg-toolkit).
- **glTF validator:** validate scenes with 5G-MAG's branch `feature/scene-validator-extensions` of [5G-MAG/glTF-Validator](https://github.com/5G-MAG/glTF-Validator), which checks all 19 extensions of Table 2; its README lists what it does not cover (the FDAM 1 amendment). The `feat/mpeg_exts` branch checks 6 extensions and serves the review of [MPEGGroup/glTF-Validator#1](https://github.com/MPEGGroup/glTF-Validator/pull/1).
- **When this document and a card's audit disagree,** re-read the code at the pin and correct the one that is wrong.

## Index

| Extension | Clause | Status | JSON write | Reference content (rt-xr-content) |
|---|---|---|---|---|
| [`MPEG_media`](#mpeg_media) | 5.2.1 | 🟡 Partial | stub | [animation_timing]†, [ar-video-plane], [geometry], [gravity], [hello_xr], [lights_punctual]†, [lights_texture_based]†, [studio_apartment], [TV], [video], [viewport_recommended]† |
| [`MPEG_accessor_timed`](#mpeg_accessor_timed) | 5.2.2 | 🟡 Partial | stub | [animation_timing]†, [ar-video-plane], [geometry], [gravity], [hello_xr], [lights_punctual]†, [lights_texture_based]†, [studio_apartment], [TV], [video], [viewport_recommended]† |
| [`MPEG_buffer_circular`](#mpeg_buffer_circular) | 5.2.3 | ✅ Full | stub | [animation_timing]†, [ar-video-plane], [geometry], [gravity], [hello_xr], [lights_punctual]†, [lights_texture_based]†, [studio_apartment], [TV], [video], [viewport_recommended]† |
| [`MPEG_scene_dynamic`](#mpeg_scene_dynamic) | 5.2.4 | 🟡 Partial | no | none |
| [`MPEG_texture_video`](#mpeg_texture_video) | 5.3.1 | 🟡 Partial | stub | [ar-video-plane], [hello_xr], [lights_texture_based]†, [studio_apartment], [TV], [video] |
| [`MPEG_mesh_linking`](#mpeg_mesh_linking) | 5.3.2 | 🟡 Partial | no | none |
| [`MPEG_audio_spatial`](#mpeg_audio_spatial) | 5.4.1 | 🟡 Partial | stub | [ar-video-plane], [geometry], [gravity], [studio_apartment], [TV], [video] |
| [`MPEG_viewport_recommended`](#mpeg_viewport_recommended) | 5.5.1 | ✅ Full | no | [viewport_recommended]† |
| [`MPEG_animation_timing`](#mpeg_animation_timing) | 5.5.2 | ✅ Full | no | [animation_timing]† |
| [`MPEG_anchor`](#mpeg_anchor) | 8.1.1 | 🟡 Partial | partial | [anchoring], [ar-video-plane], [awards], [furnitures], [hello_xr] |
| ↳ [`TRACKABLE_FLOOR`](#trackable-types) | 8.1.2.1.1 | ✅ Full | | [anchoring], [ar-video-plane], [awards], [furnitures], [hello_xr] |
| ↳ [`TRACKABLE_VIEWER`](#trackable-types) | 8.1.2.1.2 | ✅ Full | | [anchoring] |
| ↳ [`TRACKABLE_CONTROLLER`](#trackable-types) | 8.1.2.1.3 | 🟡 Partial | | [anchoring], [hello_xr] |
| ↳ [`TRACKABLE_PLANE`](#trackable-types) | 8.1.2.1.4 | 🟡 Partial | | [anchoring], [awards] |
| ↳ [`TRACKABLE_MARKER_2D`](#trackable-types) | 8.1.2.1.5 | ✅ Full | | none |
| ↳ [`TRACKABLE_MARKER_3D`](#trackable-types) | 8.1.2.1.6 | ❌ Missing | | none |
| ↳ [`TRACKABLE_MARKER_GEO`](#trackable-types) | 8.1.2.1.7 | ✅ Full | | none |
| ↳ [`TRACKABLE_APPLICATION`](#trackable-types) | 8.1.2.1.8 | ❌ Missing | | [anchoring] |
| [`MPEG_scene_interactivity`](#mpeg_scene_interactivity) | 8.2 | 🟡 Partial | partial | [anchoring], [furnitures], [geometry], [gravity], [hello_xr] |
| [`MPEG_node_interactivity`](#mpeg_node_interactivity) | 8.2 | 🟡 Partial | partial | [geometry], [gravity] |
| [`MPEG_node_avatar`](#mpeg_node_avatar) | 8.3 | 🔵 Fallback | no | none |
| [`MPEG_lights_texture_based`](#mpeg_lights_texture_based) | 8.4.2.1 | 🟡 Partial | no | [lights_texture_based]† |
| [`MPEG_lights_punctual`](#mpeg_lights_punctual) | 8.4.2.2 | ✅ Full | no | [lights_punctual]† |
| [`MPEG_primitive_V3C`](#mpeg_primitive_v3c) | G.1 | 🔵 Fallback | no | none |
| [`MPEG_sampler_YCbCr`](#mpeg_sampler_ycbcr) | G.2 | 🟡 Partial | no | [TV] |
| [`MPEG_haptic`](#mpeg_haptic) | G.3.2 | 🟡 Partial | stub | [hello_xr] |
| [`MPEG_haptic_material`](#mpeg_haptic_material) | G.3.3 | 🟡 Partial | stub | none |

† Not on `main` yet; the link points to `feature/lights-texture-based`.

[TV]: https://github.com/5G-MAG/rt-xr-content/tree/main/TV
[anchoring]: https://github.com/5G-MAG/rt-xr-content/tree/main/anchoring
[animation_timing]: https://github.com/5G-MAG/rt-xr-content/tree/feature/lights-texture-based/animation_timing
[ar-video-plane]: https://github.com/5G-MAG/rt-xr-content/tree/main/ar-video-plane
[awards]: https://github.com/5G-MAG/rt-xr-content/tree/main/awards
[furnitures]: https://github.com/5G-MAG/rt-xr-content/tree/main/furnitures
[geometry]: https://github.com/5G-MAG/rt-xr-content/tree/main/geometry
[gravity]: https://github.com/5G-MAG/rt-xr-content/tree/main/gravity
[hello_xr]: https://github.com/5G-MAG/rt-xr-content/tree/main/hello_xr
[lights_punctual]: https://github.com/5G-MAG/rt-xr-content/tree/feature/lights-texture-based/lights_punctual
[lights_texture_based]: https://github.com/5G-MAG/rt-xr-content/tree/feature/lights-texture-based/lights_texture_based
[studio_apartment]: https://github.com/5G-MAG/rt-xr-content/tree/main/studio_apartment
[video]: https://github.com/5G-MAG/rt-xr-content/tree/main/video
[viewport_recommended]: https://github.com/5G-MAG/rt-xr-content/tree/feature/lights-texture-based/viewport_recommended

---

## `MPEG_media`

Clause 5.2.1 · 🟡 Partial · JSON write: stub

Local files, HTTP, HLS and DASH sources play through the MAF media pipeline. DASH needs FFmpeg built with libxml2 (the default of rt-common-shared avcodec-build with `LIBXML2_SRC_DIR`, see [Packages/rt.xr.maf/README.md](../Packages/rt.xr.maf/README.md)).

**Table 3: top-level object**

| Property | Usage | Status | Notes |
|---|---|---|---|
| `media` | M | ✅ | One media pipeline for each item. Haptic-only items (MIME type `haptics/*`) get no pipeline. |

**Table 4: item of the media array**

| Property | Usage | Status | Notes |
|---|---|---|---|
| `name` | O | ✅ | Passed to the pipeline in MediaInfo. |
| `startTime` | O | ✅ | Rendering starts when the scene time reaches it. Ignored, with a warning, when `autoplay` is true. |
| `startTimeOffset` | O | ✅ | Passed to the pipeline as the TimeInfo offset. |
| `endTimeOffset` | O | ⚪ | The MAF API has no end offset, so the media plays to the end of the source. A warning is logged. |
| `autoplay` | O | ✅ | |
| `autoplayGroup` | O | ✅ | The media of a group start in the same frame once all of them are ready. Ignored, with a warning, when `autoplay` is false. |
| `loop` | O | ✅ | Passed to the pipeline in TimeInfo. |
| `controls` | O | ⚪ | No media controls are shown. |
| `alternatives` | M | ✅ | Every alternative is passed to the pipeline. Alternatives with a supported MIME type come first. |

**Table 5: item of the alternatives array**

| Property | Usage | Status | Notes |
|---|---|---|---|
| `mimeType` | M | ✅ | Orders the alternatives (see above). |
| `uri` | M | ✅ | Resolved against the glTF file. File URIs become local paths. |
| `tracks` | O | ✅ | Each track goes to the buffers that list it in `MPEG_buffer_circular.tracks`. |
| `extraParams` | O | ❌ | |

**Table 6: item of the tracks array**

| Property | Usage | Status | Notes |
|---|---|---|---|
| `track` | M | ✅ | Passed to the pipeline. |
| `codecs` | M | ⚪ | Not passed to the pipeline. |

---

## `MPEG_accessor_timed`

Clause 5.2.2 · 🟡 Partial · JSON write: stub

The timed accessor information header is read for each circular buffer. Video textures, scene updates, animation timing, mesh correspondences and poses all follow the media clock.

**Table 7: extension**

| Property | Usage | Status | Notes |
|---|---|---|---|
| `immutable` | O | 🟡 | Only `true` is supported. With `false`, an error is logged and the accessor is read as immutable. |
| `bufferView` | O | ✅ | When present, each buffer frame starts with the header of Table 8. |
| `suggestedUpdateRate` | O | ⚪ | Checked to be the same for all the accessors of a buffer. The buffers are polled every frame. |

**Table 8: timed accessor information header**

| Field | Status | Notes |
|---|---|---|
| `timestamp_delta` | ✅ | Added to the frame timestamp of timed metadata samples. |
| `componentType`, `type`, `normalized` | ❌ | These fields are only present when `immutable` is false. |
| `byteOffset` | 🟡 | Video textures use it to find the pixels. Timed metadata is read right after the headers. |
| `count` | ✅ | The number of elements in a timed metadata sample. |
| `max`, `min` | ⚪ | |
| `bufferViewByteOffset`, `bufferViewByteStride` | 🟡 | Same as `byteOffset`: video textures only. |
| `bufferViewByteLength` | ⚪ | |

---

## `MPEG_buffer_circular`

Clause 5.2.3 · ✅ Full · JSON write: stub

Carries decoded frames and samples from the pipeline to textures, audio readers and timed metadata.

**Table 9: extension**

| Property | Usage | Status | Notes |
|---|---|---|---|
| `count` | O | ✅ | The number of frames allocated. More than 255 is an error. |
| `media` | M | ✅ | |
| `tracks` | O | ✅ | Maps the tracks of the media to this buffer. Ignored when the alternatives list different numbers of tracks, as Table 9 requires. |

---

## `MPEG_scene_dynamic`

Clause 5.2.4 · 🟡 Partial · JSON write: no

JSON patches carried in a `mett` track move, add and remove nodes. The interactivity follows the updates (8.2.3, Figure 13): an on-going behavior
the update still defines continues, one it no longer defines runs its interrupt action, and the rest is rebuilt from the new document.

**Table 10: extension**

| Property | Usage | Status | Notes |
|---|---|---|---|
| `media` | M | ✅ | |
| `track` | O | ✅ | Only updates from this track are applied. |

Gaps in applying the updates ([#175](https://github.com/5G-MAG/rt-xr-unity-player/issues/175)):

- When an update changes materials, meshes, textures, animations, cameras, skins or media, the change is stored in the document but not rebuilt in the live scene.
- When an update changes the mesh, skin, camera or an extension of an existing node, those parts keep their loaded state.
- A node added by an update gets its transform, its mesh and, with `MPEG_node_interactivity`, its colliders and rigid body. Its skin, camera and other extensions are not created.

---

## `MPEG_texture_video`

Clause 5.3.1 · 🟡 Partial · JSON write: stub

Shows video on a surface of the scene.

**Table 11: extension**

| Property | Usage | Status | Notes |
|---|---|---|---|
| `accessor` | M | ✅ | Must be a timed accessor with UNSIGNED_BYTE components. 16-bit and float components are rejected. |
| `width` | M | ✅ | The maximum picture width, passed to the pipeline. The texture takes the size of the decoded picture. |
| `height` | M | ✅ | Same as `width`. |
| `format` | O | 🟡 | Supported: RED, GREEN, BLUE, RG, RGB, RGBA, BGR, BGRA, DEPTH_COMPONENT (8-bit only), and the planar YCbCr 4:2:0 formats `VK_FORMAT_G8_B8_R8_3PLANE_420_UNORM` and `VK_FORMAT_G8_B8R8_2PLANE_420_UNORM_KHR`. Other Vulkan YCbCr formats are not converted. |

---

## `MPEG_mesh_linking`

Clause 5.3.2 · 🟡 Partial · JSON write: no

A dependent mesh follows an animated, skinned shadow mesh.

**Table 12: extension**

| Property | Usage | Status | Notes |
|---|---|---|---|
| `correspondence` | M | ✅ | Must be SCALAR with UNSIGNED_BYTE, UNSIGNED_SHORT or UNSIGNED_INT components. |
| `mesh` | M | ✅ | The shadow mesh must be readable. |
| `pose` | M | ✅ | FLOAT MAT4, one matrix for each node listed in the sample entry. |
| `weights` | O | 🟡 | Applied to the morph targets of the shadow mesh. |

---

## `MPEG_audio_spatial`

Clause 5.4.1 · 🟡 Partial · JSON write: stub

Object sources with the distance gain of Annex D, reverb units, `playbackSpeed` and `targetSampleRate` are supported. Spatialization needs a spatializer plugin (Steam Audio).

**Table 13: extension**

| Property | Usage | Status | Notes |
|---|---|---|---|
| `sources` | O | ✅ | On a node. |
| `listener` | O | ✅ | On a node. Adds an audio listener. |
| `reverbs` | O | ✅ | At glTF file level. Reverbs on a node are ignored with a warning. |

**Table 14: source**

| Property | Usage | Status | Notes |
|---|---|---|---|
| `id` | M | ⚪ | |
| `type` | M | 🟡 | `Object` is rendered. `HOA` stays silent with a warning, because 3DoF rendering is not implemented. |
| `targetSampleRate` | M | ✅ | Requested from the pipeline. |
| `pregain` | O | ✅ | |
| `playbackSpeed` | O | ✅ | Must be between 0.5 and 2.0. Applied by resampling. |
| `attenuation` | O | ✅ | `noAttenuation`, `inverseDistance`, `linearDistance` and `exponentialDistance` (Annex D). `custom` is not attenuated, because custom functions are outside the scope of the specification. |
| `attenuationParameters` | O | ✅ | Maximum distance and roll factor. Without them the signal is not attenuated, and a warning is logged. |
| `referenceDistance` | O | ✅ | |
| `accessors` | M | ✅ | The buffer of the first accessor feeds the source. |
| `reverbFeed` | O | ✅ | |
| `reverbFeedGain` | O | ✅ | If its length differs from `reverbFeed`, the feed is ignored and an error is logged. |
| `isCluster` | O | ❌ | |
| `clusterProperties` | O | ❌ | |

**Table 15: listener**

| Property | Usage | Status | Notes |
|---|---|---|---|
| `id` | M | ✅ | The listener is created when `id` is present. |

**Table 16: reverb**

| Property | Usage | Status | Notes |
|---|---|---|---|
| `id` | M | ✅ | Referenced by `reverbFeed`. |
| `bypass` | O | ⚪ | The reverb is always rendered, so this property has no effect. |
| `properties` | M | ✅ | |
| `predelay` | O | ✅ | |

**Table 17: reverbProperty**

| Property | Usage | Status | Notes |
|---|---|---|---|
| `frequency` | M | ✅ | |
| `RT60` | M | ✅ | |
| `DSR` | M | ✅ | |

**Table 18: sourceClusterProperties**

| Property | Usage | Status | Notes |
|---|---|---|---|
| `sourceId` | M | ❌ | |
| `radius` | O | ❌ | |

---

## `MPEG_viewport_recommended`

Clause 5.5.1 · ✅ Full · JSON write: no

The parser also accepts a `viewports` array that is not part of Table 19.

**Table 19: extension**

| Property | Usage | Status | Notes |
|---|---|---|---|
| `name` | O | ✅ | Shown in the recommended viewport information. |
| `translation` | O | ✅ | FLOAT VEC3 timed accessor. |
| `rotation` | O | ✅ | FLOAT VEC4 timed accessor. |
| `type` | O | ✅ | If it differs from the type of the camera object, the camera object wins and a warning is logged. |
| `parameters` | O | ✅ | FLOAT VEC4 timed accessor, applied to the camera. The clip planes are left unchanged unless 0 < znear < zfar. |

---

## `MPEG_animation_timing`

Clause 5.5.2 · ✅ Full · JSON write: no

Follows a `glat` track.

**Table 20: extension**

| Property | Usage | Status | Notes |
|---|---|---|---|
| `accessor` | M | ✅ | Samples follow the syntax of 7.6.3.2. |

**Table 26: state values of the animation sample**

| State | Status | Notes |
|---|---|---|
| 0 `play` | ✅ | |
| 1 `stop_at_initial` | ✅ | |
| 2 `stop_at_final` | ✅ | |
| 3 `pause` | ✅ | |
| 4 `restart` | ✅ | |
| 5 `update` | ✅ | |
| 6 `loop` | ✅ | |
| 7 `loop_relative` | ✅ | The whole animation loops, because the syntax gives no start or end frame. |
| 8..63 reserved | ✅ | Ignored with a warning. |

Channel weights that differ between channels are applied as their mean to the whole animation.

---

## `MPEG_anchor`

Clause 8.1.1 · 🟡 Partial · JSON write: partial

What works depends on the trackable type (see [Trackable types](#trackable-types)). The writer stores `coordinates` under the key `nodes`, and it writes every trackable property whatever the type.

**Table 27: glTF file level**

| Property | Usage | Status | Notes |
|---|---|---|---|
| `trackables` | M | ✅ | |
| `anchors` | M | ✅ | |

**Table 28: Anchor object**

| Property | Usage | Status | Notes |
|---|---|---|---|
| `trackable` | M | ✅ | |
| `requiresAnchoring` | M | ✅ | When true, the nodes stay hidden until the trackable is tracked. |
| `minimumRequiredSpace` | O | 🟡 | Floor and plane trackables only. It is checked as a width × depth footprint, while 8.1.2 compares a volume. |
| `aligned` | O | 🟡 | `ALIGNED_SCALED` scales the assets to the plane on floor and plane trackables only. With `ALIGNED_NOTSCALED`, the assets keep their scale in the anchor space. |
| `actions` | O | ✅ | Run once, when the trackable is first tracked. |
| `light` | O | ⚪ | Not linked to `MPEG_lights_texture_based`. |

**Table 29: Trackable object**

| Property | Usage | Status | Notes |
|---|---|---|---|
| `type` | M | ✅ | All eight values (see [Trackable types](#trackable-types)). |
| `path` | M (controller) | 🟡 | Selects the left or right controller. The aim and palm subpaths use the grip pose. |
| `geometricConstraint` | M (plane) | ✅ | `HORIZONTAL_PLANE` or `VERTICAL_PLANE`. |
| `markerNode` | M (marker 2D/3D) | 🟡 | A 2D marker uses the image of the node. A 3D marker is never searched for. |
| `coordinates` | M (geo) | ✅ | Longitude, latitude and elevation. |
| `trackableId` | M (application) | 🟡 | Resolved as a cloud anchor. Cloud authentication is not set up, so it never resolves. |

**Table 31: instantiation at node or scene level**

| Property | Usage | Status | Notes |
|---|---|---|---|
| `anchor` | M | ✅ | Works on both nodes and scenes. |

### Trackable types

| Trackable (Table 30) | Status | Notes |
|---|---|---|
| `TRACKABLE_FLOOR` | ✅ | Smartphones: tap to place, resize, fix, unlock and rescan. OpenXR devices: the "Place" button of the scene panel lets you place and resize using the controller. |
| `TRACKABLE_VIEWER` | ✅ | The content is locked to the head. |
| `TRACKABLE_CONTROLLER` | 🟡 | Uses the grip pose of the left or right controller through UnityEngine.XR. Aim and palm use the grip pose too. Meta Quest only, since a phone has no controller. |
| `TRACKABLE_PLANE` | 🟡 | `geometricConstraint` picks a horizontal or vertical surface. On OpenXR devices, plane tracking is currently limited to the floor. see [#178](https://github.com/5G-MAG/rt-xr-unity-player/issues/178) |
| `TRACKABLE_MARKER_2D` | ✅ | Tracks the image of `markerNode`. |
| `TRACKABLE_MARKER_3D` | ❌ | The object is never searched for. |
| `TRACKABLE_MARKER_GEO` | ✅ | Needs geospatial services and an outdoor position. |
| `TRACKABLE_APPLICATION` | ❌ | Cloud anchors need cloud authentication, which is not set up. |

---

## `MPEG_scene_interactivity`

Clause 8.2 · 🟡 Partial · JSON write: partial

USER_INPUT and MANIPULATE need a controller. The writer has these gaps:

- Triggers are written with `type`, `userInputDescription` and `nodes` only.
- Actions are written as empty objects.
- Behaviors are written without `interruptAction` or `priority`.
- The physics properties are not written.

**Table 32: extension**

| Property | Usage | Status | Notes |
|---|---|---|---|
| `triggers` | M | ✅ | |
| `actions` | M | ✅ | |
| `behaviors` | M | ✅ | |
| `recommendedPhysicsHighPrecision` | O | ✅ | Raises the solver iterations to 16 position and 4 velocity. |
| `gravity` | O | ✅ | |
| `recommendedPhysicsFrameRate` | O | ✅ | Sets the fixed time step. |
| `bounceThreshold` | O | ✅ | |

**Table 33: trigger**

| Property | Usage | Status | Notes |
|---|---|---|---|
| `type` | M | ✅ | All four types (Table 34). |
| `nodes` (collision) | M | ✅ | Each pair of nodes is checked for collision. |
| `primitives` (collision) | O | ✅ | Primitive *i* is a trigger volume for node *i*. |
| `referenceNode` (proximity) | O | ✅ | The active camera is used when it is absent. |
| `distanceLowerLimit` (proximity) | O | ✅ | |
| `distanceUpperLimit` (proximity) | M | ✅ | |
| `nodes` (proximity) | M | ✅ | |
| `primitives` (proximity) | O | ✅ | Primitive *i* replaces node *i*. |
| `userInputDescription` (user input) | M | ✅ | The OpenXR path is mapped to an Input System binding. |
| `nodes` (user input) | O | ✅ | |
| `cameraNode` (visibility) | M | ✅ | |
| `nodes` (visibility) | M | ✅ | |

**Table 35: primitive**

| Property | Usage | Status | Notes |
|---|---|---|---|
| `type` | O | ✅ | All five shapes. |
| `boundary` | O | ⚪ | Read as an integer, although Table 35 gives a number. |
| `transformationMatrix` | O | ✅ | Translation, rotation and scale. |

**Table 36: primitive regions**

| Property | Usage | Status | Notes |
|---|---|---|---|
| `width`, `height`, `length`, `centroid`, `radius`, `baseCentroid`, `topCentroid` | M | ✅ | For every shape. |

**Table 37: action**

| Property | Usage | Status | Notes |
|---|---|---|---|
| `type` | M | 🟡 | Every type of Table 38 except `ACTION_SET_AVATAR`, which is ignored with a warning. |
| `delay` | O | ✅ | |
| `activationStatus`, `nodes` (activate) | M | ✅ | |
| `transform`, `nodes` (transform) | M | ✅ | |
| `nodes` (block) | M | ✅ | |
| `animation`, `animationControl` (animation) | M | ✅ | All four controls of Table 39. |
| `media`, `mediaControl` (media) | M | ✅ | All four controls of Table 40. |
| `manipulateActionType` (manipulate) | M | ✅ | All five types of Table 41. |
| `axis` (manipulate) | O | ✅ | |
| `userInputDescription`, `nodes` (manipulate) | M | ✅ | |
| `material`, `nodes` (set material) | M | ✅ | |
| `hapticActionNodes` (haptic) | M | 🟡 | See the haptic action node table below. |
| `avatarAction`, `nodes` (set avatar) | M | ⚪ | |

**Table 42: behavior**

| Property | Usage | Status | Notes |
|---|---|---|---|
| `triggers` | M | ✅ | |
| `actions` | M | ✅ | |
| `triggersCombinationControl` | M | ✅ | Supports `#`, `&`, `\|`, `~` and parentheses. An empty string is an OR of all triggers. |
| `triggersActivationControl` | M | ✅ | All six values of Table 43. |
| `actionsControl` | M | ✅ | `SEQUENTIAL` and `PARALLEL`. |
| `interruptAction` | O | ✅ | Run when a scene update removes a behavior that is still running. |
| `priority` | O | ✅ | Decides between behaviors that affect the same nodes. |

**Table 44: HapticActionNode**

| Property | Usage | Status | Notes |
|---|---|---|---|
| `node` | M | ✅ | |
| `hapticObject` | O | ✅ | Checked against `MPEG_haptic.hapticObjects`. |
| `actionLocation` | O | 🟡 | On a headset, it selects the left or right controller. A phone has no body location. |
| `washout` | O | ✅ | Stops the output. |
| `useCollider` | O | ⚪ | A warning is logged. |
| `materialHapticModality` | O | 🟡 | Plays a default vibration. The haptic material textures are not sampled. |
| `hapticActionMedias` | M | ✅ | |

**Table 45: HapticActionMedia**

| Property | Usage | Status | Notes |
|---|---|---|---|
| `mediaIndex` | M | 🟡 | Checked, but the payload (ISO/IEC 23090-31) is not decoded. A default vibration is played. |
| `perceptionIndices` | M | ⚪ | |
| `hapticModality` | O | ⚪ | |
| `hapticControl` | O | ✅ | All four controls of Table 50. |
| `loop` | O | ✅ | |

---

## `MPEG_node_interactivity`

Clause 8.2 · 🟡 Partial · JSON write: partial

The writer has these defects:

- It writes the properties of all triggers flat into one object, without `type`.
- It writes `isStatic` as `static`.
- It writes the primitives as text.

**Table 51: extension**

| Property | Usage | Status | Notes |
|---|---|---|---|
| `triggers` | M | ✅ | |

**Table 52: node trigger**

| Property | Usage | Status | Notes |
|---|---|---|---|
| `type` | M | ✅ | |
| `collider` (collision) | M | ✅ | |
| `isStatic` (collision) | M | ✅ | |
| `usePhysics` (collision) | M | ✅ | |
| `needPreciseCollisionDetection` (collision) | O | ✅ | |
| `linearDamping`, `angularDamping` (collision) | O | ✅ | |
| `useGravity`, `mass`, `restitution`, `staticFriction`, `dynamicFriction` (collision) | M | ✅ | |
| `primitives` (collision) | O | ⚪ | |
| `allowOcclusion` (proximity) | M | ⚪ | |
| `upperDistanceWeight`, `lowerDistanceWeight` (proximity) | O | ✅ | Applied to the limits set at scene level. |
| `primitives` (proximity) | O | ⚪ | |
| `userInputParameters` (user input) | M | ⚪ | Split into key=value pairs but not used. |
| `allowsPartialOcclusion` (visibility) | M | ✅ | |
| `nodes` (visibility) | O | ✅ | These nodes are ignored when checking occlusion. |
| `mesh` (visibility) | O | ✅ | |

---

## `MPEG_node_avatar`

Clause 8.3 · 🔵 Fallback · JSON write: no

The meshes render as ordinary glTF. Reconstruction is defined by the avatar representation scheme, not by this document, and it is not implemented.

**Table 53: extension**

| Property | Usage | Status | Notes |
|---|---|---|---|
| `type` | M | ⚪ | Checked. A type other than the MPEG reference avatar logs a warning. |
| `mappings` | M | ✅ | |

**Table 54: Mapping object**

| Property | Usage | Status | Notes |
|---|---|---|---|
| `path` | M | ✅ | Recorded for each node. The player checks that the path of a parent node is a prefix of its children's paths. |
| `node` | M | ✅ | |

---

## `MPEG_lights_texture_based`

Clause 8.4.2.1 · 🟡 Partial · JSON write: no

An equirectangular specular image becomes the environment, with its intensity and yaw rotation applied.

**Table 55: glTF file level**

| Property | Usage | Status | Notes |
|---|---|---|---|
| `lights` | M | ✅ | |

**Table 56: item of the lights array**

| Property | Usage | Status | Notes |
|---|---|---|---|
| `name` | O | ⚪ | |
| `nature` | O | ⚪ | |
| `position` | O | ⚪ | |
| `projection` | O | 🟡 | `EQUIRECTANGULAR` only. The text defines no mapping: the image is mapped as the glTF Sample Renderer and three.js do. Cube maps are not implemented, because the face order is TBD in Table 56. |
| `rotationAccessor` | O | 🟡 | Only the yaw is applied. |
| `intensityAccessor` | O | ✅ | |
| `irradianceAccessor` | M | 🟡 | The coefficients are read but not applied by default (ApplyIrradianceCoefficients). |
| `specularImages` | M | 🟡 | One image. Six images (a cube map) are ignored. |

**Table 57: scene level**

| Property | Usage | Status | Notes |
|---|---|---|---|
| `light` | M | 🟡 | Only the first listed light is used. |

---

## `MPEG_lights_punctual`

Clause 8.4.2.2 · ✅ Full · JSON write: no

Timed color, intensity and range are applied to the KHR lights of the scene.

**Table 58: extension**

| Property | Usage | Status | Notes |
|---|---|---|---|
| `light` | M | ✅ | An index into `KHR_lights_punctual`. |
| `nature` | M | ⚪ | Informative. The player does not link a physical light to an anchor. |
| `color_accessor` | O | ✅ | FLOAT VEC3. |
| `intensity_accessor` | O | ✅ | FLOAT SCALAR. |
| `range_accessor` | O | ✅ | FLOAT SCALAR. |

---

## `MPEG_primitive_V3C`

Annex G.1 · 🔵 Fallback · JSON write: no

V3C decoding and reconstruction are not implemented. The primitive is shown as it is, which is the fallback the specification describes. The player checks that the mandatory components are present and that the extension is listed in `extensionsUsed`.

**Table G.1: components**

| Property | Usage | Status | Notes |
|---|---|---|---|
| `_MPEG_V3C_CONFIG` | M | ⚪ | |
| `_MPEG_V3C_AD` | M | ⚪ | |
| `_MPEG_V3C_GVD_MAPS` | M | ⚪ | |
| `_MPEG_V3C_OVD_MAP` | O | ⚪ | |
| `_MPEG_V3C_AVD` | O | ⚪ | |
| `_MPEG_V3C_CAD` | CM | ❌ | |

**Table G.2: `_MPEG_V3C_AD`**

| Property | Usage | Status | Notes |
|---|---|---|---|
| `buffer_format` | O | ⚪ | |
| `accessor` | M | ⚪ | |

**Table G.3: `_MPEG_V3C_AVD`**

| Property | Usage | Status | Notes |
|---|---|---|---|
| `type` | O | ⚪ | |
| `maps` | M | ⚪ | |

**Table G.9: `_MPEG_V3C_CAD`**

| Property | Usage | Status | Notes |
|---|---|---|---|
| `MIV_view_parameters` | O | ❌ | |

---

## `MPEG_sampler_YCbCr`

Annex G.2 · 🟡 Partial · JSON write: no

Supports planar YCbCr 4:2:0 (the 3-plane and 2-plane formats of `MPEG_texture_video`). Without this extension on the sampler, BT.709 narrow range is assumed and a warning is logged.

**Table G.11: extension**

| Property | Usage | Status | Notes |
|---|---|---|---|
| `ycbcrModel` | O | ✅ | RGB identity, YCbCr identity, BT.709, BT.601 and BT.2020. |
| `ycbcrRange` | O | ✅ | Full and narrow. |
| `chromaFilter` | O | ⚪ | The nearest chroma sample is used, and a warning is logged. |
| `components` | O | ⚪ | Same as `chromaFilter`. |
| `xChromaOffset` | O | ⚪ | Same as `chromaFilter`. |
| `yChromaOffset` | O | ⚪ | Same as `chromaFilter`. |

---

## `MPEG_haptic`

Annex G.3.2 · 🟡 Partial · JSON write: stub

The player plays a default pulse through HapticOutput: the phone vibrator, or on a headset the controller of the hand given in `actionLocation`. The haptic payload (ISO/IEC 23090-31) is not decoded, and perceptions and modalities are not rendered. Haptic-only media (`haptics/*`) get no media pipeline. Haptic media with `autoplay` or a `startTime` start the default pulse on their own. The haptic action is described in the [`MPEG_scene_interactivity`](#mpeg_scene_interactivity) tables 44 and 45.

**Table G.13: glTF file level**

| Property | Usage | Status | Notes |
|---|---|---|---|
| `hapticObjects` | — | ✅ | |

**Table G.14: hapticObject**

| Property | Usage | Status | Notes |
|---|---|---|---|
| `accessors` | — | 🟡 | The referenced media are found and started, but their payload is not decoded. |

---

## `MPEG_haptic_material`

Annex G.3.3 · 🟡 Partial · JSON write: stub

The haptic action reads the material table and plays the same default vibration as `MPEG_haptic`.

**Table G.17: glTF file level**

| Property | Usage | Status | Notes |
|---|---|---|---|
| `materials` | — | ✅ | |

**Table G.18: material**

| Property | Usage | Status | Notes |
|---|---|---|---|
| `haptic` | — | ⚪ | |
| `stiffness`, `friction`, `vibrotactileTexture`, `temperature`, `vibration`, `custom` | — | ⚪ | The textures are not sampled. |

**Table G.19: mesh level**

| Property | Usage | Status | Notes |
|---|---|---|---|
| `hapticMaterialIndex` | — | ✅ | Checked by the haptic action when `materialHapticModality` is set. |
