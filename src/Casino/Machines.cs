using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using BeatGamesCasino.Logic;
using TMPro;
using UnityEngine;

namespace BeatGamesCasino
{
    /// <summary>Mechanical three-reel machine: real curved reels, a pull handle, five lit lines.</summary>
    public class SlotCabinet : Station
    {
        protected override bool Mirrors { get { return false; } }
        protected override bool Showing { get { return spinning; } }
        protected override string LoseSound { get { return null; } } // a losing spin just goes quiet, like the real thing
        public int Theme; SlotMachine m; readonly Transform[] reels = new Transform[3]; readonly float[] ang = new float[3]; Transform lever; Btn spin, auto; readonly Renderer[] lines = new Renderer[5]; bool spinning, autoOn; AudioSource whirr; Renderer topper; float lamp; const float RR = .3f, RW = .15f, WY = 1.2f, RZ = .06f; static Color[] Acc;
        static Mesh[] reelMesh = new Mesh[9];
        protected override void Build(MB b)
        {
            Acc = new[] { Mat.Red, Mat.Blue, Mat.Hex(0x3fe0ff) }; m = SlotMachine.All[Theme]; Color ac = Acc[Theme]; Mat body = new Mat(Theme == 0 ? Mat.Hex(0x3a0c18) : Theme == 1 ? Mat.Hex(0x0c1c3c) : Mat.Hex(0x122a34), .8f, .1f);
            var side = MB.Bend(new[] { new Vector2(-.17f, 0), new Vector2(-.17f, .1f), new Vector2(-.235f, .12f), new Vector2(-.245f, .55f), new Vector2(-.27f, .74f), new Vector2(-.36f, .82f), new Vector2(-.415f, .855f), new Vector2(-.42f, .9f), new Vector2(-.385f, .93f), new Vector2(-.27f, 1f), new Vector2(-.25f, 1.05f), new Vector2(-.245f, 1.4f), new Vector2(-.27f, 1.47f), new Vector2(-.275f, 1.86f), new Vector2(-.255f, 1.94f), new Vector2(-.18f, 1.99f), new Vector2(-.05f, 2.0f), new Vector2(.43f, 2.0f) }, .07f);
            foreach (int s in new[] { -1, 1 }) { b.K = body; b.Side(side, .43f, s * .365f - .02f, s * .365f + .02f); b.K = Mat.Gold; var e = new List<Vector3>(); foreach (var q in side) if (q.y > .13f && q.x < .4f) e.Add(new Vector3(s * .365f, q.y, q.x)); b.Tube(e, .009f, false, 10); }
            b.K = Mat.Black; b.Box(0, .05f, .1f, .7f, .1f, .5f, .01f); b.Box(0, 1.7f, .1f, .69f, .56f, .56f, .01f); b.Box(0, 1.2f, .41f, .7f, .56f, .04f, .005f); foreach (int s in new[] { -1, 1 }) b.Box(s * .29f, 1.2f, .1f, .1f, .52f, .6f, .004f); // a closed cabinet: back wall and cheeks right up to the reels
            b.K = new Mat(Mat.Hex(0x2a2a30), .5f); for (int i = 0; i < 3; i++) foreach (int s in new[] { -1, 1 }) { var rim = new Vector3[40]; for (int j = 0; j < 40; j++) { float a = j * Mathf.PI / 20; rim[j] = new Vector3((i - 1) * .16f + s * (RW / 2 - .001f), WY + Mathf.Sin(a) * (RR - .003f), RZ + .02f + Mathf.Cos(a) * (RR - .003f)); } b.Poly(Vector3.right * s, rim); } b.Box(0, 1.41f, -.21f, .69f, .115f, .02f, .004f); b.Box(0, .99f, -.21f, .69f, .11f, .02f, .004f); b.K = body; b.Box(0, .5f, .1f, .69f, .82f, .62f, .01f);
            b.K = Mat.Gold; b.Plate(new Vector3(0, .645f, -.225f), .62f, .25f, .03f, .02f); b.K = new Mat(ac * .22f, .9f, 0, .3f); b.Plate(new Vector3(0, .645f, -.231f), .58f, .21f, .022f, .01f, .003f); var art = new MB { K = new Mat(Color.white * .9f, .4f, 0, .25f) }; for (int k = 0; k < 3; k++) art.Face(new Vector3((k - 1) * .175f, .645f, -.2325f), .13f, .185f, Sym(Theme == 0 ? 5 : Theme == 1 ? k % 2 : 4)); art.Go(transform, "belly art", Kit.Textured("symbols")); // lit glass above the coin tray
            foreach (int s in new[] { -1, 1 }) { b.K = Mat.Gold; if (s < 0) b.Tube(MB.Rounded(new Vector3(0, 1.2f, -.224f), .644f, .294f, .03f), .0145f, true, 14); b.Box(s * .0795f, 1.2f, -.236f, .009f, .27f, .012f, .003f); b.K = Mat.Neon(ac, .95f); b.Box(s * .3405f, 1.2f, -.222f, .008f, .3f, .012f, .003f); }
            b.K = Mat.Gold; b.At(0, .93f, -.3f, 60); b.Box(0, 0, .03f, .69f, .21f, .045f, .012f); b.K = new Mat(Mat.Hex(0x0c0b10), .95f); b.Box(0, 0, .015f, .665f, .185f, .04f, .006f); b.Origin(); b.K = Mat.Black; b.Box(0, .4f, -.232f, .5f, .17f, .03f, .01f); b.K = Mat.Chrome; b.Round(new Vector3(0, .32f, -.235f), 24, 2.3f, 1, 90, 270, 0, new Vector2(.07f, -.05f), new Vector2(.1f, -.03f), new Vector2(.115f, .02f), new Vector2(.12f, .045f)); b.Round(new Vector3(0, .32f, -.235f), 24, 2.3f, 1, 90, 270, -.008f, new Vector2(.12f, .045f), new Vector2(.1f, 0), new Vector2(.02f, -.02f), new Vector2(0, -.02f));
            for (int i = 0; i < 3; i++) { reels[i] = Kit.Go(transform, "reel", Reel(Theme, i), Kit.Textured("symbols")).transform; reels[i].localPosition = new Vector3((i - 1) * .16f * 1f, WY, RZ + .02f); ang[i] = Rng.Next(20) * 18; reels[i].localRotation = Quaternion.Euler(ang[i], 0, 0); }
            float[][] lp = { new[] { 0f, 0 }, new[] { 1f, 1 }, new[] { -1f, -1 }, new[] { 1f, -1 }, new[] { -1f, 1 } }; for (int i = 0; i < 5; i++) { var l = new MB { K = Mat.Neon(i == 0 ? Mat.GoldC : i < 3 ? Mat.Red : Mat.Blue) }; l.Rod(new Vector3(-.3f, WY + lp[i][0] * .088f, -.243f), new Vector3(.3f, WY + lp[i][1] * .088f, -.243f), .0035f, 6); lines[i] = l.Go(transform, "line").GetComponent<Renderer>(); lines[i].enabled = false; }
            b.K = Mat.Gold; b.Plate(new Vector3(0, 2.13f, -.12f), .82f, .25f, .11f, .16f, .014f); b.Bulbs(new Vector3(0, 2.13f, -.124f), .765f, .195f, .085f, .06f, .009f); b.Lathe(new Vector3(0, 2.25f, -.03f), 16, new Vector2(.05f, 0), new Vector2(.05f, .02f), new Vector2(.04f, .025f), new Vector2(.04f, .15f), new Vector2(.05f, .155f), new Vector2(.03f, .185f), new Vector2(0, .19f)); var t = new MB { K = new Mat(Color.white, .7f) }; t.Plate(new Vector3(0, 2.13f, -.126f), .71f, .14f, .065f, .012f, .003f); t.Lathe(new Vector3(0, 2.275f, -.03f), 16, new Vector2(.044f, 0), new Vector2(.044f, .125f)); topper = t.Go(transform, "topper").GetComponent<Renderer>(); Kit.Tint(topper, ac, .35f); Kit.Text(transform, m.Name, new Vector3(0, 2.13f, -.132f), .062f, Color.white, .6f);
            var lv = new MB(); lv.K = Mat.Chrome; lv.Round(Vector3.zero, 12, 1, 1, 0, 360, 0, new Vector2(.017f, 0), new Vector2(.012f, .1f), new Vector2(.011f, .3f), new Vector2(.013f, .345f)); lv.K = new Mat(ac * .8f, .95f, 0, .1f); lv.Sphere(new Vector3(0, .37f, 0), .038f, 18); lever = lv.Go(transform, "lever").transform; lever.localPosition = new Vector3(.43f, 1.02f, -.05f); b.K = Mat.Chrome; b.At(.38f, 1.02f, -.05f, 0, 0, -90); b.Cyl(0, 0, 0, .045f, .07f, 18); b.Origin(); Hit.On(lever.gameObject, new Vector3(0, .25f, 0), new Vector3(.1f, .36f, .12f), _ => Pull());
            // paytable
            var pt = Kit.Node(Ui, "pays", new Vector3(0, 1.69f, -.2f)).transform; var back = new MB { K = new Mat(Mat.Hex(0x0a0a16), .8f, 0, .12f) }; back.Box(0, 0, .004f, .66f, .4f, .006f, .001f); back.Go(pt, "glass"); var sy = new MB { K = new Mat(Color.white * .8f, .1f, 0, .12f) }; int[] order = { 6, 5, 7, 4, 3, 0, 1 }; order = order.OrderByDescending(s => m.Pays[s]).ToArray();
            for (int i = 0; i < 8; i++) { float x = i < 4 ? -.3f : .03f, y = .145f - i % 4 * .093f; int s = i < 7 ? order[i] : -1; for (int k = 0; k < 3; k++) sy.Face(new Vector3(x + .025f + k * .052f, y, -.002f), .048f, .07f, Sym(s < 0 ? k % 2 : s)); Kit.Text(pt, "x" + (m.Pays[s < 0 ? 8 : s] / 5f).ToString("0.#"), new Vector3(x + .225f, y, -.004f), .032f, s < 0 ? Color.white : Mat.GoldC, .12f); } sy.Go(pt, "symbols", Kit.Textured("symbols"));
            var deck = Kit.Node(Ui, "deck", new Vector3(0, .935f, -.303f), Quaternion.Euler(60, 0, 0)).transform; spin = Btn.Make(deck, "SPIN", new Vector3(.25f, .015f), .145f, .1f, Go_, Pull); auto = Btn.Make(deck, "AUTO", new Vector3(.12f, .015f), .09f, .06f, Purple, () => { if (spinning && !Busy) Touch(); SetAuto(!autoOn); if (autoOn) Pull(); }); BetBar(deck, -.17f, .035f); MoneyText(deck, -.17f, -.04f); Status = Kit.Text(Ui, "", new Vector3(0, 1.43f, -.226f), .026f, Color.white, .64f);
            Kit.Solidify(transform, new Vector3(0, 1, .08f), new Vector3(.76f, 2.1f, .62f)); Kit.Pool(transform, new Vector3(0, .012f, .05f), 1.5f, 1.4f, Kit.Shadow, new Color(0, 0, 0, .85f));
        }
        static Rect Sym(int s) { return new Rect(s % 4 * .25f + .004f, 1 - (s / 4 + 1) * .5f + .008f, .242f, .484f); }
        static Mesh Reel(int th, int r)
        {
            int k = th * 3 + r; if (reelMesh[k] != null) return reelMesh[k]; var b = new MB { K = new Mat(Color.white * .85f, .55f, 0, .1f) }; Func<float, Vector3> p = a => new Vector3(0, -Mathf.Sin(a) * RR, -Mathf.Cos(a) * RR);
            for (int i = 0; i < 20; i++) { var u = Sym(SlotMachine.All[th].Strips[r][i]); for (int j = 0; j < 3; j++) { float a0 = (i - .5f + j / 3f) * 18 * Mathf.Deg2Rad, a1 = (i - .5f + (j + 1) / 3f) * 18 * Mathf.Deg2Rad, v0 = Mathf.Lerp(u.yMax, u.yMin, j / 3f), v1 = Mathf.Lerp(u.yMax, u.yMin, (j + 1) / 3f); Vector3 x = Vector3.right * RW / 2; b.Poly(p((a0 + a1) / 2), new[] { p(a0) - x, p(a0) + x, p(a1) + x, p(a1) - x }, new[] { new Vector2(u.xMin, v0), new Vector2(u.xMax, v0), new Vector2(u.xMax, v1), new Vector2(u.xMin, v1) }); } }
            reelMesh[k] = b.Build("reel"); reelMesh[k].hideFlags = HideFlags.DontUnloadUnusedAsset; return reelMesh[k];
        }
        protected override void Idle() { spin.On = true; Say("Five lines. Pull the handle!"); }
        protected override void Quiet() { spinning = false; SetAuto(false); Sound.Stop(ref whirr); foreach (var l in lines) l.enabled = false; lever.localRotation = Quaternion.identity; }
        /// <summary>The one slot machine that plays by itself. Turning auto on at another one moves it there.</summary>
        static SlotCabinet onAuto; public bool Auto { get { return autoOn; } }
        void SetAuto(bool on) { if (on) { if (onAuto != null && onAuto != this) onAuto.SetAuto(false); onAuto = this; } else if (onAuto == this) onAuto = null; autoOn = on; auto.Lit = on; }
        void Pull() { if (spinning && Busy) return; if (!Stake(Bet)) { SetAuto(false); return; } int[] s = Luck(SlotMachine.Spin, q => m.Evaluate(q)); var w = new List<int>(); int u = m.Evaluate(s, w); Owe(SlotMachine.Payout(Bet, u)); Share(s[0], s[1], s[2]); StartCoroutine(Spin(s, w, u, true)); }
        public override void Remote(int[] d) { if (spinning || d.Length < 3 || d.Take(3).Any(x => x < 0 || x > 19)) return; var w = new List<int>(); int u = m.Evaluate(d, w); StartCoroutine(Spin(new[] { d[0], d[1], d[2] }, w, u, false)); }
        void Update() { lamp = Mathf.MoveTowards(lamp, 0, Time.deltaTime * .5f); if (IsNear || lamp > 0) Kit.Tint(topper, Acc[Theme], lamp > 0 ? .4f + .6f * Mathf.PingPong(Time.time * 6, 1) : .3f + .08f * Mathf.Sin(Time.time * 2 + Id)); }
        IEnumerator Spin(int[] s, List<int> win, int units, bool mine)
        {
            spinning = true; if (mine) { Busy = true; spin.On = false; } foreach (var l in lines) l.enabled = false; Say(mine ? "Good luck!" : Who + " is spinning"); C.Sfx.Play("slot_lever", lever.position, .85f); whirr = C.Sfx.Play("slot_reels", transform.position + Vector3.up * 1.2f, .5f, 1, true); var a0 = (float[])ang.Clone(); var a1 = new float[3]; bool[] hit = new bool[3]; for (int i = 0; i < 3; i++) a1[i] = s[i] * 18 - 360 * (4 + i * 2) + Mathf.Floor(a0[i] / 360) * 360;
            float T = 2.6f; for (float t = 0; t < T; t += Time.deltaTime)
            {
                lever.localRotation = Quaternion.Euler(-75 * Mathf.Sin(Mathf.Clamp01(t / .6f) * Mathf.PI), 0, 0); for (int i = 0; i < 3; i++) { float d = 1.3f + i * .55f, p = Mathf.Clamp01(t / d); if (p >= 1 && !hit[i]) { hit[i] = true; C.Sfx.Play("slot_stop" + (i + 1), reels[i].position, .9f); if (i == 2) Sound.Stop(ref whirr); } float o = p >= 1 ? Mathf.Sin(Mathf.Min((t - d) * 26, Mathf.PI)) * 3.5f : 0; float q = 1 - Mathf.Pow(1 - p, 1.6f); reels[i].localRotation = Quaternion.Euler(Mathf.Lerp(a0[i], a1[i], q) - o, 0, 0); } yield return null;
            }
            Sound.Stop(ref whirr); lever.localRotation = Quaternion.identity; for (int i = 0; i < 3; i++) { ang[i] = Yaw(s[i] * 18); reels[i].localRotation = Quaternion.Euler(ang[i], 0, 0); } foreach (int l in win) lines[l].enabled = true; if (units > 0) lamp = units >= 50 ? 2 : .6f; if (mine) { Settle(units > 0 ? (win.Count > 1 ? win.Count + " lines pay x" : "Pays x") + (units / 5f).ToString("0.#") : "No win this time"); Busy = false; } spin.On = true; spinning = false; if (mine && autoOn) { yield return new WaitForSeconds(units > 0 ? 1.2f : .5f); if (autoOn && IsNear) Pull(); else SetAuto(false); }
        }
    }

