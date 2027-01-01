using System;
using System.Collections;
using System.Collections.Generic;
using BeatGamesCasino.Logic;
using TMPro;
using UnityEngine;

namespace BeatGamesCasino
{
    /// <summary>One playable game. Notes are taken when a bet is placed; once a result is decided it is owed, and paid even if the player walks out mid-animation.</summary>
    public abstract partial class Station : MonoBehaviour
    {
        public int Id; public string Title; protected Transform Ui; protected TextMeshPro Status, BetText, Money; protected long Bet = 100, Staked; long want = 100; long owed; protected bool Busy; public bool IsNear { get; private set; }
        static readonly long[] Steps = MakeSteps(); static long[] MakeSteps() { var l = new List<long>(); for (long k = 10; k <= 1000000000000; k *= 10) { l.Add(k); l.Add(k * 5 / 2); l.Add(k * 5); } return l.ToArray(); }
        protected static Casino C { get { return Casino.I; } }
        protected static readonly Color Go_ = Mat.Hex(0x19c37d), Gray = Mat.Hex(0x5a6080), Gold = Mat.GoldC, Purple = Mat.Hex(0xa050ff); protected static Color Red { get { return Mat.Red; } } protected static Color Blue { get { return Mat.Blue; } }

        public void Init(int id, string title) { Id = id; Title = title; Ui = Kit.Node(transform, "ui").transform; MakeRoots(); var b = new MB(); Build(b); b.Go(transform, "body"); foreach (var btn in Ui.GetComponentsInChildren<Btn>()) btn.enabled = true; Idle(); Ui.gameObject.SetActive(false); }
        protected abstract void Build(MB b);
        protected virtual void Idle() { }
        protected virtual void Abandon() { }
        public virtual void Remote(int[] d) { }
        public void Near(bool n) { if (IsNear == n) return; IsNear = n; Ui.gameObject.SetActive(n); }
        public void Leave() { StopAllCoroutines(); Abandon(); if (Perks && (owed > 0 || Staked > 0)) C.Wallet.GamePlayed(); if (owed > 0) { long o = owed; owed = 0; Returned += o; C.Wallet.Add(o); } Staked = 0; Busy = false; Quiet(); Gone(); Idle(); }
        protected virtual void Quiet() { }

        protected bool Stake(long v) { if (Locked) { C.Sfx.Play("denied", transform.position + Vector3.up, .6f); return false; } if (!Seated()) { C.Sfx.Play("denied", transform.position + Vector3.up, .6f); Say("This table is full"); return false; } Touch(); if (C.Wallet.TryBet(v)) { Staked += v; Taken += v; C.Sfx.Play("chip1", transform.position + Vector3.up, .7f); return true; } C.Sfx.Play("denied", transform.position + Vector3.up, .6f); Say(C.Wallet.Locked ? "You reached your daily limit. Betting opens again tomorrow" : v > C.Wallet.Room && v <= C.Wallet.Balance ? "That would go over your daily limit" : C.Wallet.Balance == 0 ? "Out of Bloqs! Clear maps to earn more" : "Not enough Bloqs for that bet", Red); return false; }
        protected void Refund(long v) { if (v <= 0) return; Staked -= v; Returned += v; C.Wallet.Unbet(v); }
        protected void Owe(long v) { owed = Math.Min(Wallet.Biggest, owed + Math.Max(0, Math.Min(Wallet.Biggest, v))); }
        protected long TakeOwed() { long o = owed; owed = 0; return o; }
        /// <summary>Every finished bet: game, staked, paid back, result. Goes to the log so a payout can always be checked.</summary>
        public static Action<Station, long, long, string> Settled; public long Taken, Returned;
        /// <summary>Shows the result and pays whatever is owed.</summary>
        /// <summary>Drinks and happy hour count here. Not where players win from each other, or passing a pot around would make Bloqs out of nothing.</summary>
        protected virtual bool Perks { get { return true; } }
        protected virtual string LoseSound { get { return "lose"; } }
        protected void Settle(string msg)
        {
            long extra = 0, o = owed, s = Staked; owed = 0; Staked = 0; if (s > 0) { long x = Perks ? C.Wallet.Adjust(s, o) : 0; if (Perks) C.Wallet.GamePlayed(); if (o + x >= 0) o = Math.Min(o + x, Wallet.Biggest); else { extra = C.Wallet.Take(-(o + x)); o = 0; Returned -= extra; } } Net = o - extra - s; NetAt = Time.time; if (Settled != null) Settled(this, s, o - extra, msg); Returned += o; if (o > 0) C.Wallet.Add(o); Vector3 p = transform.position + Vector3.up * 1.2f;
            if (o > s) { Say(msg + "\n<color=#ffc04a>+" + Kit.N(o - s) + " Bloqs</color>  on " + Kit.N(s), Color.white); C.Win(p, transform, o - s, s); }
            else if (o == s && s > 0) { Say(msg + "\nBet returned", Color.white); C.Sfx.Play("chip2", p); }
            else if (o > 0) { Say(msg + "\n" + Kit.N(o) + " of " + Kit.N(s) + " back", Color.white); C.Sfx.Play("chip2", p); }
            else { Say(s > 0 ? msg + "\nLost " + Kit.N(s + extra) : msg, new Color(.75f, .75f, .85f)); if (s > 0 && LoseSound != null) C.Sfx.Play(LoseSound, p, .5f); }
        }
        protected void Say(string s, Color? c = null) { if (Status != null) { Status.text = s; Status.color = c ?? Color.white; } }
        protected void Share(params int[] d) { C.Share(Id, d); }

