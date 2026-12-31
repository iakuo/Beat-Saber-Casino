using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using BeatGamesCasino.Logic;
using TMPro;
using UnityEngine;

#if NEWGAME
using PhysicMaterial = UnityEngine.PhysicsMaterial; using PhysicMaterialCombine = UnityEngine.PhysicsMaterialCombine;
#endif

namespace BeatGamesCasino
{
    public class BlackjackTable : CardTable
    {
        class Hand { public List<int> C = new List<int>(); public List<CardView> V = new List<CardView>(); public long Bet; public bool Split; public ChipStack Chips; }
        protected override float SeatScale { get { return .55f; } }
        readonly Shoe shoe = new Shoe(6); readonly List<Hand> hands = new List<Hand>(); readonly List<int> dealer = new List<int>(); bool live; ChipStack[] stacks; CardView hole;
        protected override void Build(MB b) { Table(b, "felt_bj", Go_); B = Console(b, -.76f, 1.06f, new[] { "DEAL", "HIT", "STAND", "DOUBLE", "SPLIT" }, new[] { Go_, Blue, Red, Gold, Purple }, Pick); stacks = new[] { new ChipStack(Play, Vector3.zero), new ChipStack(Play, Vector3.zero) }; }
        protected override void Idle() { base.Idle(); foreach (var s in stacks) s.Set(0); hands.Clear(); dealer.Clear(); live = false; }
        protected override void Begin() { if (!Stake(Bet)) return; Idle(); Busy = true; StartCoroutine(Round()); }
        Vector3 PSlot(int h, int k) { float cx = hands.Count == 1 ? 0 : h == 0 ? -.3f : .3f; return new Vector3(cx - .05f + k * .048f, Top + k * .0006f, -.215f + k * .004f); }
        IEnumerator Give(int h) { var d = hands[h]; int c = Luck(shoe.Draw, x => { var t = new List<int>(d.C) { x }; int v = Blackjack.Total(t); return v > 21 ? 0 : v; }); d.C.Add(c); yield return Deal(c, PSlot(h, d.C.Count - 1), true); d.V.Add(Dealt); }
        IEnumerator House(bool up) { int c = shoe.Draw(); dealer.Add(c); yield return Deal(c, new Vector3(-.15f + Mathf.Min(dealer.Count - 1, 3) * CardView.Step + Mathf.Max(0, dealer.Count - 4) * .06f, Top, .285f), up); if (!up) hole = Dealt; }
        string Show(int h) { bool s; int t = Blackjack.Total(hands[h].C, out s); return (hands.Count > 1 ? "Hand " + (h + 1) + ": " : "You have ") + (s && t < 21 ? "soft " : "") + t + "   Dealer shows " + Blackjack.Value(dealer[0]); }
        IEnumerator Round()
        {
            if (shoe.NeedsShuffle) { Say("Shuffling..."); shoe.Reset(); C.Sfx.Play("shuffle", transform.position + Vector3.up); yield return new WaitForSeconds(1.6f); }
            hands.Add(new Hand { Bet = Staked, Chips = stacks[0] }); stacks[0].Pos = new Vector3(0, Top, -.4f); stacks[0].Set(Bet); long unit = Bet; live = true;
            // every card is drawn in order; if the player leaves, Abandon finishes the hand
            yield return Give(0); yield return House(true); yield return Give(0); yield return House(false);
            if (!Blackjack.Natural(hands[0].C) && !Blackjack.Natural(dealer))
                for (int h = 0; h < hands.Count; h++)
                {
                    var d = hands[h]; if (d.C.Count == 1) yield return Give(h);
                    while (Blackjack.Total(d.C) < 21)
                    {
                        Say(Show(h)); var on = new List<int> { 1, 2 }; bool two = d.C.Count == 2 && C.Wallet.Room >= d.Bet; if (two) on.Add(3); if (two && hands.Count == 1 && Blackjack.Value(d.C[0]) == Blackjack.Value(d.C[1])) on.Add(4); yield return Ask(on.ToArray());
                        if (Choice == 1) yield return Give(h); else if (Choice == 2) break;
                        else if (Choice == 3) { if (!Stake(d.Bet)) continue; d.Bet *= 2; d.Chips.Set(d.Bet); yield return Give(h); break; }
                        else if (Choice == 4)
                        {
                            if (!Stake(unit)) continue; var n = new Hand { Bet = unit, Split = true, Chips = stacks[1] }; d.Split = true; n.C.Add(d.C[1]); n.V.Add(d.V[1]); d.C.RemoveAt(1); d.V.RemoveAt(1); hands.Add(n); stacks[0].Pos = new Vector3(-.3f, Top, -.36f); stacks[1].Pos = new Vector3(.3f, Top, -.36f); stacks[1].Set(unit);
                            yield return Slide(d.V[0], PSlot(0, 0)); yield return Slide(n.V[0], PSlot(1, 0)); yield return Give(0);
                        }
                    }
                }
            yield return Flip(hole, dealer[1]);
            if (hands.Any(x => Blackjack.Total(x.C) <= 21 && !(Blackjack.Natural(x.C) && !x.Split))) while (Blackjack.Total(dealer) < 17) { yield return new WaitForSeconds(.25f); yield return House(true); }
            live = false; int dt = Blackjack.Total(dealer); foreach (var x in hands) Owe(Blackjack.Settle(x.C, dealer, x.Bet, x.Split)); Share(dt, Blackjack.Total(hands[0].C));
            int p = Blackjack.Total(hands[0].C); Settle(hands.Count > 1 ? "Dealer has " + dt : Blackjack.Natural(hands[0].C) ? "BLACKJACK!" : p > 21 ? "Bust with " + p : dt > 21 ? "Dealer busts with " + dt : p + " against " + dt); foreach (var s in stacks) s.Set(0); Busy = false; Enable(0);
        }
        protected override void Abandon()
        {
            if (!live) { if (Busy && Staked > 0 && hands.Count == 0) Refund(Staked); return; } live = false; while (dealer.Count < 2) dealer.Add(shoe.Draw()); foreach (var h in hands) while (h.C.Count < 2) h.C.Add(shoe.Draw()); while (Blackjack.Total(dealer) < 17) dealer.Add(shoe.Draw()); foreach (var x in hands) Owe(Blackjack.Settle(x.C, dealer, x.Bet, x.Split));
        }
    }