    public class VideoPokerMachine : ScreenGame
    {
        readonly CardView[] v = new CardView[5]; readonly Btn[] hold = new Btn[5]; readonly TextMeshPro[] mark = new TextMeshPro[5]; readonly bool[] held = new bool[5]; readonly int[] hand = new int[5]; Btn deal; Shoe shoe; bool drawing; TextMeshPro pays; bool anim;
        protected override void Build(MB b)
        {
            Cabinet(b, Mat.Blue); DeckBase(); for (int i = 0; i < 5; i++) { int k = i; v[i] = new CardView(Screen); float x = (i - 2) * .158f; hold[i] = Btn.Make(Deck, "HOLD", new Vector3((i - 2) * .135f - .1f, .03f), .115f, .06f, Red, () => Hold(k)); mark[i] = Kit.Text(Screen, "", new Vector3(x, -.27f, -.012f), .032f, Gold, .16f); Hit.On(Kit.Node(Ui, "cardhit", Screen.localPosition + Screen.localRotation * new Vector3(x, -.13f, -.01f), Screen.localRotation), Vector3.zero, new Vector3(.15f, .22f, .02f), _ => Hold(k)); }
            deal = Btn.Make(Deck, "DEAL", new Vector3(.35f, .03f), .14f, .09f, Go_, Press); pays = Kit.Text(Screen, "", new Vector3(0, .115f, -.012f), .022f, Mat.Hex(0x9fc4ff), .8f); pays.lineSpacing = -10; PayText(-1);
        }
        void PayText(int hit) { var s = new List<string>(); for (int i = 9; i > 0; i--) s.Add((i == hit ? "<color=#ffc04a>" : "") + (i == 1 ? "Jacks or better" : Poker.Names[i]) + "  x" + Poker.VideoPays[i] + (i == hit ? "</color>" : "")); pays.text = s[0] + "    " + s[1] + "    " + s[2] + "\n" + s[3] + "    " + s[4] + "    " + s[5] + "\n" + s[6] + "    " + s[7] + "    " + s[8]; }
        protected override void Idle() { drawing = anim = false; hitRow = -1; PayText(-1); for (int i = 0; i < 5; i++) { held[i] = false; mark[i].text = ""; hold[i].On = false; hold[i].Lit = false; Face(i, i * 13 % 52, 180); } deal.On = true; deal.Text = "DEAL"; Say("Jacks or better"); }
        void Face(int i, int c, float yaw) { v[i].Show(c, new Vector3((i - 2) * .158f, -.13f, -.008f - (yaw > 0 && yaw < 180 ? .04f : 0)), Quaternion.Euler(0, yaw, 0), 1.45f); }
        int hitRow = -1;
        protected override int[] Pack() { int m = 0; for (int i = 0; i < 5; i++) if (held[i]) m |= 1 << i; return new[] { m, hitRow }; }
        protected override void Unpack(int[] v) { for (int i = 0; i < 5; i++) mark[i].text = (v[0] >> i & 1) != 0 ? "HELD" : ""; if (v.Length > 1 && v[1] >= -1 && v[1] < 10) PayText(v[1]); }
        void Hold(int i) { if (!drawing || anim) return; held[i] = !held[i]; hold[i].Lit = held[i]; mark[i].text = held[i] ? "HELD" : ""; C.Sfx.Play("click", Screen.position, .5f); }
        void Press() { if (anim) return; if (!drawing) { if (!Stake(Bet)) return; shoe = new Shoe(1); for (int i = 0; i < 5; i++) { held[i] = false; hold[i].Lit = false; mark[i].text = ""; hand[i] = shoe.Draw(); } Busy = drawing = true; hitRow = -1; PayText(-1); StartCoroutine(Turn(false)); } else { var got = Luck(() => { var n = (int[])hand.Clone(); for (int i = 0; i < 5; i++) if (!held[i]) n[i] = shoe.Draw(); return n; }, q => Poker.VideoPay(q)); got.CopyTo(hand, 0); drawing = false; Owe(Bet * Poker.VideoPay(hand)); StartCoroutine(Turn(true)); } }
        IEnumerator Turn(bool final)
        {
            anim = true; deal.On = false; foreach (var h in hold) h.On = false; for (int i = 0; i < 5; i++) { if (final && held[i]) continue; C.Sfx.Play("card3", Screen.position, .6f, 1.1f); for (float t = 0; t < 1; t += Time.deltaTime / .13f) { Face(i, hand[i], 180 - 180 * t); yield return null; } Face(i, hand[i], 0); }
            int p = Poker.VideoPay(hand), cat = p > 0 ? Poker.Category(Poker.Score5(hand[0], hand[1], hand[2], hand[3], hand[4])) : -1; hitRow = cat; PayText(cat); string n = cat == 1 ? "Jacks or better" : cat > 0 ? Poker.Names[cat] : "Nothing yet"; if (final) { Settle(cat > 0 ? n + "!" : "No pay"); Share(Math.Max(0, cat)); Busy = false; } else { Say(cat > 0 ? n + ". Choose cards to hold" : "Choose cards to hold"); foreach (var h in hold) h.On = true; } deal.Text = final ? "DEAL" : "DRAW"; deal.On = true; anim = false;
        }
        protected override void Abandon() { if (drawing) Owe(Bet * Poker.VideoPay(hand)); }
    }

