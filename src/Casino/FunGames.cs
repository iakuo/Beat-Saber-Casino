using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using BeatGamesCasino.Logic;
using TMPro;
using UnityEngine;

namespace BeatGamesCasino
{
    /// <summary>The drinks menu on the bar.</summary>
    public class BarMenu : Station
    {
        protected override bool Personal { get { return true; } }
        protected override bool Mirrors { get { return false; } }
        readonly Btn[] buy = new Btn[Drink.Menu.Length]; int sure = -1; float sureOff; TextMeshPro active, many; readonly TextMeshPro[] does = new TextMeshPro[Drink.Menu.Length]; string shown; int count = 1; const int Most = 100;
        static readonly int[] Cl = { 0x19c37d, 0xe0a020, 0x2a9ad8, 0xd83a50, 0xa050ff, 0x7a5236 };
        protected override void Build(MB b)
        {
            var p = Panel(b, new Vector3(0, 1.5f, .3f), 10, 2.7f, .74f); Status = Kit.Text(p, "", new Vector3(0, .315f, -.004f), .036f, Color.white, 2.6f); active = Kit.Text(p, "", new Vector3(0, -.342f, -.004f), .028f, Mat.GoldC, 2.6f); Kit.Text(p, "HOW MANY", new Vector3(-.62f, -.255f, -.004f), .032f, Color.white, .4f); many = Kit.Text(p, "x1", new Vector3(0, -.255f, -.004f), .05f, Mat.GoldC, .24f); Action<string, float, int> step = (n, x, d) => Btn.Make(p, n, new Vector3(x, -.255f), .13f, .07f, Gray, () => { count = Mathf.Clamp(d == 10 && count == 1 ? 10 : count + d, 1, Most); sure = -1; Names(); }, .034f); step("-10", -.36f, -10); step("-", -.2f, -1); step("+", .2f, 1); step("+10", .36f, 10); b.K = Mat.Chrome; foreach (int s in new[] { -1, 1 }) b.Rod(new Vector3(s * 1.1f, 1.1f, .36f), new Vector3(s * 1.1f, 1.45f, .34f), .015f);
            for (int i = 0; i < buy.Length; i++)
            {
                int k = i; var d = Drink.Menu[i]; float x = (i % 3 - 1) * .89f, y = i < 3 ? .17f : -.12f; buy[i] = Btn.Make(p, d.Name + "  " + Kit.N(d.Price), new Vector3(x, y + .05f), .84f, .095f, Mat.Hex(Cl[i]), () => Press(k), .034f);
                does[i] = Kit.Text(p, d.Does, new Vector3(x, y - .025f, -.004f), .02f, Color.white, .84f); if (d.But != "") Kit.Text(p, d.But, new Vector3(x, y - .06f, -.004f), .02f, Mat.Hex(0xff8a8a), .84f);
                float gx = (i % 2 == 0 ? -1 : 1) * (1.5f + i / 2 * .2f); HallBuilder.Tumbler(b, new Vector3(gx, 1.1165f, .62f), Mat.Hex(Cl[i])); b.K = new Mat(Color.white, .95f, 0, .1f); b.Tube(new[] { new Vector3(gx - .008f, 1.125f, .62f), new Vector3(gx + .022f, 1.235f, .615f), new Vector3(gx + .05f, 1.262f, .612f) }, .0028f, false, 8);
            }
        }
        protected override void Idle() { sure = -1; count = 1; Names(); Say("Buy the same drink again to make it last longer. Luck does not change the dice you throw in craps"); }
        static int Many(Drink d, int n) { return d.Clears ? 1 : n; } // one coffee is always enough
        void Names()
        {
            many.text = "x" + count; for (int i = 0; i < buy.Length; i++) { var d = Drink.Menu[i]; int n = Many(d, count); buy[i].Text = i == sure ? "PRESS AGAIN TO BUY" + (n > 1 ? " " + n : "") : d.Name + (n > 1 ? " x" + n : "") + "  " + Kit.N(d.Price * n); does[i].text = d.Does + (d.Games > 0 ? "  <color=#ffc04a>(" + Kit.N(d.Games * n) + " games)</color>" : ""); }
        }
        void No(string s) { sure = -1; Names(); C.Sfx.Play("denied", transform.position + Vector3.up, .6f); Say(s, Red); }
        void Press(int i)
        {
            var d = Drink.Menu[i]; int n = Many(d, count); if (C.Wallet.Balance < d.Price * n) { No("You need " + Kit.N(d.Price * n) + " Bloqs for " + (n > 1 ? n + " x " : "") + d.Name); return; } if (!C.Wallet.Fits(d, n)) { No(d.Name + " can't last longer than " + Kit.N(Wallet.MostGames) + " games"); return; }
            if (sure != i) { sure = i; sureOff = Time.time + 4; Names(); return; } sure = -1; if (!C.Wallet.Buy(d, n)) { Names(); return; } count = 1; Names(); C.Sfx.Play("cash", transform.position + Vector3.up, .8f); Say(d.Clears ? "All clear. Every drink has worn off" : "Cheers! " + d.Name + " now lasts " + Kit.N(C.Wallet.GamesLeft(d)) + " games");
        }
        void Update() { if (!IsNear) return; if (sure >= 0 && Time.time > sureOff) { sure = -1; Names(); } string s = C.DrinkText(); if (s == "") s = "No drinks active"; if (s != shown) active.text = shown = s; }
    }

