using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using BeatGamesCasino.Logic;
using TMPro;
using UnityEngine;

namespace BeatGamesCasino
{
    /// <summary>A player's pose, in casino space so everyone agrees where the tables are.</summary>
    public struct AvatarState { public bool Inside; public Vector3 H, L, R; public Quaternion Hr, Lr, Rr; public int Station; public System.Numerics.BigInteger Balance; public int Seat, Key, Drinks, Toss; public bool Look; public Color32 A, B; } // Seat is 1 to 4 at a table, 0 for none. A and B are the note colours, if Look
    /// <summary>A full avatar drawn by the game, standing in for the simple casino figure.</summary>
    public interface IBody { bool Ready { get; } void Pose(Vector3 h, Quaternion hr, Vector3 l, Quaternion lr, Vector3 r, Quaternion rr); void Show(bool on); void Look(byte[] look); void Own(); /* this is the player's own: its head is only for third person cameras */ void Destroy(); }
    public interface ICasinoNet { void SendEvent(int station, int[] data); void SendTable(int station, byte[] data); void SendLoose(byte[] data, bool sure); string Lobby { get; } }

    public class Door : MonoBehaviour
    {
        Transform l, r; float open; bool want; public Action Clicked; public TextMeshPro Sub; Renderer portal; bool hover; Renderer glow;
        /// <summary>Front is -Z. Walk through towards +Z.</summary>
        public static Door Make(Transform parent, Vector3 pos, float yaw, string title, Color portalColor)
        {
            var g = Kit.Node(parent, "door", pos, Quaternion.Euler(0, yaw, 0)); var d = g.AddComponent<Door>(); var b = new MB(); const float W = .82f, H = 2.25f;
            foreach (int s in new[] { -1, 1 }) { b.K = Mat.Marble; b.Box(s * (W + .12f), H / 2 + .05f, 0, .22f, H + .1f, .3f, .03f); b.K = Mat.Gold; b.Box(s * (W + .12f), .1f, 0, .27f, .2f, .34f, .02f); b.Box(s * (W + .12f), H - .02f, 0, .27f, .07f, .34f, .02f); } b.K = Mat.Marble; b.Box(0, H + .16f, 0, W * 2 + .48f, .26f, .3f, .03f); b.Box(0, .012f, 0, W * 2, .024f, .3f, .005f);
            foreach (int s in new[] { -1, 1 }) { b.K = Mat.Neon(s < 0 ? Mat.Red : Mat.Blue); b.Box(s * (W + .03f), H / 2 + .02f, -.15f, .022f, H, .018f, .006f); b.Saber(new Vector3(s * (W + .42f), .1f, -.02f), new Vector3(s * (W + .42f), 2.35f, -.02f), s < 0 ? Mat.Red : Mat.Blue, .024f); } b.K = Mat.NeonW; b.Box(0, H + .02f, -.15f, W * 2, .022f, .018f, .006f);
            b.K = Mat.Walnut; b.Box(0, 2.88f, -.04f, 2.6f, .58f, .1f, .04f); b.Sign(new Vector3(0, 2.88f, -.115f), 2.56f, .56f, Mat.GoldC); for (int i = 0; i < 2; i++) b.Note(new Vector3(i == 0 ? -1.5f : 1.5f, 2.88f, -.06f), .32f, i == 0 ? Mat.Red : Mat.Blue); b.Go(g.transform, "frame");
            Kit.Text(g.transform, title, new Vector3(0, 2.95f, -.13f), .17f, Mat.Hex(0xfff0d8), 2.4f); d.Sub = Kit.Text(g.transform, "", new Vector3(0, 2.73f, -.13f), .065f, Mat.GoldC, 2.3f);
            for (int k = 0; k < 2; k++)
            {
                int s = k == 0 ? -1 : 1; var hinge = Kit.Node(g.transform, "hinge", new Vector3(s * W, .03f, 0)).transform; var m = new MB { K = Mat.Walnut }; m.Box(-s * W / 2, H / 2 - .02f, 0, W - .008f, H - .05f, .06f, .012f); Color c = s < 0 ? Mat.Red : Mat.Blue;
                foreach (int f in new[] { -1, 1 }) { m.K = new Mat(c * .3f + Mat.Hex(0x120810) * .5f, .3f).As(2); m.Box(-s * W / 2, .55f, f * .032f, W * .72f, .8f, .012f, .005f); m.Box(-s * W / 2, 1.65f, f * .032f, W * .72f, .85f, .012f, .005f); m.K = Mat.Neon(c, .8f); m.Box(-s * W / 2, 1.1f, f * .033f, W * .8f, .016f, .012f, .003f); m.K = Mat.Gold; m.Rod(new Vector3(-s * (W - .09f), .85f, f * .07f), new Vector3(-s * (W - .09f), 1.35f, f * .07f), .014f); foreach (float y in new[] { .9f, 1.3f }) m.Rod(new Vector3(-s * (W - .09f), y, f * .02f), new Vector3(-s * (W - .09f), y, f * .07f), .01f); }
                m.Go(hinge, "leaf"); if (k == 0) d.l = hinge; else d.r = hinge;
            }
            var p = new MB { K = Mat.Neon(portalColor, .55f) }; p.Face(0, H / 2, .16f, W * 2, H); d.portal = p.Go(g.transform, "portal").GetComponent<Renderer>(); var hl = new MB { K = Mat.Neon(Mat.GoldC) }; hl.Box(0, 1.13f, -.045f, .012f, 2.1f, .01f, .003f); d.glow = hl.Go(g.transform, "seam").GetComponent<Renderer>(); d.glow.enabled = false;
            var h = Hit.On(g, new Vector3(0, 1.3f, -.05f), new Vector3(2.2f, 2.7f, .25f), _ => { if (d.Clicked != null) d.Clicked(); }); h.Hover = (o, _) => { d.hover = o; }; return d;
        }
        public void Open(bool o) { if (want == o) return; want = o; Casino.I.Sfx.Play(o ? "door_open" : "door_close", transform.position + Vector3.up, 1); }
        public void Snap(bool o) { want = o; open = o ? 1 : 0; Apply(); }
        void Apply() { float a = Kit.Ease(open) * 105; l.localRotation = Quaternion.Euler(0, -a, 0); r.localRotation = Quaternion.Euler(0, a, 0); }
        void Update() { float t = want ? 1 : hover ? .07f : 0; if (open != t) { open = Mathf.MoveTowards(open, t, Time.deltaTime * 1.15f); Apply(); } glow.enabled = hover && !want; }
        void OnDisable() { hover = false; }
    }

