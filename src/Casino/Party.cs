using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BeatGamesCasino.Logic;
using TMPro;
using UnityEngine;

namespace BeatGamesCasino
{
    /// <summary>
    /// A game several players bet on together. The first to bet hosts the round: their game keeps the list of who is in, and when the countdown ends sends
    /// everyone that list and one random number. Every game works out the same result from those two, and each player only ever touches their own Bloqs.
    /// If the host disappears before the start, everyone takes their bet back.
    /// </summary>
    public abstract class PartyGame : Station
    {
        public const byte Mark = 101; protected const int Max = 8; const long Biggest = 1000000000000000;
        protected class P { public int Key; public string Name = ""; public long Amount; public int Out; public bool Me; }
        protected List<P> In = new List<P>(); int host, round, done = -1, seed; bool hosting, leaving; float closeAt = -1, heard, nextSend, nextState, startedAt = -99; protected bool Running, Mine_; protected Btn BetBtn, LeaveBtn; protected TextMeshPro Big; readonly TextMeshPro[] rows = new TextMeshPro[Max], sums = new TextMeshPro[Max]; readonly Renderer[] chips = new Renderer[Max]; int shownSecs = -2;
        protected static readonly int[] Cl = { 0xff3b5c, 0x2a8cff, 0xffec50, 0x19c37d, 0xb050ff, 0xf4f4f4, 0x3fe0ff, 0xff8ae0 };
        protected override bool Personal { get { return true; } } protected override bool Mirrors { get { return false; } } protected override bool Showing { get { return Running; } }
        protected virtual int Least { get { return 2; } }
        /// <summary>Everyone puts in the same amount, set by whoever comes first.</summary>
        protected virtual bool SameStake { get { return false; } }
        protected virtual float Wait { get { return 15; } }
        protected abstract string Hint { get; }
        protected abstract IEnumerator Play_(int seed);
        /// <summary>You are walking out while the round is being played.</summary>
        protected virtual void QuitRunning() { }
        protected virtual void Changed() { }
        int Me { get { return C.SeatKey; } } P Find(int key) { return In.Find(p => p.Key == key); }
        protected long Pot { get { long t = 0; foreach (var p in In) t += p.Amount; return t; } }

