/*
 * License: 5G-MAG Public License (v1.0)
 * Author: Jordi J. Gimenez (5G-MAG)
 * Copyright: (C) 2026 5G-MAG Association
 * Copyright: (C) 2026 MotionSpell
 *
 * For full license terms please see the LICENSE file distributed with this
 * program. If this file is missing then the license can be retrieved from
 * https://www.5g-mag.com/license.
 */

using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.XR;
using rt.xr.unity;
using MediaPlayer = GLTFast.MediaPlayer;

namespace rt.xr.unity.app
{
    // In a headset the phone interface is hidden and a compact panel takes its place: the scene list, the controls of the open
    // scene and passthrough. The panel follows the viewer: it stays where it is while the head moves a little and glides back
    // in front when the head turns away. With a scene open it sits lower, under the line of sight. A controller points at
    // it (the trigger clicks); X on the left controller shows or hides it. The scene is placed in front of the viewer, or
    // around the viewer when it is room sized.
    public partial class App
    {
        public static bool Xr { get { return I != null && I.m_xr; } }

        private bool m_xr, m_xrVisible = true, m_xrTrigWas, m_xrXWas;
        private LineRenderer m_xrRay;
        private Transform m_xrDot;

        // the panel: 900 x 720 interface units, 0.54 m wide
        private const float XpScale = 0.0006f;
        private const float XpDistance = 0.75f;
        private const int XpRowsPerPage = 6;
        private Canvas m_xp;
        private RectTransform m_xpLib, m_xpPlayer, m_xpHover;
        private Text m_xpTitle, m_xpStatus, m_xpPageText, m_xpPassText, m_xpMediaText;
        private Image m_xpMediaIcon, m_xpAnimIcon;
        private Button m_xpPrev, m_xpNext;
        private int m_xpPage;
        private bool m_xpFollowing, m_xpPlayerShown;
        private SceneEntry m_xpPlayerScene;
        private float m_xpMessageUntil;
        private Button m_xpHovered;
        private XRNode m_xpHand = XRNode.RightHand;
        // placing the scene with a controller: the ray picks a spot on the floor, as a tap does on a phone
        private bool m_xrPlacing;
        private Text m_xpPlaceText, m_xpLockText;
        // since when no controller is tracked (-1: one is), and whether the panel already said so
        private float m_xrNoControllerSince = -1f;
        private bool m_xrNoControllerHintShown;

        private void EnterXr()
        {
            m_xr = true;
            // the phone interface keeps running (opening, errors) but is not drawn
            m_canvas.enabled = false;
            m_rig.Enabled = false;
            BuildXrPanel();
            var go = new GameObject("XrRay");
            go.transform.SetParent(QuestRig.Instance.Rig, false);
            m_xrRay = go.AddComponent<LineRenderer>();
            m_xrRay.material = Ui.LineMaterial();
            m_xrRay.startColor = new Color(Ui.Accent.r, Ui.Accent.g, Ui.Accent.b, 0.9f);
            m_xrRay.endColor = new Color(Ui.Accent.r, Ui.Accent.g, Ui.Accent.b, 0.25f);
            m_xrRay.startWidth = 0.003f; m_xrRay.endWidth = 0.0015f;
            m_xrRay.positionCount = 2;
            m_xrRay.enabled = false;
            var dot = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Destroy(dot.GetComponent<Collider>());
            dot.name = "XrRayDot";
            dot.transform.SetParent(QuestRig.Instance.Rig, false);
            dot.transform.localScale = Vector3.one * 0.008f;
            dot.GetComponent<Renderer>().material = Ui.LineMaterial();
            m_xrDot = dot.transform;
            m_xrDot.gameObject.SetActive(false);
            XpRefreshLibrary();
            FollowXrPanel(true);
            Debug.Log("App: headset mode, compact panel");
        }

        // ------------------------------------------------------------------ building