    public partial class Casino : MonoBehaviour
    {
        public static Casino I { get; private set; }
        public Wallet Wallet; public CasinoSettings Set; public ICasinoHost Host; public ICasinoNet Net; public Sound Sfx; public readonly List<Station> Stations = new List<Station>(); public Door MenuDoor, HallDoor; public Transform Hall; public bool Inside { get; private set; } public bool Moving { get; private set; } public bool Ready { get; private set; } public event Action<bool> InsideChanged;
        Pointer pointer; Material fade; float fadeV, vig; Station current; float nextScan, nextMirror, stepDist; Vector3 lastHead; bool snapReady = true; Transform hud; TextMeshPro hudText; readonly List<Rigidbody> coins = new List<Rigidbody>(); int coinNext; float coinsOff; readonly Dictionary<string, Remote> remotes = new Dictionary<string, Remote>(); bool physOwned; SimulationMode oldSim; bool oldIgnore; Vector3 oldGravity; float oldStep;
        public static readonly Vector3 Min = new Vector3(-14.4f, 0, -.1f), Max = new Vector3(14.4f, 5.2f, 32), Probe = new Vector3(0, 2, 13.4f);

        public static Casino Create(ICasinoHost host, CasinoSettings set, Wallet w, Vector3 doorPos, float doorYaw)
        {
            var g = new GameObject("BeatGamesCasino") { layer = Kit.Layer }; var c = g.AddComponent<Casino>(); I = c; c.Host = host; c.SeatKey = NewKey(); c.Set = set; c.Wallet = w; c.Graphics = Gfx.Make(c); c.Music = Jukebox.Make(c); g.transform.position = new Vector3(0, 0, Spot); g.transform.rotation = Quaternion.Euler(0, 180, 0);
            c.Sfx = new Sound(g.transform, set, host); c.MenuDoor = Door.Make(null, doorPos, doorYaw, "BEAT SABER CASINO", Mat.Hex(0xff9c50)); c.MenuDoor.transform.SetParent(g.transform, true); c.MenuDoor.Clicked = () => c.Enter(); Leaderboard.Make(c.MenuDoor.transform, new Vector3(2.45f, 0, -.35f), 28, true); c.Hall = Kit.Node(g.transform, "hall").transform;
            fadeSphere(c); c.pointer = new Pointer(host, g.transform); w.Changed += c.OnWallet; c.OnWallet(0); c.LightMenu(); return c;
        }
        static void fadeSphere(Casino c)
        {
            c.fade = new Material(Kit.Fade); var s = new MB().Sphere(Vector3.zero, .3f, 16).Go(c.Host.Head, "BGC fade", c.fade); s.GetComponent<MeshFilter>().sharedMesh.bounds = new Bounds(Vector3.zero, Vector3.one * 4); c.fadeGo = s; s.SetActive(false);
        }
        GameObject fadeGo;
        /// <summary>A short message on the counter above the left hand.</summary>
        public void Notice(string s, float seconds) { notice = s; noticeOff = Time.unscaledTime + seconds; } string notice; float noticeOff;
        void OnWallet(long d) { if (hudText != null) hudText.text = Kit.N(Wallet.Balance) + " BLOQS"; if (hudDrinks != null) hudDrinks.text = DrinkText(); UpdateSign(); }
        TextMeshPro hudDrinks; public string DrinkText() { string s = string.Join("   ", Wallet.Drinks.Select(e => Drink.Find(e.Key).Name + " " + e.Value)), q = PartyText(); return q == "" ? s : s == "" ? q : s + "\n" + q; }
        /// <summary>One line about what you are doing, for your Discord status.</summary>
        public string Playing() { int n = 0; foreach (var r in remotes.Values) if (r.State.Inside && r.Fresh && !Double(r)) n++; return (current != null && !(current is Kiosk) ? current is BarMenu ? "At the Bloq Bar" : "At " + System.Globalization.CultureInfo.InvariantCulture.TextInfo.ToTitleCase(current.Title.ToLowerInvariant()) : "Walking around") + " with " + Kit.N(Wallet.Balance) + " Bloqs" + (n > 0 ? " and " + n + (n == 1 ? " other" : " others") : ""); }
        // ---- voice chat, run by the plugin
        public readonly HashSet<string> Muted = new HashSet<string>(); public Func<string, bool> Talking;
        /// <summary>Where someone's head is, if they are really here with you.</summary>
        public bool RemoteHead(string id, out Vector3 at) { at = Vector3.zero; Remote r; if (!Inside || !Set.Multiplayer || !remotes.TryGetValue(id, out r) || !r.State.Inside || !r.Fresh || Double(r)) return false; at = Hall.TransformPoint(r.State.H); return true; }
        public bool AnyoneWithin(float m) { Vector3 h = HeadLocal(Hall); foreach (var r in remotes.Values) if (r.State.Inside && r.Fresh && (r.State.H - h).sqrMagnitude < m * m) return true; return false; }
        /// <summary>How far behind the menu the casino stands. Versions before 1.6.0 stood at -400 and take anyone found there for a visitor, so newer ones stay out of that spot.</summary>
        public const float Spot = -700;
        public Loose Lounge; public TossMan Toss; public Gfx Graphics; public Jukebox Music; public Func<IList<string>> MapFolders; int toss; public Func<Transform, byte[], IBody> Bodies; public Func<byte[]> MyLook; public bool Linked { get { return Net != null && Set.Multiplayer && remotes.Count > 0; } }
        public void TossScored() { toss++; Sfx.Play("win_small", Hall.TransformPoint(8.6f, 2.2f, 26.6f), .8f); }
        public void TossScores(List<Score> into) { into.Add(new Score { Notes = toss, Me = true }); if (Set.Multiplayer) foreach (var r in remotes.Values) if (r.State.Inside && r.State.Look && r.Fresh && !Double(r)) into.Add(new Score { Name = r.Name, Notes = r.State.Toss }); }
        public void RemoteLoose(string id, byte[] d) { Remote r; if (!Inside || !Set.Multiplayer || Lounge == null || !remotes.TryGetValue(id, out r) || Double(r)) return; try { Lounge.Got(d); } catch (Exception e) { Host.Log("lounge: " + e.Message); } }
        /// <summary>What someone's Beat Saber avatar looks like.</summary>
        public void RemoteLook(string id, byte[] d) { Remote r; if (remotes.TryGetValue(id, out r)) r.SetLook(d); }
        /// <summary>The number someone goes by in shared rounds, or 0.</summary>
        public int KeyOf(string id) { Remote r; return remotes.TryGetValue(id, out r) && r.State.Inside ? r.State.Key : 0; }
        public bool KeyHere(int key) { foreach (var r in remotes.Values) if (r.State.Inside && r.Fresh && r.State.Key == key) return true; return false; }
        public int RemoteCount { get { return remotes.Count; } }
        public void Flash(string s) { flash = s; flashOff = Time.unscaledTime + 9; UpdateSign(); } string flash; float flashOff;
        void UpdateSign() { if (MenuDoor == null) return; int n = 0; foreach (var r in remotes.Values) if (r.State.Inside && !Double(r)) n++; if (flash != null) { MenuDoor.Sub.text = flash; return; } MenuDoor.Sub.text = Kit.N(Wallet.Balance) + " BLOQS" + (n > 0 ? "   ·   " + n + (n == 1 ? " PLAYER INSIDE" : " PLAYERS INSIDE") : ""); }
        void OnDestroy() { DeskOff(); SelfOff(); if (Wallet != null) Wallet.Changed -= OnWallet; foreach (var r in remotes.Values) r.Destroy(); if (fadeGo != null) Destroy(fadeGo); if (tripGo != null) Destroy(tripGo); if (trip != null) Destroy(trip); Figure.Big = 1; if (hud != null) Destroy(hud.gameObject); Physic(false); if (I == this) I = null; }
        void OnApplicationQuit() { LeaveAll(); }