        // ---- shared controls
        protected Transform Panel(MB b, Vector3 pos, float tilt, float w, float h) { b.At(pos.x, pos.y, pos.z, tilt); b.K = Mat.Black; b.Box(0, 0, .02f, w, h, .04f, .01f); b.K = Mat.Gold; b.Tube(MB.Rounded(new Vector3(0, 0, .006f), w + .004f, h + .004f, .016f), .0055f, true, 6); b.Origin(); var pn = Kit.Node(Ui, "panel", pos, Quaternion.Euler(tilt, 0, 0)).transform; Hit.On(Kit.Node(pn, "backing", new Vector3(0, 0, .03f)), Vector3.zero, new Vector3(w, h, .02f), _ => { }).Dead = true; return pn; } // a greyed-out button must not let the laser through to the felt behind
        protected void BetBar(Transform p, float x, float y, Action changed = null)
        {
            Btn.Make(p, "-", new Vector3(x - .125f, y), .055f, .055f, Gray, () => Step(-1, changed), .03f); Btn.Make(p, "+", new Vector3(x + .125f, y), .055f, .055f, Gray, () => Step(1, changed), .03f);
            Btn.Make(p, "MAX", new Vector3(x + .19f, y), .065f, .055f, Gray, () => { if (Busy) return; want = Math.Max(1, BetCap); FitBet(); if (changed != null) changed(); }, .02f); BetText = Kit.Text(p, "", new Vector3(x, y, -.004f), .024f, Gold, .2f); ShowBet();
        }
        void Step(int d, Action changed) 
        {
            if (Busy) return; long n = d > 0 ? Steps[Steps.Length - 1] : Steps[0]; if (d > 0) { foreach (long s in Steps) if (s > Bet) { n = s; break; } n = Math.Min(n, Math.Max(1, BetCap)); } else foreach (long s in Steps) if (s < Bet) n = s;
            want = n; FitBet(); if (changed != null) changed();
        }
        /// <summary>The biggest bet this game takes right now: what you have, within your daily limit.</summary>
        protected virtual long BetCap { get { return C.Wallet.Room; } }
        /// <summary>Keeps the bet within what you have, and brings your chosen bet back when you can afford it again. Never runs in the middle of a hand.</summary>
        void FitBet() { if (Busy || BetText == null) return; long cap = BetCap, b = cap > 0 ? Math.Min(want, cap) : Math.Min(want, 10); if (b == Bet) return; Bet = b; ShowBet(); }
        /// <summary>Rolls a result. A lucky drink rolls twice and keeps the better one, an unlucky one the worse.</summary>
        protected static T Luck<T>(Func<T> roll, Func<T, long> worth) { T a = roll(); int l = C.Wallet.Luck; if (l == 0) return a; T b = roll(); return worth(b) > worth(a) == l > 0 ? b : a; }
        void ShowBet() { BetText.text = Kit.N(Bet); }
        protected void MoneyText(Transform p, float x, float y) { Money = Kit.Text(p, "", new Vector3(x, y, -.004f), .02f, Color.white, .3f); C.Wallet.Changed += _ => ShowMoney(); ShowMoney(); }
        void ShowMoney() { if (Money != null) Money.text = "<color=#ff5a70>\u25BC</color> " + Kit.N(C.Wallet.Balance); }
        /// <summary>Standard console along a table edge: message, a row of actions, and the bet.</summary>
        protected Btn[] Console(MB b, float z, float w, string[] labels, Color[] cols, Action<int> act, Action betChanged = null, float y = .93f)
        {
            DeskAt = new Vector3(0, y, z); var db = new MB(); var p = Panel(db, DeskAt, 50, w, .3f); p.SetParent(Desk, false); db.Go(DeskBody, "console"); Status = Kit.Text(p, "", new Vector3(0, .098f, -.004f), .022f, Color.white, w); var r = new Btn[labels.Length]; float bw = Mathf.Min(.17f, (w - .04f) / labels.Length - .012f);
            for (int i = 0; i < labels.Length; i++) { int k = i; r[i] = Btn.Make(p, labels[i], new Vector3((i - (labels.Length - 1) / 2f) * (bw + .012f), .005f), bw, .068f, cols[i], () => act(k)); }
            BetBar(p, -w * .25f, -.095f, betChanged); MoneyText(p, w * .25f, -.095f); return r;
        }
        protected static float Yaw(float a) { return Mathf.Repeat(a, 360); }
    }