        private void BuildXrPanel()
        {
            var go = new GameObject("XrPanel", typeof(RectTransform));
            go.transform.SetParent(transform, false);
            m_xp = go.AddComponent<Canvas>();
            m_xp.renderMode = RenderMode.WorldSpace;
            m_xp.worldCamera = QuestRig.Instance.Cam;
            // the text is drawn at twice the interface resolution: about two texture pixels per headset pixel at the panel's distance
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.dynamicPixelsPerUnit = 2f;
            scaler.referencePixelsPerUnit = 100f;
            var crt = (RectTransform)go.transform;
            crt.sizeDelta = new Vector2(900, 720);
            crt.localScale = Vector3.one * XpScale;

            var bg = Ui.Box(crt, new Color(0.07f, 0.07f, 0.08f, 0.94f), 40f, "Bg");
            Ui.Stretch((RectTransform)bg.transform);
            var root = Ui.R("Content", crt);
            Ui.Stretch(root);
            Ui.VBox(root, 14, 32);

            // header: title and a status line for messages
            var head = Ui.R("Header", root);
            Ui.HBox(head, 16, 0, TextAnchor.MiddleLeft);
            Ui.Size(head.gameObject, -1, 64);
            Ui.IconImage(head, "logo", Color.white, 48);
            m_xpTitle = Ui.Label(head, ProductName, 36, Ui.Bold, Color.white, TextAnchor.MiddleLeft, false);
            Ui.Size(m_xpTitle.gameObject, -1, -1, 1);
            m_xpStatus = Ui.Label(root, "", 24, Ui.Regular, Ui.Dim, TextAnchor.MiddleLeft, true);
            Ui.Size(m_xpStatus.gameObject, -1, 34);

            // the two pages share the middle of the panel
            m_xpLib = Ui.R("Scenes", root);
            Ui.VBox(m_xpLib, 10, 0);
            Ui.Size(m_xpLib.gameObject, -1, -1, 1, 1);
            m_xpPlayer = Ui.R("Player", root);
            Ui.VBox(m_xpPlayer, 18, 0);
            Ui.Size(m_xpPlayer.gameObject, -1, -1, 1, 1);
            m_xpPlayer.gameObject.SetActive(false);

            // footer: paging on the scene list, passthrough and hide on every page
            var foot = Ui.R("Footer", root);
            Ui.HBox(foot, 12, 0, TextAnchor.MiddleLeft);
            Ui.Size(foot.gameObject, -1, 80);
            m_xpPrev = XpButton(foot, "back", null, () => XpTurnPage(-1), 80);
            m_xpPageText = Ui.Label(foot, "", 24, Ui.Medium, Ui.Dim, TextAnchor.MiddleCenter, false);
            Ui.Size(m_xpPageText.gameObject, 110, -1);
            m_xpNext = XpButton(foot, "chevron", null, () => XpTurnPage(1), 80);
            m_xpPrev.name = "Btn_PreviousPage"; m_xpNext.name = "Btn_NextPage";
            Ui.Spacer(foot, 1f);
            XpButton(foot, "eye", "Passthrough", TogglePassthrough, 270, t => m_xpPassText = t);
            XpButton(foot, "close", "Hide", () => SetXrVisible(false), 150);

            m_xpHover = (RectTransform)Ui.Box(crt, Ui.Accent, 0f, "Hover").transform;
            var hi = m_xpHover.GetComponent<Image>();
            hi.sprite = Ui.Outline; hi.type = Image.Type.Sliced;
            m_xpHover.gameObject.SetActive(false);
            XpUpdatePassthroughLabel();
        }

        // A button of the panel: an icon and an optional label on a rounded box, 80 units high.
        private Button XpButton(Transform parent, string icon, string label, Action onClick, float width, Action<Text> keepLabel = null, Action<Image> keepIcon = null, bool primary = false)
        {
            var bg = Ui.Box(parent, primary ? Ui.Accent : new Color(1f, 1f, 1f, 0.10f), 22f, "Btn_" + (label ?? icon));
            Ui.Size(bg.gameObject, width, 80);
            var h = Ui.HBox(bg.transform, 12, 0, TextAnchor.MiddleCenter);
            h.padding = new RectOffset(16, 16, 0, 0);
            Color fg = primary ? Ui.OnAccent : Color.white;
            if (icon != null)
            {
                var ic = Ui.IconImage(bg.transform, icon, fg, 36);
                if (keepIcon != null) keepIcon(ic);
            }
            if (label != null)
            {
                var t = Ui.Label(bg.transform, label, 28, Ui.Medium, fg, TextAnchor.MiddleCenter, false);
                if (keepLabel != null) keepLabel(t);
            }
            return Ui.Click(bg.gameObject, bg, onClick);
        }

        private static void Clear(Transform t)
        {
            for (int i = t.childCount - 1; i >= 0; i--) Destroy(t.GetChild(i).gameObject);
        }

        // ------------------------------------------------------------------ scene list

        private void XpTurnPage(int delta)
        {
            int pages = Mathf.Max(1, (Catalog.Entries.Count + XpRowsPerPage - 1) / XpRowsPerPage);
            m_xpPage = Mathf.Clamp(m_xpPage + delta, 0, pages - 1);
            XpRefreshLibrary();
        }