        // ------------------------------------------------------------------ building
        bool building; bool AmbLeft { get { return Sfx.AmbFade > 0; } }
        /// <summary>Builds the casino, once, when somebody first wants in. Nothing of it exists while you only play maps.</summary>
        public void Build() { if (building || Ready) return; building = true; StartCoroutine(make = make ?? BuildHall()); } IEnumerator make;
        IEnumerator BuildHall()
        {
            Hall.gameObject.SetActive(false); yield return null; foreach (var step in HallBuilder.Steps(this)) { try { step(); } catch (Exception e) { Host.Log("casino build step failed: " + e); } yield return null; }
            var cm = new MB(); ChipStack.Chip(cm, 0, -.003f, 0, Mat.GoldC, .024f); var mesh = cm.Build("coin"); for (int i = 0; i < 36; i++) { var c = Kit.Go(Hall, "coin", mesh, Kit.Solid); c.AddComponent<BoxCollider>().size = new Vector3(.042f, .007f, .042f); var b = c.AddComponent<Rigidbody>(); b.mass = .01f; b.maxAngularVelocity = 30; coins.Add(b); c.SetActive(false); }
            hud = Kit.Node(null, "notes counter").transform; var p = new MB { K = Mat.Black }; p.Box(0, 0, .006f, .19f, .042f, .01f, .004f); p.K = Mat.Neon(Mat.GoldC, .8f); p.Box(0, -.0215f, .004f, .18f, .003f, .008f, .001f); p.Go(hud, "plate"); hudText = Kit.Text(hud, "", new Vector3(0, 0, -.002f), .02f, Mat.GoldC, .18f); hudDrinks = Kit.Text(hud, "", new Vector3(0, -.032f, -.002f), .011f, Mat.Hex(0x8affa0), .26f); hud.gameObject.SetActive(false); OnWallet(0); Ready = true;
        }
        public T Add<T>(string title, float x, float z, float yaw, Action<T> pre = null) where T : Station { var g = Kit.Node(Hall, title, new Vector3(x, 0, z), Quaternion.Euler(0, yaw, 0)); var s = g.AddComponent<T>(); if (pre != null) pre(s); s.Init(Stations.Count, title); Stations.Add(s); return s; }

        // ------------------------------------------------------------------ lights
        /// <summary>The shader's neon look: note coloured light from both sides, neon edges, a polished floor. Casino only.</summary>
        void Finish() { if (party == null) partyK = 0; Color a = Color.Lerp(Mat.Red, Color.HSVToRGB(Mathf.Repeat(Time.time * .13f, 1), .9f, 1), partyK), b = Color.Lerp(Mat.Blue, Color.HSVToRGB(Mathf.Repeat(Time.time * .13f + .45f, 1), .9f, 1), partyK); Shader.SetGlobalVector("_BGC_Party", new Vector4(partyK, Time.time)); Shader.SetGlobalVector("_BGC_A", Kit.Lin(a)); Shader.SetGlobalVector("_BGC_B", Kit.Lin(b)); Shader.SetGlobalFloat("_BGC_Nice", Inside && Set.RichLight ? 1 : 0); }
        void LightMenu()
        {
            Finish();             Lights.Begin(); var d = MenuDoor.transform; Lights.Add(d.TransformPoint(-1.3f, 2.2f, -1.4f), 5, Mat.Red, .9f); Lights.Add(d.TransformPoint(1.3f, 2.2f, -1.4f), 5, Mat.Blue, .9f); Lights.Add(d.TransformPoint(0, 2.4f, -1.8f), 5, Mat.Hex(0xffd9a8), .9f); Lights.End(new Color(.06f, .06f, .1f), new Color(.03f, .02f, .05f), Hall, Min, Max, Probe);
        }
        public void LightHall()
        {
            Finish();             Lights.Begin(); Action<float, float, float, float, int, float> a = (x, y, z, r, c, p) => Lights.Add(Hall.TransformPoint(x, y, z), r, Mat.Hex(c), p * 2.05f); const int warm = 0xffc684;
            if (InArena) { ArenaLights(a); ArenaSky(); if (Graphics != null) Graphics.Moved(); return; }
            if (InPit) { PitLights(a); Lights.End(new Color(.46f, .43f, .56f), new Color(.36f, .3f, .44f), Hall, Min, Max, Probe); if (Graphics != null) Graphics.Moved(); return; }
            if (Rest != null && Rest.Open || Inside && Restroom.In(HeadLocal(Hall))) { a(17.2f, 2.85f, 24.9f, 6, 0xffe9d2, 1); a(17.2f, 2.85f, 28, 6, 0xe6e4ff, 1); } else { a(0, 3.6f, 3.2f, 8, 0xffc890, .8f); a(-10.8f, 3.2f, 7, 7.5f, Soft(Mat.Red), 1.15f); } // the restroom borrows the two lights farthest from it
            a(10.8f, 3.2f, 9, 8.5f, Soft(Mat.Blue), 1.15f); a(-3.6f, 3, 6.6f, 5.5f, warm, 1.15f); a(3.6f, 3, 6.6f, 5.5f, warm, 1.15f); a(-3.6f, 3, 11, 5.8f, warm, 1.1f); a(3.6f, 3, 11, 5.8f, warm, 1.1f); foreach (float z in new[] { 15.6f, 20.2f }) foreach (float x in new[] { -4.7f, 0, 4.7f }) a(x, 3, z, 5.6f, warm, 1.1f); a(-10.4f, 3, 18, 7.5f, 0xffa070, 1.1f); a(9.8f, 3, 18, 7.5f, 0xc8b0ff, 1.1f); a(0, 3, 27, 9.5f, 0xffc08a, 1.15f);
            Lights.End(new Color(.27f, .25f, .37f), new Color(.22f, .16f, .28f), Hall, Min, Max, Probe); if (Graphics != null) Graphics.Moved();
        }

        static int Soft(Color c) { Color32 k = Color.Lerp(c, Color.white, .18f); return k.r << 16 | k.g << 8 | k.b; }