    public class BaccaratTable : CardTable
    {
        readonly Shoe shoe = new Shoe(8); readonly long[] bets = new long[3]; ChipStack[] st; static readonly string[] W = { "PLAYER wins", "TIE", "BANKER wins" };
        protected override void Build(MB b)
        {
            Table(b, "felt_bac", Red); B = Console(b, -.76f, 1.06f, new[] { "DEAL", "PLAYER", "TIE", "BANKER", "CLEAR" }, new[] { Go_, Blue, Gold, Red, Gray }, Press); float[] x = { -.5f, 0, .5f }, z = { -.25f, -.39f, -.25f }; st = new ChipStack[3];
            for (int i = 0; i < 3; i++) { int k = i; st[i] = new ChipStack(Play, new Vector3(x[i], Top, z[i])); Hit.On(Kit.Node(Spots, "spot", new Vector3(x[i], Top, z[i])), Vector3.zero, new Vector3(.2f, .03f, .2f), _ => Press(k + 1)); }
        }
        protected override void Idle() { Clear(); Array.Clear(bets, 0, 3); foreach (var s in st) s.Set(0); Say("Bet on Player, Tie or Banker"); Enable(1, 2, 3); }
        void Press(int i)
        {
            if (Busy) return; if (i == 0) { Begin(); return; } if (i == 4) { Refund(bets.Sum()); Idle(); return; }
            if (bets.All(q => q == 0)) Clear(); if (!Stake(Bet)) return; bets[i - 1] += Bet; st[i - 1].Set(bets[i - 1]); Say("Player " + Kit.N(bets[0]) + "   Tie " + Kit.N(bets[1]) + "   Banker " + Kit.N(bets[2])); Enable(0, 1, 2, 3, 4);
        }
        protected override void Begin() { if (bets.Sum() == 0) return; Busy = true; Enable(); Clear(); if (shoe.NeedsShuffle) shoe.Reset(); var hand = Luck(() => { var a = new List<int>(); var b = new List<int>(); Baccarat.Play(shoe.Draw, a, b); return new[] { a, b }; }, q => Baccarat.Settle(bets, Baccarat.Winner(q[0], q[1]))); List<int> p = hand[0], k = hand[1]; int w = Baccarat.Winner(p, k); Owe(Baccarat.Settle(bets, w)); Array.Clear(bets, 0, 3); StartCoroutine(Round(p, k, w)); }
        IEnumerator Round(List<int> p, List<int> k, int w)
        {
            for (int i = 0; i < 3; i++) for (int s = 0; s < 2; s++) { var h = s == 0 ? p : k; if (i >= h.Count) continue; yield return Deal(h[i], new Vector3((s == 0 ? -.48f : .12f) + i * CardView.Step, Top, .22f), true); Say("Player " + Baccarat.Total(p.Take(i + 1).ToList()) + "   Banker " + Baccarat.Total(k.Take(s == 0 ? i : i + 1).ToList())); yield return new WaitForSeconds(i == 2 ? .5f : .15f); }
            Share(w); Settle(W[w] + "  " + Baccarat.Total(p) + " to " + Baccarat.Total(k)); foreach (var s in st) s.Set(0); Busy = false; Enable(1, 2, 3);
        }
        protected override void Abandon() { Refund(bets.Sum()); }
    }

    public class HoldemTable : CardTable
    {
        protected override long BetCap { get { return C.Wallet.Room / 3; } } // room left to call
        ChipStack ante, call; List<int> p, d, bd; readonly long[] at = new long[1];
        protected override void Build(MB b) { Table(b, "felt_holdem", Blue); B = Console(b, -.76f, 1.06f, new[] { "ANTE", "CALL 2X", "FOLD" }, new[] { Go_, Gold, Red }, Pick); ante = new ChipStack(Play, new Vector3(-.133f, Top, -.38f)); call = new ChipStack(Play, new Vector3(.133f, Top, -.38f)); }
        protected override void Idle() { base.Idle(); ante.Set(0); call.Set(0); Say("Place your ante"); }
        protected override void Begin() { if (!Stake(Bet)) return; Idle(); Busy = true; at[0] = Bet; ante.Set(Bet); StartCoroutine(Round()); }
        IEnumerator Round()
        {
            var deal = Luck(() => { var s = new Shoe(1); var l = new[] { new List<int>(), new List<int>(), new List<int>() }; for (int i = 0; i < 9; i++) l[i < 2 ? 0 : i < 4 ? 1 : 2].Add(s.Draw()); return l; }, l => Poker.Best(l[0].Concat(l[2]).ToList()) > Poker.Best(l[1].Concat(l[2]).ToList()) ? 1 : 0); p = deal[0]; d = deal[1]; bd = deal[2]; Enable(); var dv = new CardView[2];
            for (int i = 0; i < 2; i++) { yield return Deal(p[i], new Vector3((i - .5f) * CardView.Step, Top, -.2f), true); yield return Deal(d[i], new Vector3(-.67f + i * CardView.Step, Top, .29f), false); dv[i] = Dealt; }
            for (int i = 0; i < 3; i++) yield return Deal(bd[i], new Vector3((i - 2) * CardView.Step, Top, .24f), true);
            var five = p.Concat(bd.Take(3)).ToList(); Say(Poker.Names[Poker.Category(Poker.Best(five))] + " so far. Call costs " + Kit.N(at[0] * 2)); bool can = C.Wallet.Room >= at[0] * 2; yield return can ? Ask(1, 2) : Ask(2);
            if (Choice != 1 || !Stake(at[0] * 2)) { Share(0); Settle("Folded"); ante.Set(0); Busy = false; Enable(0); yield break; }
            call.Set(at[0] * 2); int ps = Poker.Best(p.Concat(bd).ToList()), ds = Poker.Best(d.Concat(bd).ToList()); Owe(Poker.SettleHoldem(ps, ds, at[0]));
            for (int i = 3; i < 5; i++) { yield return Deal(bd[i], new Vector3((i - 2) * CardView.Step, Top, .24f), true); yield return new WaitForSeconds(.4f); } for (int i = 0; i < 2; i++) yield return Flip(dv[i], d[i]); yield return new WaitForSeconds(.3f);
            string pn = Poker.Names[Poker.Category(ps)], dn = Poker.Names[Poker.Category(ds)]; Share(Poker.Category(ps), Poker.Category(ds)); Settle(!Poker.HoldemQualifies(ds) ? "Dealer does not qualify" : pn + " against " + dn); ante.Set(0); call.Set(0); Busy = false; Enable(0);
        }
    }

