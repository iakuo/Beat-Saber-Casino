using System;
using System.Linq;
using BeatSaberMarkupLanguage;
using BeatSaberMarkupLanguage.Attributes;
using BeatSaberMarkupLanguage.Settings;
using SiraUtil.Tools.FPFC;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.XR;
using VRUIControls;
using Zenject;

namespace BeatGamesCasino
{
    /// <summary>Connects the casino to the running game menu.</summary>
    internal class CasinoManager : IInitializable, ITickable, IDisposable, ICasinoHost
    {
        [Inject] readonly IVRPlatformHelper vr = null; [Inject] readonly GameScenesManager scenes = null; [InjectOptional] readonly SettingsManager settings = null; [InjectOptional] readonly IFPFCSettings fpfc = null; [InjectOptional] readonly MenuPlayerController injected = null; [InjectOptional] readonly SongPreviewPlayer music = null; [InjectOptional] readonly VRInputModule inputModule = null; [Inject] readonly CasinoNet net = null; [InjectOptional] readonly PlayerDataModel playerData = null; float nextColour; [Inject] readonly DiContainer box = null; [InjectOptional] readonly BeatSaber.BeatAvatarSDK.AvatarDataModel avatarModel = null; UnityEngine.InputSystem.InputAction runAction; bool runSeen;
        Transform origin, head; VRController left, right; Camera cam; float far; Vector3 rigPos; Quaternion rigRot; VRInputModule input; float nextDaily; bool failed; int waited; GameObject[] pile = new GameObject[0];
        public Casino Casino { get; private set; } readonly Menu menu = new Menu();