        // ---- looks
        protected const float DW = 2.36f, RowY = .52f, RowH = .15f; protected Transform Display;
        protected Transform Cabinet(MB b, Color ac, string bet)
        {
            b.K = Mat.Walnut; b.Box(0, 1.92f, .37f, DW + .16f, 1.72f, .12f, .04f); b.K = Mat.Gold; b.Tube(MB.Rounded(new Vector3(0, 1.84f, .3f), DW + .03f, 1.47f, .04f), .014f, true, 8); b.K = new Mat(Mat.Hex(0x0c0a18), .85f); b.Box(0, 1.84f, .295f, DW, 1.44f, .02f, .003f); b.Sign(new Vector3(0, 2.76f, .27f), 1.7f, .26f, ac); b.K = Mat.Marble; b.Box(0, .06f, .36f, 2.1f, .12f, .4f, .03f); b.K = Mat.Walnut; b.Box(0, .58f, .4f, 2.0f, .94f, .24f, .03f); b.Box(0, .4f, .08f, 1.5f, .8f, .24f, .03f); b.K = Mat.Gold; b.Tube(MB.Rounded(new Vector3(0, .4f, -.042f), 1.3f, .56f, .05f), .008f, true, 6); b.K = new Mat(ac * .25f + Mat.Hex(0x120810) * .5f, .25f).As(2); b.Plate(new Vector3(0, .4f, -.052f), 1.25f, .51f, .04f, .02f, .012f); Kit.Text(transform, Title, new Vector3(0, 2.76f, .263f), .11f, Mat.Hex(0xfff0d0), 1.55f);
            Display = Kit.Node(transform, "display", new Vector3(0, 1.84f, .28f)).transform; for (int i = 0; i < Max; i++) { float y = RowY - i * RowH; var c = new MB { K = new Mat(Color.white, .5f) }.Box(.27f, y, 0, .035f, .085f, .012f, .003f).Go(Display, "chip"); chips[i] = c.GetComponent<Renderer>(); Kit.Tint(chips[i], Mat.Hex(Cl[i]), .7f); c.SetActive(false); rows[i] = Kit.Text(Display, "", new Vector3(.55f, y, -.004f), .042f, Color.white, .48f, TextAlignmentOptions.Left); sums[i] = Kit.Text(Display, "", new Vector3(.97f, y, -.004f), .036f, Gold, .36f, TextAlignmentOptions.Right); }
            Big = Kit.Text(Display, "", new Vector3(-.45f, 0, -.05f), .12f, Color.white, 1.1f); var p = Panel(b, new Vector3(0, .93f, -.14f), 48, 1.7f, .36f); Status = Kit.Text(p, "", new Vector3(0, .115f, -.004f), .03f, Color.white, 1.64f); BetBar(p, -.56f, .0f); MoneyText(p, -.56f, -.09f); BetBtn = Btn.Make(p, bet, new Vector3(0, -.05f), .34f, .11f, Go_, Join); LeaveBtn = Btn.Make(p, "TAKE BACK", new Vector3(.32f, -.05f), .24f, .08f, Red, Back, .026f);
            Kit.Solidify(transform, new Vector3(0, 1.3f, .3f), new Vector3(2.4f, 2.6f, .5f)); Kit.Pool(transform, new Vector3(0, .012f, .2f), 3.4f, 1.8f, Kit.Shadow, new Color(0, 0, 0, .85f)); return p;
        }
        protected virtual string Side(P p) { return Kit.N(p.Amount); }
        protected void List() { for (int i = 0; i < Max; i++) { bool on = i < In.Count; if (chips[i].gameObject.activeSelf != on) chips[i].gameObject.SetActive(on); rows[i].text = on ? In[i].Me ? "<b>YOU</b>" : In[i].Name : ""; sums[i].text = on ? Side(In[i]) : ""; } }
        void Refresh() { List(); Buttons(); shownSecs = -2; Changed(); }
        protected void Buttons() { BetBtn.On = !Running && !leaving && !(SameStake && Staked > 0); LeaveBtn.On = !Running && !leaving && Staked > 0; }
        protected override void Idle() { Big.text = ""; Refresh(); Say(Hint); }
        void Tell()
        {
            if (Running || host == 0) return; int secs = closeAt < 0 ? -1 : Mathf.Max(0, Mathf.CeilToInt(closeAt - Time.time)); if (secs == shownSecs) return; if (secs >= 0 && secs <= 3 && shownSecs > secs && IsNear) C.Sfx.Play("plink2", Display.position, .5f); shownSecs = secs; Big.text = secs >= 0 ? secs.ToString() : "";
            string pot = SameStake && In.Count > 0 ? "Stake " + Kit.N(In[0].Amount) + ". " : ""; Say(secs < 0 ? pot + "Waiting for another player to join" : pot + (Staked > 0 ? "You're in! " : "Join now! ") + "Starts in " + secs);
        }

        // ---- your buttons
        void No(string s) { C.Sfx.Play("denied", transform.position + Vector3.up, .6f); Say(s, Red); shownSecs = -2; }
        void Join()
        {
            if (Running || leaving) return; if (SameStake && Staked > 0) return; if (Staked == 0 && In.Count >= Max) { No("This round is full, wait for the next one"); return; } long v = SameStake && In.Count > 0 ? In[0].Amount : Bet; if (Staked + v > Biggest) { No("That is more than this game can hold"); return; } if (!Stake(v)) return;
            if (host == 0) { host = Me; hosting = true; round = Rng.Next(1 << 30) + 1; In.Clear(); closeAt = -1; } if (hosting) Put(Me, "", Staked, true); nextSend = nextState = 0; Refresh();
        }
        void Back()
        {
            if (Running || Staked == 0 || leaving) return; if (!hosting) { leaving = true; nextSend = 0; Buttons(); Say("Taking your bet back..."); return; } // the host has to let go of it first, or the round could start with it still in
            In.RemoveAll(p => p.Me); Send(3, w => { }); Refund(Staked); Reset(); Idle();
        }
        void Reset() { host = 0; hosting = leaving = false; closeAt = -1; In = new List<P>(); shownSecs = -2; }
        void Put(int key, string name, long amount, bool me) { var p = Find(key); if (p == null) { if (In.Count >= Max) return; In.Add(p = new P { Key = key, Me = me }); if (closeAt > 0) closeAt = Mathf.Max(closeAt, Time.time + 5); } p.Name = name; p.Amount = amount; }