    /// <summary>A small stand for quick one-button games.</summary>
    public abstract class Pedestal : Station
    {
        protected override bool Mirrors { get { return false; } }
        protected override bool Showing { get { return Run; } }
        protected Btn[] B; protected bool Run; protected const float Top = 1.0f;
        protected void Stand(MB b, Color ac, string[] labels, Color[] cols, Action<int> act, float w = 1, float tall = 0)
        {
            b.K = Mat.Marble; b.Box(0, .06f, .2f, 1.06f * w, .12f, .6f, .02f); b.K = Mat.Walnut; b.Box(0, .52f, .2f, .98f * w, .82f, .52f, .02f); foreach (int s in new[] { -1, 1 }) { b.K = Mat.Gold; b.Round(new Vector3(s * .49f * w, .12f, -.055f), 14, 1, 1, 0, 360, 0, new Vector2(.036f, 0), new Vector2(.024f, .06f), new Vector2(.03f, .4f), new Vector2(.024f, .74f), new Vector2(.036f, .8f)); }
            b.K = Mat.Gold; b.Plate(new Vector3(0, .5f, -.068f), .84f * w, .62f, .05f, .02f); b.K = new Mat(ac * .28f + Mat.Hex(0x120810) * .5f, .25f).As(2); b.Plate(new Vector3(0, .5f, -.08f), .79f * w, .57f, .04f, .02f, .012f); b.K = Mat.Wood; b.Box(0, .965f, .22f, 1.14f * w, .06f, .62f, .025f); b.K = Mat.Gold; b.Box(0, .93f, .22f, 1.1f * w, .014f, .58f, .004f); b.K = new Mat(ac * .22f, .08f); b.Box(0, .996f, .24f, 1.04f * w, .006f, .5f, .002f);
            b.K = Mat.Gold; foreach (int s in new[] { -1, 1 }) { b.Rod(new Vector3(s * .5f * w, .98f, .48f), new Vector3(s * .5f * w, 2.1f + tall, .48f), .019f, 12); b.Round(new Vector3(s * .5f * w, .99f, .48f), 14, 1, 1, 0, 360, 0, new Vector2(.04f, 0), new Vector2(.036f, .015f), new Vector2(.019f, .04f)); } b.Sign(new Vector3(0, 2.13f + tall, .44f), 1.14f * w, .26f, ac); Kit.Text(transform, Title, new Vector3(0, 2.13f + tall, .433f), .09f, Mat.Hex(0xfff0d0), .98f);
            B = Console(b, -.2f, 1.06f, labels, cols, act, null, .97f); Kit.Solidify(transform, new Vector3(0, .55f, .2f), new Vector3(1.1f * w, 1.1f, .62f)); Kit.Pool(transform, new Vector3(0, .012f, .1f), 1.9f * w, 1.6f, Kit.Shadow, new Color(0, 0, 0, .85f));
        }
        protected void Lock(bool on, bool mine) { Run = on; if (mine) Busy = on; foreach (var b in B) b.On = !(on && mine); }
        protected override void Quiet() { Lock(false, true); }
        protected Vector3 At { get { return transform.position + Vector3.up * 1.1f; } }
    }