        private void XpRefreshLibrary()
        {
            if (m_xpLib == null) return;
            Clear(m_xpLib);
            var entries = Catalog.Entries;
            int pages = Mathf.Max(1, (entries.Count + XpRowsPerPage - 1) / XpRowsPerPage);
            m_xpPage = Mathf.Clamp(m_xpPage, 0, pages - 1);
            m_xpPageText.text = (m_xpPage + 1) + " / " + pages;
            m_xpPrev.interactable = m_xpPage > 0;
            m_xpNext.interactable = m_xpPage < pages - 1;
            if (entries.Count == 0)
            {
                Ui.Label(m_xpLib, Catalog.Loading ? "Reading the scene list..." : (string.IsNullOrEmpty(Catalog.Problem) ? "No scenes found." : Catalog.Problem), 28, Ui.Regular, Ui.Dim, TextAnchor.MiddleLeft, true);
                return;
            }
            for (int i = m_xpPage * XpRowsPerPage; i < Math.Min(entries.Count, (m_xpPage + 1) * XpRowsPerPage); i++)
            {
                var e = entries[i];
                var row = Ui.Box(m_xpLib, new Color(1f, 1f, 1f, 0.06f), 18f, "Scene_" + e.FileName);
                Ui.Size(row.gameObject, -1, 72);
                var h = Ui.HBox(row.transform, 16, 0, TextAnchor.MiddleLeft);
                h.padding = new RectOffset(24, 24, 0, 0);
                var col = Ui.R("Text", row.transform);
                Ui.VBox(col, 0, 0, TextAnchor.MiddleLeft);
                Ui.Size(col.gameObject, -1, -1, 1);
                Ui.Label(col, Shorten(e.Title, 44), 28, Ui.Medium, Color.white, TextAnchor.MiddleLeft, false);
                Ui.Label(col, Shorten(e.FileName, 60), 20, Ui.Regular, Ui.Dim, TextAnchor.MiddleLeft, false);
                var kinds = new List<string>();
                if (e.UsesAnchor) kinds.Add("anchors");
                if (e.UsesMedia) kinds.Add("media");
                if (e.UsesInteractivity) kinds.Add("interactive");
                if (kinds.Count > 0) Ui.Label(row.transform, string.Join(" · ", kinds), 20, Ui.Medium, Ui.Accent, TextAnchor.MiddleRight, false);
                Ui.Click(row.gameObject, row, () => { XpMessage("Opening " + e.Title + "...", Ui.Dim, 60f); OpenScene(e); });
            }
        }

        private static string Shorten(string s, int max)
        {
            if (string.IsNullOrEmpty(s) || s.Length <= max) return s ?? "";
            return s.Substring(0, max - 1) + "…";
        }

        private void XpShowPaging(bool on)
        {
            m_xpPrev.gameObject.SetActive(on);
            m_xpNext.gameObject.SetActive(on);
            m_xpPageText.gameObject.SetActive(on);
        }

        // ------------------------------------------------------------------ open scene

        private void XpShowPlayer()
        {
            m_xpPlayerShown = true;
            m_xpPlayerScene = m_current;
            m_xpLib.gameObject.SetActive(false);
            m_xpPlayer.gameObject.SetActive(true);
            XpShowPaging(false);
            m_xpTitle.text = Shorten(m_current != null ? m_current.Title : ProductName, 40);
            XpMessage(m_current != null ? m_current.FileName : "", Ui.Dim, 0f);
            Clear(m_xpPlayer);

            // media and animation, when the scene has them
            var players = FindObjectsByType<MediaPlayer>(FindObjectsSortMode.InstanceID).Where(p => p != null && p.HasPipeline).ToList();
            if (players.Count > 0 && m_mediaAll.Count == 0)
            {
                // the phone controls were not built (the scene asks for no media controls): the panel always has them
                m_mediaAll = players;
                foreach (var p in players) m_mediaPlaying[p] = p.autoPlay && !MediaPlayer.HoldAutoplay;
            }
            m_xpMediaText = null; m_xpMediaIcon = m_xpAnimIcon = null;
            var playRow = Ui.R("Playback", m_xpPlayer);
            Ui.HBox(playRow, 14, 0, TextAnchor.MiddleLeft);
            Ui.Size(playRow.gameObject, -1, 80);
            if (players.Count > 0)
            {
                var first = players[0];
                XpButton(playRow, "play", "Play", () => ToggleMedia(first), 200, t => m_xpMediaText = t, i => m_xpMediaIcon = i, true);
                XpButton(playRow, "stop", "Stop", () => StopMedia(first), 170);
                XpButton(playRow, "volume", "Sound", () => { m_muted = !m_muted; AudioListener.volume = m_muted ? 0f : 1f; XpMessage(m_muted ? "Sound off" : "Sound on", Ui.Dim, 1.5f); }, 190);
            }
            if (m_anims.Count > 0)
                XpButton(playRow, "play", "Animation", ToggleAnimation, 250, null, i => m_xpAnimIcon = i);
            if (players.Count == 0 && m_anims.Count == 0)
                Ui.Label(playRow, "No media or animation in this scene.", 26, Ui.Regular, Ui.Dim, TextAnchor.MiddleLeft, false);

            var sceneRow = Ui.R("Scene", m_xpPlayer);
            Ui.HBox(sceneRow, 14, 0, TextAnchor.MiddleLeft);
            Ui.Size(sceneRow.gameObject, -1, 80);
            XpButton(sceneRow, "target", "Recentre", RecentreXrScene, 220);
            XpButton(sceneRow, "refresh", "Restart", RestartScene, 210);
            XpButton(sceneRow, "back", "Scenes", () => LeavePlayer(), 210);

            // a scene with floor or plane anchors can be put where the viewer points, as on a phone
            m_xrPlacing = false; m_xpPlaceText = m_xpLockText = null;
            m_userScale = 1f; m_userYaw = 0f;
            if (GLTFast.AnchorPlacement.HasPlaceable)
            {
                var placeRow = Ui.R("Placement", m_xpPlayer);
                Ui.HBox(placeRow, 14, 0, TextAnchor.MiddleLeft);
                Ui.Size(placeRow.gameObject, -1, 80);
                XpButton(placeRow, "pin", "Place", XrTogglePlacing, 190, t => m_xpPlaceText = t);
                XpButton(placeRow, "anchor", "Lock in place", XrToggleLock, 290, t => m_xpLockText = t);
                XpButton(placeRow, "reset", "Reset size", ResetArTransform, 250);
            }

            var hint = Ui.Label(m_xpPlayer, "X on the left controller shows or hides this panel.", 22, Ui.Regular, Ui.Dim, TextAnchor.MiddleLeft, true);
            Ui.Size(hint.gameObject, -1, 40);
            XpUpdatePlayerLabels();
            FollowXrPanel(true);
        }