        // ------------------------------------------------------------------ coming and going
        public void Enter() { if (!Inside && !Moving && isActiveAndEnabled) StartCoroutine(EnterCo()); }
        public void Exit() { if (Inside && !Moving) StartCoroutine(ExitCo()); }
        IEnumerator EnterCo()
        {
            Moving = true; pointer.Reset(); bool dark = !Ready; if (dark) { MenuDoor.Sub.text = "OPENING..."; yield return Fade(1, .25f); Build(); while (!Ready) yield return null; } Host.SaveRig(); bool walk = Set.WalkAnimation;
            if (dark) { SetFade(1); UpdateSign(); } else if (walk) { MenuDoor.Open(true); yield return new WaitForSeconds(.5f); yield return Glide(MenuDoor.transform.TransformPoint(0, 0, .3f), 1.5f, 0, 1); } else yield return Fade(1, .25f);
            Swap(true); HeadTo(Hall.TransformPoint(0, 0, walk ? .1f : 2.4f)); HallDoor.Snap(walk); yield return null; lastHead = Host.Head.position;
            if (walk) { yield return Glide(Hall.TransformPoint(0, 0, 2.6f), 1.5f, 1, 0); HallDoor.Open(false); } else yield return Fade(0, .3f); Moving = false; pointer.Reset();
        }
        IEnumerator ExitCo()
        {
            Moving = true; pointer.Reset(); LeaveAll(); bool walk = Set.WalkAnimation;
            if (walk) { HallDoor.Open(true); yield return new WaitForSeconds(.45f); yield return Glide(Hall.TransformPoint(0, 0, -.2f), 1.5f, 0, 1); } else yield return Fade(1, .25f);
            Swap(false); Host.RestoreRig(); yield return null; Vector3 home = Host.Head.position;
            if (walk) { MenuDoor.Snap(true); HeadTo(MenuDoor.transform.TransformPoint(0, 0, .1f)); yield return Glide(home, 1.5f, 1, 0); MenuDoor.Open(false); Host.RestoreRig(); } else { MenuDoor.Snap(false); yield return Fade(0, .3f); } Moving = false;
        }
        /// <summary>Immediate exit, for when a level starts or the menu goes away.</summary>
        public void ForceExit() { if (!Inside && !Moving) return; StopAllCoroutines(); building = false; /* a map cut in while it was being built: the next visit carries on from there */ ClearNuke(); LeaveAll(); if (Inside) Swap(false); Host.RestoreRig(); MenuDoor.Snap(false); SetFade(0); Moving = false; pointer.Reset(); }
        void LeaveAll() { foreach (var s in Stations) try { s.Leave(); } catch (Exception e) { Host.Log("leaving " + s.Title + ": " + e); } Sfx.StopAll(); }
        void Swap(bool inside)
        {
            if (Below) SetPlace(0); if (drain != null) drain.SetActive(false); foreach (var r in unseen) if (r != null) r.forceRenderingOff = false; unseen.Clear(); rigY = 0; monkeOn = false; spinUntil = 0; Inside = inside; if (inside) { Regrow(); if (fridge != null) fridge.Reset(); } if (inside) { Hall.gameObject.SetActive(true); LightHall(); } else { Wallet.HappyUntil = 0; if (party != null) StopCoroutine(party); party = null; foreach (var s in Stations) s.Near(false); Sober(true); Hall.gameObject.SetActive(false); LightMenu(); vig = 0; } MenuDoor.gameObject.SetActive(!inside); hud.gameObject.SetActive(inside); if (!inside) { DeskOff(); SelfOff(); } Physic(inside); current = null; if (InsideChanged != null) InsideChanged(inside);
        }
        /// <summary>The game does not need physics in the menu, so make sure it runs here and is put back after.</summary>
        void Physic(bool on)
        {
            if (on == physOwned) return; physOwned = on; if (on) { oldSim = Physics.simulationMode; oldIgnore = Physics.GetIgnoreLayerCollision(Kit.Layer, Kit.Layer); oldGravity = Physics.gravity; oldStep = Time.fixedDeltaTime; Time.fixedDeltaTime = 1 / 90f; Physics.simulationMode = SimulationMode.FixedUpdate; Physics.IgnoreLayerCollision(Kit.Layer, Kit.Layer, false); Physics.gravity = Vector3.down * 9.81f; Physics.SyncTransforms(); } else { Physics.simulationMode = oldSim; Physics.IgnoreLayerCollision(Kit.Layer, Kit.Layer, oldIgnore); Physics.gravity = oldGravity; Time.fixedDeltaTime = oldStep; }
        }
        void HeadTo(Vector3 floor) { Vector3 d = floor - Host.Head.position; d.y = 0; Host.MoveRig(d); }
        IEnumerator Glide(Vector3 floor, float speed, float f0, float f1)
        {
            Vector3 total = floor - Host.Head.position; total.y = 0; float T = Mathf.Clamp(total.magnitude / speed, .8f, 6), prev = 0, py = 0, step = .28f;
            for (float t = 0; t < T;) { yield return null; t = Mathf.Min(T, t + Mathf.Min(Time.deltaTime, .05f)); float e = Kit.Ease(t / T), y = Mathf.Sin(t * 5.6f * Mathf.PI) * .01f * Mathf.Sin(t / T * Mathf.PI); Host.MoveRig(total * (e - prev) + Vector3.up * (y - py)); prev = e; py = y; if (t > step) { step += .5f; Step(); } SetFade(f1 > f0 ? Mathf.InverseLerp(T * .62f, T * .96f, t) : 1 - Mathf.InverseLerp(0, T * .4f, t)); }
            SetFade(f1);
        }
        IEnumerator Fade(float to, float d) { float a = fadeV; for (float t = 0; t < d; t += Time.deltaTime) { SetFade(Mathf.Lerp(a, to, t / d)); yield return null; } SetFade(to); }
        void SetFade(float v) { fadeV = v; fade.SetFloat("_Fade", v); fade.SetFloat("_Vig", vig); bool on = v > .001f || vig > .01f; if (fadeGo.activeSelf != on) fadeGo.SetActive(on); }
        void Step() { Vector3 p = Host.Head.position; p.y = Hall.position.y + rigY; if (InPit && HeadLocal(Hall).z > Pit.Z + Pit.Front) return; Sfx.Play("step" + UnityEngine.Random.Range(1, 5), p, .5f, UnityEngine.Random.Range(.9f, 1.1f)); }