        // ---- messages: 0 state from the host, 1 I bet this much, 2 let me out, 3 round called off, 4 cashed out
        void Send(byte kind, Action<BinaryWriter> more) { var ms = new MemoryStream(); var w = new BinaryWriter(ms); w.Write(Mark); w.Write(kind); w.Write((ushort)host); w.Write(round); more(w); w.Flush(); C.ShareTable(Id, ms.ToArray()); }
        void State(bool go) { Send(0, w => { w.Write(go); w.Write(closeAt < 0 ? -1f : Mathf.Max(0, closeAt - Time.time)); w.Write(seed); w.Write((byte)In.Count); foreach (var p in In) { w.Write((ushort)p.Key); w.Write(p.Amount); w.Write(p.Name); } }); }
        protected void ShareOut(int at) { Send(4, w => w.Write(at)); }
        protected virtual void SomeoneOut(P p) { }
        protected override void Party(string id, string name, byte[] d)
        {
            var r = new BinaryReader(new MemoryStream(d)); r.ReadByte(); int kind = r.ReadByte(), h = r.ReadUInt16(), rd = r.ReadInt32(), from = C.KeyOf(id); if (from <= 0 || from == Me || h == 0) return;
            if (kind == 1 || kind == 2) { if (!hosting || Running || h != Me || rd != round) return; if (kind == 2) { In.RemoveAll(p => p.Key == from); } else { long v = r.ReadInt64(); if (v <= 0 || v > Biggest || SameStake && In.Count > 0 && v != In[0].Amount) return; Put(from, name, v, false); } nextState = 0; Refresh(); return; }
            if (kind == 4) { int at = r.ReadInt32(); if (!Running || rd != round) return; var p = Find(from); if (p == null || p.Out != 0 || at < 50) return; p.Out = at; List(); SomeoneOut(p); return; }
            if (from != h) return; if (kind == 3) { if (Running || hosting || host != h || rd != round) return; bool had = Staked > 0; Refund(Staked); Reset(); Idle(); if (had) Say("The round was called off. Your bet is back"); return; }
            if (kind != 0 || Running || rd == done) return; bool go = r.ReadBoolean(); float secs = r.ReadSingle(); int sd = r.ReadInt32(), n = r.ReadByte(); if (n > Max || float.IsNaN(secs)) return; var l = new List<P>(); for (int i = 0; i < n; i++) { var p = new P { Key = r.ReadUInt16(), Amount = r.ReadInt64(), Name = r.ReadString() }; if (p.Amount <= 0 || p.Amount > Biggest || l.Exists(x => x.Key == p.Key)) return; p.Me = p.Key == Me; p.Name = p.Name == "" ? name : Clean(p.Name); l.Add(p); }
            if (go) { if (hosting || host != h && Staked > 0 || l.Count < Least) return; host = h; round = rd; In = l; Begin(sd); return; }
            if (hosting) { if (h >= Me) return; Send(3, w => { }); hosting = false; } // two rounds opened at once: the lower number keeps theirs
            else if (host != 0 && host != h && host < h && Time.time - heard < 4) return;
            if (host != h || round != rd) leaving = false; host = h; round = rd; In = l; heard = Time.time; closeAt = secs < 0 ? -1 : Time.time + Mathf.Min(secs, 60); string say = null;
            if (Staked > 0) { bool inIt = Find(Me) != null; if (leaving) { if (!inIt) { Refund(Staked); leaving = false; say = "Your bet is back"; } } else if (SameStake && In.Count > 0 && In[0].Amount != Staked) { Refund(Staked); say = "Someone else was first, their stake is " + Kit.N(In[0].Amount); } else if (!inIt && In.Count >= Max) { Refund(Staked); say = "This round is full. Your bet is back"; } }
            Refresh(); if (say != null) { Say(say); shownSecs = closeAt < 0 ? -1 : Mathf.CeilToInt(closeAt - Time.time); }
        }
        static string Clean(string s) { s = s.Replace("<", "").Replace(">", ""); return s.Length > 24 ? s.Substring(0, 24) : s; }