    /// <summary>Heads or tails with a note coin: one side in each note colour.</summary>
    public class CoinToss : Pedestal
    {
        public const double Pays = 1.95; Transform coin; TextMeshPro streak; readonly List<int> last = new List<int>(); static readonly Vector3 Rest = new Vector3(0, Top + .014f, .2f);
        protected override void Build(MB b)
        {
            Stand(b, Mat.GoldC, new[] { "HEADS", "TAILS" }, new[] { Red, Blue }, Toss); b.K = Mat.Black; b.Box(0, 1.88f, .5f, 1.0f, .12f, .04f, .015f); var m = new MB { K = Mat.Gold }; m.Cyl(0, -.007f, 0, .1f, .014f, 40, .003f); foreach (int s in new[] { -1, 1 }) { m.At(0, s * .0078f, 0, s > 0 ? 90 : -90); m.K = Mat.Neon(s > 0 ? Red : Blue, .55f); var p = new Vector3[32]; for (int i = 0; i < 32; i++) { float a = i * Mathf.PI / 16; p[i] = new Vector3(Mathf.Sin(a), Mathf.Cos(a)) * .082f; } m.Poly(Vector3.back, p); } m.Origin(); coin = m.Go(transform, "coin").transform;
            Kit.Text(coin, "H", new Vector3(0, .0095f, 0), .075f, Color.white, .15f, TextAlignmentOptions.Center, Quaternion.Euler(90, 0, 0)); Kit.Text(coin, "T", new Vector3(0, -.0095f, 0), .075f, Color.white, .15f, TextAlignmentOptions.Center, Quaternion.Euler(-90, 0, 0)); streak = Kit.Text(transform, "", new Vector3(0, 1.88f, .47f), .06f, Color.white, 1); coin.localPosition = Rest;
        }
        protected override void Idle() { coin.localPosition = Rest; coin.localRotation = Quaternion.identity; Say("Call it! Pays x" + Pays.ToString("0.00")); }
        void Toss(int pick) { if (Run && Busy || !Stake(Bet)) return; Mine(); int r = Luck(() => Rng.Next(2), q => q == pick ? 1 : 0); if (r == pick) Owe((long)Math.Floor(Bet * Pays + 1e-6)); Share(pick, r); StartCoroutine(Flip(r, pick, true)); }
        public override void Remote(int[] d) { if (!Run && d.Length > 1 && d[0] >= 0 && d[0] < 2 && d[1] >= 0 && d[1] < 2) StartCoroutine(Flip(d[1], d[0], false)); }
        IEnumerator Flip(int r, int pick, bool mine)
        {
            Lock(true, mine); Say((mine ? "" : Who + " called ") + (pick == 0 ? "HEADS" : "TAILS") + "..."); C.Sfx.Play("chip1", At, .9f, 1.2f); float turn = 360 * 7 + (r == 0 ? 0 : 180); const float T = 1.5f;
            for (float t = 0; t < T; t += Time.deltaTime) { float q = t / T; coin.localPosition = Rest + Vector3.up * (4 * q * (1 - q) * .78f); coin.localRotation = Quaternion.Euler(turn * q, q * 40, 0); yield return null; }
            for (float t = 0; t < .35f; t += Time.deltaTime) { float q = t / .35f; coin.localPosition = Rest + Vector3.up * Mathf.Abs(Mathf.Sin(q * Mathf.PI * 2)) * .035f * (1 - q); coin.localRotation = Quaternion.Euler(turn + Mathf.Sin(q * 30) * 9 * (1 - q), 40, 0); yield return null; }
            coin.localPosition = Rest; coin.localRotation = Quaternion.Euler(turn, 40, 0); C.Sfx.Play("chip3", At, .8f); last.Insert(0, r); if (last.Count > 8) last.RemoveAt(8); streak.text = string.Join(" ", last.Select(x => "<color=#" + ColorUtility.ToHtmlStringRGB(x == 0 ? Red : Blue) + ">" + (x == 0 ? "H" : "T") + "</color>")); string m = r == 0 ? "HEADS" : "TAILS"; if (mine) { Settle(m); Lock(false, true); } else { Lock(false, false); Say(m); }
        }
    }