        // ------------------------------------------------------------------ frame
        public Vector3 HeadLocal(Transform t) { return t.InverseTransformPoint(Host.Head.position); }
        float nextIdle; bool blind;
        /// <summary>The head is in a wall, where one could see behind the scenes. Physical steps can take you there, so the view goes dark.</summary>
        bool Buried(Vector3 h)
        {
            if (Below) return false; if (h.x > Restroom.Wall) return !(h.x < Restroom.X1 - .03f && (h.x > Restroom.X0 ? h.z > Restroom.Z0 && h.z < Restroom.Z1 : Mathf.Abs(h.z - Restroom.DoorZ) < Restroom.DoorW)); return h.x < Min.x || h.z < -.35f || h.z > Max.z + .1f;
        }
        void Update()
        {
            if (!Inside && !Moving)
            {   // in the menu there is only the door: its button, and now and then the text on its sign
                pointer.Tick(); if (AmbLeft) Sfx.Tick(false); if (Time.unscaledTime < nextIdle) return; nextIdle = Time.unscaledTime + .5f; if (flash != null && Time.unscaledTime > flashOff) { flash = null; UpdateSign(); } Limits.Tick(Wallet, true); return;
            }
            if (flash != null && Time.unscaledTime > flashOff) { flash = null; UpdateSign(); } Sfx.Tick(Inside, InArena ? Playground.Loops[ArenaZone] : "ambience"); Limits.Tick(Wallet, !Inside); if (Menu != null) { if (Inside && !Moving) { if (Host.Pause) Menu.Toggle(); } else if (Menu.Open) Menu.Close(); } if (!Moving) { pointer.Tick(); if (InPit) Notes.Hands(pointer); } foreach (var r in remotes.Values) r.Tick(Inside); if (!Inside) return; if (!Moving) { Walk(); bool b = Buried(HeadLocal(Hall)); if (b != blind) { blind = b; SetFade(b ? 1 : 0); } } ArenaTick(); Hud(); Desk(); SelfTick(); DapTick(); PartyTick(Time.deltaTime); RoomTone();
            if (Time.time > nextScan) { nextScan = Time.time + .2f; Finish(); Scan(); Seating(); if (hudDrinks != null && notice == null) { string q = DrinkText(); if (hudDrinks.text != q) hudDrinks.text = q; } } foreach (var s in Stations) s.Frame(); if (Time.time > nextMirror && remotes.Count > 0) { nextMirror = Time.time + .16f; foreach (var s in Stations) s.Mirror(); } if (coinsOff > 0 && Time.time > coinsOff) { coinsOff = 0; foreach (var c in coins) c.gameObject.SetActive(false); }
        }
        void LateUpdate() { if (Inside) foreach (var s in Stations) s.PanelFrame(); }
        /// <summary>You are standing at this game.</summary>
        public bool At(Station s) { return Inside && current == s; }
        void Walk()
        {
            float dt = Mathf.Min(Time.deltaTime, .05f); Vector2 s = Host.Stick(0), r = Host.Stick(1); bool monke = Monke, moving = !monke && s.magnitude > .18f, run = Host.Run != Set.AutoRun; float push, held = PartySpeed(ref run, out push); if (InPit) held *= Pit.Slow(HeadLocal(Hall)); float speed = held * Set.MoveSpeed * (run ? 1.8f : 1) * (1 + (float)Wallet.RunBonus); vig = Mathf.MoveTowards(vig, Set.Vignette && !Host.Mouse && (moving || !Set.SnapTurn && Mathf.Abs(r.x) > .3f) ? .85f : 0, dt * 4); SetFade(fadeV);
            if (moving) { Vector3 f = Host.Head.forward; f.y = 0; if (f.sqrMagnitude < .01f) f = Host.Head.up; f.y = 0; f.Normalize(); Vector3 rt = Vector3.Cross(Vector3.up, f), d = Vector3.ClampMagnitude(f * s.y + rt * (s.x + push), 1); Host.MoveRig(Slide(d * (d.magnitude * speed * dt))); } if (monke) Swing(dt); else Stand(dt);
            if (Set.SnapTurn) { if (Mathf.Abs(r.x) > .7f && snapReady) { snapReady = false; Turn(r.x > 0 ? 45 : -45); } else if (Mathf.Abs(r.x) < .35f) snapReady = true; } else if (Mathf.Abs(r.x) > .2f) Turn(r.x * Mathf.Clamp(Set.TurnSpeed, 10, 720) * dt);
            Vector3 h = Host.Head.position, m = h - lastHead; m.y = 0; lastHead = h; if (m.magnitude < .5f) stepDist += m.magnitude; if (stepDist > (moving ? run ? 1.25f : .82f : .62f)) { stepDist = 0; foot = -foot; if (!monke) Step(); } if (!moving) stepDist = Mathf.MoveTowards(stepDist, 0, dt * .15f); bool going = moving && m.magnitude > dt * .2f; float part = stepDist / (run ? 1.25f : .82f); Gait(going, part, run, dt); Bob(going, part, run, dt);
        }
        static readonly RaycastHit[] caps = new RaycastHit[16];
        /// <summary>Capsule sweep with sliding, so tables and walls are solid but never trap the player.</summary>
        Vector3 Slide(Vector3 move)
        {
            if (InPit) { Vector3 at = Host.Head.position; return Hall.TransformPoint(Pit.Clamp(Hall.InverseTransformPoint(at + move))) - at; } Vector3 p = Host.Head.position; p.y = Hall.position.y; Vector3 done = Vector3.zero;
            for (int k = 0; k < 3 && move.sqrMagnitude > 1e-9f; k++)
            {
                float len = move.magnitude; Vector3 dir = move / len, q = p + done; int n = Physics.CapsuleCastNonAlloc(q + Vector3.up * .45f, q + Vector3.up * 1.3f, .2f, dir, caps, len + .02f, 1 << Kit.Layer, QueryTriggerInteraction.Ignore); int best = -1; for (int i = 0; i < n; i++) if (caps[i].rigidbody == null && caps[i].distance > 0 && caps[i].collider.transform.IsChildOf(Hall) && (best < 0 || caps[i].distance < caps[best].distance)) best = i;
                if (best < 0) { done += move; break; } float go = Mathf.Clamp(caps[best].distance - .015f, 0, len); done += dir * go; Vector3 nn = caps[best].normal; nn.y = 0; nn.Normalize(); move = Vector3.ProjectOnPlane(dir * (len - go), nn); move.y = 0;
            }
            Vector3 e = Restroom.Clamp(Hall.InverseTransformPoint(p + done), Hall.InverseTransformPoint(p), Min, Max); return Hall.TransformPoint(e) - p;
        }
        /// <summary>The direction closest to f in which a panel of this half size fits, so it never ends up inside a wall or a machine. Shorter than 1 where it is cramped: the panel then comes closer and shrinks by as much, and looks the same size.</summary>
        public Vector3 Room(Vector3 f, float distance, Vector3 half)
        {
            Vector3 eye = Host.Head.position; Physics.SyncTransforms();
            foreach (float s in new[] { 1, .75f, .55f, .4f }) for (int k = 0; k <= 12; k++)
            {
                Vector3 d = Quaternion.Euler(0, (k + 1) / 2 * (k % 2 == 0 ? -30 : 30), 0) * f, at = eye + (d * distance + Vector3.down * .12f) * s; Vector3 l = Hall.InverseTransformPoint(at); if (!InArena && (l.x < Min.x + .1f || l.x > Max.x - .1f || l.z < .1f || l.z > Max.z - .1f)) continue; bool hit = false; int n = Physics.BoxCastNonAlloc(eye + d * .05f, half * s, d, caps, Quaternion.LookRotation(d), distance * s, 1 << Kit.Layer, QueryTriggerInteraction.Ignore);
                for (int i = 0; i < n; i++) hit |= caps[i].rigidbody == null && caps[i].collider.transform.IsChildOf(Hall); if (!hit) return d * s;
            }
            return f * .4f;
        }
        void Hud()
        {
            if (notice != null) { bool on = Time.unscaledTime < noticeOff; string low = on ? notice : DrinkText(); if (!on) notice = null; if (hudDrinks.text != low) hudDrinks.text = low; } if (Host.Mouse) return; var h = Host.Hand(0); if (h == null) return; hud.position = h.position + Vector3.up * .085f; Vector3 d = hud.position - Host.Head.position; if (d.sqrMagnitude > .0025f) hud.rotation = Quaternion.LookRotation(d); hud.gameObject.SetActive(d.magnitude < 1.3f && d.magnitude > .15f);
        }
        void Scan() { if (Below) { current = null; return; } Vector3 p = Host.Head.position; float best = 2.2f; var was = current; current = null; foreach (var s in Stations) { Vector3 d = s.transform.position - p; d.y = 0; float m = d.magnitude; s.Near(m < (s.IsNear ? 6 : 5.3f)); if (s == was) m -= .8f; if (m < best) { best = m; current = s; } } }