        // ---- every frame
        protected virtual void Update()
        {
            float now = Time.time; if (Running) { if (hosting && now - startedAt < 3 && now > nextState) { nextState = now + .5f; State(true); } return; } if (host == 0) return;
            if (hosting)
            {
                if (In.RemoveAll(p => !p.Me && !C.KeyHere(p.Key)) > 0) Refresh(); if (In.Count < Least) closeAt = -1; else if (closeAt < 0) { closeAt = now + Wait; nextState = 0; }
                if (closeAt > 0 && now >= closeAt) { seed = Rng.Next(int.MaxValue); startedAt = now; State(true); nextState = now + .5f; Begin(seed); return; } if (now > nextState) { nextState = now + .5f; State(false); }
            }
            else if (now - heard > 6) { bool had = Staked > 0; Refund(Staked); Reset(); Idle(); if (had) Say("The host left. Your bet is back"); return; }
            else if (Staked > 0 && now > nextSend) { nextSend = now + .5f; if (leaving) Send(2, w => { }); else { var p = Find(Me); if (p == null || p.Amount != Staked) Send(1, w => w.Write(Staked)); } }
            Tell();
        }
        void Begin(int sd)
        {
            done = round; Running = true; leaving = false; foreach (var p in In) p.Out = 0; var me = Find(Me); Mine_ = me != null && Staked >= me.Amount && Staked > 0; if (Staked > 0) Refund(Mine_ ? Staked - me.Amount : Staked); Busy = Mine_; Big.text = ""; Refresh(); StartCoroutine(Whole(sd)); // a bet that did not make it onto the list in time comes straight back
        }
        IEnumerator Whole(int sd) { yield return Play_(sd); Running = Mine_ = Busy = false; Reset(); Idle(); }
        protected override void Abandon() { if (Running) { if (Mine_) QuitRunning(); } else if (host != 0) { if (hosting) Send(3, w => { }); else if (Staked > 0) Send(2, w => { }); Refund(Staked); } Running = Mine_ = false; Reset(); }
        /// <summary>One player gets the whole pot. It is owed at once, so nothing is lost if the winner walks out during the show.</summary>
        protected P Winner(int i) { var p = In[i]; if (Mine_ && p.Me) Owe(Pot); return p; }
        protected void Over(P p) { if (Mine_) { Settle(p.Me ? "YOU WIN THE POT!" : p.Name + " wins " + Kit.N(Pot)); Busy = false; } else Say(p.Name + " wins " + Kit.N(Pot)); Big.text = p.Me && Mine_ ? "YOU WIN!" : p.Name + "\nWINS"; if (IsNear) { C.Sfx.Play("slot_big", Display.position, p.Me ? .3f : .5f); C.Burst(Display.TransformPoint(-.45f, 0, -.1f), 1, Mat.GoldC, Mat.Hex(Cl[In.IndexOf(p)])); } }
    }