        private void XpShowLibrary()
        {
            m_xpPlayerShown = false;
            m_xpPlayerScene = null;
            m_xpPlayer.gameObject.SetActive(false);
            m_xpLib.gameObject.SetActive(true);
            XpShowPaging(true);
            m_xpTitle.text = ProductName;
            XpRefreshLibrary();
            FollowXrPanel(true);
        }

        private void XpUpdatePlayerLabels()
        {
            if (m_xpMediaText != null && m_mediaAll.Count > 0)
            {
                var first = m_mediaAll[0];
                // as on the phone: Pause only while the media plays, not once it has been stopped
                bool playing = first != null && ShowsPause(first.Started, m_mediaStopped.Contains(first), m_mediaPlaying.ContainsKey(first) && m_mediaPlaying[first]);
                m_xpMediaText.text = playing ? "Pause" : "Play";
                if (m_xpMediaIcon != null) m_xpMediaIcon.sprite = Ui.Icon(playing ? "pause" : "play");
            }
            if (m_xpAnimIcon != null) m_xpAnimIcon.sprite = Ui.Icon(m_animPlaying && AnimationRunning() ? "pause" : "play");
        }

        private void RecentreXrScene()
        {
            if (GLTFast.AnchorPlacement.Locked)
            {
                XpMessage("The scene is fixed. Press Unlock to move it.", Ui.Warn, 3f);
                return;
            }
            if (m_viewer.SceneUsesAnchors && !m_viewer.PreviewWithoutAR) PlaceAnchoredSceneForXr();
            else PlaceSceneForXr();
            XpMessage("Scene placed in front of you", Ui.Dim, 1.5f);
        }

        // ------------------------------------------------------------------ passthrough, messages, visibility

        private void TogglePassthrough()
        {
            var rig = QuestRig.Instance;
            if (rig == null) return;
            rig.Passthrough = !rig.Passthrough;
            XpUpdatePassthroughLabel();
        }

        private void XpUpdatePassthroughLabel()
        {
            var rig = QuestRig.Instance;
            if (m_xpPassText != null) m_xpPassText.text = rig != null && rig.Passthrough ? "Passthrough on" : "Passthrough off";
        }

        // a line under the title; 0 seconds keeps it until the next message
        private void XpMessage(string text, Color color, float seconds)
        {
            m_xpMessageUntil = seconds > 0f ? Time.unscaledTime + seconds : float.MaxValue;
            if (m_xpStatus != null) { m_xpStatus.text = text; m_xpStatus.color = color; }
        }

        // the toasts and errors of the phone interface are shown on the panel
        private void XrToast(string text, float seconds) { if (m_xr) XpMessage(text, Color.white, seconds); }
        private void XrError(string title, string detail)
        {
            if (!m_xr) return;
            string first = string.IsNullOrEmpty(detail) ? "" : detail.Split('\n')[0];
            XpMessage(title + (first.Length > 0 ? ": " + Shorten(first, 70) : ""), Ui.Bad, 12f);
            SetXrVisible(true);
        }

        private void SetXrVisible(bool on)
        {
            m_xrVisible = on;
            m_xp.enabled = on;
            if (on) FollowXrPanel(true);
            else { m_xrRay.enabled = false; m_xrDot.gameObject.SetActive(false); XpHover(null); }
        }

        // ------------------------------------------------------------------ following the viewer

