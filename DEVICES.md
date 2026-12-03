# Specifications
- TS 26.119 (rel. 18): Device Media Capabilities for Augmented Reality Services
- TR 26.928 (rel. 18): Extended Reality (XR) in 5G; 4.8.1 - Device Types


## Mobile XR - XR5G-P1

### Android ARcore

- Ensure the build is configured for Android
- Configure the [ARCore](https://docs.unity3d.com/Packages/com.unity.xr.arcore@5.2/manual/index.html) plugin for ARFoundation
- Add the optional [ARCore extensions package](https://developers.google.com/ar/develop/unity-arf/getting-started-extensions?ar_foundations_version=6)
- Configure the player for OpenGL ES 3.2 graphics
- In Unity's build settings, select the MobileXR scene only

## HMD - XR5G-V4 / XR5G-A3

### Meta / Android / OpenXR

The Meta Quest 3 app is built from the same `MobileXR` scene as the phone app; on a headset the XR Scene Player switches to its
headset mode by itself. Phones and the Quest share the Android build target, whose XR loader is saved as ARCore. With both
ARCore and OpenXR selected the app is an ARCore app, which the Quest opens as a flat window: an Android build with both loaders,
or none, is refused.

- In the editor: the *XR Scene Player* menu chooses the device, *Android Phone (ARCore)* or *Meta Quest 3 (OpenXR)* (the checked
  one is the current choice). It selects that loader alone for Android, enables the OpenXR Meta Quest feature for the Quest,
  leaves `MobileXR` alone in *Scenes In Build* and sets the package name `com.fivegmag.rtxrplayer`; then Build & Run
- Command line: `tools/build-android.sh --quest` builds `Build/quest/rt-xr-unity-player-quest.apk` for the Quest and sets the
  project back to the device chosen before (add `--run` to install and start it on the connected headset)
- OpenXR features already enabled for Android: Meta Quest, the Oculus Touch, Meta Quest Touch Plus and Touch Pro controller
  profiles, the KHR simple controller profile, and the AR Foundation session, camera, plane, raycast and anchor features
- The player uses Vulkan graphics

`MPEG_anchor` on the headset: `TRACKABLE_FLOOR` is the floor of the tracking space (the OpenXR stage), `TRACKABLE_VIEWER` the
head and `TRACKABLE_CONTROLLER` the grip pose of a controller, with the axes of the OpenXR STAGE, VIEW and grip spaces (-Z is
forward, so a node at (0, 0, -2) under a viewer anchor is 2 m in front of the eyes). The other trackable types are not resolved.
Nodes without an anchor are placed relative to where the viewer stands when the scene opens, -Z facing where the head faces.
Haptic actions pulse the controller of the hand in `actionLocation` (both controllers when no hand is given).

The trackable spaces follow the glTF reference space on every device, phones included: the viewer looks along -Z, as a glTF
camera. On a phone a node at (0, 0, -2) under a viewer anchor is 2 m in front of the phone camera, and a scene placed on a
floor or a wall faces the viewer with its +Z, as the front of a glTF asset. Content authored with the viewer looking along +Z
shows behind the viewer.

On the headset the room is seen through the passthrough cameras by default. The interface is a compact panel that follows the
viewer: the scene list, and once a scene is open its controls (play, pause, stop, sound, animation, recentre, restart, back to
the scenes). It sits lower with a scene open, out of the view of the scene, and glides back in front when the head turns away.
Point at it with either controller and press the trigger; X on the left controller shows or hides it. The passthrough button
on the panel switches to a dark background.

The `MetaQuestARF` scene is the earlier Quest application: it loads one glTF file given in the scene and has no scene library.