    /// <summary>Everyone throws Bloqs in, the wheel is cut into slices as big as each share, and one player takes it all.</summary>
    public class PotWheel : PartyGame
    {
        Transform wheel; GameObject cut; string sig; const float R = .56f; protected override string Hint { get { return "Winner takes all! The more you put in, the bigger your slice.\nNeeds at least 2 players"; } }
        protected override bool Perks { get { return false; } }
        protected override void Build(MB b) { Cabinet(b, Mat.GoldC, "ADD TO POT"); wheel = Kit.Node(Display, "wheel", new Vector3(-.45f, -.02f, -.02f)).transform; b.X = Matrix4x4.TRS(Display.localPosition + new Vector3(-.45f, -.02f, 0), Quaternion.identity, Vector3.one); b.K = Mat.Gold; var ring = new List<Vector3>(); for (int i = 0; i < 96; i++) { float a = i * Mathf.PI / 48; ring.Add(new Vector3(Mathf.Sin(a) * (R + .015f), Mathf.Cos(a) * (R + .015f), -.02f)); } for (int i = 0; i < 96; i++) b.Rod(ring[i], ring[(i + 1) % 96], .012f, 6); b.K = Mat.Neon(Mat.Hex(0xff3b4c)); b.Poly(Vector3.back, new Vector3(-.04f, R + .07f, -.045f), new Vector3(.04f, R + .07f, -.045f), new Vector3(0, R - .05f, -.045f)); b.Origin(); }
        protected override string Side(P p) { long t = Pot; return Kit.N(p.Amount) + (t > 0 ? "\n<size=75%><color=#a8b4e0>" + (100.0 * p.Amount / t).ToString("0.0") + "%</color></size>" : ""); }
        protected override void Changed()
        {
            string s = string.Join(",", In.Select(p => p.Amount)); if (s == sig) return; sig = s; if (cut != null) { Destroy(cut.GetComponent<MeshFilter>().sharedMesh); Destroy(cut); } var b = new MB(); double t = Math.Max(1, Pot), at = 0; if (!Running) wheel.localRotation = Quaternion.identity;
            if (In.Count == 0) { b.K = new Mat(Mat.Hex(0x241a44), .5f); Slice(b, 0, 1); } for (int i = 0; i < In.Count; i++) { double w = In[i].Amount / t; b.K = new Mat(Mat.Hex(Cl[i]) * .85f, .5f, 0, .3f); Slice(b, at, at + w); at += w; } b.K = Mat.Gold; b.At(0, 0, -.004f, -90); b.Cyl(0, 0, 0, .07f, .02f, 28, .006f); b.Origin(); cut = b.Go(wheel, "slices");
        }
        AudioSource clicks; protected override void Quiet() { Sound.Stop(ref clicks); }
        static void Slice(MB b, double a, double z) { int n = Mathf.Max(1, Mathf.CeilToInt((float)(z - a) * 90)); for (int i = 0; i < n; i++) { float p = (float)(a + (z - a) * i / n) * Mathf.PI * 2, q = (float)(a + (z - a) * (i + 1) / n) * Mathf.PI * 2; b.Poly(Vector3.back, Vector3.zero, new Vector3(Mathf.Sin(p), Mathf.Cos(p)) * R, new Vector3(Mathf.Sin(q), Mathf.Cos(q)) * R); } }
        protected override IEnumerator Play_(int seed)
        {
            double x; int w = PartyRules.Pick(In.ConvertAll(p => p.Amount), seed, out x); var win = Winner(w); Say("Pot of " + Kit.N(Pot) + ". Good luck!"); float end = 360 * 6 + (float)x * 360; const float T = 7.5f; if (IsNear) { var hits = new List<float>(); for (float h = 5; h < end; h += 10) hits.Add(T * (1 - Mathf.Pow(1 - h / end, 1 / 3f))); StartCoroutine(C.Sfx.Clicks(hits, T, Display.position, .7f, q => clicks = q)); }
            for (float t = 0; t < T; t += Time.deltaTime) { float k = 1 - t / T, a = end * (1 - k * k * k); wheel.localRotation = Quaternion.Euler(0, 0, a); yield return null; }
            wheel.localRotation = Quaternion.Euler(0, 0, end); Over(win); yield return new WaitForSeconds(4);
        }
    }