        // Where the panel wants to be: in front of the eyes for the scene list, lower down with a scene open so that it stays out
        // of the view of the scene.
        private Vector3 XpTarget()
        {
            var head = QuestRig.Instance.Cam.transform;
            Vector3 flat = Vector3.ProjectOnPlane(head.forward, Vector3.up).normalized;
            if (flat == Vector3.zero) flat = Vector3.ProjectOnPlane(head.up, Vector3.up).normalized;
            if (flat == Vector3.zero) flat = Vector3.forward;
            float drop = m_xpPlayerShown ? 0.42f : 0.10f;
            float dist = m_xpPlayerShown ? 0.62f : XpDistance;
            return head.position + flat * dist - Vector3.up * drop;
        }

        // The panel glides back in front once the head has turned away by more than 28 degrees or moved away, holds still while
        // it is pointed at, and always faces the eyes.
        private void FollowXrPanel(bool snap)
        {
            if (m_xp == null || QuestRig.Instance == null || QuestRig.Instance.Cam == null) return;
            var head = QuestRig.Instance.Cam.transform;
            Vector3 target = XpTarget();
            var t = m_xp.transform;
            if (snap) { t.position = target; m_xpFollowing = false; }
            else
            {
                Vector3 toPanel = Vector3.ProjectOnPlane(t.position - head.position, Vector3.up);
                Vector3 toTarget = Vector3.ProjectOnPlane(target - head.position, Vector3.up);
                float angle = Vector3.Angle(toPanel, toTarget);
                float off = (t.position - target).magnitude;
                if (!m_xpFollowing && (angle > 28f || off > 0.35f) && m_xpHovered == null) m_xpFollowing = true;
                if (m_xpFollowing)
                {
                    t.position = Vector3.Lerp(t.position, target, 1f - Mathf.Exp(-4f * Time.unscaledDeltaTime));
                    if (angle < 2f && off < 0.03f) m_xpFollowing = false;
                }
            }
            Vector3 look = t.position - head.position;
            if (look.sqrMagnitude > 1e-6f) t.rotation = Quaternion.LookRotation(look, Vector3.up);
        }

        // ------------------------------------------------------------------ scene placement

        // a scene smaller than a room is put 1.6 m in front of the viewer, standing on the floor; a room-sized one is put
        // around the viewer
        private void PlaceSceneForXr()
        {
            var rig = QuestRig.Instance;
            if (rig == null) return;
            Bounds b = rt.xr.Utils.ComputeBounds(m_viewer.gameObject);
            var head = rig.Cam.transform;
            Vector3 flat = Vector3.ProjectOnPlane(head.forward, Vector3.up).normalized;
            if (flat == Vector3.zero) flat = Vector3.forward;
            float footprint = Mathf.Max(b.size.x, b.size.z);
            if (footprint > 5f)
            {
                var floor = new Vector3(b.center.x, b.min.y, b.center.z);
                rig.Rig.position = floor - new Vector3(head.localPosition.x, 0, head.localPosition.z);
            }
            else
            {
                Vector3 target = new Vector3(head.position.x, rig.Rig.position.y, head.position.z) + flat * 1.6f;
                Vector3 bottom = new Vector3(b.center.x, b.min.y, b.center.z);
                m_viewer.transform.position += target - bottom;
            }
        }

        /// <summary>The distance in front of the viewer at which a scene, or the floor of its anchors, is put.</summary>
        public const float XrSceneDistance = 1.6f;

        /// <summary>
        /// The spot on the floor, <see cref="XrSceneDistance"/> in front of the viewer along the direction the viewer faces
        /// (flattened to the floor), where the floor of the anchors of a scene is placed.
        /// </summary>
        public static Vector3 XrFloorPoint(Vector3 headPosition, Vector3 headForward, float floorHeight)
        {
            Vector3 flat = Vector3.ProjectOnPlane(headForward, Vector3.up);
            flat = flat.sqrMagnitude < 1e-6f ? Vector3.forward : flat.normalized;
            return new Vector3(headPosition.x, floorHeight, headPosition.z) + flat * XrSceneDistance;
        }

        // A scene with MPEG_anchor keeps its own layout: the anchored nodes are attached to the floor of the tracking space, the
        // viewer and the controllers. The nodes without an anchor are relative to the scene origin, which is put where the
        // viewer stands, at head height, with its -Z where the head faces, as the LOCAL space of OpenXR (see
        // ARUtilities.GltfViewTurn for the half turn).
        private void PlaceAnchoredSceneForXr()
        {
            var rig = QuestRig.Instance;
            if (rig == null) return;
            var head = rig.Cam.transform;
            Vector3 flat = Vector3.ProjectOnPlane(head.forward, Vector3.up).normalized;
            if (flat == Vector3.zero) flat = Vector3.forward;
            m_viewer.transform.SetPositionAndRotation(head.position, Quaternion.LookRotation(flat, Vector3.up) * ARUtilities.GltfViewTurn);
            // the floor of TRACKABLE_FLOOR anchors is placed as a floor is on a phone, at a spot in front of the viewer (it turns to
            // face the viewer there), not left at the origin of the tracking space, where the viewer may stand behind the content
            GLTFast.AnchorPlacement.TryPlacePose(new Pose(XrFloorPoint(head.position, head.forward, rig.Rig.position.y), Quaternion.identity), false, true);
        }