    public class ThreeCardTable : CardTable
    {
        protected override float SeatScale { get { return .55f; } }
        protected override long BetCap { get { return C.Wallet.Room / (withPair ? 3 : 2); } }
        ChipStack ante, play, pair; bool withPair; List<int> p, d; bool live; long unit; bool paired;
        protected override void Build(MB b) { Table(b, "felt_tcp", Purple); B = Console(b, -.76f, 1.06f, new[] { "DEAL", "PLAY", "FOLD", "PAIR+" }, new[] { Go_, Gold, Red, Blue }, i => { if (i == 3) { if (!Busy) { withPair = !withPair; B[3].Lit = withPair; Say(withPair ? "Pair plus side bet is on" : "Pair plus side bet is off"); } } else Pick(i); }); pair = new ChipStack(Play, new Vector3(-.262f, Top, -.36f)); ante = new ChipStack(Play, new Vector3(0, Top, -.39f)); play = new ChipStack(Play, new Vector3(.262f, Top, -.36f)); }
        protected override void Idle() { base.Idle(); ante.Set(0); play.Set(0); pair.Set(0); live = false; Enable(0, 3); }
        protected override void Begin() { if (!Stake(withPair ? Bet * 2 : Bet)) return; Idle(); Busy = true; unit = Bet; paired = withPair; ante.Set(Bet); if (paired) pair.Set(Bet); StartCoroutine(Round()); }
        IEnumerator Round()
        {
            var deal = Luck(() => { var s = new Shoe(1); var l = new[] { new List<int>(), new List<int>() }; for (int i = 0; i < 6; i++) l[i % 2].Add(s.Draw()); return l; }, l => Poker.Score3(l[0]) > Poker.Score3(l[1]) ? 1 : 0); p = deal[0]; d = deal[1]; live = true; Enable(); var dv = new CardView[3];
            for (int i = 0; i < 3; i++) { yield return Deal(p[i], new Vector3((i - 1) * CardView.Step, Top, -.19f), true); yield return Deal(d[i], new Vector3((i - 1) * CardView.Step, Top, .262f), false); dv[i] = Dealt; }
            Say("You have: " + Poker.Names3[Poker.Category(Poker.Score3(p))]); yield return C.Wallet.Room >= unit ? Ask(1, 2) : Ask(2); bool go = Choice == 1 && Stake(unit); live = false; if (go) play.Set(unit); Owe(Poker.SettleThree(p, d, paired ? unit : 0, unit, go));
            for (int i = 0; i < 3; i++) yield return Flip(dv[i], d[i]); int ds = Poker.Score3(d); Share(go ? 1 : 0); Settle(!go ? "Folded" : Poker.Category(ds) == 0 && (ds >> 8 & 15) < 12 ? "Dealer does not qualify" : Poker.Names3[Poker.Category(Poker.Score3(p))] + " against " + Poker.Names3[Poker.Category(ds)].ToLower()); ante.Set(0); play.Set(0); pair.Set(0); Busy = false; Enable(0, 3);
        }
        protected override void Abandon() { if (live) Owe(Poker.SettleThree(p, d, paired ? unit : 0, unit, false)); }
    }

    public class HiLoTable : CardTable
    {
        ChipStack chips; double mult; long unit; bool live; int card;
        protected override void Build(MB b) { Table(b, "felt_hilo", Gold); B = Console(b, -.76f, 1.06f, new[] { "START", "HIGHER", "LOWER", "CASH OUT" }, new[] { Go_, Red, Blue, Gold }, Pick); chips = new ChipStack(Play, new Vector3(0, Top, -.39f)); }
        protected override void Idle() { base.Idle(); chips.Set(0); live = false; }
        protected override void Begin() { if (!Stake(Bet)) return; Idle(); Busy = true; unit = Bet; mult = 1; chips.Set(unit); StartCoroutine(Round()); }
        long Worth { get { return Wallet.Fit(unit * mult + 1e-6); } }
        IEnumerator Round()
        {
            Enable(); card = Rng.Next(52); live = true; yield return Deal(card, new Vector3(-.52f, Top, .285f), true); int n = 0;
            while (true)
            {
                double h = HiLo.Multiplier(card, true), l = HiLo.Multiplier(card, false); Say((n > 0 ? "Worth " + Kit.N(Worth) + ".  " : "") + "Higher x" + h.ToString("0.00") + "   Lower x" + l.ToString("0.00")); var on = new List<int>(); if (h > 0) on.Add(1); if (l > 0) on.Add(2); if (n > 0) on.Add(3); yield return Ask(on.ToArray());
                if (Choice == 3) { live = false; Owe(Worth); Share(1, n); Settle("Cashed out after " + n + (n == 1 ? " card" : " cards")); break; }
                bool hi = Choice == 1; int c = Luck(() => Rng.Next(52), q => (hi ? Logic.Cards.High(q) > Logic.Cards.High(card) : Logic.Cards.High(q) < Logic.Cards.High(card)) ? 1 : 0); bool ok = hi ? Cards.High(c) > Cards.High(card) : Cards.High(c) < Cards.High(card); if (ok) mult *= hi ? h : l; else live = false;
                if (n > 0 && n % 7 == 0) Clear(); yield return Deal(c, new Vector3(-.52f + (n % 7 + 1) * .12f, Top, .285f), true); n++; card = c; if (!ok) { Share(0, n); Settle(Cards.RankName(c) + ". So close!"); break; } C.Sfx.Play("cash", transform.position + Vector3.up, .6f, 1 + n * .06f); chips.Set(Worth);
            }
            chips.Set(0); Busy = false; Enable(0);
        }
        protected override void Abandon() { if (live) Owe(Worth); }
    }

    /// <summary>Flat clickable felt layout.</summary>
    static class Layout
    {
        public static Transform Make(Station s, Transform ui, string tex, Vector3 pos, float w, float h, int cu, int cv, Action<float, float> click, Action<bool, float, float> hover = null)
        {
            var q = Quaternion.Euler(90, 0, 0); var m = new MB { K = new Mat(Color.white, .04f) }.Face(0, 0, 0, w, h).Go(s.transform, "layout", Kit.Textured(tex)).transform; m.localPosition = pos; m.localRotation = q; var g = Kit.Node(ui, "layouthit", pos, q);
            var hit = Hit.On(g, Vector3.zero, new Vector3(w, h, .02f), p => click((p.x / w + .5f) * cu, (.5f - p.y / h) * cv)); if (hover != null) hit.Hover = (on, p) => hover(on, (p.x / w + .5f) * cu, (.5f - p.y / h) * cv); return m;
        }
    }