    /// <summary>Everyone puts in the same stake and gets a runner. The first over the line takes the pot.</summary>
    public class NoteRace : PartyGame
    {
        readonly Transform[] run = new Transform[Max]; const float X0 = -1.08f, X1 = .06f; AudioSource hoof; protected override bool SameStake { get { return true; } } protected override bool Perks { get { return false; } }
        protected override string Hint { get { return "Same stake for everyone, the first note home takes it all.\nThe first player sets the stake. Needs at least 2 players"; } }
        protected override void Build(MB b)
        {
            Cabinet(b, Mat.Hex(0x3fe0ff), "JOIN RACE"); b.X = Matrix4x4.TRS(Display.localPosition, Quaternion.identity, Vector3.one); for (int i = 0; i <= Max; i++) { b.K = Mat.Neon(Color.Lerp(Mat.Red, Mat.Blue, i / (float)Max), .6f); b.Box((X0 + X1) / 2, RowY + RowH / 2 - i * RowH, -.004f, X1 - X0 + .14f, .005f, .006f, 0); } for (int i = 0; i < Max * 2; i++) for (int j = 0; j < 2; j++) { b.K = (i + j) % 2 == 0 ? Mat.White : Mat.Black; b.Box(X1 + .02f + j * .035f, RowY + RowH / 2 - (i + .5f) * RowH / 2, -.003f, .034f, RowH / 2 - .004f, .004f, 0); } b.Origin();
            for (int i = 0; i < Max; i++) { var m = new MB(); m.Note(Vector3.zero, .085f, Mat.Hex(Cl[i]), 90); m.K = Mat.Neon(Mat.Hex(Cl[i]), .6f); for (int k = -1; k < 2; k++) m.Rod(new Vector3(-.06f, k * .025f, 0), new Vector3(k == 0 ? -.14f : -.11f, k * .025f, 0), .004f, 5); run[i] = m.Go(Display, "runner").transform; At(i, 0, 0); run[i].gameObject.SetActive(false); } Big.transform.localPosition = new Vector3(-.5f, 0, -.12f);
        }
        void At(int i, float p, float t) { run[i].localPosition = new Vector3(X0 + p * (X1 - X0), RowY - i * RowH + Mathf.Abs(Mathf.Sin(t * 9 + i)) * .018f, -.06f); run[i].localRotation = Quaternion.Euler(0, 0, Mathf.Sin(t * 9 + i) * 6); }
        protected override void Changed() { for (int i = 0; i < Max; i++) { bool on = i < In.Count; if (run[i].gameObject.activeSelf != on) run[i].gameObject.SetActive(on); if (!Running) At(i, 0, 0); } }
        protected override IEnumerator Play_(int seed)
        {
            var r = new System.Random(seed); int n = In.Count, w = r.Next(n); var win = Winner(w); float[] fin = new float[n], a = new float[n], ph = new float[n]; for (int i = 0; i < n; i++) { fin[i] = i == w ? 8 : 8.2f + (float)r.NextDouble() * 1.4f; a[i] = ((float)r.NextDouble() - .5f) * .2f; ph[i] = (float)r.NextDouble() * 6; } for (int i = 0; i < n; i++) At(i, 0, 0); Say("They're off! Pot of " + Kit.N(Pot)); if (IsNear) hoof = C.Sfx.Play("race", Display.position, .7f, 1.05f, true);
            for (float t = 0; t < 8.05f; t += Time.deltaTime) { for (int i = 0; i < n; i++) { float q = t / fin[i]; At(i, Mathf.Clamp01(q + (a[i] + .035f * Mathf.Sin(q * 9 + ph[i])) * Mathf.Sin(Mathf.Clamp01(q) * Mathf.PI)), t); } yield return null; }
            Sound.Stop(ref hoof); Over(win); yield return new WaitForSeconds(4);
        }
        protected override void Quiet() { Sound.Stop(ref hoof); }
    }