    public class KenoMachine : ScreenGame
    {
        Grid g; readonly HashSet<int> picks = new HashSet<int>(); Btn play; TextMeshPro pay; bool run; static readonly Color Off = Mat.Hex(0x2b3a78), On = Mat.Hex(0x2f9bff), Drawn = Mat.Hex(0x7a2340), Win = Mat.Hex(0xffc04a);
        protected override void Build(MB b) { Cabinet(b, Purple); g = new Grid(Screen, new Vector3(-.11f, -.035f, -.008f), 10, 8, .058f, Ui, Click); pay = Kit.Text(Screen, "", new Vector3(.305f, -.03f, -.012f), .026f, Gold, .22f); pay.rectTransform.sizeDelta = new Vector2(.22f, .45f); play = Btn.Make(Deck, "PLAY", new Vector3(.32f, .03f), .16f, .09f, Go_, Start_); Btn.Make(Deck, "QUICK PICK", new Vector3(-.28f, .03f), .2f, .065f, Blue, () => { if (run) return; Touch(); picks.Clear(); while (picks.Count < 6) picks.Add(Rng.Next(80)); Paint(null, 0); }); Btn.Make(Deck, "CLEAR", new Vector3(-.09f, .03f), .13f, .065f, Red, () => { if (run) return; Touch(); picks.Clear(); Paint(null, 0); }); DeckBase(); }
        protected override void Idle() { run = false; Paint(null, 0); }
        void Click(int i) { if (run) return; Touch(); if (!picks.Remove(i)) { if (picks.Count >= Keno.MaxPicks) { Say("Eight numbers at most"); return; } picks.Add(i); } C.Sfx.Play("tick", Screen.position, .6f); Paint(null, 0); }
        int Paint(int[] d, int n)
        {
            var hit = new HashSet<int>(); for (int k = 0; k < n; k++) hit.Add(d[k] - 1); int h = 0; for (int i = 0; i < 80; i++) { bool p = picks.Contains(i), x = hit.Contains(i); if (p && x) h++; g.Set(i, i + 1, p && x ? Win : p ? On : x ? Drawn : Off, p && x ? .9f : p ? .7f : x ? .6f : .4f); } g.Apply(); play.On = !run && picks.Count > 0; if (!run) Say(picks.Count == 0 ? "Pick up to 8 numbers" : picks.Count + " picked. 20 numbers are drawn");
            hits = n > 0 ? h : 0; Table_(picks.Count, hits); return h;
        }
        int hits;
        protected override int[] Pack() { return new[] { picks.Count, hits }; }
        protected override void Unpack(int[] v) { if (v.Length > 1 && v[0] >= 0 && v[0] <= Keno.MaxPicks) Table_(v[0], v[1]); }
        void Table_(int count, int h)
        {
            var s = new List<string> { "<color=#ffffff>HITS</color>" }; for (int k = 1; k <= count; k++) { double v = Keno.Pay(count, k); if (v > 0) s.Add((k == h ? "<color=#ffffff>" : "<color=#ffc04a>") + k + "   x" + v.ToString("#,0.#") + "</color>"); } pay.text = string.Join("\n", s);
        }
        void Start_() { if (run || picks.Count == 0 || !Stake(Bet)) return; var d = Luck(Keno.Draw, q => (long)(Keno.Pay(picks.Count, q.Count(x => picks.Contains(x - 1))) * 1000)); int h = d.Count(x => picks.Contains(x - 1)); Owe(Wallet.Fit(Bet * Keno.Pay(picks.Count, h) + 1e-6)); StartCoroutine(Draw(d, h)); }
        IEnumerator Draw(int[] d, int h) { run = Busy = true; Say("Drawing..."); for (int n = 1; n <= 20; n++) { bool good = picks.Contains(d[n - 1] - 1); Paint(d, n); C.Sfx.Play(good ? "cash" : "peg", Screen.position, good ? .6f : .4f, good ? 1 : .8f + n * .02f); yield return new WaitForSeconds(.13f); } run = Busy = false; Share(h); Settle("Hit " + h + " of " + picks.Count); play.On = true; }
    }