    public class RouletteTable : Station
    {
        public override int Seats { get { return 4; } }
        protected override bool Showing { get { return spinning; } }
        class Spot { public int[] N; public long Amt; public ChipStack S; }
        readonly Dictionary<string, Spot> spots = new Dictionary<string, Spot>(); List<KeyValuePair<Vector2, long>> last = new List<KeyValuePair<Vector2, long>>(), cur = new List<KeyValuePair<Vector2, long>>(); Transform wheel, ball, dolly, cursor; Btn[] B; const float Cell = .12f, Top = .905f, LX = .36f, LZ = -.12f; float wa; AudioSource roll; TextMeshPro board; readonly List<int> hist = new List<int>(); bool spinning; readonly Stack<ChipStack> spare = new Stack<ChipStack>(); Dealer cr;
        protected override void Build(MB b)
        {
            b.K = Mat.Wood; b.Box(0, .845f, 0, 2.8f, .11f, 1.3f, .03f); b.K = Mat.Leather; b.Tube(RR(1.4f, .65f, .12f, .905f), .045f, true, 10); b.K = Mat.Neon(Blue, .9f); b.Tube(RR(1.37f, .62f, .1f, .785f), .007f, true, 6); b.K = new Mat(Mat.Hex(0x084a3a), .05f); b.Box(0, .895f, 0, 2.7f, .012f, 1.2f, .002f); b.K = Mat.Dark; foreach (int s in new[] { -1, 1 }) b.Lathe(new Vector3(s * .9f, 0, 0), 20, new Vector2(.3f, 0), new Vector2(.3f, .05f), new Vector2(.14f, .1f), new Vector2(.12f, .6f), new Vector2(.28f, .8f));
            Layout.Make(this, Ui, "rlayout", new Vector3(LX, .9025f, LZ), 14 * Cell, 5 * Cell, 14, 5, Click, Hover); var w = new Vector3(-.92f, .9f, .08f); b.K = Mat.Wood; b.Lathe(w, 48, new Vector2(.43f, 0), new Vector2(.435f, .05f), new Vector2(.42f, .075f), new Vector2(.39f, .07f), new Vector2(.325f, .025f), new Vector2(.32f, .0f)); b.K = Mat.Gold; b.Tube(Ring(w, .425f, .072f), .007f, true, 6); for (int i = 0; i < 8; i++) { float a = i * Mathf.PI / 4; b.K = Mat.Chrome; b.Sphere(w + new Vector3(Mathf.Sin(a) * .36f, .052f, Mathf.Cos(a) * .36f), .009f, 8); }
            wheel = Kit.Node(transform, "wheel", w + Vector3.up * .016f).transform; var f = new MB { K = new Mat(Color.white, .7f) }; var pv = new Vector3[48]; var uv = new Vector2[48]; for (int i = 0; i < 48; i++) { float a = i * Mathf.PI / 24; pv[i] = new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)) * .322f; uv[i] = new Vector2(.5f + Mathf.Sin(a) * .497f, .5f + Mathf.Cos(a) * .497f); } f.Poly(Vector3.up, pv, uv); f.Go(wheel, "disc", Kit.Textured("rwheel"));
            var t = new MB { K = Mat.Gold }; t.Lathe(Vector3.zero, 24, new Vector2(.17f, .001f), new Vector2(.12f, .02f), new Vector2(.05f, .04f), new Vector2(.025f, .07f), new Vector2(.014f, .1f), new Vector2(.022f, .115f), new Vector2(0, .125f)); for (int i = 0; i < 4; i++) { float a = i * Mathf.PI / 2; Vector3 d = new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)); t.Rod(Vector3.up * .07f, d * .085f + Vector3.up * .075f, .005f); t.Sphere(d * .088f + Vector3.up * .075f, .01f, 8); } for (int i = 0; i < 37; i++) { float a = (i + .5f) * Mathf.PI * 2 / 37; Vector3 d = new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)); t.Rod(d * .178f + Vector3.up * .004f, d * .255f + Vector3.up * .006f, .0016f, 4); } t.Tube(Ring(Vector3.zero, .256f, .004f, 37), .002f, true, 4); t.Go(wheel, "turret");
            ball = new MB { K = Mat.White }.Sphere(Vector3.zero, .0125f, 12).Go(transform, "ball").transform; ball.localPosition = new Vector3(.1f, Top + .0125f, .45f); dolly = new MB { K = Mat.Chrome }.Lathe(Vector3.zero, 16, new Vector2(.02f, 0), new Vector2(.016f, .02f), new Vector2(.007f, .03f), new Vector2(.007f, .055f), new Vector2(.013f, .065f), new Vector2(0, .075f)).Go(transform, "dolly").transform; dolly.gameObject.SetActive(false);
            cursor = new MB { K = Mat.Neon(Gold) }.Tube(Ring(Vector3.zero, .026f, 0, 20), .003f, true, 5).Go(Ui, "cursor").transform; cursor.gameObject.SetActive(false);
            b.K = Mat.Walnut; b.Box(-1.28f, 1.35f, .565f, .34f, .88f, .05f, .03f); b.K = new Mat(Mat.Hex(0x0c0a18), .85f); b.Box(-1.28f, 1.35f, .538f, .29f, .82f, .008f, .003f); b.K = Mat.Gold; b.Tube(MB.Rounded(new Vector3(-1.28f, 1.35f, .536f), .3f, .84f, .03f), .009f, true, 6); board = Kit.Text(transform, "", new Vector3(-1.28f, 1.35f, .53f), .05f, Color.white, .3f); board.rectTransform.sizeDelta = new Vector2(.3f, .8f);
            B = Console(b, -.88f, 1.1f, new[] { "SPIN", "REPEAT", "UNDO", "CLEAR" }, new[] { Go_, Purple, Gray, Red }, Press); Kit.Solidify(transform, new Vector3(0, .45f, 0), new Vector3(2.8f, .9f, 1.3f)); cr = Dealer.Make(this, new Vector3(-.28f, 0, .87f), Blue, new Vector3(-.44f, .902f, .47f), new Vector3(-.12f, .902f, .47f)); Kit.Pool(transform, new Vector3(0, .012f, 0), 3.9f, 2.6f, Kit.Shadow, new Color(0, 0, 0, .8f));
        }
        static Vector3[] Ring(Vector3 c, float r, float y, int n = 40) { var p = new Vector3[n]; for (int i = 0; i < n; i++) { float a = i * Mathf.PI * 2 / n; p[i] = c + new Vector3(Mathf.Sin(a) * r, y, Mathf.Cos(a) * r); } return p; }
        public static List<Vector3> RR(float hx, float hz, float r, float y) { var o = new List<Vector3>(); for (int q = 0; q < 4; q++) for (int i = 0; i <= 5; i++) { float a = (q * 90 + i * 18) * Mathf.Deg2Rad; o.Add(new Vector3((q == 0 || q == 3 ? 1 : -1) * (hx - r) + Mathf.Cos(a) * r, y, (q < 2 ? 1 : -1) * (hz - r) + Mathf.Sin(a) * r)); } return o; }
        static Vector3 Pos(float x, float y) { return new Vector3(LX + (x - 7) * Cell, Top, LZ + (2.5f - y) * Cell); }
        void Hover(bool on, float x, float y) { float cx = 0, cy = 0; on = on && !(spinning && Busy) && Roulette.Pick(x, y, out cx, out cy) != null; cursor.gameObject.SetActive(on); if (on) cursor.localPosition = Pos(cx, cy); }
        protected override void Idle() { Take(); Say("Point at the felt to bet. Lines give splits and corners"); }
        void Take() { foreach (var s in spots.Values) { s.S.Set(0); spare.Push(s.S); } spots.Clear(); cur.Clear(); Btns(); }
        void Btns() { bool mine = spinning && Busy; B[1].Text = last.Count > 0 ? "REPEAT " + Kit.N(last.Sum(q => q.Value)) : "REPEAT"; B[0].On = !mine && cur.Count > 0; B[1].On = !mine && cur.Count == 0 && last.Count > 0; B[2].On = B[3].On = !mine && cur.Count > 0; }
        void Click(float x, float y) { if (!(spinning && Busy)) Place(x, y, Bet); }
        bool Place(float x, float y, long amt)
        {
            float cx, cy; var n = Roulette.Pick(x, y, out cx, out cy); if (n == null || !Stake(amt)) return false; string k = string.Join(",", n); Spot s; if (!spots.TryGetValue(k, out s)) spots[k] = s = new Spot { N = n, S = spare.Count > 0 ? spare.Pop() : new ChipStack(Play, Vector3.zero) }; s.S.Pos = Pos(cx, cy); s.Amt += amt; s.S.Set(s.Amt); cur.Add(new KeyValuePair<Vector2, long>(new Vector2(x, y), amt)); dolly.gameObject.SetActive(false); Say("Total bet " + Kit.N(Staked)); Btns(); return true;
        }
        void Press(int i)
        {
            if (spinning && Busy) return; if (i == 1) { foreach (var k in last.ToArray()) if (!Place(k.Key.x, k.Key.y, k.Value)) break; }
            else if (i == 2 && cur.Count > 0) { var k = cur[cur.Count - 1]; cur.RemoveAt(cur.Count - 1); float cx, cy; var n = Roulette.Pick(k.Key.x, k.Key.y, out cx, out cy); string key = string.Join(",", n); var s = spots[key]; s.Amt -= k.Value; s.S.Set(s.Amt); if (s.Amt == 0) { spare.Push(s.S); spots.Remove(key); } Refund(k.Value); Say("Total bet " + Kit.N(Staked)); Btns(); }
            else if (i == 3) { Refund(cur.Sum(q => q.Value)); Take(); }
            else if (i == 0 && cur.Count > 0) { int r = Luck(() => Rng.Next(37), q => spots.Values.Sum(s => Roulette.Payout(s.N, s.Amt, q))); long w = 0; foreach (var s in spots.Values) w += Roulette.Payout(s.N, s.Amt, r); Owe(w); last = new List<KeyValuePair<Vector2, long>>(cur); Mine(); Share(r); StartCoroutine(Spin(r, true)); }
        }
        protected override void Abandon() { if (!spinning) Refund(cur.Sum(q => q.Value)); }
        protected override void Quiet() { spinning = false; Sound.Stop(ref roll); }
        public override void Remote(int[] d) { if (!spinning && d.Length > 0 && d[0] >= 0 && d[0] < 37) StartCoroutine(Spin(d[0], false)); }
        void Update() { if (!IsNear && !spinning) return; wa = Yaw(wa + Time.deltaTime * (spinning ? 70 : 12)); wheel.localRotation = Quaternion.Euler(0, wa, 0); }
        IEnumerator Spin(int r, bool mine)
        {
            spinning = true; if (mine) Busy = true; Btns(); dolly.gameObject.SetActive(false); Say(mine ? "No more bets" : Who + " is spinning"); Vector3 c = wheel.localPosition; ball.SetParent(transform, true); float target = Array.IndexOf(Roulette.Wheel, r) * 360f / 37; const float T = 6.2f, From = 42; Vector3 lip = c + new Vector3(Mathf.Sin(From * Mathf.Deg2Rad) * .375f, .052f, Mathf.Cos(From * Mathf.Deg2Rad) * .375f), grip = lip + Vector3.up * .0125f; bool held = cr.Take(this, ball.localPosition + Vector3.up * .0125f); // picks the ball up, brings it to the rim and flicks it
            for (float t = 0; held && t < .3f && !cr.There(this); t += Time.deltaTime) yield return null; Vector3 b0 = ball.localPosition; for (float t = 0; held && t < 1; t += Time.deltaTime / .38f) { float e = Kit.Ease(t); Vector3 q = Vector3.Lerp(b0, lip, e) + Vector3.up * (Mathf.Sin(e * Mathf.PI) * .08f); held = cr.Drag(this, q + Vector3.up * .0125f); ball.localPosition = held ? cr.Fingertips(this) - Vector3.up * .0125f : q; yield return null; } if (held) cr.Drag(this, grip + new Vector3(.03f, .02f, -.05f)); cr.Let(this, .25f); float turns = 3060 + Mathf.Repeat(wa + target - From - 3060, 360); roll = C.Sfx.Play("roulette_spin", transform.TransformPoint(c), .9f);
            for (float t = 0; t < T; t += Time.deltaTime)
            {
                float p = t / T, rel = target - turns * Mathf.Pow(1 - p, 2.1f), a = (wa + rel) * Mathf.Deg2Rad, k = Mathf.InverseLerp(.66f, .92f, p), rad = Mathf.Lerp(.375f, .218f, k * k), y = Mathf.Lerp(.052f, .012f, k) + (p > .72f ? Mathf.Abs(Mathf.Sin((p - .72f) * 75)) * .035f * (1 - p) * 4 : 0);
                ball.localPosition = c + new Vector3(Mathf.Sin(a) * rad, y, Mathf.Cos(a) * rad); yield return null;
            }
            roll = null; ball.SetParent(wheel, false); float ta = target * Mathf.Deg2Rad; ball.localPosition = new Vector3(Mathf.Sin(ta) * .218f, .012f, Mathf.Cos(ta) * .218f); hist.Insert(0, r); if (hist.Count > 9) hist.RemoveAt(9); board.text = string.Join("\n", hist.Select(h => "<color=" + (h == 0 ? "#30e090" : Roulette.IsRed(h) ? "#ff4860" : "#e8e8f8") + ">" + h + "</color>"));
            Vector3 dp = r == 0 ? Pos(.5f, 1.5f) : Pos((r - 1) / 3 + 1.5f, 2 - (r - 1) % 3 + .5f); dolly.localPosition = dp + Vector3.up * .01f; dolly.gameObject.SetActive(true); if (mine) { Settle(Roulette.Describe(r)); yield return new WaitForSeconds(.8f); Busy = spinning = false; Take(); } else { spinning = false; Say(Roulette.Describe(r)); Btns(); }
        }
    }

    public static class DiceKit
    {
        static readonly Vector3[] N = { Vector3.up, Vector3.right, Vector3.forward, Vector3.back, Vector3.left, Vector3.down }; static Mesh mesh; public const float S = .05f;
        static readonly int[][] Pip = { new[] { 4 }, new[] { 0, 8 }, new[] { 0, 4, 8 }, new[] { 0, 2, 6, 8 }, new[] { 0, 2, 4, 6, 8 }, new[] { 0, 2, 3, 5, 6, 8 } };
        public static Transform Make(Transform parent)
        {
            if (mesh == null)
            {
                var b = new MB { K = new Mat(Mat.Hex(0xd8142e), .9f) }; b.Box(Vector3.zero, Vector3.one * S, .006f); b.K = new Mat(Color.white, .3f, 0, .15f);
                for (int f = 0; f < 6; f++) { Vector3 n = N[f], u = Mathf.Abs(n.y) > .5f ? Vector3.right : Vector3.up, w = Vector3.Cross(n, u); foreach (int p in Pip[f]) { Vector3 c = n * (S / 2 + .0004f) + u * (p % 3 - 1) * S * .27f + w * (p / 3 - 1) * S * .27f; var q = new Vector3[10]; for (int i = 0; i < 10; i++) { float a = i * Mathf.PI / 5; q[i] = c + (u * Mathf.Cos(a) + w * Mathf.Sin(a)) * S * .095f; } b.Poly(n, q); } }
                mesh = b.Build("die"); mesh.hideFlags = HideFlags.DontUnloadUnusedAsset;
            }
            return Kit.Go(parent, "die", mesh, Kit.Solid).transform;
        }
        /// <summary>Face pointing up in the given parent's space, 1..6.</summary>
        public static int Read(Transform die, Vector3 up, out float flat) { int best = 0; flat = -2; for (int i = 0; i < 6; i++) { float d = Vector3.Dot(die.rotation * N[i], up); if (d > flat) { flat = d; best = i + 1; } } return best; }
        public static Quaternion Show(int v, float yaw) { return Quaternion.Euler(0, yaw, 0) * Quaternion.FromToRotation(N[v - 1], Vector3.up); }
    }

    public class CrapsTable : Station
    {
        public override int Seats { get { return 4; } }
        protected override int[] Pack() { return new[] { g.Point, shownA, shownB }; }
        protected override void Unpack(int[] v) { if (v.Length < 3) return; Puck(v[0]); big.text = v[1] >= 1 && v[1] <= 6 && v[2] >= 1 && v[2] <= 6 ? v[1] + " + " + v[2] + " = " + (v[1] + v[2]) : ""; }
        int shownA, shownB; readonly Craps g = new Craps(); readonly ChipStack[] st = new ChipStack[Craps.Zones]; readonly Grab[] dice = new Grab[2]; Btn[] B; Transform puck; TextMeshPro puckText; bool rolling, open; const float Top = .8f, W = 2.1f, H = 1.05f, LZ = -.13f; TextMeshPro big;
        protected override void Build(MB b)
        {
            b.K = Mat.Wood; b.Box(0, .4f, .1f, 2.5f, .78f, 1.66f, .04f); b.K = new Mat(Mat.Hex(0x083e68), .05f); b.Box(0, .79f, .1f, 2.34f, .016f, 1.5f, .001f); b.K = Mat.Wood; b.Box(-1.22f, .88f, .1f, .1f, .26f, 1.66f, .02f); b.Box(1.22f, .88f, .1f, .1f, .26f, 1.66f, .02f); b.Box(0, .92f, .88f, 2.5f, .34f, .1f, .02f); b.Box(0, .83f, -.7f, 2.5f, .16f, .08f, .02f);
            b.K = new Mat(Mat.Hex(0x6a1030), .3f); for (int i = 0; i < 30; i++) for (int j = 0; j < 3; j++) { float x = -1.1f + i * .0758f, y = .84f + j * .07f, z = .83f; Vector3 t = new Vector3(x + .038f, y + .035f, z - .02f); Vector3[] q = { new Vector3(x, y, z), new Vector3(x + .0758f, y, z), new Vector3(x + .0758f, y + .07f, z), new Vector3(x, y + .07f, z) }; for (int k = 0; k < 4; k++) { Vector3 a = q[k], c = q[(k + 1) % 4]; Vector3 n = Vector3.Cross(c - a, t - a); if (n.z > 0) n = -n; b.Poly(n, a, c, t); } }
            b.K = Mat.Leather; b.Tube(new[] { new Vector3(-1.22f, .9f, -.7f), new Vector3(-1.22f, 1.03f, -.55f), new Vector3(-1.22f, 1.03f, .88f), new Vector3(1.22f, 1.03f, .88f), new Vector3(1.22f, 1.03f, -.55f), new Vector3(1.22f, .9f, -.7f) }, .045f, false, 10); b.K = Mat.Neon(Red, .9f); b.Box(0, .74f, -.735f, 2.4f, .012f, .012f, .003f); b.K = Mat.Neon(Blue, .9f); foreach (int s in new[] { -1, 1 }) b.Box(s * 1.256f, .74f, .1f, .012f, .012f, 1.6f, .003f);
            Layout.Make(this, Ui, "craps", new Vector3(0, Top + .001f, LZ), W, H, 8, 4, Click); for (int i = 0; i < Craps.Zones; i++) { float u, v; Craps.Centre(i, out u, out v); st[i] = new ChipStack(Play, P(u + (i < 7 ? .28f : 0), v + .22f)); }
            Action<Vector3, Vector3> box = (c, s) => Kit.Solidify(transform, c, s); box(new Vector3(0, .4f, .1f), new Vector3(2.5f, .8f, 1.66f)); box(new Vector3(-1.24f, 1, .1f), new Vector3(.14f, .5f, 1.66f)); box(new Vector3(1.24f, 1, .1f), new Vector3(.14f, .5f, 1.66f)); box(new Vector3(0, 1.05f, .9f), new Vector3(2.5f, .7f, .14f)); box(new Vector3(0, .83f, -.7f), new Vector3(2.5f, .16f, .08f));
            var pm = new PhysicMaterial { bounciness = .42f, dynamicFriction = .5f, staticFriction = .5f, bounceCombine = PhysicMaterialCombine.Maximum }; for (int i = 0; i < 2; i++) { var d = DiceKit.Make(transform); d.localPosition = Home(i); d.localRotation = DiceKit.Show(i == 0 ? 6 : 5, 20 + i * 30); var c = d.gameObject.AddComponent<BoxCollider>(); c.size = Vector3.one * DiceKit.S; c.material = pm; dice[i] = Grab.On(d.gameObject, .04f, "dice_hit"); dice[i].Thrown = v => Throw(v); Movers.Add(d); }
            puck = Kit.Node(transform, "puck").transform; var pb = new MB { K = Mat.White }; pb.Cyl(0, 0, 0, .042f, .014f, 24); pb.Go(puck, "disc"); puckText = Kit.Text(puck, "OFF", new Vector3(0, .0155f, 0), .022f, Color.black, .1f, TextAlignmentOptions.Center, Quaternion.Euler(90, 0, 0));
            big = Kit.Text(transform, "", new Vector3(0, 1.32f, .8f), .13f, Gold, 1.6f); B = Console(b, -.9f, 1.1f, new[] { "ROLL", "CLEAR BETS" }, new[] { Go_, Red }, i => { if (rolling) return; if (i == 0) Throw(transform.rotation * new Vector3(UnityEngine.Random.Range(-.5f, .5f), 1.3f, UnityEngine.Random.Range(2.3f, 3.1f)), true); else { ClearBets(); Show(); } }, null, .92f); Kit.Pool(transform, new Vector3(0, .012f, .1f), 3.7f, 2.9f, Kit.Shadow, new Color(0, 0, 0, .8f));
        }
        static Vector3 Home(int i) { return new Vector3(.75f + i * .09f, Top + DiceKit.S / 2 + .002f, .52f); }
        static Vector3 P(float u, float v) { return new Vector3((u / 8 - .5f) * W, Top + .002f, LZ + (.5f - v / 4) * H); }
        protected override void Idle() { for (int i = 0; i < 12; i++) st[i].Set(g.Bets[i]); Show(); Say("Bet on the felt, then grab and throw the dice"); foreach (var d in dice) { d.Live = true; if (d.Body != null) d.GoHome(); } }
        void Show() { for (int i = 0; i < 12; i++) st[i].Set(g.Bets[i]); Puck(g.Point); Staked = g.Total; }
        void Puck(int point) { int k = Array.IndexOf(new[] { 4, 5, 6, 8, 9, 10 }, point); puck.localPosition = k < 0 ? new Vector3(-.95f, Top + .001f, .55f) : P(k + .24f, .24f); puckText.text = k < 0 ? "OFF" : "ON"; }
        void Click(float u, float v) { if (rolling) return; int z = Craps.Zone(u, v); if (z < 0) return; if (!g.CanBet(z)) { Say("Line bets open again after this point"); return; } if (!Stake(Bet)) return; g.Bets[z] += Bet; st[z].Set(g.Bets[z]); Say("On the table: " + Kit.N(g.Total)); }
        void ClearBets() { for (int i = 0; i < 12; i++) if (g.CanRemove(i)) { long v = g.Bets[i]; g.Bets[i] = 0; Refund(v); } }
        void Throw(Vector3 v, bool auto = false)
        {
            if (rolling) return; Vector3 l = transform.InverseTransformDirection(v); if (g.Total == 0 || !auto && l.magnitude < 1f) { Say(g.Total == 0 ? "Place a bet first" : "Throw them a little harder"); StartCoroutine(Later(.6f)); return; }
            foreach (var d in dice) { d.Held = false; d.Live = false; } Vector3 start = auto ? new Vector3(.3f, Top + .22f, -.45f) : transform.InverseTransformPoint((dice[0].transform.localPosition - Home(0)).sqrMagnitude > (dice[1].transform.localPosition - Home(1)).sqrMagnitude ? dice[0].transform.position : dice[1].transform.position);
            start.x = Mathf.Clamp(start.x, -1, 1); start.y = Mathf.Max(start.y, Top + .15f); start.z = Mathf.Clamp(start.z, -.6f, .3f); l.z = Mathf.Clamp(Mathf.Abs(l.z), 1.6f, 4); l.y = Mathf.Clamp(l.y, -.5f, 1.6f); l.x = Mathf.Clamp(l.x, -1.5f, 1.5f); StartCoroutine(Roll(start, l));
        }
        IEnumerator Later(float s) { yield return new WaitForSeconds(s); if (!rolling) foreach (var d in dice) if (!d.Held) d.GoHome(); }
        IEnumerator Roll(Vector3 start, Vector3 v)
        {
            rolling = open = true; Busy = true; B[0].On = B[1].On = false; big.text = ""; shownA = shownB = 0; int[] r = new int[2]; bool ok = false;
            for (int tries = 0; tries < 4 && !ok; tries++)
            {
                C.Sfx.Play("dice_throw", transform.TransformPoint(start)); for (int i = 0; i < 2; i++) { var b = dice[i].Body; b.isKinematic = false; dice[i].transform.localPosition = start + Vector3.right * (i * .08f - .04f); dice[i].transform.rotation = UnityEngine.Random.rotation; b.velocity = transform.TransformDirection(v + UnityEngine.Random.insideUnitSphere * .3f); b.angularVelocity = UnityEngine.Random.onUnitSphere * UnityEngine.Random.Range(18, 38); }
                float still = 0; for (float t = 0; t < 5 && still < .25f; t += Time.deltaTime) { bool q = dice.All(d => d.Body.velocity.sqrMagnitude < .0009f && d.Body.angularVelocity.sqrMagnitude < .02f); still = q && t > .4f ? still + Time.deltaTime : 0; yield return null; }
                ok = true; for (int i = 0; i < 2; i++) { float flat; r[i] = DiceKit.Read(dice[i].transform, transform.up, out flat); float y = dice[i].transform.localPosition.y; if (flat < .97f || y < Top || y > Top + .06f) ok = false; } start = new Vector3(.2f, Top + .25f, -.4f); v = new Vector3(UnityEngine.Random.Range(-.6f, .6f), 1.3f, 2.6f);
            }
            if (!ok) { r[0] = Rng.Next(6) + 1; r[1] = Rng.Next(6) + 1; for (int i = 0; i < 2; i++) { dice[i].transform.localPosition = Home(i); dice[i].transform.localRotation = DiceKit.Show(r[i], 15); } }
            Finish(r[0], r[1]); yield return new WaitForSeconds(1.4f); foreach (var d in dice) { d.Live = true; if (!d.Held) d.GoHome(); } rolling = false; Busy = false; B[0].On = B[1].On = true;
        }
        void Finish(int a, int b)
        {
            open = false; Staked = g.Total; int before = g.Point; long win = g.Roll(a, b); long left = g.Total; Staked -= left; shownA = a; shownB = b; big.text = a + " + " + b + " = " + (a + b); Share(a, b); string m = a + b == 7 && before != 0 ? "Seven out" : g.Point != 0 && before == 0 ? "Point is " + g.Point : before != 0 && g.Point == 0 ? "Point made!" : "Rolled " + (a + b); Owe(win); if (win > 0 || Staked > 0) Settle(m); else Say(m); Show();
        }
        protected override void Abandon() { if (open) { open = false; Owe(g.Roll(Rng.Next(6) + 1, Rng.Next(6) + 1)); } ClearBets(); Array.Clear(g.Bets, 0, 12); g.Point = 0; rolling = false; B[0].On = B[1].On = true; big.text = ""; shownA = shownB = 0; }
        public override void Remote(int[] d) { if (rolling || d.Length < 2 || d[0] < 1 || d[0] > 6 || d[1] < 1 || d[1] > 6) return; big.text = d[0] + " + " + d[1] + " = " + (d[0] + d[1]); C.Sfx.Play("dice_throw", transform.position + Vector3.up); }
    }

    public class SicBoTable : Station
    {
        public override int Seats { get { return 4; } }
        protected override bool Showing { get { return rolling; } }
        readonly long[] bets = new long[SicBo.Zones]; readonly ChipStack[] st = new ChipStack[SicBo.Zones]; readonly Transform[] dice = new Transform[3]; Btn[] B; bool rolling; const float Top = .905f, W = 1.7f, H = .85f, LX = .3f, LZ = -.12f; static readonly Vector3 Dome = new Vector3(-.9f, .93f, .34f); Dealer cr;
        protected override void Build(MB b)
        {
            b.K = Mat.Wood; b.Box(0, .845f, 0, 2.5f, .11f, 1.25f, .03f); b.K = Mat.Leather; b.Tube(RouletteTable.RR(1.25f, .625f, .12f, .905f), .045f, true, 10); b.K = Mat.Neon(Red, .9f); b.Tube(RouletteTable.RR(1.22f, .6f, .1f, .785f), .007f, true, 6); b.K = new Mat(Mat.Hex(0x600e28), .05f); b.Box(0, .895f, 0, 2.4f, .012f, 1.15f, .002f); b.K = Mat.Dark; foreach (int s in new[] { -1, 1 }) b.Lathe(new Vector3(s * .8f, 0, 0), 20, new Vector2(.3f, 0), new Vector2(.3f, .05f), new Vector2(.14f, .1f), new Vector2(.12f, .6f), new Vector2(.28f, .8f));
            Layout.Make(this, Ui, "sicbo", new Vector3(LX, .9025f, LZ), W, H, 8, 4, Click); for (int i = 0; i < bets.Length; i++) { float u, v; SicBo.Centre(i, out u, out v); st[i] = new ChipStack(Play, new Vector3(LX + ((u + .27f) / 8 - .5f) * W, Top, LZ + (.5f - (v + .2f) / 4) * H)); }
            b.K = Mat.Gold; b.Lathe(new Vector3(Dome.x, .9f, Dome.z), 32, new Vector2(.2f, 0), new Vector2(.2f, .02f), new Vector2(.18f, .03f), new Vector2(0, .03f)); b.K = Mat.Chrome; for (int i = 0; i < 6; i++) { var arc = new List<Vector3>(); for (int k = 0; k <= 8; k++) { float a = k * Mathf.PI / 16; Vector3 d = Quaternion.Euler(0, i * 60, 0) * Vector3.forward; arc.Add(new Vector3(Dome.x, .93f, Dome.z) + d * Mathf.Cos(a) * .18f + Vector3.up * Mathf.Sin(a) * .22f); } b.Tube(arc, .003f, false, 5); } b.Sphere(new Vector3(Dome.x, 1.155f, Dome.z), .012f, 10);
            for (int i = 0; i < 3; i++) { dice[i] = DiceKit.Make(transform); Rest(i, i + 4); } B = Console(b, -.86f, 1.1f, new[] { "SHAKE", "CLEAR" }, new[] { Go_, Red }, i => { if (rolling && Busy) return; if (i == 1) { Refund(bets.Sum()); Take(); Say("Bets cleared"); } else if (bets.Sum() > 0) Roll(); }); Kit.Solidify(transform, new Vector3(0, .45f, 0), new Vector3(2.5f, .9f, 1.25f)); cr = Dealer.Make(this, new Vector3(-.42f, 0, .85f), Red, new Vector3(-.58f, .902f, .47f), new Vector3(-.26f, .902f, .47f)); Kit.Pool(transform, new Vector3(0, .012f, 0), 3.6f, 2.5f, Kit.Shadow, new Color(0, 0, 0, .8f));
        }
        void Rest(int i, int v) { float a = i * Mathf.PI * 2 / 3; dice[i].localPosition = Dome + new Vector3(Mathf.Sin(a) * .065f, .026f, Mathf.Cos(a) * .065f); dice[i].localRotation = DiceKit.Show(v, i * 40 + 10); }
        protected override void Idle() { Take(); Say("Bet on the three dice"); }
        void Take() { Array.Clear(bets, 0, bets.Length); foreach (var s in st) s.Set(0); }
        void Click(float u, float v) { if (rolling && Busy) return; int z = SicBo.Zone(u, v); if (z < 0 || !Stake(Bet)) return; bets[z] += Bet; st[z].Set(bets[z]); Say("Total bet " + Kit.N(Staked)); }
        void Roll() { int[] r = Luck(() => new[] { Rng.Next(6) + 1, Rng.Next(6) + 1, Rng.Next(6) + 1 }, q => { long v = 0; for (int z = 0; z < bets.Length; z++) v += bets[z] * SicBo.Return(z, q[0], q[1], q[2]); return v; }); long w = 0; for (int z = 0; z < bets.Length; z++) w += bets[z] * SicBo.Return(z, r[0], r[1], r[2]); Owe(w); Array.Clear(bets, 0, bets.Length); Mine(); Share(r); StartCoroutine(Anim(r, true)); }
        public override void Remote(int[] d) { if (!rolling && d.Length == 3 && d.All(x => x >= 1 && x <= 6)) StartCoroutine(Anim(d, false)); }
        IEnumerator Anim(int[] r, bool mine)
        {
            rolling = true; if (mine) { Busy = true; B[0].On = B[1].On = false; } Vector3 knob = Dome + Vector3.up * .24f; bool held = cr.Take(this, knob, Figure.Flat); for (float w = 0; held && w < .3f && !cr.There(this); w += Time.deltaTime) yield return null; C.Sfx.Play("dice_shake", transform.TransformPoint(Dome)); Say(mine ? "Shaking..." : Who + " is shaking"); var q = new Quaternion[3]; for (int i = 0; i < 3; i++) q[i] = UnityEngine.Random.rotation;
            for (float t = 0; t < 1.7f; t += Time.deltaTime) { float e = Mathf.InverseLerp(1.7f, 1.1f, t); if (held && t < 1.25f) held = cr.Drag(this, knob + Vector3.up * (Mathf.Abs(Mathf.Sin(t * 12)) * .022f)); else if (held) { held = false; cr.Let(this, .2f); } for (int i = 0; i < 3; i++) { Rest(i, r[i]); Quaternion f = dice[i].localRotation; dice[i].localPosition += new Vector3(Mathf.Sin(t * 31 + i * 2) * .03f, Mathf.Abs(Mathf.Sin(t * 17 + i * 1.3f)) * .11f, Mathf.Cos(t * 27 + i) * .03f) * e; dice[i].localRotation = Quaternion.Slerp(f, Quaternion.Euler(t * 900 + i * 90, t * 700, t * 500) * q[i], e); } yield return null; }
            for (int i = 0; i < 3; i++) Rest(i, r[i]); string m = r[0] + " · " + r[1] + " · " + r[2] + "  =  " + r.Sum() + (r[0] == r[1] && r[1] == r[2] ? "  TRIPLE!" : ""); if (mine) { Settle(m); Busy = false; } else Say(m); yield return new WaitForSeconds(.5f); if (mine) foreach (var s in st) s.Set(0); rolling = false; B[0].On = B[1].On = true;
        }
        protected override void Abandon() { Refund(bets.Sum()); } protected override void Quiet() { rolling = false; B[0].On = B[1].On = true; for (int i = 0; i < 3; i++) Rest(i, i + 4); }
    }
}