    /// <summary>One rocket for everyone. Bet, ride together, and jump off before it blows. The house pays, so you never play against each other.</summary>
    public class PartyRocket : PartyGame
    {
        LineRenderer line; Transform rocket; Btn cash; double at; long unit; bool riding; AudioSource hum; protected override int Least { get { return 1; } } protected override float Wait { get { return 12; } }
        protected override string Hint { get { return "One rocket for everyone! Bet, then jump off before it blows.\nIt leaves 12 seconds after the first bet"; } }
        protected override void Build(MB b)
        {
            var p = Cabinet(b, Mat.Hex(0xff6ad5), "GET ON"); LeaveBtn.transform.localPosition = new Vector3(.67f, -.1f, 0); LeaveBtn.transform.localScale = Vector3.one * .8f; cash = Btn.Make(p, "CASH OUT", new Vector3(.39f, -.03f), .36f, .12f, Gold, Cash); var g = Kit.Node(Display, "curve", new Vector3(0, 0, -.02f)); line = g.AddComponent<LineRenderer>(); line.useWorldSpace = false; line.sharedMaterial = Kit.Solid; line.widthMultiplier = .018f; line.positionCount = 0; line.alignment = LineAlignment.TransformZ; line.startColor = Mat.Blue; line.endColor = Mat.Red; line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            b.X = Matrix4x4.TRS(Display.localPosition, Quaternion.identity, Vector3.one); b.K = Mat.Neon(Mat.Hex(0x34406e), .5f); b.Box(-1.08f, -.05f, -.006f, .006f, 1.1f, .006f, 0); b.Box(-.45f, -.6f, -.006f, 1.26f, .006f, .006f, 0); b.Origin(); rocket = new MB().Note(Vector3.zero, .11f, Mat.Red, 180).Go(Display, "rocket").transform; Big.transform.localPosition = new Vector3(-.5f, .4f, -.03f);
        }
        protected override void Idle() { line.positionCount = 0; rocket.localPosition = new Vector3(-1.08f, -.6f, -.07f); rocket.localRotation = Quaternion.identity; rocket.gameObject.SetActive(true); cash.On = false; Big.color = Color.white; base.Idle(); }
        protected override string Side(P p) { return p.Out > 0 ? "<color=#8affa0>x" + (p.Out / 100.0).ToString("#,0.00") + "\n<size=75%>" + (p.Out >= 100 ? "+" : "-") + Kit.N(Math.Abs(PartyRules.Pay(p.Amount, p.Out) - p.Amount)) + "</size></color>" : Kit.N(p.Amount); }
        void Plot(float t, double m) { float k = Mathf.Min(1, t / 9), sx = 1.2f * k, top = Mathf.Max(1.6f, (float)m); line.positionCount = 32; for (int i = 0; i < 32; i++) { float q = i / 31f; line.SetPosition(i, new Vector3(-1.08f + sx * q, -.6f + .9f * (float)((Crash.At(t * q) - Crash.Start) / top), 0)); } Big.color = m < 1 ? new Color(.62f, .66f, .85f) : Color.white; Vector3 e = line.GetPosition(31), d = e - line.GetPosition(27); rocket.localPosition = e + Vector3.back * .06f; rocket.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg - 90 + Mathf.Sin(t * 9) * 5); Big.text = "x" + m.ToString("#,0.00"); }
        void Cash() { if (!riding) return; riding = false; cash.On = false; int c = (int)Math.Round(at * 100); Owe(PartyRules.Pay(unit, c)); ShareOut(c); var me = In.Find(p => p.Me); if (me != null) me.Out = c; List(); Busy = false; Settle("You jumped off at x" + at.ToString("#,0.00")); }
        protected override void SomeoneOut(P p) { if (!IsNear) return; C.Sfx.Play("cash", Display.position, .4f); C.Flyer(Display.TransformPoint(.6f, RowY - In.IndexOf(p) * RowH, -.1f), p.Name + " x" + (p.Out / 100.0).ToString("0.00"), .05f); }
        protected override IEnumerator Play_(int seed)
        {
            double end = PartyRules.Rocket(seed); riding = Mine_; unit = Staked; at = Crash.Start; cash.On = riding; Say(riding ? "Lift off! Jump off any time.\nBelow x1.00 you get part of your bet back" : "Lift off! Join the next one"); if (IsNear) hum = C.Sfx.Play("ball_roll", Display.position, .4f, .6f, true);
            for (float t = 0; ; ) { t += Time.deltaTime; double m = Math.Min(Crash.At(t), end); if (m < end) at = m; Plot(t, m); if (hum != null) hum.pitch = .6f + Mathf.Min(1.6f, (float)m * .12f); if (m >= end) break; yield return null; }
            Sound.Stop(ref hum); cash.On = false; Big.text = "x" + end.ToString("#,0.00"); Big.color = Mat.Red; rocket.gameObject.SetActive(false); if (IsNear) { C.Sfx.Play("explode", Display.position, .7f); C.Burst(rocket.position, 1, Mat.Red, Mat.GoldC); } if (riding) { riding = false; Settle("The rocket blew at x" + end.ToString("#,0.00")); Busy = false; } else if (!Mine_) Say("The rocket blew at x" + end.ToString("#,0.00")); yield return new WaitForSeconds(4);
        }
        protected override void QuitRunning() { if (!riding) return; riding = false; Owe(PartyRules.Pay(unit, (int)Math.Round(at * 100))); }
        protected override void Quiet() { Sound.Stop(ref hum); }
    }
}