    /// <summary>A note hides under one of three cups. The shuffle is for show: where it ends up is pure chance.</summary>
    public class CupsGame : Pedestal
    {
        public const double Pays = 2.9; readonly Transform[] cup = new Transform[3]; Transform note; bool choose; const float DX = .32f;
        protected override void Build(MB b)
        {
            Stand(b, Purple, new[] { "SHUFFLE", "LEFT", "MIDDLE", "RIGHT" }, new[] { Go_, Red, Gold, Blue }, Press); for (int i = 0; i < 3; i++) { var m = new MB { K = new Mat(Color.Lerp(Red, Blue, i / 2f) * .55f, .85f, .1f, .08f) }; m.Lathe(Vector3.zero, 28, new Vector2(.095f, 0), new Vector2(.09f, .02f), new Vector2(.066f, .19f), new Vector2(0, .195f)); m.K = Mat.Gold; m.Tube(CircleAt(.096f, .006f), .006f, true, 6); cup[i] = m.Go(transform, "cup").transform; int k = i; Hit.On(Kit.Node(Ui, "cuphit", Spot(i) + Vector3.up * .1f), Vector3.zero, new Vector3(.2f, .22f, .2f), _ => { if (choose) Press(k + 1); }); } note = new MB().Note(Vector3.zero, .07f, Red).Go(transform, "hidden note").transform;
        }
        static List<Vector3> CircleAt(float r, float y) { var p = new List<Vector3>(); for (int i = 0; i < 28; i++) { float a = i * Mathf.PI / 14; p.Add(new Vector3(Mathf.Sin(a) * r, y, Mathf.Cos(a) * r)); } return p; }
        static Vector3 Spot(int i) { return new Vector3((i - 1) * DX, Top, .24f); }
        void Rest(int at, int lift) { for (int i = 0; i < 3; i++) { cup[i].localPosition = Spot(i) + Vector3.up * (i == lift ? .2f : 0); cup[i].localRotation = Quaternion.identity; } note.localPosition = Spot(at) + Vector3.up * .036f; note.gameObject.SetActive(true); }
        protected override void Idle() { choose = false; Rest(1, 1); Buttons(); Say("Find the note. Pays x" + Pays.ToString("0.00") + ". Pure luck, 1 in 3"); }
        void Buttons() { bool mine = Busy; B[0].On = !mine; for (int i = 1; i < 4; i++) B[i].On = choose; }
        void Press(int i)
        {
            if (i == 0) { if (Busy || !Stake(Bet)) return; Busy = true; picked = false; Buttons(); int seed = Rng.Next(1 << 20); Share(0, seed); StartCoroutine(Shuffle(seed, true)); return; }
            if (!choose) return; choose = false; picked = true; Buttons(); int pick = i - 1, at = Luck(() => Rng.Next(3), q => q == pick ? 1 : 0); if (at == pick) Owe((long)Math.Floor(Staked * Pays + 1e-6)); Share(1, pick, at); StartCoroutine(Reveal(pick, at, true));
        }
        public override void Remote(int[] d) { if (d.Length < 2) return; if (d[0] == 0) { StopAllCoroutines(); StartCoroutine(Shuffle(d[1], false)); } else if (d[0] == 1 && d.Length > 2 && d[1] >= 0 && d[1] < 3 && d[2] >= 0 && d[2] < 3) { StopAllCoroutines(); StartCoroutine(Reveal(d[1], d[2], false)); } }
        IEnumerator Shuffle(int seed, bool mine)
        {
            Say(mine ? "Keep your eyes on it..." : Who + " is playing"); Rest(1, 1); for (float t = 0; t < .35f; t += Time.deltaTime) { cup[1].localPosition = Spot(1) + Vector3.up * .2f * (1 - t / .35f); yield return null; } Rest(1, -1); note.gameObject.SetActive(false); var q = new System.Random(seed);
            for (int n = 0; n < 9; n++) { int a = q.Next(3), b = (a + 1 + q.Next(2)) % 3; C.Sfx.Play("card2", At, .5f, 1.1f); float d = Mathf.Lerp(.24f, .13f, n / 8f); for (float t = 0; t < d; t += Time.deltaTime) { float g = t / d * Mathf.PI, z = Mathf.Sin(g) * .12f; cup[a].localPosition = Vector3.Lerp(Spot(a), Spot(b), t / d) + Vector3.forward * z; cup[b].localPosition = Vector3.Lerp(Spot(b), Spot(a), t / d) + Vector3.back * z; yield return null; } for (int i = 0; i < 3; i++) cup[i].localPosition = Spot(i); }
            if (mine) { choose = true; Buttons(); Say("Which cup?"); }
        }
        IEnumerator Reveal(int pick, int at, bool mine)
        {
            Rest(at, -1); for (float t = 0; t < .4f; t += Time.deltaTime) { cup[pick].localPosition = Spot(pick) + Vector3.up * .2f * Kit.Ease(t / .4f); yield return null; } string m = pick == at ? "Found it!" : "Empty. It was " + (at == 0 ? "left" : at == 1 ? "in the middle" : "right"); if (mine) Settle(m); else Say(m); yield return new WaitForSeconds(.5f); if (at != pick) for (float t = 0; t < .4f; t += Time.deltaTime) { cup[at].localPosition = Spot(at) + Vector3.up * .2f * Kit.Ease(t / .4f); yield return null; } yield return new WaitForSeconds(.6f); if (mine) Busy = false; Buttons();
        }
        protected override void Abandon() { if (!picked) Refund(Staked); } // no cup chosen yet, so nothing was won or lost
        bool picked;
        protected override void Quiet() { choose = false; }
    }