    public class MinesMachine : ScreenGame
    {
        Grid g; bool[] bomb; readonly bool[] open = new bool[25]; int n, bombs = 3; bool live; long unit; Btn start, cash; TextMeshPro info; static readonly Color Shut = Mat.Hex(0x34406e);
        protected override void Build(MB b) { Cabinet(b, Mat.Red); g = new Grid(Screen, new Vector3(-.15f, -.035f, -.008f), 5, 5, .094f, Ui, Click); info = Kit.Text(Screen, "", new Vector3(.26f, -.03f, -.012f), .034f, Color.white, .3f); info.rectTransform.sizeDelta = new Vector2(.3f, .4f); start = Btn.Make(Deck, "START", new Vector3(.34f, .03f), .15f, .085f, Go_, Begin); cash = Btn.Make(Deck, "CASH OUT", new Vector3(.17f, .03f), .16f, .085f, Gold, Cash); Btn m = null; m = Btn.Make(Deck, "3 BOMBS", new Vector3(-.24f, .03f), .22f, .065f, Red, () => { if (live) return; bombs = bombs == 3 ? 5 : bombs == 5 ? 10 : bombs == 10 ? Mines.All : 3; m.Text = bombs + " BOMBS"; Info(); Hint(); }); DeckBase(); }
        protected override void Idle() { live = false; for (int i = 0; i < 25; i++) g.Set(i, 97, Shut, .35f); g.Apply(); start.On = true; cash.On = false; n = 0; Info(); Hint(); }
        void Hint() { Say(bombs == Mines.All ? "One note, 24 bombs. Find it for x50!" : "Find the notes, dodge the bombs"); }
        long Worth { get { return Wallet.Fit(unit * Mines.Multiplier(bombs, n) + 1e-6); } }
        void Info() { info.text = "<color=#8fa0d8>NEXT NOTE</color>\nx" + Mines.Multiplier(bombs, Math.Min(n + 1, 25 - bombs)).ToString("#,0.00") + (n > 0 ? "\n\n<color=#8fa0d8>WORTH</color>\n<color=#ffc04a>" + Kit.N(Worth) + "</color>" : ""); }
        protected override int[] Pack() { return new[] { bombs, n, (int)unit, (int)(unit >> 32) }; }
        protected override void Unpack(int[] v) { if (v.Length < 4 || v[0] != 3 && v[0] != 5 && v[0] != 10 && v[0] != Mines.All || v[1] < 0 || v[1] > 25 - v[0]) return; long bet = Join(v, 1); info.text = "<color=#8fa0d8>NEXT NOTE</color>\nx" + Mines.Multiplier(v[0], Math.Min(v[1] + 1, 25 - v[0])).ToString("#,0.00") + (v[1] > 0 ? "\n\n<color=#8fa0d8>WORTH</color>\n<color=#ffc04a>" + Kit.N(Wallet.Fit(bet * Mines.Multiplier(v[0], v[1]) + 1e-6)) + "</color>" : ""); }
        void Begin() { if (live || !Stake(Bet)) return; Idle(); unit = Bet; bomb = Mines.Place(bombs); Array.Clear(open, 0, 25); live = Busy = true; start.On = false; Info(); }
        void Click(int i)
        {
            if (!live || open[i]) return; int lk = C.Wallet.Luck; if (lk != 0 && bomb[i] == lk > 0 && 25 - n - bombs > 0 && Rng.Unit() * (25 - n) < (lk > 0 ? 25 - n - bombs : bombs)) { var sw = new List<int>(); for (int q = 0; q < 25; q++) if (q != i && !open[q] && bomb[q] != bomb[i]) sw.Add(q); if (sw.Count > 0) { int q = sw[Rng.Next(sw.Count)]; bool t = bomb[q]; bomb[q] = bomb[i]; bomb[i] = t; } } open[i] = true; if (bomb[i]) { live = false; C.Sfx.Play("explode", Screen.position); End(i); Share(0, n); Settle("Boom! After " + n + (n == 1 ? " note" : " notes")); return; }
            n++; g.Set(i, 99, Mat.Hex(0x39e08e), .8f); g.Apply(); C.Sfx.Play("cash", Screen.position, .5f, .9f + n * .05f); cash.On = true; Info(); if (n == 25 - bombs) Cash();
        }
        void Cash() { if (!live || n == 0) return; live = false; Owe(Worth); End(-1); Share(1, n); Settle(bombs == Mines.All ? "YOU FOUND IT! x50" : "Cashed out at x" + Mines.Multiplier(bombs, n).ToString("#,0.00")); }
        void End(int boom) { for (int i = 0; i < 25; i++) if (bomb[i]) g.Set(i, 98, i == boom ? Mat.Red : Mat.Hex(0x802038), i == boom ? 1 : .5f); else if (!open[i]) g.Set(i, 99, Mat.Hex(0x2a5a50), .3f); g.Apply(); Busy = false; start.On = true; cash.On = false; }
        protected override void Abandon() { if (live) { if (n > 0) Owe(Worth); else Refund(unit); live = false; } }
    }