        /// <summary>Everyone at a shared table has a seat. You get the free one nearest to where you stand, and keep it while you have a bet down.</summary>
        void Seating()
        {
            foreach (var s in Stations)
            {
                if (s.Seats < 2) continue; int taken = Taken(s); if (s != current && !s.Holding) s.Seat = -1; else if (s.Seat < 0) s.Seat = FreeSeat(s); else if ((taken & 1 << s.Seat) != 0 && !s.Holding && Outranked(s)) s.Seat = FreeSeat(s);
                s.Arrange(s.Shared_(taken != 0));
            }
        }
        /// <summary>Two people picked the same seat at once: the higher number keeps it, so exactly one of them moves, once.</summary>
        bool Outranked(Station s) { foreach (var e in remotes) { var r = e.Value; int seat = r.State.Station == s.Id ? r.State.Seat - 1 : s.SeatOf(e.Key); if (seat == s.Seat && r.Fresh && !Double(r) && r.State.Key >= SeatKey) return true; } return false; }
        /// <summary>Tells players apart at tables and in shared rounds. Never from UnityEngine.Random: Beat Saber restarts that at 0 with every menu, which gave everyone the same number.</summary>
        public int SeatKey { get; private set; }
        static int NewKey() { return Rng.Next(64999) + 1; }
        /// <summary>Someone here has the same number. Both sides pick a new one, but not in the middle of a bet.</summary>
        void OwnKey(int theirs) { if (theirs != SeatKey) return; foreach (var s in Stations) if (s.Holding) return; int k = NewKey(); while (KeyHere(k)) k = NewKey(); SeatKey = k; Host.Trace("player number was taken, using another"); }
        int Taken(Station s) { int m = s.TakenSeats(); if (Set.Multiplayer) foreach (var r in remotes.Values) if (r.State.Inside && r.Fresh && r.State.Station == s.Id && r.State.Seat > 0 && r.State.Seat <= s.Seats && !Double(r)) m |= 1 << r.State.Seat - 1; return m; }
        public int FreeSeat(Station s) { int taken = Taken(s), best = -1; float d = 1e9f; Vector3 h = HeadLocal(s.transform); h.y = 0; for (int i = 0; i < s.Seats; i++) { float q = (s.SeatPoint(i) - h).sqrMagnitude; if ((taken & 1 << i) == 0 && q < d) { d = q; best = i; } } return best; }

        // ------------------------------------------------------------------ rewards
        public void Win(Vector3 p, Transform station, long gain, long stake)
        {
            float x = stake > 0 ? gain / (float)stake : 1; bool slot = station.GetComponent<SlotCabinet>() != null; Sfx.Play(slot ? x >= 25 ? "slot_jackpot" : x >= 4 ? "slot_big" : "slot_win" : x >= 25 ? "jackpot" : x >= 4 ? "win_big" : "win_small", p, .8f); Host.Buzz(0, .6f, .15f); Host.Buzz(1, .6f, .15f); if (!Inside) return; var game = station.GetComponent<Station>(); if (game != null) Share(255, new[] { game.Id, (int)gain, (int)(gain >> 32) }); StartCoroutine(Popup(p, station.rotation, "+" + Kit.N(gain))); int n = Mathf.Clamp((int)(4 + x * 2), 5, 36); Vector3 src = p + station.rotation * new Vector3(0, .35f, -.25f); Sfx.Play(slot ? "slot_coins" : "coins", src, .7f); coinsOff = Time.time + 5;
            for (int i = 0; i < n; i++) { var c = coins[coinNext = (coinNext + 1) % coins.Count]; c.gameObject.SetActive(true); c.position = c.transform.position = src + UnityEngine.Random.insideUnitSphere * .08f; c.rotation = UnityEngine.Random.rotation; c.velocity = station.rotation * new Vector3(UnityEngine.Random.Range(-.8f, .8f), UnityEngine.Random.Range(1.2f, 2.6f), UnityEngine.Random.Range(-1.3f, -.3f)); c.angularVelocity = UnityEngine.Random.insideUnitSphere * 20; }
        }
        IEnumerator Popup(Vector3 p, Quaternion r, string s) { var t = Kit.Text(null, s, p, .11f, Mat.GoldC, 2); for (float k = 0; k < 1.6f; k += Time.deltaTime) { t.transform.position = p + Vector3.up * (.3f + Kit.Ease(k / 1.6f) * .5f); t.transform.rotation = Quaternion.LookRotation(t.transform.position - Host.Head.position); t.alpha = Mathf.Clamp01(3.2f - k * 2); yield return null; } Destroy(t.gameObject); }