        // ------------------------------------------------------------------ every frame

        private static bool XrButton(XRNode node, InputFeatureUsage<bool> usage)
        {
            var d = InputDevices.GetDeviceAtXRNode(node);
            bool v;
            return d.isValid && d.TryGetFeatureValue(usage, out v) && v;
        }

        private static readonly InputFeatureUsage<Vector3> PointerPosition = new InputFeatureUsage<Vector3>("PointerPosition");
        private static readonly InputFeatureUsage<Quaternion> PointerRotation = new InputFeatureUsage<Quaternion>("PointerRotation");

        // The pointing ray of a controller in the tracking space: the OpenXR aim pose when the controller reports one, else its grip.
        private static bool XrPointer(XRNode node, out Vector3 pos, out Quaternion rot)
        {
            pos = Vector3.zero; rot = Quaternion.identity;
            var d = InputDevices.GetDeviceAtXRNode(node);
            if (!d.isValid) return false;
            bool tracked;
            if (d.TryGetFeatureValue(CommonUsages.isTracked, out tracked) && !tracked) return false;
            if (d.TryGetFeatureValue(PointerPosition, out pos) && d.TryGetFeatureValue(PointerRotation, out rot) && rot != new Quaternion(0, 0, 0, 0)) return true;
            return d.TryGetFeatureValue(CommonUsages.devicePosition, out pos) && d.TryGetFeatureValue(CommonUsages.deviceRotation, out rot);
        }

