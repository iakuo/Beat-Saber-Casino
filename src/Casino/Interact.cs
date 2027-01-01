using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace BeatGamesCasino
{
    /// <summary>What the casino needs from whatever is running it (the game, or the editor preview).</summary>
    public interface ICasinoHost
    {
        Transform Head { get; }
        Transform Hand(int i);            // 0 left, 1 right
        Transform Palm(int i);            // the same hand as it is really held, without the player's own controller settings
        bool Trigger(int i);
        Vector2 Stick(int i);
        bool Mouse { get; }               // played with a mouse, so the head is the only hand
        int Emote { get; }                // the key of an emote that went down this frame, 1 to 9, only with a mouse
        void HideHead(bool on);           // whether the player's own eyes skip what is only meant for third person cameras
        bool Swap { get; }                // the key that swaps the saber colour went down this frame, only with a mouse
        bool Slap { get; }                // the key for a dap went down this frame, only with a mouse
        bool Watches(Camera c);           // a first person camera of another mod that covers the screen, only with a mouse
        bool Pause { get; }               // the pause button went down this frame
        bool Run { get; }                 // sprint button held
        void Buzz(int i, float strength, float seconds);
        void MoveRig(Vector3 worldDelta);
        void TurnRig(float degrees);      // about the head
        void SaveRig(); void RestoreRig(); // the menu standing position
        bool Blocked(int i, Transform hand, float distance); // a menu button sits between this hand and what it points at
        void Trace(string s);             // why a click did or did not land
        float Volume { get; }
        void Log(string s);
    }

    public class CasinoSettings
    {
        public virtual bool WalkAnimation { get; set; } = true;
        public virtual bool DrainSpin { get; set; } = true; // apart from the walk-in: skipping the walk does not mean skipping the ride
        public virtual bool SnapTurn { get; set; } = true;
        public virtual bool Vignette { get; set; } = true; public virtual bool ViewBobbing { get; set; } = true; public virtual bool Crosshair { get; set; } = true; public virtual bool DesktopBody { get; set; } = true; public virtual bool HeadsetBody { get; set; } = false; // only without a headset
        public virtual bool RichLight { get; set; } = true;
        public virtual bool Shadows { get; set; } = false; public virtual bool DeepLight { get; set; } = false; public virtual bool LightBeams { get; set; } = false; public virtual bool Fog { get; set; } = false; public virtual bool BeatSaberExtras { get; set; } = false; // the graphics options, for people with power to spare
        public virtual bool PartyView { get; set; } = true; // the restroom's party items may bend the picture
        public virtual bool Music { get; set; } = true; public virtual float MusicVolume { get; set; } = .1f; public virtual bool MusicQuiet { get; set; } = false; /* the old default of 35% was turned down once */ public virtual bool MusicShuffle { get; set; } = true;
        public virtual float MoveSpeed { get; set; } = 2.2f; public virtual bool MonkeFound { get; set; } = false; public virtual bool Monke { get; set; } = false; public virtual float MonkeHeight { get; set; } = .55f; // arm movement, hidden until its button was pressed three times
        public virtual bool AutoRun { get; set; } = false;
        public virtual bool Voice { get; set; } = false; public virtual bool MicMuted { get; set; } = false; public virtual string Microphone { get; set; } = "Default"; public virtual string VoiceOutput { get; set; } = "Default"; public virtual float VoiceVolume { get; set; } = 1; // off until asked for: strangers in the open lobby could hear you
        public virtual bool GlobalBoard { get; set; } = false; public virtual bool GlobalListed { get; set; } = false; public virtual bool GlobalAsked { get; set; } = false; // switched on once for everybody, by GlobalClient.Join
        public virtual bool BeatAvatars { get; set; } = true; public virtual bool Suit { get; set; } = false; public virtual bool FridgeFound { get; set; } = false; public virtual bool Fridge { get; set; } = false; /* whether it follows */ public virtual string MonkeSaber { get; set; } = ""; /* a file in CustomSabers, "neon", or nothing for the one from Saber Factory */ // the casino-only outfit
        public virtual bool Discord { get; set; } = true;
        public virtual string CounterColor { get; set; } = "Casino gold"; public virtual string CounterCustom { get; set; } = "#FFC759"; public virtual bool CounterModifiers { get; set; } = true; public virtual bool CounterCombo { get; set; } = true;
        public virtual float TurnSpeed { get; set; } = 110; // smooth turning, degrees a second
        public virtual float AmbienceVolume { get; set; } = .6f;
        public virtual float EffectsVolume { get; set; } = .8f;
        public virtual bool Multiplayer { get; set; } = true;
        public virtual bool OpenLobby { get; set; } = true; // public: strangers can join. Leaving it is one press on the Most Bloqs board
    }

    /// <summary>Anything a laser can click. The point is in this transform's local space.</summary>
    public class Hit : MonoBehaviour
    {
        public Action<Vector3> Click; public Action<bool, Vector3> Hover; public bool Live = true, Dead; Station owner; bool looked; public Station Owner { get { if (!looked) { looked = true; owner = GetComponentInParent<Station>(true); } return owner; } }
        public static Hit On(GameObject g, Vector3 centre, Vector3 size, Action<Vector3> click) { var c = g.AddComponent<BoxCollider>(); c.isTrigger = true; c.center = centre; c.size = size; var h = g.AddComponent<Hit>(); h.Click = click; return h; }
    }

    public class Btn : MonoBehaviour
    {
        public TextMeshPro Label; Hit hit; Renderer rend; Transform cap; Color col; bool hover, on = true, lit; float push; Action act;
        static readonly Dictionary<Vector2, Mesh> meshes = new Dictionary<Vector2, Mesh>();
        public static Btn Make(Transform parent, string s, Vector3 pos, float w, float h, Color col, Action act, float text = 0)
        {
            var g = Kit.Node(parent, "btn " + s, pos); var b = g.AddComponent<Btn>(); b.col = col; b.act = act; Mesh m; var key = new Vector2(w, h);
            if (!meshes.TryGetValue(key, out m) || m == null) { m = new MB { K = new Mat(Color.white, .8f) }.Box(0, 0, 0, w, h, .022f, .007f).Build("btn"); m.hideFlags = HideFlags.DontUnloadUnusedAsset; meshes[key] = m; }
            var c = Kit.Go(g.transform, "cap", m, Kit.Solid); b.cap = c.transform; b.rend = c.GetComponent<Renderer>();
            b.Label = Kit.Text(c.transform, s, new Vector3(0, 0, -.0125f), text > 0 ? text : Mathf.Min(h * .42f, w * 1.35f / Mathf.Max(3, s.Length)), Color.white, w * .95f);
            b.hit = Hit.On(g, new Vector3(0, 0, -.005f), new Vector3(w + .008f, h + .008f, .04f), _ => b.Press()); b.hit.Hover = (o, p) => { b.hover = o; b.Paint(); }; b.Paint(); return b;
        }
        void Press() { if (!on) return; push = 1; Casino.I.Sfx.Play("click", transform.position, .5f); if (act != null) act(); }
        public bool On { get { return on; } set { if (on == value) return; on = value; hit.Live = value; Paint(); } }
        public bool IsLit { get { return lit; } } public bool Lit { set { if (lit == value) return; lit = value; Paint(); } }
        public string Text { set { if (Label.text != value) Label.text = value; } }
        /// <summary>Gives a copy of this button the look it has for someone else.</summary>
        public void PaintLike(Renderer r, TextMeshPro t, bool isOn, bool isLit) { Kit.Tint(r, isOn ? col * (isLit ? .9f : .55f) : new Color(.09f, .09f, .12f), isOn ? isLit ? .7f : .22f : 0); t.color = isOn ? Color.white : new Color(1, 1, 1, .28f); }
        void Paint() { Kit.Tint(rend, on ? col * (hover ? 1f : lit ? .9f : .55f) : new Color(.09f, .09f, .12f), on ? hover ? .75f : lit ? .7f : .22f : 0); Label.color = on ? Color.white : new Color(1, 1, 1, .28f); }
        void Update() { if (push <= 0) return; push = Mathf.Max(0, push - Time.deltaTime * 6); cap.localPosition = new Vector3(0, 0, Mathf.Sin(push * Mathf.PI) * .012f); }
        void OnDisable() { hover = false; push = 0; if (cap != null) { cap.localPosition = Vector3.zero; Paint(); } }
    }

    /// <summary>A loose physics object the player can pick up and throw.</summary>
    public class Grab : MonoBehaviour
    {
        public Rigidbody Body; public Action<Vector3> Thrown; public string HitSound = "chip3"; public bool Live = true; Vector3 home; Quaternion homeRot; float lastHit; public bool Held;
        public static Grab On(GameObject g, float mass, string sound) { var b = g.AddComponent<Rigidbody>(); b.mass = mass; b.maxAngularVelocity = 40; b.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic; b.sleepThreshold = .01f; var r = g.AddComponent<Grab>(); r.Body = b; r.HitSound = sound; r.SetHome(); return r; }
        public void SetHome() { home = transform.localPosition; homeRot = transform.localRotation; }
        public void GoHome() { Held = false; Body.isKinematic = false; Body.velocity = Body.angularVelocity = Vector3.zero; transform.localPosition = home; transform.localRotation = homeRot; }
        void OnCollisionEnter(Collision c) { float s = c.relativeVelocity.magnitude; if (s < .35f || Time.time - lastHit < .06f) return; lastHit = Time.time; Casino.I.Sfx.Play(HitSound, transform.position, Mathf.Clamp01(s * .25f), UnityEngine.Random.Range(.92f, 1.1f)); }
        void Update() { if (!Held && transform.position.y < Casino.I.transform.position.y - 2) GoHome(); }
    }

    /// <summary>Lasers, clicking, grabbing and throwing for both hands.</summary>
    public class Pointer
    {
        class H { public bool down; public Hit over; public Transform dot; public Grab held; public Vector3 grabPos; public Quaternion grabRot; public readonly Vector3[] p = new Vector3[6]; public readonly float[] t = new float[6]; public int n; }
        readonly H[] hs = { new H(), new H() }; readonly ICasinoHost host; static readonly RaycastHit[] buf = new RaycastHit[96]; readonly Transform root;
        public Pointer(ICasinoHost host, Transform root)
        {
            this.host = host; this.root = root; foreach (var h in hs) { h.dot = new MB { K = Mat.NeonW }.Sphere(Vector3.zero, .006f, 8).Go(root, "cursor").transform; h.dot.gameObject.SetActive(false); }
        }
        public static bool Cast(Ray r, float max, out Hit hit, out Grab grab, out RaycastHit info, Transform root)
        {
            hit = null; grab = null; info = default(RaycastHit); int n = Physics.RaycastNonAlloc(r, buf, max, 1 << Kit.Layer, QueryTriggerInteraction.Collide); float solid = max, best = max;
            for (int i = 0; i < n; i++) { var c = buf[i].collider; if (!c.transform.IsChildOf(root)) continue; if (!c.isTrigger && c.attachedRigidbody == null && buf[i].distance < solid) solid = buf[i].distance; }
            for (int i = 0; i < n; i++)
            {
                var c = buf[i].collider; if (buf[i].distance > solid + .25f || buf[i].distance >= best || !c.transform.IsChildOf(root)) continue;
                Hit h; Grab g; c.TryGetComponent(out h); c.TryGetComponent(out g); if (h != null && h.Live) { hit = h; grab = null; } else if (g != null && g.Live) { grab = g; hit = null; } else continue;
                best = buf[i].distance; info = buf[i];
            }
            return hit != null || grab != null;
        }
        /// <summary>This hand is on a button or holds something.</summary>
        public bool Busy(int i) { return hs[i].over != null || hs[i].held != null; }
        /// <summary>The mouse points at something to pick up.</summary>
        public bool Near { get; private set; }
        public void Tick()
        {
            Near = false; for (int i = 0; i < 2; i++)
            {
                var h = hs[i]; var hand = host.Hand(i); if (hand == null) continue; // the hand model may be hidden by saber mods, so its visibility does not matter
                bool d = host.Trigger(i); bool edge = d && !h.down, up = !d && h.down; h.down = d; h.p[h.n % 6] = host.Mouse && h.held != null ? hand.TransformPoint(h.grabPos) : hand.position; h.t[h.n++ % 6] = Time.time;
                if (h.held != null)
                {
                    h.held.Body.MovePosition(hand.TransformPoint(h.grabPos)); h.held.Body.MoveRotation(hand.rotation * h.grabRot); h.held.transform.SetPositionAndRotation(hand.TransformPoint(h.grabPos), hand.rotation * h.grabRot);
                    if (up || !h.held.Held) Release(h); h.dot.gameObject.SetActive(false); continue;
                }
                Hit hit; Grab g; RaycastHit info; bool bare = Casino.I != null && Casino.I.Bare, any = Cast(new Ray(hand.position, hand.forward), bare ? 2.5f : 7, out hit, out g, out info, root); if (hit != null && hit.Dead) { hit = null; any = false; } var game = hit != null ? hit.Owner : null; if (game != null && game.Locked) { if (edge) { Casino.I.Sfx.Play("denied", info.point, .4f); host.Buzz(i, .3f, .05f); } hit = null; any = false; } // someone else is using it
                if (edge && Casino.I != null && !Casino.I.Inside)
                {
                    if (any && host.Blocked(i, hand, info.distance)) edge = false; else if (any) host.Trace("Door clicked");
                    else { Vector3 to = Casino.I.MenuDoor.transform.position + Vector3.up * 1.3f - hand.position; float off = Vector3.Angle(hand.forward, to); if (off < 40) host.Trace("Trigger pulled near the door but not on it: " + off.ToString("0") + " degrees off, " + to.magnitude.ToString("0.0") + " m away, hand " + i + " at " + hand.position); }
                }
                Near |= g != null; h.dot.gameObject.SetActive(any && !bare && !(host.Mouse && Casino.I != null && Casino.I.Inside)); /* a crosshair does that there */ if (any) { h.dot.position = info.point; h.dot.localScale = Vector3.one * Mathf.Clamp(info.distance * .6f, .2f, 1.6f); }
                if (h.over != hit) { if (h.over != null && h.over.Hover != null) h.over.Hover(false, Vector3.zero); h.over = hit; if (hit != null) host.Buzz(i, .25f, .02f); }
                if (hit != null && hit.Hover != null) hit.Hover(true, hit.transform.InverseTransformPoint(info.point));
                if (!edge) continue;
                if (hit != null) { host.Buzz(i, .7f, .04f); if (game != null) game.Pressed(); if (hit.Click != null) hit.Click(hit.transform.InverseTransformPoint(info.point)); }
                else if (g != null) { host.Buzz(i, .6f, .05f); h.held = g; g.Held = true; g.Body.isKinematic = true; h.grabRot = Quaternion.Inverse(hand.rotation) * g.transform.rotation; float r = Mathf.Min(info.distance, host.Mouse ? .6f : .12f); h.grabPos = new Vector3(0, 0, r); }
            }
        }
        void Release(H h)
        {
            var g = h.held; h.held = null; if (g == null) return; bool was = g.Held; g.Held = false; if (!was) return; int a = (h.n - 1) % 6, b = h.n % 6; float dt = Mathf.Max(.01f, h.t[a] - h.t[b]); Vector3 v = Vector3.ClampMagnitude((h.p[a] - h.p[b]) / dt * 1.25f, 9); if (host.Mouse) { var t = host.Head; v = Vector3.ClampMagnitude(v * .5f + t.forward * 3.2f + Vector3.up * .8f, 7); }
            v *= Casino.I.ThrowPower; g.Body.isKinematic = false; g.Body.velocity = v; g.Body.angularVelocity = UnityEngine.Random.insideUnitSphere * (4 + v.magnitude * 6); if (g.Thrown != null) g.Thrown(v);
        }
        public void Reset() { foreach (var h in hs) { if (h.held != null) { h.held.Held = false; h.held.GoHome(); h.held = null; } if (h.over != null && h.over.Hover != null) h.over.Hover(false, Vector3.zero); h.over = null; h.down = true; h.dot.gameObject.SetActive(false); } }
    }

    public class Sound
    {
        readonly AudioSource[] pool = new AudioSource[18]; int next; readonly CasinoSettings set; readonly ICasinoHost host; readonly AudioSource amb; public float AmbFade;
        public Sound(Transform root, CasinoSettings s, ICasinoHost h)
        {
            set = s; host = h; for (int i = 0; i < pool.Length; i++) { pool[i] = Src(root, 1); } for (int i = 0; i < far.Length; i++) { far[i] = Src(root, .85f); far[i].maxDistance = 26; far[i].priority = 200; far[i].gameObject.AddComponent<AudioLowPassFilter>().cutoffFrequency = 3000; } amb = Src(root, 0); amb.clip = Kit.Sound("ambience"); amb.loop = true; amb.priority = 10;
        }
        readonly AudioSource[] far = new AudioSource[4]; int farNext;
        /// <summary>A quiet sound from across the room, with the brightness that distance takes away. Follows the ambience volume.</summary>
        public void Far(string n, Vector3 pos, float vol) { var clip = Kit.Sound(n); if (clip == null || set.AmbienceVolume <= 0) return; var s = far[farNext = (farNext + 1) % far.Length]; if (s.isPlaying) return; s.transform.position = pos; s.clip = clip; s.volume = vol * Mathf.Min(1, set.AmbienceVolume * 1.6f) * host.Volume; s.pitch = UnityEngine.Random.Range(.96f, 1.04f); s.Play(); }
        static float[][] flaps;
        /// <summary>A wheel's flapper, as one sound with every click exactly when its pin passes. Times are in seconds from now. Mixed off the main thread.</summary>
        public System.Collections.IEnumerator Clicks(List<float> at, float length, Vector3 pos, float vol, Action<AudioSource> got)
        {
            float t0 = Time.time; if (flaps == null) { var l = new List<float[]>(); for (int i = 1; i < 5; i++) { var c = Kit.Sound("flap" + i); if (c == null) yield break; var f = new float[c.samples * c.channels]; if (!c.GetData(f, 0)) yield break; if (c.channels > 1) { var m = new float[c.samples]; for (int k = 0; k < m.Length; k++) m[k] = f[k * c.channels]; f = m; } l.Add(f); } flaps = l.ToArray(); }
            const int Hz = 44100; int seed = UnityEngine.Random.Range(0, 100000); var job = System.Threading.Tasks.Task.Run(() =>
            {
                var o = new float[(int)((length + .2f) * Hz)]; var r = new System.Random(seed); for (int i = 0; i < at.Count; i++) { float gap = i > 0 ? at[i] - at[i - 1] : .02f, g = Mathf.Lerp(.42f, .85f, Mathf.Clamp01(gap / .22f)) * (.86f + .14f * (float)r.NextDouble()); var f = flaps[r.Next(flaps.Length)]; int n0 = (int)(at[i] * Hz), n = Math.Min(f.Length, o.Length - n0); if (n0 < 0) continue; for (int k = 0; k < n; k++) o[n0 + k] += f[k] * g; } for (int k = 0; k < o.Length; k++) { float v = o[k]; if (v > 1) o[k] = 1; else if (v < -1) o[k] = -1; } return o;
            });
            while (!job.IsCompleted) yield return null; if (job.IsFaulted) yield break; var clip = AudioClip.Create("wheel", job.Result.Length, 1, Hz, false); clip.SetData(job.Result, 0); UnityEngine.Object.Destroy(clip, length + 2); got(PlayClip(clip, pos, vol, Mathf.Min(Time.time - t0, .3f)));
        }
        static bool Vary(string n) { return n.StartsWith("chip") || n.StartsWith("card") || n.StartsWith("coin") || n.StartsWith("dice") || n == "click" || n == "stack" || n.StartsWith("slot_stop") || n == "slot_lever" || n == "shuffle"; }
        static AudioSource Src(Transform root, float blend) { var a = Kit.Node(root, "audio").AddComponent<AudioSource>(); a.playOnAwake = false; a.spatialBlend = blend; a.minDistance = 1; a.maxDistance = 16; a.rolloffMode = AudioRolloffMode.Linear; a.dopplerLevel = 0; return a; }
        public AudioSource Play(string n, Vector3 pos, float vol = 1, float pitch = 1, bool loop = false)
        {
            var clip = Kit.Sound(n); var s = clip == null ? null : PlayClip(clip, pos, vol, 0, pitch == 1 && Vary(n) ? UnityEngine.Random.Range(.95f, 1.06f) : pitch, loop); return s;
        }
        AudioSource PlayClip(AudioClip clip, Vector3 pos, float vol, float from, float pitch = 1, bool loop = false)
        {
            AudioSource s = null;
            for (int i = 0; i < pool.Length && s == null; i++) { var c = pool[next = (next + 1) % pool.Length]; if (!c.isPlaying) s = c; } if (s == null) return null;
            s.transform.position = pos; s.clip = clip; s.volume = vol * set.EffectsVolume * host.Volume; s.pitch = pitch; s.loop = loop; s.timeSamples = 0; s.Play(); if (from > 0) s.time = from; return s;
        }
        public static void Stop(ref AudioSource s) { if (s != null) { s.loop = false; s.Stop(); } s = null; }
        public void StopAll() { foreach (var s in pool) if (s != null) { s.loop = false; s.Stop(); } foreach (var s in far) if (s != null) s.Stop(); }
        /// <summary>The loop of the place you are in. A new place fades the old loop out first. An empty name is silence.</summary>
        public void Tick(bool inside, string loop = "ambience")
        {
            if (inside && loop != playing) { if (AmbFade <= 0 || amb.clip == null) { amb.Stop(); playing = loop; amb.clip = loop == "" ? null : Kit.Sound(loop); AmbFade = 0; } else inside = false; }
            AmbFade = Mathf.MoveTowards(AmbFade, inside ? 1 : 0, Time.deltaTime * .8f); if (amb.clip == null) return; amb.volume = AmbFade * set.AmbienceVolume * host.Volume; if (AmbFade > 0 && !amb.isPlaying) amb.Play(); else if (AmbFade <= 0 && amb.isPlaying) amb.Stop();
        }
        string playing = "ambience"; /// <summary>What is heard now, for the checks.</summary>
        public string Loop { get { return amb.isPlaying && amb.clip != null ? amb.clip.name : ""; } }
    }
}