        // ------------------------------------------------------------------ multiplayer
        /// <summary>The game someone at this spot (in hall space) is standing at, or -1.</summary>
        public int StationAt(Vector3 p) { if (p.y < -3) return -1; float best = 2.2f; int id = -1; foreach (var s in Stations) { Vector3 d = s.transform.localPosition - p; d.y = 0; if (d.magnitude < best) { best = d.magnitude; id = s.Id; } } return id; }
        public void Share(int station, int[] d) { if (Net != null && Set.Multiplayer) Net.SendEvent(station, d); }
        public void ShareTable(int station, byte[] d) { if (Net != null && Set.Multiplayer) Net.SendTable(station, d); }
        public AvatarState Snapshot()
        {
            var a = new AvatarState { Inside = Inside, Station = current != null ? current.Id : -1, Seat = current != null ? current.Seat + 1 : 0, Key = SeatKey, Drinks = Wallet.DrinkMask, Toss = Math.Min(toss, 60000), Look = true, A = Mat.Red, B = Mat.Blue, Balance = Wallet.Balance, Hr = Quaternion.identity, Lr = Quaternion.identity, Rr = Quaternion.identity }; if (!Inside) return a; Quaternion q = Quaternion.Inverse(Hall.rotation); var h = Host.Head; a.H = Hall.InverseTransformPoint(h.position); a.Hr = q * h.rotation; bool sabers = InArena && Blades; /* sabers point where the settings say, bare hands look the way they are held */ Transform l = sabers ? Host.Hand(0) : Host.Palm(0), r = sabers ? Host.Hand(1) : Host.Palm(1); if (l != null) { a.L = Hall.InverseTransformPoint(l.position); a.Lr = q * l.rotation; } if (r != null) { a.R = Hall.InverseTransformPoint(r.position); a.Rr = q * r.rotation; } if (Host.Mouse) { Vector3 at; Quaternion way; DeskHand(h.position, h.rotation, 0, out at, out way); a.L = Hall.InverseTransformPoint(at); a.Lr = q * way; DeskHand(h.position, h.rotation, 1, out at, out way); a.R = Hall.InverseTransformPoint(at); a.Rr = q * way; EmoteHead(ref a.H, ref a.Hr); } Whirl(ref a); return a;
        }
        public void RemoteState(string id, string name, AvatarState s) { Remote r; if (!remotes.TryGetValue(id, out r)) { if (!Ready) return; remotes[id] = r = new Remote(id, name); } bool was = r.State.Inside; r.Push(s); if (s.Inside && s.Key > 0) OwnKey(s.Key); if (was != s.Inside) { UpdateSign(); if (was) Clear(id); } }
        void Clear(string id) { foreach (var s in Stations) s.Drop(id); }
        public const string SteamPrefix = "steam:";
        /// <summary>The same friend can reach us through a game lobby and the open casino lobby at once. The open lobby knows more, so that one is shown.</summary>
        bool Double(Remote r) { if (r.Steam) return false; foreach (var o in remotes.Values) if (o.Steam && o.Fresh && o.Name == r.Name) return true; return false; }
        public struct Score { public string Name, Id; public System.Numerics.BigInteger Notes; public bool Me; }
        /// <summary>You, and everyone in the lobby whose balance is known.</summary>
        public void Scores(List<Score> into) { into.Add(new Score { Name = "", Notes = Wallet.Balance, Me = true }); if (!Set.Multiplayer) return; foreach (var r in remotes.Values) if (r.State.Balance >= 0 && r.Fresh && !Double(r)) into.Add(new Score { Name = r.Name, Id = r.Id, Notes = r.State.Balance }); }
        public void RemoteEvent(string id, int station, int[] d) { Remote r; if (!Inside || !Set.Multiplayer || station < 0 || station < EmoteEvent && station >= Stations.Count || !remotes.TryGetValue(id, out r) || !r.State.Inside || Double(r)) return;
            if (station == DapEvent) { RemoteDap(r, d); return; } if (station == EmoteEvent) { RemoteEmote(r, d); return; } if (station == Playground.Event) { RemoteTag(r, d); return; } if (station == TossMan.Event) { if (Toss != null) Toss.Told(d); return; }
            if (station == 255) { if (d.Length < 3 || d[0] < 0 || d[0] >= Stations.Count) return; long won = (long)d[2] << 32 | (uint)d[1]; if (won <= 0) return; var t = Stations[d[0]].transform; if (HeadLocal(t).sqrMagnitude > 100) return; Vector3 at = t.position + Vector3.up * 1.45f; Sfx.Play(Stations[d[0]] is SlotCabinet ? "slot_win" : "win_small", at, .3f); StartCoroutine(Popup(at, t.rotation, r.Name + "  +" + Kit.N(won))); return; }
            try { Stations[station].Event(id, r.Name, d, r.State.Look ? (Color)r.State.A : Mat.Red, r.State.Look ? (Color)r.State.B : Mat.Blue); } catch (Exception e) { Host.Log("remote event: " + e.Message); } }
        public void RemoteTable(string id, int station, byte[] d) { Remote r; if (!Inside || !Set.Multiplayer || station < 0 || station >= Stations.Count || !remotes.TryGetValue(id, out r) || !r.State.Inside || Double(r)) return; try { Stations[station].Table(id, r.Name, d); } catch (Exception e) { Host.Log("remote table: " + e.Message); } }
        public void RemoteLeft(string id) { Remote r; if (remotes.TryGetValue(id, out r)) { r.Destroy(); remotes.Remove(id); Clear(id); UpdateSign(); } }
        /// <summary>A game lobby closed. Players from elsewhere stay.</summary>
        public void RemoteClear(bool all = false) { foreach (var id in new List<string>(remotes.Keys)) if (all || !id.StartsWith(SteamPrefix) && !id.StartsWith("mp+")) RemoteLeft(id); }