        private void UpdateXr()
        {
            if (!m_xr)
            {
                if (QuestRig.Active && QuestRig.Instance != null && QuestRig.Instance.Cam != null && m_canvas != null) EnterXr();
                return;
            }
            QuestRig.SuppressTurn = false;

            // the page follows the app: the scene controls once a scene is open, the list otherwise
            bool inPlayer = m_screen == Screen_.Player && m_current != null;
            if (inPlayer && (!m_xpPlayerShown || m_xpPlayerScene != m_current)) XpShowPlayer();
            else if (!inPlayer && m_xpPlayerShown) XpShowLibrary();
            if (m_xpPlayerShown) XpUpdatePlayerLabels();
            if (Time.unscaledTime > m_xpMessageUntil) XpMessage(m_xpPlayerShown && m_current != null ? m_current.FileName : "", Ui.Dim, 0f);

            bool x = XrButton(XRNode.LeftHand, CommonUsages.primaryButton);
            if (x && !m_xrXWas) SetXrVisible(!m_xrVisible);
            m_xrXWas = x;
            // the scene was closed, or has nothing to place: the placing ends
            if (m_xrPlacing && !(inPlayer && GLTFast.AnchorPlacement.HasPlaceable)) XrStopPlacing();
            // with the panel hidden the controller still points while a scene is being placed
            if (!m_xrVisible && !m_xrPlacing) return;
            if (m_xrVisible) FollowXrPanel(false);

            // the hand whose trigger was pressed last points; the right one to begin with
            bool leftTrig = XrButton(XRNode.LeftHand, CommonUsages.triggerButton), rightTrig = XrButton(XRNode.RightHand, CommonUsages.triggerButton);
            if (leftTrig && !rightTrig && m_xpHand != XRNode.LeftHand) { m_xpHand = XRNode.LeftHand; m_xrTrigWas = true; }
            else if (rightTrig && !leftTrig && m_xpHand != XRNode.RightHand) { m_xpHand = XRNode.RightHand; m_xrTrigWas = true; }
            Vector3 pos; Quaternion rot;
            if (!XrPointer(m_xpHand, out pos, out rot))
            {
                var other = m_xpHand == XRNode.RightHand ? XRNode.LeftHand : XRNode.RightHand;
                if (!XrPointer(other, out pos, out rot))
                {
                    m_xrRay.enabled = false; m_xrDot.gameObject.SetActive(false); XpHover(null);
                    // no controller: bare hands are not supported, and nothing else would tell the user why nothing responds
                    if (m_xrNoControllerSince < 0f) m_xrNoControllerSince = Time.unscaledTime;
                    string hint = XrControllerHint(Time.unscaledTime - m_xrNoControllerSince, m_xrNoControllerHintShown);
                    if (hint != null) { m_xrNoControllerHintShown = true; XpMessage(hint, Ui.Warn, 0f); }
                    return;
                }
                m_xpHand = other;
            }
            if (m_xrNoControllerSince >= 0f)
            {
                m_xrNoControllerSince = -1f;
                if (m_xrNoControllerHintShown) { m_xrNoControllerHintShown = false; XpMessage("", Ui.Dim, 0.1f); }
            }
            var rig = QuestRig.Instance.Rig;
            Vector3 origin = rig.TransformPoint(pos);
            Vector3 dir = rig.rotation * rot * Vector3.forward;
            var panel = (RectTransform)m_xp.transform;
            var plane = new Plane(-panel.forward, panel.position);
            float enter;
            m_xrRay.enabled = true;
            m_xrRay.SetPosition(0, origin);
            Button best = null;
            bool onPanel = false;
            if (m_xrVisible && plane.Raycast(new Ray(origin, dir), out enter) && enter < 4f)
            {
                Vector3 p = origin + dir * enter;
                Vector3 l = panel.InverseTransformPoint(p);
                onPanel = panel.rect.Contains(new Vector2(l.x, l.y));
                if (onPanel)
                {
                    m_xrRay.SetPosition(1, p);
                    m_xrDot.gameObject.SetActive(true);
                    m_xrDot.position = p - dir * 0.002f;
                    foreach (var b in panel.GetComponentsInChildren<Button>(false))
                    {
                        if (!b.interactable) continue;
                        var brt = (RectTransform)b.transform;
                        Vector3 bl = brt.InverseTransformPoint(p);
                        if (brt.rect.Contains(new Vector2(bl.x, bl.y))) best = b;
                    }
                }
            }
            // placing: the ray ends on the floor where the scene would go
            Vector3 floorPoint = Vector3.zero;
            bool onFloor = m_xrPlacing && !onPanel && !GLTFast.AnchorPlacement.Locked && XrFloorHit(origin, dir, rig.position.y, out floorPoint);
            if (m_xrPlacing)
            {
                QuestRig.SuppressTurn = true;
                Vector2 stick;
                if (!GLTFast.AnchorPlacement.Locked && XrStick(XRNode.RightHand, out stick) && XrSceneStep(stick, Time.unscaledDeltaTime, ref m_userScale, ref m_userYaw))
                    GLTFast.AnchorPlacement.SetUserTransform(m_userScale, m_userYaw);
            }
            m_xrDot.localScale = Vector3.one * (onFloor ? 0.03f : 0.008f);
            if (onFloor)
            {
                m_xrRay.SetPosition(1, floorPoint);
                m_xrDot.gameObject.SetActive(true);
                m_xrDot.position = floorPoint + Vector3.up * 0.01f;
            }
            else if (!onPanel)
            {
                m_xrRay.SetPosition(1, origin + dir * 0.6f);
                m_xrDot.gameObject.SetActive(false);
            }
            XpHover(best);

            bool trig = XrButton(m_xpHand, CommonUsages.triggerButton);
            if (trig && !m_xrTrigWas)
            {
                if (best != null)
                {
                    Debug.Log("XrPanel: click " + best.name);
                    XrPulse(m_xpHand, 0.35f, 0.03f);
                    best.onClick.Invoke();
                }
                else if (onFloor) XrPlaceAt(floorPoint);
                else Debug.Log("XrPanel: trigger " + m_xpHand + ", on the panel=" + onPanel + ", no button");
            }
            m_xrTrigWas = trig;
        }

        // ------------------------------------------------------------------ placing with a controller

        /// <summary>The longest distance, in metres, at which the ray of a controller is taken to meet the floor.</summary>
        public const float XrPlaceRange = 8f;
        /// <summary>Turn, in degrees a second, and size, in doublings a second (about), of the scene at full tilt of the stick.</summary>
        public const float XrTurnSpeed = 90f, XrSizeSpeed = 0.7f;
        private const float XrStickDeadZone = 0.3f;

        /// <summary>
        /// Where a pointing ray meets the floor, the horizontal plane at <paramref name="floorHeight"/>. False when the ray points
        /// level or up, or meets the floor farther than <see cref="XrPlaceRange"/>.
        /// </summary>
        public static bool XrFloorHit(Vector3 origin, Vector3 direction, float floorHeight, out Vector3 point)
        {
            point = Vector3.zero;
            direction = direction.normalized;
            if (direction.y > -0.01f) return false;
            float distance = (floorHeight - origin.y) / direction.y;
            if (distance <= 0f || distance > XrPlaceRange) return false;
            point = origin + direction * distance;
            return true;
        }

        /// <summary>
        /// The size and the turn of a scene after the stick has been held for <paramref name="seconds"/>: right and left turn it
        /// (clockwise seen from above to the right), up and down make it larger and smaller. True when the stick changed anything.
        /// </summary>
        public static bool XrSceneStep(Vector2 stick, float seconds, ref float scale, ref float yawDegrees)
        {
            bool changed = false;
            if (Mathf.Abs(stick.x) > XrStickDeadZone)
            {
                yawDegrees = Mathf.Repeat(yawDegrees + stick.x * XrTurnSpeed * seconds + 180f, 360f) - 180f;
                changed = true;
            }
            if (Mathf.Abs(stick.y) > XrStickDeadZone)
            {
                scale = Mathf.Clamp(scale * Mathf.Exp(stick.y * XrSizeSpeed * seconds), 0.05f, 20f);
                changed = true;
            }
            return changed;
        }