    public class CrashMachine : ScreenGame
    {
        LineRenderer line; Transform rocket; TextMeshPro big, hist; Btn go, cash; bool run, inPlay; double at; long unit; readonly List<double> last = new List<double>(); AudioSource hum;
        protected override void Build(MB b)
        {
            Cabinet(b, Gold); var l = Kit.Node(Screen, "curve", new Vector3(0, 0, -.01f)); line = l.AddComponent<LineRenderer>(); line.useWorldSpace = false; line.sharedMaterial = Kit.Solid; line.widthMultiplier = .012f; line.positionCount = 0; line.alignment = LineAlignment.TransformZ; line.startColor = Mat.Blue; line.endColor = Mat.Red; line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            b.K = Mat.Neon(Mat.Hex(0x34406e), .5f); b.X = Matrix4x4.TRS(Screen.localPosition, Screen.localRotation, Vector3.one); b.Box(-.38f, -.03f, -.004f, .004f, .46f, .004f, 0); b.Box(0, -.25f, -.004f, .76f, .004f, .004f, 0); b.Origin(); rocket = new MB().Note(Vector3.zero, .06f, Mat.Red, 180).Go(Screen, "rocket").transform; big = Kit.Text(Screen, "", new Vector3(-.05f, .09f, -.014f), .11f, Color.white, .8f); hist = Kit.Text(Screen, "", new Vector3(0, -.275f, -.012f), .022f, Mat.Hex(0x9fb0e8), .8f); go = Btn.Make(Deck, "LAUNCH", new Vector3(-.2f, .03f), .24f, .085f, Go_, Launch); cash = Btn.Make(Deck, "CASH OUT", new Vector3(.17f, .03f), .32f, .095f, Gold, Cash); DeckBase();
        }
        protected override void Idle() { run = inPlay = false; phase = 0; flown = 0; shown = Crash.Start; line.positionCount = 0; rocket.localPosition = new Vector3(-.38f, -.25f, -.04f); rocket.localRotation = Quaternion.identity; big.text = "x0.50"; big.color = Color.white; go.On = true; cash.On = false; Past(last); Say("Cash out before the note misses"); }
        protected override void Quiet() { Sound.Stop(ref hum); }
        protected override bool Free { get { return base.Free && !run; } }
        int phase; float flown; double shown; // 0 waiting, 1 climbing, 2 missed
        protected override int[] Pack() { var r = new List<int> { phase, (int)(flown * 100), (int)Math.Round(shown * 100) }; r.AddRange(last.Take(8).Select(x => (int)Math.Round(x * 100))); return r.ToArray(); }
        void Past(IEnumerable<double> p) { hist.text = string.Join("   ", p.Select(x => "x" + x.ToString("#,0.00"))); }
        protected override void Unpack(int[] v)
        {
            if (v.Length < 3 || v[1] < 0 || v[1] > 9000 || v[2] < 50 || v[2] > Crash.Cap * 100) return; float t = v[1] / 100f; if (v[0] != 1 || phase != 1 || Mathf.Abs(t - flown) > .6f) flown = t; if (v[0] == 2 && phase == 1) C.Sfx.Play("explode", Screen.position, .5f); phase = v[0]; shown = v[2] / 100.0; Past(v.Skip(3).Where(x => x >= 100 && x <= Crash.Cap * 100).Select(x => x / 100.0)); if (phase == 2) { big.text = "x" + shown.ToString("#,0.00"); big.color = Mat.Red; rocket.localPosition = new Vector3(0, 0, .2f); }
        }
        protected override void WatchFrame() { if (phase != 1) return; flown += Time.deltaTime; Plot(flown, Math.Min(Crash.At(flown), Crash.Cap)); }
        void Plot(float t, double m)
        {
            float k = Mathf.Min(1, t / 9), sx = .74f * k, top = Mathf.Max(1.6f, (float)m); line.positionCount = 24; for (int i = 0; i < 24; i++) { float q = i / 23f; line.SetPosition(i, new Vector3(-.38f + sx * q, -.25f + .4f * (float)((Crash.At(t * q) - Crash.Start) / top), 0)); } big.color = m < 1 ? Half : Color.white; Vector3 e = line.GetPosition(23), d = e - line.GetPosition(20); rocket.localPosition = e + Vector3.back * .035f; rocket.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg - 90 + Mathf.Sin(t * 9) * 5); big.text = "x" + m.ToString("#,0.00");
        }
        static readonly Color Half = new Color(.62f, .66f, .85f);
        void Launch() { if (run || !Stake(Bet)) return; unit = Bet; inPlay = true; at = Crash.Start; StartCoroutine(Fly(Luck(Crash.Point, q => (long)(q * 100)))); }
        void Cash() { if (!inPlay || !run) return; inPlay = false; Owe(PartyRules.Pay(unit, (int)Math.Round(at * 100))); Share(1, (int)Math.Round(at * 100)); cash.On = false; Busy = false; Settle("Cashed out at x" + at.ToString("#,0.00")); }
        IEnumerator Fly(double end)
        {
            run = Busy = true; go.On = false; cash.On = false; hum = C.Sfx.Play("ball_roll", Screen.position, .35f, .6f, true); cash.On = true; Say("Cash out any time! Below x1.00 you get part of your bet back"); var pts = new List<Vector3>(); float t = 0; double m = Crash.Start; bool first = true;
            while (first || m < end)
            {
                first = false; t += Time.deltaTime; m = Math.Min(Crash.At(t), end); if (inPlay && m < end) at = m; phase = 1; flown = t; shown = m; Plot(t, m); if (hum != null) hum.pitch = .6f + Mathf.Min(1.6f, (float)m * .12f); if (m >= end) break; yield return null;
            }
            Sound.Stop(ref hum); C.Sfx.Play("explode", Screen.position, .7f); phase = 2; shown = end; big.text = "x" + end.ToString("#,0.00"); big.color = Mat.Red; rocket.localPosition = new Vector3(0, 0, .2f); cash.On = false; last.Insert(0, end); if (last.Count > 8) last.RemoveAt(8); Past(last); if (inPlay) { inPlay = false; Share(0, (int)(end * 100)); Settle("Missed at x" + end.ToString("#,0.00")); Busy = false; } run = false; yield return new WaitForSeconds(.4f); go.On = true;
        }
        protected override void Abandon() { if (!inPlay) return; inPlay = false; Owe(PartyRules.Pay(unit, (int)Math.Round(at * 100))); }
    }

    public class BigSixWheel : Station
    {
        protected override bool Showing { get { return run; } }
        readonly long[] theirs = new long[7];
        protected override int[] Pack() { return Split(bets); }
        protected override void Unpack(int[] v) { if (v.Length != 14) return; for (int i = 0; i < 7; i++) theirs[i] = Join(v, i); Show(); }
        Transform wheel, flap; readonly long[] bets = new long[7]; readonly Btn[] spot = new Btn[7]; readonly TextMeshPro[] amt = new TextMeshPro[7]; Btn spin, clear; float ang; bool run; const float R = .95f; static readonly Vector3 Hub = new Vector3(0, 1.9f, .55f);
        protected override void Build(MB b)
        {
            wheel = Kit.Node(transform, "wheel", Hub).transform; var d = new MB { K = new Mat(Color.white, .6f, 0, .22f) }; var p = new Vector3[54]; var uv = new Vector2[54]; for (int i = 0; i < 54; i++) { float a = i * Mathf.PI / 27; p[i] = new Vector3(Mathf.Sin(a), Mathf.Cos(a)) * R; uv[i] = new Vector2(.5f + Mathf.Sin(a) * .497f, .5f + Mathf.Cos(a) * .497f); } d.Poly(Vector3.back, p, uv); d.Go(wheel, "disc", Kit.Textured("bigsix"));
            var t = new MB { K = Mat.Gold }; var rim = new List<Vector3>(); for (int i = 0; i < 108; i++) { float a = i * Mathf.PI / 54; rim.Add(new Vector3(Mathf.Sin(a) * R, 0, Mathf.Cos(a) * R)); } t.At(0, 0, 0, -90); t.Tube(rim, .03f, true, 10); t.Origin(); t.K = Mat.Chrome; for (int i = 0; i < 54; i++) { float a = (i + .5f) * Mathf.PI / 27; Vector3 q = new Vector3(Mathf.Sin(a), Mathf.Cos(a)) * (R - .025f); t.Rod(q, q + Vector3.back * .05f, .006f, 6); } t.K = Mat.Dark; t.At(0, 0, .012f, 90); t.Cyl(0, 0, 0, R, .05f, 72, .01f); t.K = Mat.Gold; t.At(0, 0, 0, -90); t.Lathe(Vector3.zero, 32, new Vector2(.13f, 0), new Vector2(.125f, .02f), new Vector2(.07f, .035f), new Vector2(.06f, .06f), new Vector2(0, .07f)); t.Origin(); t.Go(wheel, "rim");
            var f = new MB { K = new Mat(Mat.Red, .5f, 0, .5f) }; f.Poly(Vector3.back, new Vector3(-.035f, .06f, 0), new Vector3(.035f, .06f, 0), new Vector3(0, -.1f, 0)); f.Poly(Vector3.forward, new Vector3(-.035f, .06f, .002f), new Vector3(.035f, .06f, .002f), new Vector3(0, -.1f, .002f)); flap = f.Go(transform, "flapper").transform; flap.localPosition = Hub + new Vector3(0, R + .04f, -.06f);
            b.K = Mat.Marble; b.Box(0, .1f, .74f, 1.7f, .2f, .3f, .04f); b.K = Mat.Walnut; b.Box(0, 1.05f, .76f, .3f, 1.9f, .14f, .03f); b.K = Mat.Gold; foreach (int s in new[] { -1, 1 }) b.Rod(new Vector3(s * .72f, .18f, .74f), new Vector3(s * .1f, 1.86f, .72f), .035f); b.K = Mat.Gold; b.Box(Hub.x, Hub.y + R + .1f, Hub.z - .03f, .12f, .07f, .1f, .015f); b.K = Mat.Neon(Mat.GoldC, .9f); var ring = new List<Vector3>(); for (int i = 0; i < 108; i++) { float a = i * Mathf.PI / 54; ring.Add(new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)) * (R + .09f)); } b.At(Hub.x, Hub.y, Hub.z + .06f, -90); b.K = Mat.Walnut; b.Tube(ring, .045f, true, 12); b.K = Mat.Neon(Mat.Hex(0xffd9a0), .95f); for (int i = 0; i < 108; i += 3) b.Sphere(ring[i] + Vector3.up * .045f, .015f, 6); b.Origin();
            b.K = Mat.Wood; b.Box(0, .7f, -.35f, 1.9f, .08f, .6f, .03f); b.K = Mat.Walnut; b.Box(0, .33f, -.3f, 1.7f, .66f, .4f, .03f); b.K = Mat.Gold; b.Box(0, .655f, -.35f, 1.84f, .014f, .56f, .004f); for (int k = 0; k < 3; k++) { b.K = Mat.Gold; b.Tube(MB.Rounded(new Vector3((k - 1) * .54f, .34f, -.503f), .48f, .46f, .04f), .007f, true, 6); b.K = new Mat(Mat.Red * .28f + Mat.Hex(0x120810) * .5f, .25f).As(2); b.Plate(new Vector3((k - 1) * .54f, .34f, -.512f), .45f, .43f, .03f, .02f, .01f); } // low enough to leave the whole panel in view
            var pn = Panel(b, new Vector3(0, .95f, -.4f), 42, 1.8f, .46f); Status = Kit.Text(pn, "", new Vector3(0, .175f, -.004f), .03f, Color.white, 1.7f); Color[] c = { Blue, Red, Purple, Go_, Mat.Hex(0xe68214), Gold, Mat.Hex(0xb8c0e0) }; for (int i = 0; i < 7; i++) { int k = i, v = BigSix.Values[i]; float x = (i - 3) * .245f; spot[i] = Btn.Make(pn, v == 45 ? "SABER" : v.ToString(), new Vector3(x, .065f), .22f, .1f, c[i], () => Add(k), v == 45 ? .035f : .05f); Kit.Text(pn, "PAYS " + v + ":1", new Vector3(x, .0f, -.004f), .018f, Gold, .22f); amt[i] = Kit.Text(pn, "", new Vector3(x, -.035f, -.004f), .026f, Color.white, .22f); }
            BetBar(pn, -.6f, -.14f); MoneyText(pn, 0, -.14f); spin = Btn.Make(pn, "SPIN", new Vector3(.68f, -.135f), .24f, .09f, Go_, Spin); clear = Btn.Make(pn, "CLEAR", new Vector3(.42f, -.135f), .16f, .07f, Red, () => { if (run) return; Refund(bets.Sum()); Take(); }); Kit.Solidify(transform, new Vector3(0, .37f, -.35f), new Vector3(1.9f, .74f, .6f)); Kit.Solidify(transform, new Vector3(0, 1, .74f), new Vector3(1.9f, 2, .2f)); Hit.On(Kit.Node(Ui, "wheelhit", Hub + Vector3.back * .04f), Vector3.zero, new Vector3(R * 1.8f, R * 1.8f, .04f), _ => Spin()); /* the wheel itself can be clicked too */ Kit.Pool(transform, new Vector3(0, .012f, 0), 3, 2.4f, Kit.Shadow, new Color(0, 0, 0, .8f));
        }
        protected override void Idle() { Take(); Say("Bet on a number, then press SPIN or click the wheel"); }
        void Take() { Array.Clear(theirs, 0, 7); Array.Clear(bets, 0, 7); Show(); } void Show() { for (int i = 0; i < 7; i++) { long v = bets[i] > 0 ? bets[i] : theirs[i]; amt[i].text = v > 0 ? Kit.N(v) : ""; spot[i].Lit = bets[i] > 0; spot[i].On = !(run && Busy); } spin.On = !(run && Busy); clear.On = spin.On && bets.Sum() > 0; }
        void Add(int i) { if (run && Busy || !Stake(Bet)) return; bets[i] += Bet; Show(); Say("Total bet " + Kit.N(Staked)); }
        void Spin() { if (run && Busy) return; if (bets.Sum() == 0) { C.Sfx.Play("denied", transform.position + Vector3.up, .5f); Say("Pick a number to bet on first, then spin", Gold); return; } Mine(); int s = Luck(() => Rng.Next(54), q => { long v = 0; for (int i = 0; i < 7; i++) v += BigSix.Payout(BigSix.Values[i], bets[i], q); return v; }); long w = 0; for (int i = 0; i < 7; i++) w += BigSix.Payout(BigSix.Values[i], bets[i], s); Owe(w); Share(s); StartCoroutine(Turn(s, true)); }
        public override void Remote(int[] d) { if (!run && d.Length > 0 && d[0] >= 0 && d[0] < 54) StartCoroutine(Turn(d[0], false)); }
        AudioSource clicks;
        IEnumerator Turn(int s, bool mine)
        {
            run = true; if (mine) Busy = true; Show(); Say(mine ? "Round and round..." : Who + " is spinning"); const float st = 360f / 54; float a0 = ang, a1 = s * st + UnityEngine.Random.Range(-.35f, .35f) * st + 360 * 5, T = 7; if (a1 - a0 < 1500) a1 += 360; int tick = Mathf.FloorToInt(a0 / st + .5f); float fl = 0; var hits = new List<float>(); for (int k = tick + 1; (k - .5f) * st < a1; k++) hits.Add(T * (1 - Mathf.Pow(1 - ((k - .5f) * st - a0) / (a1 - a0), 1 / 2.4f))); StartCoroutine(C.Sfx.Clicks(hits, T, flap.position, .95f, q => clicks = q));
            for (float t = 0; t < T; t += Time.deltaTime) { float p = 1 - Mathf.Pow(1 - t / T, 2.4f); ang = Mathf.Lerp(a0, a1, p); wheel.localRotation = Quaternion.Euler(0, 0, ang); int k = Mathf.FloorToInt(ang / st + .5f); if (k != tick) { tick = k; fl = 1; } fl = Mathf.MoveTowards(fl, 0, Time.deltaTime * 8); flap.localRotation = Quaternion.Euler(0, 0, -28 * fl); yield return null; }
            ang = Yaw(a1); wheel.localRotation = Quaternion.Euler(0, 0, ang); flap.localRotation = Quaternion.identity; string m = "It's " + BigSix.Label(BigSix.Wheel[s]); run = false; if (mine) { Settle(m); Busy = false; Array.Clear(bets, 0, 7); } else Say(m); Show();
        }
        protected override void Abandon() { if (!run) Refund(bets.Sum()); } protected override void Quiet() { run = false; Sound.Stop(ref clicks); }
    }

    public class PlinkoBoard : Station
    {
        protected override bool Mirrors { get { return false; } }
        protected override bool Blocks { get { return false; } }
        const float DX = .098f, DY = .098f, TopY = 2.3f, Z = .3f; int falling; readonly Dictionary<Color, Stack<Transform>> pool = new Dictionary<Color, Stack<Transform>>(); readonly Dictionary<Transform, Color> kind = new Dictionary<Transform, Color>(); int balls; readonly List<Transform> live = new List<Transform>(); readonly Renderer[] slot = new Renderer[13]; readonly float[] flash = new float[13];
        protected override void Build(MB b)
        {
            b.K = Mat.Walnut; b.Box(0, 1.6f, .42f, 1.62f, 2.02f, .1f, .04f); b.K = Mat.Gold; b.Tube(MB.Rounded(new Vector3(0, 1.6f, .355f), 1.54f, 1.92f, .06f), .016f, true, 8); b.Sign(new Vector3(0, 2.72f, .33f), .92f, .22f, Color.Lerp(Mat.Red, Mat.Blue, .5f)); b.K = new Mat(Mat.Hex(0x120c2a), .6f); b.Box(0, 1.62f, .345f, 1.42f, 1.62f, .02f, .002f); foreach (int s in new[] { -1, 1 }) { b.K = Mat.Neon(s < 0 ? Mat.Red : Mat.Blue, .95f); b.Box(s * .728f, 1.62f, .34f, .01f, 1.62f, .02f, .003f); } b.K = Mat.Marble; b.Box(0, .06f, .4f, 1.5f, .12f, .46f, .03f); b.K = Mat.Walnut; b.Box(0, .35f, .4f, 1.4f, .5f, .4f, .03f); b.K = Mat.Gold; b.Box(0, .605f, .4f, 1.46f, .02f, .44f, .006f);
            for (int r = 0; r < 12; r++) for (int i = 0; i < r + 3; i++) { b.K = Mat.Neon(Color.Lerp(Mat.Red, Mat.Blue, i / (r + 2f)), .75f); float x = (i - (r + 2) / 2f) * DX, y = TopY - (r + 1) * DY; b.At(x, y, .335f, -90); b.Cyl(0, 0, 0, .0085f, .06f, 8, .002f); b.Origin(); }
            for (int i = 0; i < 13; i++) { float x = (i - 6) * DX; var s = new MB { K = new Mat(Color.white, .5f) }; s.Box(x, TopY - 13.35f * DY, .31f, DX * .92f, .075f, .07f, .01f); slot[i] = s.Go(transform, "slot").GetComponent<Renderer>(); Kit.Tint(slot[i], Col(i), .4f); Kit.Text(transform, "x" + Plinko.Pays[i].ToString("0.#"), new Vector3(x, TopY - 13.35f * DY, .27f), .026f, Color.white, DX); }
            var p = Panel(b, new Vector3(0, .84f, -.02f), 48, .9f, .26f); Status = Kit.Text(p, "", new Vector3(0, .085f, -.004f), .024f, Color.white, .88f); Btn.Make(p, "DROP", new Vector3(.3f, -.03f), .22f, .1f, Go_, Drop); BetBar(p, -.24f, .0f); MoneyText(p, -.24f, -.075f); b.K = Mat.Walnut; b.Box(0, .4f, .12f, .5f, .8f, .22f, .03f); Kit.Text(transform, "PLINKO", new Vector3(0, 2.72f, .323f), .11f, Mat.Hex(0xfff0d0), .8f); Kit.Solidify(transform, new Vector3(0, 1.2f, .3f), new Vector3(1.56f, 2.4f, .5f)); Kit.Pool(transform, new Vector3(0, .012f, .2f), 2.4f, 1.6f, Kit.Shadow, new Color(0, 0, 0, .85f));
        }
        static Color Col(int i) { return Color.Lerp(Mat.Hex(0x3a4c9c), i < 6 ? Mat.Red : Mat.Blue, Mathf.Abs(i - 6) / 4f); }
        protected override void Idle() { foreach (var t in live) { t.gameObject.SetActive(false); pool[kind[t]].Push(t); } live.Clear(); falling = 0; Say("Drop a note. Drop a few!"); }
        void Drop() { if (falling >= 12 || !Stake(Bet)) return; int path = Luck(Plinko.Path, q => (long)(Plinko.Pays[Plinko.Slot(q)] * 1000)); long w = Wallet.Fit(Bet * Plinko.Pays[Plinko.Slot(path)] + 1e-6); Owe(w); Share(path); C.Sfx.Play("plinko_drop", transform.position + Vector3.up * 2.2f, .6f); StartCoroutine(Fall(path, Bet, w, true)); }
        protected override string LoseSound { get { return null; } } // the landing already has its own sound
        static readonly int[] Scale = { 0, 2, 4, 7, 9 }; float nextPlink;
        /// <summary>Each row is the next note of a five-note scale, so a falling ball climbs a tune and any number of balls stay in harmony.</summary>
        void Plink(int row, Vector3 at, bool mine) { if (Time.time < nextPlink) return; nextPlink = Time.time + .045f; C.Sfx.Play("plink" + (1 + row / 5), at, mine ? .55f : .28f, Mathf.Pow(2, Scale[row % 5] / 12f)); }
        public override void Remote(int[] d) { if (d.Length > 0 && d[0] >= 0 && d[0] < 4096 && live.Count < 24) StartCoroutine(Fall(d[0], 0, 0, false)); }
        IEnumerator Fall(int path, long bet, long win, bool mine)
        {
            if (mine) falling++; bool even = (balls++ & 1) == 0; Color col = mine ? even ? Mat.Red : Mat.Blue : even ? WhoA : WhoB; Stack<Transform> st; if (!pool.TryGetValue(col, out st)) pool[col] = st = new Stack<Transform>(); var t = st.Count > 0 ? st.Pop() : new MB().Note(Vector3.zero, .042f, col).Go(transform, "ball").transform; kind[t] = col; t.gameObject.SetActive(true); live.Add(t); float jz = UnityEngine.Random.Range(-.012f, .012f), spin = 0; Vector3 a = new Vector3(0, TopY + .1f, Z), z = new Vector3(0, TopY - DY + .03f, Z); int k = 0;
            for (float q = 0; q < 1; q += Time.deltaTime / .22f) { t.localPosition = Vector3.Lerp(a, z, q * q); yield return null; }
            for (int r = 0; r < 12; r++) { int s = path >> r & 1; k += s; a = z; z = new Vector3((k - (r + 1) / 2f) * DX, TopY - (r + 2) * DY + .03f, Z + jz); if (IsNear) Plink(r, t.position, mine); float dir = s * 2 - 1; for (float q = 0; q < 1; q += Time.deltaTime / .17f) { float y = Mathf.Lerp(a.y, z.y, q) + .075f * q * (1 - q) * 2; t.localPosition = new Vector3(Mathf.Lerp(a.x, z.x, q), y, z.z); spin -= dir * Time.deltaTime * 420; t.localRotation = Quaternion.Euler(0, 0, spin); yield return null; } }
            if (IsNear) C.Sfx.Play(Plinko.Pays[k] >= 3.5 ? "plinko_high" : Plinko.Pays[k] >= 1.2 ? "plinko_mid" : "plinko_low", t.position, mine ? .85f : .4f); flash[k] = 1; live.Remove(t); t.gameObject.SetActive(false); st.Push(t); if (mine) { falling--; Land(bet, win, k); }
        }
        void Land(long bet, long win, int k)
        {   // several balls can be in the air, so each pays its own share
            Owe(-win); long restStake = Staked - bet; Staked = bet; long rest = TakeOwed(); Owe(win); Settle("x" + Plinko.Pays[k].ToString("0.#")); Owe(rest); Staked = restStake;
        }
        void Update() { for (int i = 0; i < 13; i++) if (flash[i] > 0) { flash[i] = Mathf.Max(0, flash[i] - Time.deltaTime * 2); Kit.Tint(slot[i], Col(i), .4f + .6f * flash[i]); } }
    }

    public class DerbyTrack : Station
    {
        protected override bool Showing { get { return racing; } }
        readonly long[] theirs = new long[6];
        protected override int[] Pack() { return Split(bets); }
        protected override void Unpack(int[] v) { if (v.Length != 12) return; for (int i = 0; i < 6; i++) theirs[i] = Join(v, i); Show(); }
        readonly Transform[] run = new Transform[6]; readonly long[] bets = new long[6]; readonly Btn[] b_ = new Btn[6]; readonly TextMeshPro[] amt = new TextMeshPro[6]; Btn go, clear; bool racing; AudioSource hoof; const float L = 3.2f, Y = 1.12f; static Color[] Cl;
        protected override void Build(MB b)
        {
            Cl = new[] { Mat.Red, Mat.Blue, Mat.Hex(0x50506a), Mat.Hex(0xff6a1e), Mat.GoldC, Mat.Hex(0xb050ff) }; b.K = Mat.Walnut; b.Box(0, .5f, .75f, 3.8f, 1f, 1.5f, .05f); b.K = Mat.Wood; b.Box(0, 1.02f, .75f, 3.86f, .08f, 1.56f, .03f); b.K = new Mat(Mat.Hex(0x1a1236), .5f); b.Box(0, 1.07f, .75f, 3.7f, .02f, 1.4f, .003f); for (int i = 0; i <= 6; i++) { b.K = Mat.Neon(Color.Lerp(Mat.Red, Mat.Blue, i / 6f), .7f); b.Box(0, 1.085f, .1f + i * .215f, 3.6f, .008f, .008f, .002f); } for (int i = 0; i < 12; i++) for (int j = 0; j < 2; j++) { b.K = (i + j) % 2 == 0 ? Mat.White : Mat.Black; b.Box(L / 2 + .02f + j * .055f, 1.083f, .155f + i * .107f, .053f, .004f, .105f, 0); }
            foreach (int s in new[] { 0, 1 }) { b.K = Mat.Chrome; b.Rod(new Vector3(L / 2 + .05f, 1.06f, .06f + s * 1.38f), new Vector3(L / 2 + .05f, 1.6f, .06f + s * 1.38f), .015f); } b.K = Mat.Gold; b.Box(L / 2 + .05f, 1.62f, .75f, .06f, .09f, 1.5f, .02f); b.K = Mat.Neon(Mat.Hex(0xffd9a0), .95f); for (int i = 0; i < 14; i++) b.Sphere(new Vector3(L / 2 + .018f, 1.62f, .1f + i * .1f), .012f, 6);
            for (int i = 0; i < 6; i++) { var r = new MB(); if (i == 2) { r.K = Mat.Black; r.Sphere(Vector3.zero, .05f, 12); for (int k = 0; k < 14; k++) { Vector3 d = Quaternion.Euler(k * 51, k * 97, 0) * Vector3.up; r.Rod(d * .045f, d * .075f, .006f, 5); } } else { r.At(0, 0, 0, 0, 90); r.Note(Vector3.zero, .1f, Cl[i], 90); r.Origin(); r.At(0, 0, 0, 0, 0); r.K = Mat.NeonW; r.Poly(Vector3.back, new Vector3(-.03f, -.031f, -.0505f), new Vector3(-.03f, .031f, -.0505f), new Vector3(.03f, 0, -.0505f)); } r.K = Mat.Neon(Cl[i], .6f); for (int k = 0; k < 3; k++) r.Rod(new Vector3(-.07f, (k - 1) * .028f, 0), new Vector3(-.13f - (k == 1 ? .04f : 0), (k - 1) * .028f, 0), .004f, 5); run[i] = r.Go(transform, "racer").transform; Kit.Text(transform, (i + 1).ToString(), new Vector3(-L / 2 - .17f, 1.09f, .2f + i * .215f), .1f, Color.white, .2f, TextAlignmentOptions.Center, Quaternion.Euler(90, 0, 0)); }
            var p = Panel(b, new Vector3(0, 1.0f, -.2f), 45, 2.1f, .44f); b.K = Mat.Dark; b.Box(0, .45f, -.08f, 1.7f, .85f, .2f, .02f); Status = Kit.Text(p, "", new Vector3(0, .175f, -.004f), .03f, Color.white, 2); for (int i = 0; i < 6; i++) { int k = i; float x = (i - 2.5f) * .335f; b_[i] = Btn.Make(p, (i + 1) + "  " + Derby.Names[i], new Vector3(x, .07f), .315f, .085f, Cl[i], () => Add(k), .027f); Kit.Text(p, "PAYS x" + Derby.Pays[i].ToString("0.0"), new Vector3(x, .008f, -.004f), .02f, Gold, .3f); amt[i] = Kit.Text(p, "", new Vector3(x, -.03f, -.004f), .026f, Color.white, .3f); }
            BetBar(p, -.75f, -.14f); MoneyText(p, -.2f, -.14f); go = Btn.Make(p, "RACE", new Vector3(.82f, -.135f), .28f, .09f, Go_, Race); clear = Btn.Make(p, "CLEAR", new Vector3(.54f, -.135f), .18f, .07f, Red, () => { if (!racing) { Refund(bets.Sum()); Take(); } }); Kit.Solidify(transform, new Vector3(0, .6f, .7f), new Vector3(3.86f, 1.2f, 1.6f)); Kit.Pool(transform, new Vector3(0, .012f, .7f), 5, 2.8f, Kit.Shadow, new Color(0, 0, 0, .85f));
        }
        void At(int i, float p, float t) { run[i].localPosition = new Vector3(-L / 2 + p * L, Y + .055f + Mathf.Abs(Mathf.Sin(t * 9 + i)) * .03f, .2f + i * .215f); run[i].localRotation = Quaternion.Euler(0, 0, Mathf.Sin(t * 9 + i) * 7); }
        protected override void Idle() { Take(); for (int i = 0; i < 6; i++) At(i, 0, -i / 9f); Say("Back a runner"); }
        void Take() { Array.Clear(theirs, 0, 6); Array.Clear(bets, 0, 6); Show(); } void Show() { for (int i = 0; i < 6; i++) { long v = bets[i] > 0 ? bets[i] : theirs[i]; amt[i].text = v > 0 ? Kit.N(v) : ""; b_[i].Lit = bets[i] > 0; b_[i].On = !(racing && Busy); } go.On = clear.On = !(racing && Busy) && bets.Sum() > 0; }
        void Add(int i) { if (racing && Busy || !Stake(Bet)) return; bets[i] += Bet; Show(); Say("Total bet " + Kit.N(Staked)); }
        void Race() { if (racing && Busy || bets.Sum() == 0) return; Mine(); int w = Luck(Derby.Winner, q => (long)(bets[q] * Derby.Pays[q])); int seed = Rng.Next(1 << 20); Owe((long)Math.Floor(bets[w] * Derby.Pays[w] + 1e-6)); Share(w, seed); StartCoroutine(Go(w, seed, true)); }
        public override void Remote(int[] d) { if (!racing && d.Length > 1 && d[0] >= 0 && d[0] < 6) StartCoroutine(Go(d[0], d[1], false)); }
        IEnumerator Go(int w, int seed, bool mine)
        {
            racing = true; if (mine) Busy = true; Show(); var r = new System.Random(seed); float[] fin = new float[6], a = new float[6], ph = new float[6]; for (int i = 0; i < 6; i++) { fin[i] = i == w ? 9.2f : 9.45f + (float)r.NextDouble() * 1.6f; a[i] = ((float)r.NextDouble() - .5f) * .16f; ph[i] = (float)r.NextDouble() * 6; } Say(mine ? "They're off!" : Who + " started a race"); hoof = C.Sfx.Play("race", transform.TransformPoint(0, 1.1f, .7f), .8f, 1, true); int lead = -1; bool done = false;
            for (float t = 0; t < 11.2f; t += Time.deltaTime) { int best = 0; float bp = -1; for (int i = 0; i < 6; i++) { float q = t / fin[i], p = q >= 1 ? 1 + (1 - Mathf.Exp(-(q - 1) * 9)) * .055f : Mathf.Clamp01(q + a[i] * Mathf.Sin(q * Mathf.PI) + .035f * Mathf.Sin(q * 9 + ph[i]) * Mathf.Sin(q * Mathf.PI)); At(i, p, q < 1.1f ? t : 0); if (p > bp) { bp = p; best = i; } } if (best != lead && t > 1 && t < 9) { lead = best; Say(Derby.Names[best] + " leads!"); } if (t > 9.2f && !done) { done = true; Say(Derby.Names[w] + " wins!"); } yield return null; }
            Sound.Stop(ref hoof); racing = false; if (mine) { Settle(Derby.Names[w] + " wins!"); Busy = false; Array.Clear(bets, 0, 6); } Show(); yield return new WaitForSeconds(2.5f); if (!racing) for (int i = 0; i < 6; i++) At(i, 0, -i / 9f);
        }
        protected override void Abandon() { if (!racing) Refund(bets.Sum()); } protected override void Quiet() { racing = false; Sound.Stop(ref hoof); }
    }
}