        class Remote
        {
            public AvatarState State; readonly Figure f; readonly TextMeshPro tag; readonly string name; public string Name { get { return name; } } public bool Fresh { get { return Time.time - seen < 12; } } float seen; bool fresh = true;
            public readonly bool Steam; public readonly string Id; float nextTag; GameObject pick; Transform crown; CrownKind worn;
            public Remote(string id, string name)
            {
                Id = id; Steam = id.StartsWith(SteamPrefix);
                int h = 17; foreach (char c in id) h = h * 31 + c; this.name = (name ?? "Player").Replace("<", "").Replace(">", ""); if (this.name.Length > 24) this.name = this.name.Substring(0, 24); f = new Figure(I.Hall, Color.HSVToRGB(Mathf.Repeat(h * .6180339f, 1), .8f, 1), false, false); tag = Kit.Text(f.Root, this.name, Vector3.zero, .06f, Color.white, 2); f.Root.gameObject.SetActive(false);
            }
            public readonly HandSpeed[] Speed = { new HandSpeed(), new HandSpeed() }; public readonly bool[] Armed = new bool[4]; public readonly float[] Peak = new float[4]; public float NextDap, Applause; public bool Shown { get { return f.Root.gameObject.activeSelf; } }
            // ---- bomb tag
            public bool TagOn; public int TagRound = -1; Transform bomb;
            public bool Touched(Vector3 p) { Vector3 h = f.Head.localPosition; return (p - h).sqrMagnitude < .0576f || (p - h - Vector3.down * .4f).sqrMagnitude < .09f || (p - HandAt(0)).sqrMagnitude < .0169f || (p - HandAt(1)).sqrMagnitude < .0169f; }
            Transform[] blade; /// <summary>Their sabers in saber mode, in their own note colours.</summary>
            void Blade(bool on) { if (blade == null) { if (!on) return; blade = new Transform[2]; for (int i = 0; i < 2; i++) { blade[i] = NeonSaber(State.Look ? (Color)(i == 0 ? State.A : State.B) : i == 0 ? Mat.Red : Mat.Blue).Go(f.Root, "saber").transform; } } for (int i = 0; i < 2; i++) { if (blade[i].gameObject.activeSelf != on) blade[i].gameObject.SetActive(on); var h = i == 0 ? f.L : f.R; if (on) { blade[i].localPosition = h.localPosition; blade[i].localRotation = h.localRotation * Quaternion.Euler(0, 180, 0); } } }
            public void Bomb(bool on) { if (bomb == null) { if (!on) return; bomb = Kit.Go(f.Root, "tag bomb", Playground.BombMesh(), Kit.Solid).transform; bomb.localScale = Vector3.one * .3f; } if (bomb.gameObject.activeSelf != on) bomb.gameObject.SetActive(on); if (on) { bomb.localPosition = f.Head.localPosition + Vector3.up * (1.02f + Mathf.Sin(Time.time * 3) * .04f); bomb.localRotation = Quaternion.Euler(0, Time.time * 80 % 360, 0); } }
            public Vector3 HandAt(int i) { return (i == 0 ? f.L : f.R).localPosition; }
            bool pet; Fridge fridge; IBody body; byte[] look, tried; GameObject tie; /* the first byte says whether they wear the suit, the rest is the avatar */ public void SetLook(byte[] d) { if (d.Length == 0 || tried != null && tried.SequenceEqual(d)) return; tried = d; bool suit = (d[0] & 1) != 0; pet = (d[0] & 2) != 0; if (tie == null && suit) tie = Suit.Tie(f); if (tie != null) tie.SetActive(suit); if (d.Length == 1) { look = null; if (body != null) body.Destroy(); body = null; return; } look = d; if (body != null) body.Look(d); }
            public void Push(AvatarState s) { if (s.Inside && (s.R - s.H).sqrMagnitude < .001f && (s.L == Vector3.zero || (s.L - s.H).sqrMagnitude < .001f)) { Resting(s.H, s.Hr, 0, 0, out s.L, out s.Lr); Resting(s.H, s.Hr, 1, 0, out s.R, out s.Rr); } /* somebody on a desktop with a version before 1.11.3 */ if (!State.Inside && s.Inside) fresh = true; State = s; seen = Time.time; }
            public void Tick(bool inside)
            {
                bool on = inside && State.Inside && Time.time - seen < 6 && I.Set.Multiplayer && !I.Double(this) && I.SameRoom(State.H); if (f.Root.gameObject.activeSelf != on) f.Root.gameObject.SetActive(on); bool walks = on && pet && State.H.y > -1; if (walks && fridge == null) fridge = Fridge.Make(I, false, () => State.H); if (fridge != null && fridge.gameObject.activeSelf != walks) { fridge.gameObject.SetActive(walks); if (walks) fridge.Reset(); } if (body != null) body.Show(on); if (!on) { Speed[0].Reset(); Speed[1].Reset(); return; } if (body == null && look != null && I.Bodies != null && I.Set.BeatAvatars) { try { body = I.Bodies(I.Hall, look); } catch (Exception e) { I.Host.Log("avatar: " + e.Message); } look = body == null ? null : look; } bool full = body != null && body.Ready && I.Set.BeatAvatars; if (f.Head.gameObject.activeSelf == full) { f.Head.gameObject.SetActive(!full); f.Body.gameObject.SetActive(!full); f.L.gameObject.SetActive(!full); f.R.gameObject.SetActive(!full); } if (body != null) body.Show(full); float k = fresh ? 1 : 1 - Mathf.Exp(-Time.deltaTime * 14); fresh = false; Quaternion flip = Quaternion.Euler(0, 180, 0); // meshes face -Z
                f.Pose(Vector3.Lerp(f.Head.localPosition, State.H, k), Quaternion.Slerp(f.Head.localRotation, State.Hr * flip, k), Vector3.Lerp(f.L.localPosition, State.L, k), Quaternion.Slerp(f.L.localRotation, State.Lr * flip, k), Vector3.Lerp(f.R.localPosition, State.R, k), Quaternion.Slerp(f.R.localRotation, State.Rr * flip, k)); if (full) body.Pose(f.Head.localPosition, f.Head.localRotation * flip, f.L.localPosition, f.L.localRotation * flip, f.R.localPosition, f.R.localRotation * flip); bool can = I.Menu != null && I.Menu.Picking; if (pick == null && can) { pick = Kit.Node(f.Root, "pick"); Hit.On(pick, Vector3.zero, new Vector3(.6f, 1.6f, .6f), _ => { if (I.Menu != null && I.Menu.Picking) { I.Menu.Pick(Id, name); I.Sfx.Play("click", f.Head.position, .7f); } }); } if (pick != null) { if (pick.activeSelf != can) pick.SetActive(can); if (can) pick.transform.localPosition = f.Head.localPosition + Vector3.down * .55f; } var ck = I.CrownFor(Id); if (ck != worn) { worn = ck; if (crown != null) UnityEngine.Object.Destroy(crown.gameObject); crown = ck == CrownKind.None ? null : Crown.Make(f.Root, ck); if (crown != null) crown.localScale = Vector3.one * 1.3f; } if (crown != null) { crown.localPosition = f.Head.localPosition + Vector3.up * (.36f + Mathf.Sin(Time.time * 1.6f) * .012f); crown.localRotation = Quaternion.Euler(0, Time.time * 28 % 360, 0); } // floats level above hats and hair
                Blade(I.InArena && I.Blades); for (int i = 0; i < 2; i++) Speed[i].Tick(HandAt(i) - f.Head.localPosition, Time.deltaTime);
                var t = tag.transform; t.position = f.Head.position + Vector3.up * (full ? crown != null ? .86f : .58f : crown != null ? .68f : .3f); Vector3 d = t.position - I.Host.Head.position; if (d.sqrMagnitude > .01f) t.rotation = Quaternion.LookRotation(d);
                if (Time.unscaledTime < nextTag) return; nextTag = Time.unscaledTime + .2f; string s = (I.Muted.Contains(Id) ? name + " <size=60%><color=#ff8a8a>MUTED</color></size>" : I.Talking != null && I.Talking(Id) ? "<color=#8affa0>" + name + " <size=60%>TALKING</size></color>" : name) + "\n<size=65%>" + (State.Balance >= 0 ? "<color=#ffc04a>" + Kit.N(State.Balance) + " Bloqs</color>" : "") + (State.Station >= 0 && State.Station < I.Stations.Count ? "  " + I.Stations[State.Station].Title : "") + Glass() + "</size>"; if (tag.text != s) tag.text = s;
            }
            string Glass() { if (State.Drinks == 0) return ""; var l = new List<string>(); for (int i = 0; i < Drink.Menu.Length; i++) if ((State.Drinks >> i & 1) != 0) l.Add(Drink.Menu[i].Name); return "\n<color=#8affa0>" + string.Join(", ", l) + "</color>"; }
            public void Destroy() { if (body != null) body.Destroy(); if (fridge != null) UnityEngine.Object.Destroy(fridge.gameObject); if (f.Root != null) UnityEngine.Object.Destroy(f.Root.gameObject); }
        }
    }
}