        public void Initialize()
        {
            scenes.transitionDidStartEvent += Transition; Bank.FindReplays(); Bank.Daily();
            try { BSMLSettings.Instance.AddSettingsMenu("Casino", "BeatGamesCasino.settings.bsml", menu); } catch (Exception e) { Plugin.Log.Warn("Settings menu: " + e.Message); }
        }
        void Setup()
        {
            var p = injected != null ? injected : Resources.FindObjectsOfTypeAll<MenuPlayerController>().FirstOrDefault(x => x.gameObject.scene.IsValid()); var main = Camera.main; if (p == null || main == null) { if (++waited == 600) Plugin.Log.Warn("Still waiting for the menu player"); return; }
            left = p.leftController; right = p.rightController; cam = main; head = main.transform; var adj = left.GetComponentInParent<VRCenterAdjust>(); origin = adj != null ? adj.transform : left.transform.parent; input = inputModule != null ? inputModule : UnityEngine.Object.FindObjectOfType<VRInputModule>();
            Plugin.LoadAssets(); CutSounds.Load(); Kit.Font = BeatSaberUI.MainTextFont; Kit.FontMaterial = null; Kit.Layer = (cam.cullingMask & 1) != 0 ? 0 : Enumerable.Range(0, 32).First(i => (cam.cullingMask & 1 << i) != 0);
            Color a, b; NoteColours(out a, out b); Mat.Red = a; Mat.Blue = b;
            Casino = Casino.Create(this, Plugin.Settings, Bank.Wallet, new Vector3(0, 0, -3.1f), 180); SceneManager.MoveGameObjectToScene(Casino.gameObject, left.gameObject.scene); Casino.Net = net; Casino.InsideChanged += Inside; Casino.MapFolders = MapFolders; net.Casino = Casino; if (net.Avatars == null) net.Avatars = new BeatAvatars(box, avatarModel); Casino.Bodies = net.Avatars.Make; Casino.MyLook = net.Avatars.Own; Casino.Rack = new SaberRack(Casino, Plugin.Settings); Casino.FetchSong = (say, done) => Casino.StartCoroutine(SongFetch.Get(MapFolders()[0], say, done)); Casino.Clothes = avatarModel != null ? net.Avatars : null;
            if (pile.Length == 0) pile = Resources.FindObjectsOfTypeAll<Transform>().Where(t => t.name == "PileOfNotes" && t.gameObject.scene.IsValid() && t.gameObject.activeSelf).Select(t => t.gameObject).ToArray(); foreach (var g in pile) g.SetActive(false); // it sits exactly where the door goes
            Plugin.Log.Info($"Casino ready to open. origin={Path(origin)} head={Path(head)} colour space={QualitySettings.activeColorSpace} stereo={XRSettings.stereoRenderingMode} physics={Physics.simulationMode} layer={Kit.Layer} fpfc={Fpfc}");
        }
        static string Path(Transform t) { return t.parent == null ? t.name : Path(t.parent) + "/" + t.name; }
        static readonly System.Reflection.FieldInfo channels = HarmonyLib.AccessTools.Field(typeof(SongPreviewPlayer), "_audioSourceControllers"); bool hushed; AudioSource[] menuSound;
        /// <summary>While the casino plays music, the menu's own player is only muted. A menu music mod uses that player too, so it keeps its song, its place and its settings.</summary>
        void Hush()
        {
            bool on = Casino != null && Casino.Music != null && Casino.Music.Active; if (!on && !hushed || music == null || channels == null) return; hushed = on;
            if (menuSound == null) { var l = channels.GetValue(music) as Array; if (l == null) return; menuSound = l.Cast<object>().Where(v => v != null).Select(v => (AudioSource)HarmonyLib.AccessTools.Field(v.GetType(), "audioSource").GetValue(v)).ToArray(); } foreach (var s in menuSound) if (s != null) s.mute = on;
        }
        /// <summary>Where this player's maps are: the game's own folder, and any folder added to SongCore.</summary>
        static System.Collections.Generic.IList<string> MapFolders()
        {
            string game = System.IO.Path.GetFullPath(System.IO.Path.Combine(Application.dataPath, "..")); var l = new System.Collections.Generic.List<string> { System.IO.Path.Combine(Application.dataPath, "CustomLevels") }; string f = System.IO.Path.Combine(game, "UserData", "SongCore", "folders.xml");
            try { if (System.IO.File.Exists(f)) foreach (var e in System.Xml.Linq.XDocument.Load(f).Descendants("folder")) { string p = (string)e.Element("Path"); if (string.IsNullOrWhiteSpace(p) || (string)e.Element("Name") == "Example") continue; p = System.IO.Path.GetFullPath(System.IO.Path.Combine(game, p.Trim())); if (System.IO.Directory.Exists(p) && !l.Contains(p)) l.Add(p); } } catch (Exception e) { Plugin.Log.Debug("SongCore folders: " + e.Message); } return l;
        }
        float nextIdle, lastTick, slept; bool resting;
        /// <summary>The door goes to sleep with the menu while a map runs, and wakes up when the menu is back.</summary>
        void Doze(bool on) { if (Casino == null || resting == on) return; resting = on; slept = Time.unscaledTime; Casino.gameObject.SetActive(!on); }
        public void Tick()
        {
            float clock = Time.unscaledTime; bool back = clock - lastTick > 1; lastTick = clock; if (resting) { if (!back && clock - slept < 5) return; Doze(false); nextIdle = 0; }
            if (Casino != null && !Casino.Inside && !Casino.Moving && !rigSaved && !hushed && clock < nextIdle) { if (Fpfc && Input.GetKeyDown(KeyCode.F8)) Casino.Enter(); return; } nextIdle = clock + 1;
            Hush();
            fly.Hold(Fpfc && Casino != null && (Casino.Inside || Casino.Moving), fpfc); if (Casino != null) { bool here = Casino.Inside || Casino.Moving; if (!here) rigSaved = false; else if (rigSaved && rigFly != Fpfc) { Plugin.Log.Info("Switched between VR and FPFC inside the casino, going back to the menu"); Casino.ForceExit(); } if (Fpfc && Input.GetKeyDown(KeyCode.F8) && !Casino.Moving) { if (Casino.Inside) Casino.Exit(); else Casino.Enter(); } }
            if (Casino == null) { if (failed) return; try { Setup(); } catch (Exception e) { failed = true; Plugin.Log.Error(e); } return; }
            if (Time.unscaledTime > nextColour && !Casino.Inside && !Casino.Moving) { nextColour = Time.unscaledTime + 1; Color a, b; NoteColours(out a, out b); if (a != Mat.Red || b != Mat.Blue) { Plugin.Log.Info("Note colours changed, repainting the casino"); MultiplayerPlus.Forget(); net.Casino = null; UnityEngine.Object.Destroy(Casino.gameObject); Casino = null; return; } }
            if (Casino.Inside) { float see = Casino.InArena ? 130 : 60; if (cam != null && cam.farClipPlane != see) cam.farClipPlane = see; /* the forest is 85 m from corner to corner */ Lasers(!Casino.Bare && !Casino.Moving && !Fpfc); } else Lasers(!Casino.Moving); // the menu's cursor would hang in the open door
            Grips(!(Casino.Inside && (Fpfc || Casino.OwnBody || Casino.InArena && Casino.Blades)));
            if (Bank.News != null) { Casino.Flash(Bank.News); Bank.News = null; }
            if (Time.unscaledTime > nextDaily) { nextDaily = Time.unscaledTime + (Casino.Inside ? 2 : 30); Bank.Daily(); Bank.Save(); }
        }
        /// <summary>Left and right note colours from the colour scheme picked in the game, or the casino's own red and blue when none is.</summary>
        void NoteColours(out Color left, out Color right)
        {
            left = Mat.DefaultRed; right = Mat.DefaultBlue; try { var d = playerData != null ? playerData.playerData : null; var s = d != null ? d.colorSchemesSettings : null; if (s == null || !s.overrideDefaultColors) return; var c = s.GetSelectedColorScheme(); if (c == null) return; left = Glow(c.saberAColor); right = Glow(c.saberBColor); } catch (Exception e) { Plugin.Log.Debug("note colours: " + e.Message); }
        }
        /// <summary>Very dark note colours are lifted a little, or the neon would go out.</summary>
        static Color Glow(Color c) { c.a = 1; float m = c.maxColorComponent; if (m > 1) { c.r /= m; c.g /= m; c.b /= m; } else if (m < .02f) c = new Color(.35f, .35f, .35f); else if (m < .35f) { c.r *= .35f / m; c.g *= .35f / m; c.b *= .35f / m; } c.a = 1; return c; }
        static readonly System.Reflection.FieldInfo[] beams = new[] { "_leftLaserPointer", "_rightLaserPointer", "_leftCursorTransform", "_rightCursorTransform", "_laserPointer", "_cursorTransform" }.Select(n => typeof(VRPointer).GetField(n, Priv)).Where(f => f != null).ToArray(); readonly System.Collections.Generic.List<Renderer> dark = new System.Collections.Generic.List<Renderer>(); float nextBeam;
        /// <summary>Shows or hides the menu's laser and cursor on both hands. Only their drawing is switched, so the menu finds them as it left them.</summary>
        void Lasers(bool show)
        {
            if (show) { if (dark.Count == 0) return; foreach (var r in dark) if (r != null) r.forceRenderingOff = false; dark.Clear(); nextBeam = 0; return; }
            if (Time.unscaledTime < nextBeam) return; nextBeam = Time.unscaledTime + .25f; var p = Pointer(); if (p == null) return;
            foreach (var f in beams) { var c = f.GetValue(p) as Component; if (c == null) continue; foreach (var r in c.GetComponentsInChildren<Renderer>(true)) if (!r.forceRenderingOff) { r.forceRenderingOff = true; dark.Add(r); } }
        }
        readonly System.Collections.Generic.List<Renderer> grips = new System.Collections.Generic.List<Renderer>(); float nextGrip;
        /// <summary>Shows or hides the menu's handles, and what other mods hang on them, so that saber mode shows only the sabers. Looks again now and then, because mods put theirs on late.</summary>
        void Grips(bool show)
        {
            if (show) { if (grips.Count == 0) return; foreach (var r in grips) if (r != null) r.forceRenderingOff = false; grips.Clear(); nextGrip = 0; return; }
            if (Time.unscaledTime < nextGrip) return; nextGrip = Time.unscaledTime + .25f; for (int i = 0; i < 2; i++) foreach (var c in new[] { i == 0 ? left : right, Ctl(i) }) if (c != null) foreach (var r in c.GetComponentsInChildren<Renderer>(true)) if (!r.forceRenderingOff && !r.transform.IsChildOf(Casino.transform) && r.GetComponentInParent<VRLaserPointer>() == null /* aims at the buttons, and has its own switch */) { r.forceRenderingOff = true; grips.Add(r); }
        }
        void Inside(bool on)
        {   // the menu is 400 m away, so a short far plane removes it from rendering without touching its state
            if (on) { far = cam.farClipPlane; cam.farClipPlane = 60; } else { cam.farClipPlane = far; Lasers(true); Grips(true); }
            if (music != null) try { if (on) music.FadeOut(1); else music.CrossfadeToDefault(); } catch (Exception e) { Plugin.Log.Debug("menu music: " + e.Message); } Bank.Save();
        }
        void Transition(GameScenesManager.SceneTransitionType type, float duration) { if (Casino != null) { Casino.ForceExit(); Casino.Music.Stop(); Hush(); } Lasers(true); Grips(true); net.Pause(); Bank.Save(); Doze(true); }
        public void Dispose() { scenes.transitionDidStartEvent -= Transition; try { if (BSMLSettings.Instance != null) BSMLSettings.Instance.RemoveSettingsMenu(menu); } catch (Exception) { } if (Casino != null) { Casino.ForceExit(); Hush(); UnityEngine.Object.Destroy(Casino.gameObject); } foreach (var g in pile) if (g != null) g.SetActive(true); foreach (var t in palm) if (t != null) UnityEngine.Object.Destroy(t.gameObject); if (runAction != null) runAction.Dispose(); Bank.Save(); }

