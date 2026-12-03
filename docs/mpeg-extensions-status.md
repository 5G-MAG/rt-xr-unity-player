# MPEG-I Scene Description extensions: implementation status

Status of the MPEG extensions of ISO/IEC 23090-14:2025 (second edition) in the player (rt-xr-gITFast rt-xr/development at fee68283). Clause numbers follow the second edition. Trackable types of `MPEG_anchor` are listed under it.

| Extension | Clause | Parsing | Runtime | Device tested | JSON write | Reference content (rt-xr-content) | Gaps against the specification | Notes |
|---|---|---|---|---|---|---|---|---|
| `MPEG_media` | 5.2.1 | yes | partial | yes | stub | TV, ar-video-plane, geometry, gravity, studio_apartment, video | endTimeOffset ignored (5.2.1 Table 4: media shall be generated up to it); warning logged | Local files, HTTP, HLS and DASH sources through the MAF media pipeline |
| `MPEG_buffer_circular` | 5.2.3 | yes | full | yes | stub | TV, ar-video-plane, geometry, gravity, studio_apartment, video | – | Carries decoded frames and samples from the pipeline to textures and audio readers |
| `MPEG_accessor_timed` | 5.2.2 | yes | partial | yes | stub | TV, ar-video-plane, geometry, gravity, studio_apartment, video | immutable=false not supported: componentType/type/normalized changing over time (Table 7) are read as immutable; error logged | Timed accessor header checked per circular buffer; timed data of animation; scene updates; vertex correspondence and pose follow the media clock |
| `MPEG_texture_video` | 5.3.1 | yes | partial | yes | stub | TV, ar-video-plane, studio_apartment, video | only UNSIGNED_BYTE accessors: DEPTH_COMPONENT or other formats with 16-bit or float components are rejected (Table 11) | Video on a surface of the scene |
| `MPEG_sampler_YCbCr` | G.2 | yes | partial | yes | no | TV | components swizzle; chromaFilter; xChromaOffset and yChromaOffset ignored (Table G.11); warning logged. Only ycbcrModel and ycbcrRange applied | Planar YCbCr 4:2:0 only (3-plane and 2-plane formats); other Vulkan formats are not converted. App.ExtRef.cs still says Not supported |
| `MPEG_audio_spatial` | 5.4.1 | partial | partial | yes | stub | TV, ar-video-plane, geometry, gravity, studio_apartment, video | HOA sources silent: 5.4.1 requires 3DoF rendering; cluster sources not read (Tables 14 and 18) | Object sources, Annex D distance gain, reverb units (RT60, DSR, pre-delay), playbackSpeed, targetSampleRate. Cluster sources (Tables 14 and 18) are not read. HOA sources stay silent. Spatialization needs a spatializer plugin (Steam Audio) |
| `MPEG_anchor` | 8.1.1 | yes | partial | partial | yes | anchoring, ar-video-plane, awards, furnitures | minimumRequiredSpace checked as a width x depth footprint on floor and plane trackables only; 8.1.2 compares volume | Support depends on the trackable type (rows below) |
| ↳ `TRACKABLE_FLOOR` | 8.1.1 | yes | full | yes | yes | anchoring, ar-video-plane, awards, furnitures, hello_xr | – | Tap to place, resize, fix, unlock and rescan. On a Meta Quest the floor of the tracking space (OpenXR stage), not a detected plane |
| ↳ `TRACKABLE_VIEWER` | 8.1.1 | yes | full | partial | yes | anchoring | – | Content locked to the head; seen rendering; not tested while moving |
| ↳ `TRACKABLE_CONTROLLER` | 8.1.1 | yes | partial | no | yes | anchoring, hello_xr | aim and palm poses use the grip pose | Grip pose of the left or right controller through UnityEngine.XR; on a Meta Quest only (no controller on a phone) |
| ↳ `TRACKABLE_PLANE` | 8.1.1 | yes | partial | partial | yes | anchoring, awards | – | geometricConstraint picks the surface (horizontal or vertical); plane matching on a textured wall untested |
| ↳ `TRACKABLE_MARKER_2D` | 8.1.1 | yes | full | no | yes | none | – | Image tracking in code; not tried with a marker |
| ↳ `TRACKABLE_MARKER_3D` | 8.1.1 | yes | missing | no | yes | none | – | The object is never searched for |
| ↳ `TRACKABLE_MARKER_GEO` | 8.1.1 | yes | full | no | yes | none | – | Needs geospatial services and an outdoor position |
| ↳ `TRACKABLE_APPLICATION` | 8.1.1 | yes | missing | no | yes | anchoring | – | Cloud anchors need cloud authentication; not set up |
| `MPEG_scene_interactivity` | 8.2 | yes | full | partial | partial | anchoring, furnitures, geometry, gravity | – | All trigger and action types in code; USER_INPUT and MANIPULATE need a controller. JSON write covers triggers, actions and behaviors but not haptic action nodes |
| `MPEG_node_interactivity` | 8.2 | yes | full | yes | yes | geometry, gravity | proximity trigger allowOcclusion parsed but not applied (Table 52; should) | Node-level proximity weights, visibility and physics-only nodes |
| `MPEG_haptic` | G.3.2 | yes | partial | no | stub | hello_xr | haptic payload (ISO/IEC 23090-31) not decoded: a default vibration is played; perceptions and modalities not rendered | Rendered as a default pulse (HapticOutput): the phone vibrator, or on a headset the controller of the hand in actionLocation. Haptic-only media (haptics/*) get no media pipeline. Most cases not run on a device |
| `MPEG_haptic_material` | G.3.3 | yes | partial | no | stub | none | haptic material textures not sampled: a default vibration is played | The haptic action reads the material table; same vibrator output as MPEG_haptic |
| `MPEG_animation_timing` | 5.5.2 | yes | full | yes | no | none | – | Follows a glat track (play; pause; stop at final). The scene used for the device test is not in rt-xr-content |
| `MPEG_scene_dynamic` | 5.2.4 | yes | partial | yes | no | none | updates that change materials; meshes; textures; animations; cameras; skins; lights or media are kept in the document but not rebuilt in the live scene | JSON patches from a mett track move nodes; new meshes and materials are not rebuilt in place |
| `MPEG_viewport_recommended` | 5.5.1 | yes | full | no | no | none | – | No timed test file exists (clause 7 defines no sample entry for it) |
| `MPEG_mesh_linking` | 5.3.2 | yes | partial | partial | no | none | morph target weights untested | A dependent mesh follows an animated skinned shadow mesh; one case checked; morph weights untested |
| `MPEG_lights_punctual` | 8.4.2.2 | yes | full | no | no | none | – | Timed colour; intensity and range applied to the KHR lights of the scene; no timed test file exists |
| `MPEG_lights_texture_based` | 8.4.2.1 | yes | partial | no | no | none | cube maps not implemented (face order is TBD in Table 56); irradianceAccessor not applied; rotation applied as yaw only | Equirectangular specular image, intensity and yaw rotation; cube maps, irradiance coefficients and full rotation missing |
| `MPEG_node_avatar` | 8.3 | yes | fallback | no | no | none | fallback only: reconstruction from the avatar representation is not implemented | Meshes render as ordinary glTF (reconstruction is defined by the representation scheme, not the text); avatar paths are mapped for lookup by interactivity actions |
| `MPEG_primitive_V3C` | G.1 | yes | fallback | no | no | none | fallback only: V3C decoding and reconstruction (Annex G.1) not implemented | The documented fallback only: the primitive is shown as it is |

## Legend

| Column | Value | Meaning |
|---|---|---|
| parsing | yes | every property of the edition-2 semantics tables is read |
| parsing | partial | some properties are not read (see unread properties) |
| runtime | full | the code applies what the extension specifies; see spec gaps for exceptions |
| runtime | partial | some features of the extension are applied, others are not |
| runtime | fallback | only the fallback behaviour the specification documents |
| runtime | missing | not implemented |
| device tested | yes / partial / no | seen working on an Android phone, for all, some or none of the features |
| JSON write | yes | the schema writes the extension back to glTF JSON |
| JSON write | partial | some objects of the extension are written |
| JSON write | stub | the writer exists but throws NotImplementedException |
| JSON write | no | no writer |

The glTFast export of a Unity scene writes no MPEG extension.