    /// <summary>Two dice each, you against the house. Ties give the bet back.</summary>
    public class DiceDuel : Pedestal
    {
        public const double Pays = 1.93; readonly Transform[] die = new Transform[4]; TextMeshPro you, house;
        protected override void Build(MB b)
        {
            Stand(b, Blue, new[] { "ROLL" }, new[] { Go_ }, _ => Roll()); b.K = Mat.Black; b.Box(0, 1.62f, .5f, 1.16f, .2f, .04f, .015f); for (int i = 0; i < 4; i++) { die[i] = DiceKit.Make(transform); die[i].localScale = Vector3.one * 1.5f; Rest(i, i + 2); } b.K = Mat.Neon(Mat.GoldC, .8f); b.Box(0, 1.001f, .24f, .008f, .004f, .46f, 0); you = Kit.Text(transform, "YOU", new Vector3(-.29f, 1.62f, .47f), .075f, Color.white, .54f); house = Kit.Text(transform, "HOUSE", new Vector3(.29f, 1.62f, .47f), .075f, Color.white, .54f); you.enableWordWrapping = house.enableWordWrapping = false;
        }
        void Rest(int i, int v) { die[i].localPosition = new Vector3((i < 2 ? -.27f : .27f) + (i % 2 == 0 ? -.07f : .07f), Top + .0375f, .26f + (i % 2 == 0 ? .03f : -.03f)); die[i].localRotation = DiceKit.Show(v, i * 37 + 12); }
        protected override void Idle() { you.text = "YOU"; house.text = "HOUSE"; for (int i = 0; i < 4; i++) Rest(i, i + 2); Say("Beat the house. Pays x" + Pays.ToString("0.00") + ", ties return your bet"); }
        void Roll() { if (Run && Busy || !Stake(Bet)) return; Mine(); int[] r = Luck(() => new[] { Rng.Next(6) + 1, Rng.Next(6) + 1, Rng.Next(6) + 1, Rng.Next(6) + 1 }, q => q[0] + q[1] - q[2] - q[3]); int d = r[0] + r[1] - r[2] - r[3]; Owe(d > 0 ? (long)Math.Floor(Bet * Pays + 1e-6) : d == 0 ? Bet : 0); Share(r); StartCoroutine(Throw(r, true)); }
        public override void Remote(int[] d) { if (!Run && d.Length == 4 && d.All(x => x >= 1 && x <= 6)) StartCoroutine(Throw(d, false)); }
        IEnumerator Throw(int[] r, bool mine)
        {
            Lock(true, mine); you.text = mine ? "YOU" : Who; house.text = "HOUSE"; Say(mine ? "Rolling..." : Who + " is rolling"); C.Sfx.Play("dice_throw", At); for (int half = 0; half < 2; half++) { var q = new Quaternion[2]; for (int i = 0; i < 2; i++) q[i] = UnityEngine.Random.rotation; for (float t = 0; t < .9f; t += Time.deltaTime) { float e = 1 - t / .9f; for (int i = 0; i < 2; i++) { int k = half * 2 + i; Rest(k, r[k]); Quaternion f = die[k].localRotation; die[k].localPosition += new Vector3(Mathf.Sin(t * 13 + i) * .05f * e, Mathf.Abs(Mathf.Sin(t * 10 + i)) * .3f * e, 0); die[k].localRotation = Quaternion.Slerp(f, Quaternion.Euler(t * 800, t * 600 + i * 90, 0) * q[i], e); } yield return null; } for (int i = 0; i < 2; i++) Rest(half * 2 + i, r[half * 2 + i]); C.Sfx.Play("dice_hit", At, .8f); (half == 0 ? you : house).text = (r[half * 2] + r[half * 2 + 1]).ToString(); yield return new WaitForSeconds(.2f); }
            int a = r[0] + r[1], b = r[2] + r[3]; string m = a + " against " + b; if (mine) { Settle(m + (a == b ? ", a tie" : "")); Lock(false, true); } else { Lock(false, false); Say(m); }
        }
    }
}