        // ---- ICasinoHost
        bool Fpfc { get { return fpfc != null && fpfc.Enabled; } }
        public Transform Head { get { return head; } }
        const System.Reflection.BindingFlags Priv = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
        static readonly System.Reflection.FieldInfo[] ptrHands = { typeof(VRPointer).GetField("_leftVRController", Priv), typeof(VRPointer).GetField("_rightVRController", Priv) }; static readonly System.Reflection.FieldInfo ptrData = typeof(VRPointer).GetField("_currentPointerData", Priv);
#if NEWGAME
        static readonly System.Reflection.FieldInfo ptrOf = typeof(VRInputModule).GetField("_vrPointer", Priv); VRPointer Pointer() { return input != null && ptrOf != null ? ptrOf.GetValue(input) as VRPointer : null; }
#else
        VRPointer Pointer() { return input != null ? input.vrPointer : null; }
#endif
        VRController Ctl(int i)
        {   // normally the menu's own controllers; if a mod has swapped those out, whatever the menu laser is using
            var c = i == 0 ? left : right; if (c != null && c.active) return c; var p = Pointer(); if (p == null || ptrHands[i] == null) return null; c = ptrHands[i].GetValue(p) as VRController; return c != null && c.active ? c : null;
        }
        public Transform Hand(int i) { if (Fpfc) return i == 1 ? head : null; var c = Ctl(i); if (c == null) return null; return c.viewAnchorTransform != null ? c.viewAnchorTransform : c.transform; }
        static readonly System.Reflection.FieldInfo helperOf = typeof(VRController).GetField("_vrPlatformHelper", Priv); readonly Transform[] palm = new Transform[2];
#if NEWGAME
        static int Index(VRController c) { return c.nodeIndex; }
#else
        static int Index(VRController c) { return c.nodeIdx; }
#endif
        /// <summary>
        /// The hand as the headset sees it, turned the way the game does for this kind of controller before anybody's settings. The game's controller settings and mods like
        /// EasyOffset change the controller object, so this asks the headset instead of the controller.
        /// </summary>
        public Transform Palm(int i)
        {
            var c = Fpfc ? null : Ctl(i); var h = c != null && helperOf != null ? helperOf.GetValue(c) as IVRPlatformHelper : null; if (h == null) return Hand(i); Vector3 p; Quaternion q; if (!h.GetNodePose(c.node, Index(c), out p, out q)) return palm[i] != null ? palm[i] : Hand(i);
            Pose o; if (!h.TryGetPoseOffsetForNode(c.node, out o)) o = Pose.identity; if (c.node == UnityEngine.XR.XRNode.LeftHand) o = new Pose(new Vector3(-o.position.x, o.position.y, o.position.z), new Quaternion(o.rotation.x, -o.rotation.y, -o.rotation.z, o.rotation.w)); // the game keeps it for the right hand
            var up = c.transform.parent; if (palm[i] == null) palm[i] = new GameObject("BeatGamesCasino palm").transform; if (palm[i].parent != up) palm[i].SetParent(up, false); palm[i].localPosition = p + q * o.position; palm[i].localRotation = q * o.rotation; return palm[i];
        }
        public bool Trigger(int i) { if (Fpfc) return i == 1 && Input.GetMouseButton(0); var c = Ctl(i); return c != null && c.triggerValue > .7f; }
        public Vector2 Stick(int i) { if (Fpfc) return i != 0 ? Vector2.zero : new Vector2(Keys(KeyCode.D, KeyCode.RightArrow) - Keys(KeyCode.A, KeyCode.LeftArrow), Keys(KeyCode.W, KeyCode.UpArrow) - Keys(KeyCode.S, KeyCode.DownArrow)); var c = Ctl(i); return c != null ? c.thumbstick : Vector2.zero; }
        static int Keys(KeyCode a, KeyCode b) { return Input.GetKey(a) || Input.GetKey(b) ? 1 : 0; }
        /// <summary>Played with a mouse, without a headset.</summary>
        public bool Mouse { get { return Fpfc; } }
        public int Emote { get { if (Fpfc) for (int i = 1; i <= Casino.Emotes; i++) if (Input.GetKeyDown(KeyCode.Alpha0 + i) || Input.GetKeyDown(KeyCode.Keypad0 + i)) return i; return 0; } }
        bool hidHead;
        public void HideHead(bool on) { const int bit = 1 << Casino.ThirdPerson; if (cam == null) return; if (on) { if ((cam.cullingMask & bit) != 0) { cam.cullingMask &= ~bit; hidHead = true; } } else if (hidHead) { cam.cullingMask |= bit; hidHead = false; } }
        public bool Swap { get { return Fpfc && Input.GetKeyDown(KeyCode.Space); } }
        public bool Slap { get { return Fpfc && (Input.GetMouseButtonDown(1) || Input.GetKeyDown(KeyCode.E)); } }
        public bool Watches(Camera c) { return Fpfc && cam2.Shows(c); }
        /// <summary>The same button that pauses a map, or Esc or P without a headset.</summary>
        public bool Pause { get { return Fpfc ? Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.P) : vr.GetMenuButtonDown(); } }
        /// <summary>Left stick pressed in. Asked for in two ways, because headsets and runtimes report it differently.</summary>
        public bool Run
        {
            get
            {
                if (Fpfc) return Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift); bool on = false; var d = InputDevices.GetDeviceAtXRNode(XRNode.LeftHand); if (d.isValid) d.TryGetFeatureValue(CommonUsages.primary2DAxisClick, out on);
                if (!on) { if (runAction == null) { runAction = new UnityEngine.InputSystem.InputAction("casino run", UnityEngine.InputSystem.InputActionType.Button); foreach (var c in new[] { "thumbstickClicked", "primary2DAxisClick", "joystickClicked", "thumbstickPressed" }) UnityEngine.InputSystem.InputActionSetupExtensions.AddBinding(runAction, "<XRController>{LeftHand}/" + c); runAction.Enable(); } on = runAction.ReadValue<float>() > .5f; }
                if (on && !runSeen) { runSeen = true; Plugin.Log.Info("Sprint button works"); } return on;
            }
        }
        public void Buzz(int i, float strength, float seconds) { if (!Fpfc) vr.TriggerHapticPulse(i == 0 ? XRNode.LeftHand : XRNode.RightHand, seconds, strength, .5f); }
        readonly Cam2Follow cam2 = new Cam2Follow(); Transform Space { get { return head.parent != null ? head.parent : origin; } }
        // In FPFC the camera itself moves instead of the play space, because Camera2 looks only at the camera's place within that space.
        readonly FlyCam fly = new FlyCam(); bool rigSaved, rigFly;
        public void MoveRig(Vector3 d) { if (rigFly) { cam2.Shift(fly.Move(d)); return; } origin.position += d; cam2.Moved(Space); }
        public void TurnRig(float d) { if (rigFly) { fly.Turn(d); return; } origin.RotateAround(head.position, Vector3.up, d); cam2.Moved(Space); }
        public void SaveRig()
        {
            rigSaved = true; rigFly = Fpfc && fly.Save(head); if (!rigFly) { rigPos = origin.localPosition; rigRot = origin.localRotation; } cam2.Begin(Space);
            if (rigFly) { cam2.Shift(fly.Move(Vector3.up * (origin.position.y + 1.65f - head.position.y))); Plugin.Log.Info("FPFC: WASD walks, Shift runs, left mouse button clicks, right mouse button or E daps, 1 to 9 are emotes, Esc or P opens the menu, F8 goes in and out"); }
        }
        public void RestoreRig() { if (rigFly) { cam2.Shift(fly.Restore()); return; } origin.localPosition = rigPos; origin.localRotation = rigRot; cam2.End(Space); }
        public bool Blocked(int i, Transform hand, float distance)
        {   // only a real, clickable menu item that is on this laser and nearer than the target counts; backdrops and leftovers do not
            var p = Pointer(); if (p == null || ptrData == null || Fpfc || p.lastSelectedVrController != Ctl(i)) return false; var d = ptrData.GetValue(p) as PointerEventData; if (d == null) return false; var r = d.pointerCurrentRaycast; var g = r.gameObject; if (g == null || !g.activeInHierarchy) return false;
            var h = ExecuteEvents.GetEventHandler<IPointerClickHandler>(g); Vector3 to = r.worldPosition - hand.position; bool block = h != null && to.magnitude < distance - .05f && Vector3.Angle(hand.forward, to) < 8;
            Trace((block ? "Click left to a menu item in front of the door: " : "Ignoring menu item under the laser: ") + Path(g.transform) + " at " + to.magnitude.ToString("0.0") + " m, door at " + distance.ToString("0.0") + " m"); return block;
        }
        public void Trace(string s) { Plugin.Log.Info(s); }
        public float Volume { get { return settings != null ? Mathf.Clamp01(settings.settings.audio.volume) : 1; } }
        public void Log(string s) { Plugin.Log.Error(s); }

        class Menu
        {
            static CasinoSettings S { get { return Plugin.Settings; } }
            [UIValue("drain")] bool Drain { get => S.DrainSpin; set => S.DrainSpin = value; }
            [UIValue("walk")] bool Walk { get => S.WalkAnimation; set => S.WalkAnimation = value; }
            [UIValue("bob")] bool ViewBob { get => S.ViewBobbing; set => S.ViewBobbing = value; } [UIValue("cross")] bool Cross { get => S.Crosshair; set => S.Crosshair = value; } [UIValue("bodyd")] bool BodyD { get => S.DesktopBody; set => S.DesktopBody = value; } [UIValue("bodyv")] bool BodyV { get => S.HeadsetBody; set => S.HeadsetBody = value; }
            [UIValue("snap")] bool Snap { get => S.SnapTurn; set => S.SnapTurn = value; }
            [UIValue("richlight")] bool RichLight { get => S.RichLight; set => S.RichLight = value; }
            [UIValue("shadows")] bool Shadows { get => S.Shadows; set => S.Shadows = value; } [UIValue("deep")] bool Deep { get => S.DeepLight; set => S.DeepLight = value; } [UIValue("beams")] bool Beams { get => S.LightBeams; set => S.LightBeams = value; } [UIValue("fog")] bool Fog { get => S.Fog; set => S.Fog = value; } [UIValue("extras")] bool Extras { get => S.BeatSaberExtras; set => S.BeatSaberExtras = value; } [UIValue("partyview")] bool PartyView { get => S.PartyView; set => S.PartyView = value; }
            [UIValue("music")] bool Music { get => S.Music; set => S.Music = value; } [UIValue("musicvolume")] float MusicVolume { get => S.MusicVolume; set => S.MusicVolume = value; } [UIValue("shuffle")] bool Shuffle { get => S.MusicShuffle; set => S.MusicShuffle = value; }
            [UIValue("vignette")] bool Vignette { get => S.Vignette; set => S.Vignette = value; }
            [UIValue("turn")] float Turn { get => S.TurnSpeed; set => S.TurnSpeed = value; } [UIAction("degrees")] string Degrees(float v) { return v.ToString("0") + "°/s"; }
            [UIValue("speed")] float Speed { get => S.MoveSpeed; set => S.MoveSpeed = value; }
            [UIValue("ambience")] float Ambience { get => S.AmbienceVolume; set => S.AmbienceVolume = value; }
            [UIValue("effects")] float Effects { get => S.EffectsVolume; set => S.EffectsVolume = value; }
            [UIValue("run")] bool Run { get => S.AutoRun; set => S.AutoRun = value; } [UIValue("avatars")] bool Avatars { get => S.BeatAvatars; set => S.BeatAvatars = value; } [UIValue("discord")] bool Discord { get => S.Discord; set => S.Discord = value; }
            [UIValue("global")] bool Global { get => S.GlobalBoard; set => S.GlobalBoard = value; }
            [UIValue("voice")] bool VoiceOn { get => S.Voice; set => S.Voice = value; } [UIValue("micmuted")] bool MicMuted { get => S.MicMuted; set => S.MicMuted = value; } [UIValue("voicevolume")] float VoiceVolume { get => S.VoiceVolume; set => S.VoiceVolume = value; } [UIAction("percent")] string Percent(float v) { return Mathf.RoundToInt(v * 100) + "%"; }
            [UIValue("mics")] readonly System.Collections.Generic.List<object> mics = Voice.Mics().Select(v => (object)v).ToList(); [UIValue("mic")] object Mic { get => mics.Contains(S.Microphone) ? S.Microphone : Voice.Default; set => S.Microphone = value as string; }
            [UIValue("outputs")] readonly System.Collections.Generic.List<object> outputs = Voice.Outputs().Select(v => (object)v).ToList(); [UIValue("output")] object Output { get => outputs.Contains(S.VoiceOutput) ? S.VoiceOutput : Voice.Default; set => S.VoiceOutput = value as string; }
            [UIValue("limits")] readonly System.Collections.Generic.List<object> limits = Limits.All.Select(v => (object)Limits.Name(v)).ToList(); [UIValue("limit")] object Limit { get { var w = Bank.Wallet; return Limits.Name(Limits.All.OrderBy(x => Math.Abs(x - (w.NextLimit >= 0 ? w.NextLimit : w.Limit))).First()); } set { int i = limits.IndexOf(value); if (i >= 0) { Bank.Wallet.SetLimit(Limits.All[i]); Bank.Save(); } } }
            [UIValue("colors")] readonly System.Collections.Generic.List<object> colors = NotesColors.All.Select(v => (object)v).ToList(); [UIValue("color")] object CounterColor { get => S.CounterColor; set => S.CounterColor = value as string; }
            [UIValue("custom")] Color Custom { get { Color c; return ColorUtility.TryParseHtmlString(S.CounterCustom, out c) ? c : Color.white; } set => S.CounterCustom = "#" + ColorUtility.ToHtmlStringRGB(value); }
            [UIValue("showmods")] bool ShowMods { get => S.CounterModifiers; set => S.CounterModifiers = value; } [UIValue("showcombo")] bool ShowCombo { get => S.CounterCombo; set => S.CounterCombo = value; }
            [UIValue("open")] bool Open { get => S.OpenLobby; set => S.OpenLobby = value; }
            [UIValue("multiplayer")] bool Multi { get => S.Multiplayer; set => S.Multiplayer = value; }
        }
    }
}