        private static bool XrStick(XRNode node, out Vector2 value)
        {
            value = Vector2.zero;
            var d = InputDevices.GetDeviceAtXRNode(node);
            return d.isValid && d.TryGetFeatureValue(CommonUsages.primary2DAxis, out value);
        }

        private void XrTogglePlacing()
        {
            if (m_xrPlacing) { XrStopPlacing(); XpMessage("", Ui.Dim, 0.1f); return; }
            if (GLTFast.AnchorPlacement.Locked) { XpMessage("The scene is fixed. Press Unlock to move it.", Ui.Warn, 3f); return; }
            m_xrPlacing = true;
            XpUpdatePlaceLabels();
            XpMessage("Point at the floor, trigger to place. Right stick: turn and size.", Ui.Dim, 0f);
        }

        private void XrStopPlacing()
        {
            m_xrPlacing = false;
            HideReticle();
            XpUpdatePlaceLabels();
            // with the panel hidden nothing else points: the ray goes away
            if (!m_xrVisible && m_xrRay != null) { m_xrRay.enabled = false; m_xrDot.gameObject.SetActive(false); }
        }

        // The trigger on the floor: the scene goes there (provisionally, with the blue circle on the spot); the trigger on the circle
        // fixes it, elsewhere moves it.
        private void XrPlaceAt(Vector3 point)
        {
            if (ConfirmOnReticle(point)) { XrPulse(m_xpHand, 0.6f, 0.06f); return; }
            if (GLTFast.AnchorPlacement.TryPlacePose(new Pose(point, Quaternion.identity), false, true))
            {
                ShowReticle(point, Vector3.up);
                XrPulse(m_xpHand, 0.35f, 0.03f);
                XpMessage("Trigger on the circle fixes the scene, elsewhere moves it.", Ui.Dim, 0f);
            }
            else XpMessage("The scene could not be placed there.", Ui.Warn, 3f);
        }

        private void XrToggleLock()
        {
            bool fix = !GLTFast.AnchorPlacement.Locked;
            if (fix) FixScene();
            else
            {
                GLTFast.AnchorPlacement.Locked = false;
                XpUpdatePlaceLabels();
                XpMessage("Unlocked. Press Place to choose a spot.", Ui.Dim, 3f);
            }
        }

        // the scene stays where it is: the placing ends
        private void XrSceneFixed()
        {
            m_xrPlacing = false;
            XpUpdatePlaceLabels();
            XpMessage("Fixed here. Press Unlock to move it.", Ui.Dim, 3f);
        }

        private void XpUpdatePlaceLabels()
        {
            if (m_xpPlaceText != null) m_xpPlaceText.text = m_xrPlacing ? "Done" : "Place";
            if (m_xpLockText != null) m_xpLockText.text = GLTFast.AnchorPlacement.Locked ? "Unlock" : "Lock in place";
        }

        /// <summary>Seconds without a tracked controller after which the panel says that hands are not supported.</summary>
        public const float XrControllerHintDelay = 3f;

        /// <summary>
        /// The line for the panel when no controller has been tracked for <paramref name="secondsWithoutController"/>: once, after
        /// <see cref="XrControllerHintDelay"/> seconds. Null while there is nothing to say.
        /// </summary>
        public static string XrControllerHint(float secondsWithoutController, bool alreadyShown)
        {
            if (alreadyShown || secondsWithoutController < XrControllerHintDelay) return null;
            return "No controller found. Pick up a controller: hands are not supported.";
        }

        private void XpHover(Button b)
        {
            if (b == m_xpHovered) return;
            m_xpHovered = b;
            if (b == null) { m_xpHover.gameObject.SetActive(false); return; }
            var brt = (RectTransform)b.transform;
            m_xpHover.gameObject.SetActive(true);
            m_xpHover.SetAsLastSibling();
            m_xpHover.anchorMin = m_xpHover.anchorMax = m_xpHover.pivot = new Vector2(0.5f, 0.5f);
            m_xpHover.position = brt.TransformPoint(brt.rect.center);
            m_xpHover.sizeDelta = brt.rect.size + new Vector2(8f, 8f);
            XrPulse(m_xpHand, 0.12f, 0.015f);
        }

        private static void XrPulse(XRNode node, float amplitude, float seconds)
        {
            var d = InputDevices.GetDeviceAtXRNode(node);
            if (d.isValid) d.SendHapticImpulse(0, amplitude, seconds);
        }
    }
}