    public class ChipStack
    {
        readonly GameObject g; readonly MeshFilter f; public long Amount; static readonly long[] D = { 10000, 5000, 1000, 500, 100, 50, 10 }; static readonly int[] Cl = { 0xe8e8f4, 0xff8a1e, 0xffc04a, 0x8a3cff, 0x202030, 0xd81e3c, 0x2a80e0 };
        public Transform T { get { return g.transform; } }
        public ChipStack(Transform parent, Vector3 pos, bool ghost = false) { if (!ghost) { var s = parent.GetComponentInParent<Station>(true); if (s != null) s.OwnChips.Add(this); } g = Kit.Go(parent, "chips", null, Kit.Solid); g.transform.localPosition = pos; f = g.GetComponent<MeshFilter>(); g.SetActive(false); }
        public static void Chip(MB b, float x, float y, float z, Color c, float r = .021f)
        {
            b.K = new Mat(c, .55f); b.Cyl(x, y, z, r, .006f, 16, .001f); b.K = new Mat(Color.Lerp(c, Color.white, .75f), .4f);
            for (int k = 0; k < 6; k++) { float a = k * Mathf.PI / 3; Vector3 o = new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)), t = new Vector3(o.z, 0, -o.x) * r * .2f, m = new Vector3(x, y, z); b.Poly(Vector3.up, m + o * r * .97f + t + Vector3.up * .0063f, m + o * r * .97f - t + Vector3.up * .0063f, m + o * r * .72f - t + Vector3.up * .0063f, m + o * r * .72f + t + Vector3.up * .0063f); b.Poly(o, m + o * r * 1.01f + t + Vector3.up * .0055f, m + o * r * 1.01f - t + Vector3.up * .0055f, m + o * r * 1.01f - t + Vector3.up * .0005f, m + o * r * 1.01f + t + Vector3.up * .0005f); }
        }
        public void Set(long v)
        {
            if (v == Amount) return; Amount = v; if (f.sharedMesh != null) UnityEngine.Object.Destroy(f.sharedMesh); g.SetActive(v > 0); if (v <= 0) return;
            var b = new MB(); int n = 0; long r = v; for (int i = 0; i < D.Length && n < 14; i++) while (r >= D[i] && n < 14) { r -= D[i]; b.At(0, 0, 0, 0, n * 37); Chip(b, (n % 3 - 1) * .0012f, n * .0065f, 0, Mat.Hex(Cl[i])); n++; }
            if (n == 0) Chip(b, 0, 0, 0, Mat.Hex(0x2a80e0)); f.sharedMesh = b.Build("chips");
        }
        public Vector3 Pos { set { g.transform.localPosition = value; } }
    }

    public class CardView
    {
        public readonly Transform T; readonly MeshFilter f; public int Card = -1; static readonly Mesh[] meshes = new Mesh[52]; public const float W = .118f, H = .166f, Step = .124f; // Step: from one card to the next in a row
        public CardView(Transform parent, bool ghost = false) { if (!ghost) { var s = parent.GetComponentInParent<Station>(true); if (s != null) s.OwnCards.Add(this); } T = Kit.Go(parent, "card", null, Kit.Textured("cards")).transform; f = T.GetComponent<MeshFilter>(); T.gameObject.SetActive(false); }
        static Mesh M(int c)
        {
            if (meshes[c] != null) return meshes[c]; var b = new MB { K = new Mat(Color.white, .45f) }; var o = new List<Vector2>(); float r = .008f;
            for (int q = 0; q < 4; q++) { var m = new Vector2(q == 0 || q == 3 ? 1 : -1, q < 2 ? 1 : -1); for (int s = 0; s <= 3; s++) { float a = (q * 90 + s * 30) * Mathf.Deg2Rad; o.Add(new Vector2(m.x * (W / 2 - r), m.y * (H / 2 - r)) + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r); } }
            for (int side = 0; side < 2; side++)
            {
                float u0 = side == 0 ? c % 13 : 0, v0 = side == 0 ? c / 13 : 4; var p = new Vector3[o.Count]; var uv = new Vector2[o.Count];
                for (int i = 0; i < o.Count; i++) { p[i] = new Vector3(o[i].x, o[i].y, side == 0 ? -.0006f : .0006f); float x = (side == 0 ? o[i].x : -o[i].x) / W + .5f, y = o[i].y / H + .5f; uv[i] = new Vector2((u0 + Mathf.Lerp(.012f, .988f, x)) / 13, 1 - (v0 + 1 - Mathf.Lerp(.012f, .988f, y)) / 5); }
                b.Poly(side == 0 ? Vector3.back : Vector3.forward, p, uv);
            }
            meshes[c] = b.Build("card"); meshes[c].hideFlags = HideFlags.DontUnloadUnusedAsset; return meshes[c];
        }
        public void Show(int c, Vector3 p, Quaternion r, float scale = 1) { Card = c; f.sharedMesh = M(c); T.localPosition = p; T.localRotation = r; T.localScale = Vector3.one * scale; T.gameObject.SetActive(true); }
        public void Hide() { T.gameObject.SetActive(false); }
    }

    /// <summary>Half-moon felt table with a dealer and animated cards.</summary>
    public abstract class CardTable : Station
    {
        protected Dealer Croupier; protected readonly List<CardView> Views = new List<CardView>(); int used; protected Btn[] B; protected int Choice; protected const float Top = .905f; protected static readonly Quaternion Up = Quaternion.Euler(90, 0, 0), Down = Over(0); /* the shoe stands within the dealer's reach, and cards come out of the slot in front */ static readonly Vector3 ShoePos = new Vector3(.52f, .955f, .36f); const float ShoeTurn = 25; static readonly Vector3 Slot = new Vector3(.52f, Top + .012f, .36f) + Quaternion.Euler(0, ShoeTurn, 0) * new Vector3(0, 0, -.115f);
        /// <summary>A card on the table while it is turned over its long side: 0 is face down, 1 face up.</summary>
        static Quaternion Over(float k) { return Quaternion.Euler(90, 0, 0) * Quaternion.Euler(0, 180 * (1 - k), 0); }
        public override int Seats { get { return 4; } }
        /// <summary>How much of full size a hand is drawn at when the table is shared.</summary>
        protected virtual float SeatScale { get { return .45f; } }
        static Vector3 Out(int seat, out Quaternion r) { float a = (seat - 1.5f) * 36; r = Quaternion.Euler(0, -a, 0); return r * Vector3.back; }
        protected override void LanePlay(int seat, Transform t) { if (seat < 0) { t.localPosition = Vector3.zero; t.localRotation = Quaternion.identity; t.localScale = Vector3.one; return; } Quaternion r; Vector3 d = Out(seat, out r); float s = SeatScale; t.localRotation = r; t.localScale = Vector3.one * s; t.localPosition = new Vector3(0, Top, .5f) + d * .95f - r * (new Vector3(0, Top, -.4f) * s); }
        protected override void LaneDesk(int seat, Transform t) { if (seat < 0) { t.localPosition = Vector3.zero; t.localRotation = Quaternion.identity; t.localScale = Vector3.one; return; } Quaternion r; Vector3 d = Out(seat, out r); const float s = .72f; t.localRotation = r; t.localScale = Vector3.one * s; t.localPosition = new Vector3(0, DeskAt.y, .5f) + d * 1.28f - r * (DeskAt * s); }
        public override Vector3 SeatPoint(int seat) { Quaternion r; return new Vector3(0, 0, .5f) + Out(seat, out r) * 1.75f; }
        protected void Table(MB b, string felt, Color accent)
        {
            const float R = 1.1f, Z = .5f; var o = new List<Vector2>(); for (int i = 0; i <= 28; i++) { float a = Mathf.PI * i / 28; o.Add(new Vector2(Mathf.Cos(a) * R, Z - Mathf.Sin(a) * R)); }
            b.K = Mat.Wood; b.Prism(o, .80f, .895f); b.K = Mat.Gold; for (int i = 1; i < 28; i++) b.Sphere(new Vector3(o[i].x * 1.0f, .86f, Z + (o[i].y - Z)), .011f, 6); b.K = Mat.Leather; var rail = new List<Vector3>(); foreach (var q in o) rail.Add(new Vector3(q.x, .905f, q.y)); b.Tube(rail, .058f, false, 14); for (int i = 0; i < 5; i++) { float a = Mathf.PI * (i + .5f) / 5; b.K = Mat.Gold; b.Lathe(new Vector3(Mathf.Cos(a) * 1.02f, .899f, Z - Mathf.Sin(a) * 1.02f), 20, new Vector2(.036f, 0), new Vector2(.043f, .006f), new Vector2(.036f, .008f), new Vector2(.033f, 0)); b.K = Mat.Black; b.Lathe(new Vector3(Mathf.Cos(a) * 1.02f, .899f, Z - Mathf.Sin(a) * 1.02f), 20, new Vector2(.033f, .001f), new Vector2(0, .001f)); } b.K = Mat.Neon(accent, .9f); var strip = new List<Vector3>(); foreach (var q in o) strip.Add(new Vector3(q.x * .985f, .812f, Z + (q.y - Z) * .985f)); b.Tube(strip, .007f, false, 6);
            b.K = Mat.Walnut; b.Lathe(new Vector3(0, 0, .12f), 32, new Vector2(.42f, 0), new Vector2(.42f, .05f)); b.Round(new Vector3(0, 0, .12f), 32, 1, 1, 0, 360, 0, new Vector2(.42f, .05f), new Vector2(.3f, .09f), new Vector2(.15f, .2f), new Vector2(.2f, .38f), new Vector2(.13f, .56f), new Vector2(.2f, .7f), new Vector2(.44f, .82f)); b.K = Mat.Gold; b.Tube(Circle(.158f, .56f, .12f), .014f, true, 8); b.K = Mat.Gold; b.Tube(Circle(.42f, .055f, .12f), .008f, true, 6);
            // chip tray and shoe
            b.K = Mat.Black; b.Box(-.02f, .915f, .43f, .62f, .025f, .11f, .008f); int[] cl = { 0x2a80e0, 0xd81e3c, 0x202030, 0x8a3cff, 0xffc04a, 0xff8a1e, 0xe8e8f4 }; for (int k = 0; k < 7; k++) for (int j = 0; j < 9; j++) { b.At(-.26f + k * .08f, .938f, .385f + j * .0095f, 90); b.K = new Mat(Mat.Hex(cl[k]) * (j % 2 == 0 ? 1 : .75f), .5f); b.Cyl(0, 0, 0, .024f, .008f, 12, .001f); }
            b.At(ShoePos.x, .905f, ShoePos.z, 0, ShoeTurn); b.K = new Mat(Mat.Hex(0x101018), .9f); b.Box(0, .055f, .045f, .13f, .1f, .21f, .012f); foreach (int s in new[] { -1, 1 }) b.Box(s * .0605f, .032f, -.075f, .009f, .054f, .06f, .004f); b.Box(0, .003f, -.02f, .13f, .008f, .17f, .003f); b.K = Mat.White; b.Box(0, .045f, -.062f, .102f, .06f, .006f, .002f); b.K = Mat.Gold; b.Tube(MB.Rounded(new Vector3(0, .055f, -.0605f), .118f, .088f, .012f), .0025f, true, 8); b.Origin();
            b.K = new Mat(Color.white, .02f); // felt
            var fm = new MB { K = new Mat(Color.white, .04f) }; var fp = new Vector3[29]; var uv = new Vector2[29]; for (int i = 0; i < 29; i++) { Vector2 q = new Vector2(o[i].x * .965f, Z + (o[i].y - Z) * .965f); fp[i] = new Vector3(q.x, .8965f, q.y); uv[i] = new Vector2(q.x / 2.2f + .5f, 1 - (Z - q.y) / 1.1f); } fm.Poly(Vector3.up, fp, uv); fm.Go(transform, "felt", Kit.Textured(felt));
            Kit.Solidify(transform, new Vector3(0, .45f, .28f), new Vector3(2.15f, .9f, .5f)); Kit.Solidify(transform, new Vector3(0, .45f, -.22f), new Vector3(1.6f, .9f, .55f)); Croupier = Dealer.Make(this, new Vector3(0, 0, .72f), accent, new Vector3(-.4f, .8975f, .4f), ShoePos + new Vector3(-.03f, .056f, .03f)); Croupier.Tidy(new Vector3(-.26f, .964f, .42f), new Vector3(-.1f, .964f, .42f), new Vector3(-.18f, .964f, .42f), new Vector3(-.02f, .964f, .42f)); Kit.Pool(transform, new Vector3(0, .012f, 0), 3f, 2.4f, Kit.Shadow, new Color(0, 0, 0, .8f));
        }
        protected static Vector3[] Circle(float r, float y, float z, int n = 28) { var p = new Vector3[n]; for (int i = 0; i < n; i++) { float a = i * Mathf.PI * 2 / n; p[i] = new Vector3(Mathf.Sin(a) * r, y, z + Mathf.Cos(a) * r); } return p; }
        protected override void Idle() { Clear(); Say("Place your bet"); Enable(0); }
        protected void Enable(params int[] on) { for (int i = 0; i < B.Length; i++) B[i].On = Array.IndexOf(on, i) >= 0; }
        protected void Clear() { foreach (var v in Views) v.Hide(); used = 0; }
        protected CardView Next() { if (used == Views.Count) Views.Add(new CardView(Play)); return Views[used++]; }
        protected IEnumerator Ask(params int[] on) { Choice = -1; Enable(on); while (Choice < 0) yield return null; Enable(); }
        protected void Pick(int i) { Choice = i; if (!Busy && i == 0) Begin(); }
        protected abstract void Begin();
        protected CardView Dealt;
        protected IEnumerator Deal(int card, Vector3 to, bool up, float scale = 1)
        {
            var v = Next(); Dealt = v; bool held = Croupier.Take(v, Slot); for (float w = 0; held && w < .2f && !Croupier.There(v); w += Time.deltaTime) yield return null; C.Sfx.Play("card" + UnityEngine.Random.Range(1, 3), Play.TransformPoint(to), .8f, UnityEngine.Random.Range(.95f, 1.08f)); Vector3 from = Play.InverseTransformPoint(transform.TransformPoint(Slot)); to.y += used * .0004f;
            for (float t = 0; t < 1; t += Time.deltaTime / .32f) { float e = Kit.Ease(t); Vector3 p = Vector3.Lerp(from, to, e); p.y += Mathf.Sin(e * Mathf.PI) * (up ? .055f : .015f); v.Show(card, p, Over(up ? Mathf.Clamp01((e - .36f) / .56f) : 0), scale); if (held) { held = Croupier.Drag(v, transform.InverseTransformPoint(Play.TransformPoint(p)) + Vector3.forward * .025f); if (up && e > .3f) { held = false; Croupier.Let(v); } } yield return null; }
            v.Show(card, to, up ? Up : Down, scale); if (held) Croupier.Let(v); yield return new WaitForSeconds(.08f);
        }
        protected IEnumerator Flip(CardView v, int card)
        {
            Vector3 p = v.T.localPosition, on = transform.InverseTransformPoint(v.T.position); bool held = Croupier.Take(v, on); for (float w = 0; held && w < .3f && !Croupier.There(v); w += Time.deltaTime) yield return null; C.Sfx.Play("card3", v.T.position, .8f); float s = v.T.localScale.x; for (float t = 0; t < 1; t += Time.deltaTime / .28f) { float e = Kit.Ease(t); v.Show(card, p + Vector3.up * Mathf.Sin(e * Mathf.PI) * .06f, Over(e), s); if (held) { held = Croupier.Drag(v, on + new Vector3(.02f + .05f * e, .012f + Mathf.Sin(e * Mathf.PI) * .11f, .02f)); if (e > .55f) { held = false; Croupier.Let(v); } } yield return null; } v.Show(card, p, Up, s);
        }
        protected IEnumerator Slide(CardView v, Vector3 to) { Vector3 a = v.T.localPosition; for (float t = 0; t < 1; t += Time.deltaTime / .2f) { v.T.localPosition = Vector3.Lerp(a, to, Kit.Ease(t)); yield return null; } v.T.localPosition = to; }
    }

    /// <summary>Upright electronic machine with a tilted screen and a button deck.</summary>
    public abstract class ScreenGame : Station
    {
        protected Transform Screen, Deck; protected const float SW = .84f, SH = .6f;
        protected void Cabinet(MB b, Color accent)
        {
            var side = new[] { new Vector2(-.13f, 0), new Vector2(-.13f, .09f), new Vector2(-.19f, .11f), new Vector2(-.2f, .72f), new Vector2(-.24f, .79f), new Vector2(-.36f, .84f), new Vector2(-.4f, .875f), new Vector2(-.385f, .915f), new Vector2(-.17f, 1.02f), new Vector2(-.1f, 1.07f), new Vector2(-.045f, 1.2f), new Vector2(-.03f, 1.55f), new Vector2(-.06f, 1.7f), new Vector2(-.14f, 1.78f), new Vector2(-.17f, 1.84f), new Vector2(-.17f, 2.02f), new Vector2(-.13f, 2.09f), new Vector2(-.05f, 2.12f), new Vector2(.36f, 2.12f) };
            foreach (int s in new[] { -1, 1 }) { b.K = new Mat(Color.Lerp(accent * .13f, Mat.Hex(0x14101a), .5f), .85f); b.Side(side, .38f, s * .47f - .022f, s * .47f + .022f); b.K = Mat.Gold; var e = new List<Vector3>(); for (int i = 2; i < side.Length - 1; i++) e.Add(new Vector3(s * .47f, side[i].y, side[i].x)); b.Tube(e, .0075f, false, 6); }
            b.K = Mat.Walnut; b.Box(0, .45f, .1f, .9f, .72f, .52f, .01f); b.K = Mat.Gold; b.Plate(new Vector3(0, .47f, -.175f), .66f, .5f, .04f, .02f); b.K = new Mat(accent * .2f, .3f).As(2); b.Plate(new Vector3(0, .47f, -.18f), .62f, .46f, .03f, .01f, .004f); b.K = Mat.Black; b.Box(0, .05f, .1f, .88f, .1f, .44f, .01f); b.Box(0, 1.35f, .22f, .9f, 1.0f, .3f, .01f); b.Box(0, 1.94f, .14f, .9f, .32f, .46f, .01f);
            b.K = Mat.Gold; b.At(0, .9f, -.24f, 62); b.Box(0, 0, .036f, .9f, .32f, .05f, .012f); b.K = new Mat(Mat.Hex(0x0b0b12), .95f); b.Box(0, 0, .022f, .87f, .29f, .045f, .006f); b.Origin();
            b.At(0, 1.35f, -.005f, 8); b.K = Mat.Gold; b.Plate(new Vector3(0, 0, .004f), SW + .05f, SH + .05f, .035f, .03f, .01f); b.K = new Mat(Mat.Hex(0x070914), .92f, 0, .25f); b.Plate(Vector3.zero, SW + .012f, SH + .012f, .022f, .01f, .003f); b.Origin(); b.K = Mat.Chrome; for (int k = 0; k < 9; k++) foreach (int s in new[] { -1, 1 }) b.Box(s * .26f + (k - 4) * .026f, 1.715f, -.0f, .012f, .05f, .07f, .004f); b.Sign(new Vector3(0, 1.935f, -.13f), .84f, .19f, accent);
            Screen = Kit.Node(transform, "screen", new Vector3(0, 1.35f, -.009f), Quaternion.Euler(8, 0, 0)).transform; Deck = Kit.Node(Ui, "deck", new Vector3(0, .904f, -.248f), Quaternion.Euler(62, 0, 0)).transform;
            Kit.Text(transform, Title, new Vector3(0, 1.935f, -.136f), .075f, Mat.Hex(0xfff0d0), .72f); Kit.Solidify(transform, new Vector3(0, 1, .1f), new Vector3(.96f, 2, .6f)); Kit.Pool(transform, new Vector3(0, .012f, 0), 1.7f, 1.5f, Kit.Shadow, new Color(0, 0, 0, .85f));
        }
        protected void DeckBase(float y = -.09f) { Status = Kit.Text(Ui, "", Screen.localPosition + Screen.localRotation * new Vector3(0, SH / 2 - .05f, -.012f), .03f, Color.white, SW, TextAlignmentOptions.Center, Screen.localRotation); BetBar(Deck, -.24f, y); MoneyText(Deck, .22f, y); }
    }

    /// <summary>Clickable grid of numbered cells drawn as one mesh.</summary>
    public class Grid
    {
        readonly byte[] raw; readonly Mesh m; readonly Color[] col; readonly Vector2[] uv, gm; public readonly int W, H; readonly float s; public Transform T;
        public Grid(Transform parent, Vector3 pos, int w, int h, float cell, Transform ui, Action<int> click)
        {
            W = w; H = h; s = cell; raw = new byte[w * h * 5]; var st = parent.GetComponentInParent<Station>(true); if (st != null) st.Board = this; var b = new MB { K = new Mat(Color.white, .4f) }; for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) b.Face(Centre(x + y * w), cell * .94f, cell * .94f); m = b.Build("grid"); col = m.colors; uv = m.uv; gm = m.uv2; T = Kit.Go(parent, "grid", m, Kit.Textured("digits")).transform; T.localPosition = pos;
            var g = Kit.Node(ui, "gridhit"); g.transform.SetPositionAndRotation(T.position, T.rotation); Hit.On(g, Vector3.zero, new Vector3(w * cell, h * cell, .03f), p => { int x = (int)((p.x / s) + W / 2f), y = (int)(H / 2f - p.y / s); if (x >= 0 && y >= 0 && x < W && y < H) click(y * W + x); });
        }
        public Vector3 Centre(int i) { return new Vector3((i % W + .5f - W / 2f) * s, (H / 2f - i / W - .5f) * s, 0); }
        public void Write(System.IO.BinaryWriter w) { w.Write((byte)(W * H)); w.Write(raw); }
        public void Read(byte[] b) { int n = W * H; if (b.Length != n * 5 + 1 || b[0] != n) return; for (int i = 0; i < n; i++) { int k = 1 + i * 5; if (b[k] < 100) Set(i, b[k], new Color32(b[k + 1], b[k + 2], b[k + 3], 255), b[k + 4] / 255f); } Apply(); }
        public void Set(int i, int digit, Color c, float glow) { Color32 q = c; int z = i * 5; raw[z] = (byte)digit; raw[z + 1] = q.r; raw[z + 2] = q.g; raw[z + 3] = q.b; raw[z + 4] = (byte)(Mathf.Clamp01(glow) * 255); float u = digit % 10 * 102 / 1024f, v = 1 - (digit / 10 + 1) * 102 / 1024f, d = 102 / 1024f; int k = i * 4; uv[k] = new Vector2(u, v); uv[k + 1] = new Vector2(u, v + d); uv[k + 2] = new Vector2(u + d, v + d); uv[k + 3] = new Vector2(u + d, v); c = Kit.Lin(c); c.a = glow; for (int j = 0; j < 4; j++) col[k + j] = c; }
        public void Apply() { m.colors = col; m.uv = uv; }
    }
}
