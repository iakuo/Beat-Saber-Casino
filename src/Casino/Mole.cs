using System.Collections;
using System.Collections.Generic;
using BeatGamesCasino.Logic;
using TMPro;
using UnityEngine;

namespace BeatGamesCasino
{
    /// <summary>Whack-a-mole with sabers: slice the notes along their arrows as they pop up, and leave the bombs alone.</summary>
    public class MoleGame : Pedestal
    {
        const float Cell = .37f, Size = .14f, Blade = .95f, CutSpeed = 1.1f, Out = -.085f, In = .09f; const float Wide = 1.28f; const int Max = 6;
        class Prop { public Transform T; public bool Bomb; public int Hand; } class Live { public int I; public Prop P; public float Left; } class Half { public Transform T; public Renderer R; public Vector3 V, W; public float Age = 9; }
        Transform board; readonly Transform[] sabers = new Transform[2]; readonly List<Prop> props = new List<Prop>(); readonly List<Live> up = new List<Live>(); readonly Half[] halves = new Half[8]; int halfNext; TextMeshPro score, count; bool boom; int earned, sliced, missed, color; /* without a headset there is one saber, and this is its side */ long bet; MoleRound round;
        readonly Vector3[] wasA = new Vector3[2], wasB = new Vector3[2]; bool seen; static readonly Vector2[] Dirs = { Vector2.down, Vector2.left, Vector2.right, Vector2.up }; static readonly float[] Spin = { 0, -90, 90, 180 };
        protected override bool Blocks { get { return false; } }
        protected override void Build(MB b)
        {
            Stand(b, Mat.Hex(0x9a5cff), new[] { "START" }, new[] { Go_ }, _ => Begin(), Wide, .2f); b.K = Mat.Black; b.Box(0, 2.09f, .5f, 1.0f * Wide, .13f, .04f, .015f); score = Kit.Text(transform, "", new Vector3(0, 2.09f, .47f), .068f, Color.white, 1);
            board = Kit.Node(transform, "board", new Vector3(0, 1.505f, .3f), Quaternion.identity).transform; var m = new MB { K = new Mat(Mat.Hex(0x1a1236), .7f) }; m.Box(0, 0, .12f, 1.14f, 1.0f, .24f, .03f); foreach (int s in new[] { -1, 1 }) { m.K = Mat.Neon(s < 0 ? Mat.Red : Mat.Blue, .9f); m.Box(s * .555f, 0, -.002f, .01f, .92f, .012f, .003f); }
            for (int i = 0; i < MoleRound.Holes; i++) { Vector3 c = Hole(i); m.K = new Mat(Color.black, 0); m.At(c.x, c.y, -.001f, -90); m.Cyl(0, 0, 0, .11f, .002f, 32, .0005f); m.K = Mat.Chrome; var ring = new List<Vector3>(); for (int k = 0; k < 36; k++) { float a = k * Mathf.PI / 18; ring.Add(new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)) * .113f); } m.Tube(ring, .007f, true, 8); m.Origin(); } m.Go(board, "board");
            count = Kit.Text(board, "", new Vector3(0, 0, -.2f), .3f, Color.white, .8f);
            for (int h = 0; h < 2; h++) { sabers[h] = new MB().Saber(Vector3.back * .1f, Vector3.forward * Blade, h == 0 ? Mat.Red : Mat.Blue, .011f).Go(transform, "saber").transform; sabers[h].gameObject.SetActive(false); }
            var half = new MB { K = new Mat(Color.white, .7f) }.Box(0, 0, 0, Size, Size * .48f, Size, .012f).Build("half note"); half.hideFlags = HideFlags.DontUnloadUnusedAsset; for (int i = 0; i < halves.Length; i++) { var g = Kit.Go(board, "half", half, Kit.Solid); halves[i] = new Half { T = g.transform, R = g.GetComponent<Renderer>() }; g.SetActive(false); }
        }
        static Vector3 Hole(int i) { return new Vector3((i % 3 - 1) * Cell, (1 - i / 3) * Cell, 0); }
        protected override void Idle() { Clear(); score.text = "<color=#ffc04a>SLICE THE NOTES</color>"; Say(C.Host.Mouse ? "Hold left click and swipe along the arrows.\nSPACE swaps your saber's color. Leave the bombs" : "You start at x0.50, every slice adds more.\nHit a bomb and you lose the whole bet"); }
        void Clear() { foreach (var l in up) l.P.T.gameObject.SetActive(false); up.Clear(); foreach (var h in halves) if (h != null) { h.Age = 9; h.T.gameObject.SetActive(false); } foreach (var s in sabers) if (s != null) s.gameObject.SetActive(false); if (count != null) count.text = ""; seen = false; }
        protected override void Quiet() { base.Quiet(); Clear(); }
        protected override void Abandon() { if (Run && Busy && !boom) Owe(MoleRound.Pay(bet, earned)); boom = false; earned = 0; }

        void Begin() { if (Run && Busy || !Stake(Bet)) return; Mine(); bet = Bet; int seed = Luck(() => Rng.Next(int.MaxValue), s => new MoleRound(s).Total); Share(0, seed); StartCoroutine(Round(seed, true)); }
        public override void Remote(int[] d)
        {
            if (Busy || !IsNear || d.Length < 2) return; if (d[0] == 0) { StopAllCoroutines(); Quiet(); StartCoroutine(Round(d[1], false)); return; } if (!Run || d.Length < 3) return; var l = up.Find(x => x.I == d[1]); if (l == null) return; if (d[2] == 2) { Bang(l); boom = true; } else Cut(l, d[2] == 1, Dirs[round.Items[l.I].Dir]);
        }
        IEnumerator Round(int seed, bool mine)
        {
            Lock(true, mine); round = new MoleRound(seed); sliced = missed = 0; earned = MoleRound.Start; boom = false; Show(); Say(!mine ? Who + " is playing" : C.Host.Mouse ? "Get ready! Hold left click and swipe, SPACE swaps the color" : "Get ready! Red with your left, blue with your right"); if (mine) { seen = false; color = 0; foreach (var s in sabers) s.gameObject.SetActive(true); }
            for (int k = 3; k > 0; k--) { count.text = k.ToString(); C.Sfx.Play("plink2", board.position, .6f); for (float t = 0; t < .7f; t += Time.deltaTime) { if (mine) Hold(); yield return null; } } count.text = ""; C.Sfx.Play("plink3", board.position, .7f, 1.5f); if (mine) Say(C.Host.Mouse ? "Swipe along the arrows. SPACE: other color" : "Slice along the arrows. Leave the bombs!");
            int next = 0; float clock = 0; while (!boom && (next < round.Items.Count || up.Count > 0))
            {
                float dt = Mathf.Min(Time.deltaTime, .05f); clock += dt; while (next < round.Items.Count && round.Items[next].At <= clock) Pop(next++);
                for (int i = up.Count - 1; i >= 0; i--) { var l = up[i]; l.Left -= dt; float full = round.Items[l.I].Up, age = full - l.Left, k = Mathf.Min(Kit.Ease(Mathf.Clamp01(age / .16f)), Kit.Ease(Mathf.Clamp01(l.Left / .16f))); Vector3 p = Hole(round.Items[l.I].Hole); p.z = Mathf.Lerp(In, Out, k); l.P.T.localPosition = p; if (l.Left > 0) continue; up.RemoveAt(i); l.P.T.gameObject.SetActive(false); if (!l.P.Bomb) { missed++; if (IsNear) C.Sfx.Play("mole_miss", l.P.T.position, mine ? .4f : .2f); Show(); } }
                if (mine) { Hold(); Slice(Time.deltaTime); } yield return null; // the real time, or a slow hand would look fast during a hitch
            }
            for (float t = 0; t < (boom ? .9f : .5f); t += Time.deltaTime) { if (mine) Hold(); yield return null; }
            foreach (var l in up) l.P.T.gameObject.SetActive(false); up.Clear(); foreach (var s in sabers) s.gameObject.SetActive(false); if (!mine) { Lock(false, false); Say(boom ? Who + " hit a bomb" : Who + " sliced " + sliced + " of " + MoleRound.Notes); yield break; }
            string msg = boom ? "BOOM! That was a bomb" : (missed == 0 ? "PERFECT! " : "") + "Sliced " + sliced + " of " + MoleRound.Notes + "  x" + (earned / 1000f).ToString("0.00"); if (!boom) Owe(MoleRound.Pay(bet, earned)); boom = false; earned = 0; Settle(msg); Lock(false, true);
        }
        void Show() { score.text = "<color=#ffc04a>x" + (earned / 1000f).ToString("0.00") + "</color>   " + sliced + " / " + MoleRound.Notes; }
        void Pop(int i)
        {
            var it = round.Items[i]; var p = props.Find(x => !x.T.gameObject.activeSelf && x.Bomb == it.Bomb && (it.Bomb || x.Hand == it.Hand)); if (p == null) { var m = new MB(); if (it.Bomb) { m.K = new Mat(Mat.Hex(0x14141c), .9f, .4f); m.Sphere(Vector3.zero, Size * .42f, 16); for (int k = 0; k < 14; k++) { float y = 1 - 2 * (k + .5f) / 14, a = k * 2.39996f, q = Mathf.Sqrt(1 - y * y); var d = new Vector3(Mathf.Cos(a) * q, y, Mathf.Sin(a) * q); m.K = Mat.Chrome; m.Rod(d * Size * .38f, d * Size * .68f, .006f, 6); } m.K = Mat.Neon(Mat.Hex(0xff2020), .7f); m.Sphere(Vector3.back * Size * .36f, .016f, 10); } else m.Note(Vector3.zero, Size, it.Hand == 0 ? Mat.Red : Mat.Blue); p = new Prop { Bomb = it.Bomb, Hand = it.Hand, T = m.Go(board, it.Bomb ? "bomb" : "note").transform }; if (!it.Bomb) Kit.Tint(p.T.GetComponent<Renderer>(), Color.white * 1.3f, .28f); props.Add(p); }
            p.T.localRotation = Quaternion.Euler(0, 0, it.Bomb ? 0 : Spin[it.Dir]); Vector3 at = Hole(it.Hole); at.z = In; p.T.localPosition = at; p.T.gameObject.SetActive(true); up.Add(new Live { I = i, P = p, Left = it.Up }); if (IsNear) C.Sfx.Play("mole_pop", board.TransformPoint(at), .35f, it.Bomb ? .6f : 1);
        }
        /// <summary>Puts the sabers in your hands.</summary>
        void Hold() { if (C.Host.Mouse) { HoldOne(); return; } for (int h = 0; h < 2; h++) { var t = C.Host.Hand(h); if (t != null) sabers[h].SetPositionAndRotation(t.position, t.rotation); } }
        /// <summary>Without a headset: one saber whose tip follows the crosshair across the board. It dips in while the button is held, and the swap key gives it the other color.</summary>
        void HoldOne()
        {
            if (C.Host.Swap) { color = 1 - color; C.Sfx.Play("click", sabers[color].position, .7f, color == 0 ? .9f : 1.15f); } for (int h = 0; h < 2; h++) if (sabers[h].gameObject.activeSelf != (h == color)) sabers[h].gameObject.SetActive(h == color); C.Grip = sabers[color];
            var t = C.Host.Head; Vector3 f = board.InverseTransformDirection(t.forward), o = board.InverseTransformPoint(t.position); float far = f.z > .1f ? Mathf.Clamp((Out - o.z) / f.z, .5f, 1.9f) : 1.15f; Vector3 tip = t.position + t.forward * (far - (C.Host.Trigger(1) ? 0 : .16f)), from = t.TransformPoint(.32f, -.34f, .1f), way = (tip - from).normalized; sabers[color].SetPositionAndRotation(tip - way * (Blade - .02f), Quaternion.LookRotation(way));
        }
        float lastDt;
        void Slice(float now)
        {
            float dt = Mathf.Max(now, lastDt); lastDt = now; // hands can arrive one frame late, so after a hitch the longer frame is the honest one
            for (int h = 0; h < 2 && !boom; h++)
            {
                bool mouse = C.Host.Mouse; if (mouse && h == 0) continue; var t = C.Host.Hand(h); if (t == null) continue; int side = mouse ? color : h; Vector3 a = board.InverseTransformPoint(t.position), b = board.InverseTransformPoint(t.position + t.forward * (mouse ? 2.2f : Blade)), a0 = wasA[h], b0 = wasB[h]; wasA[h] = a; wasB[h] = b; if (!seen || dt < 1e-5f || mouse && !C.Host.Trigger(h) || (a - a0).sqrMagnitude > .25f) continue;
                for (int i = up.Count - 1; i >= 0 && !boom; i--)
                {
                    var l = up[i]; Vector3 c = l.P.T.localPosition; if (c.z > 0) continue; float reach = l.P.Bomb ? Size * .5f : Size * .68f, best = reach * reach, u = -1; // bombs are a little smaller to hit than notes, so a near miss stays a miss
                    for (int s = 1; s <= Max; s++) { Vector3 p = Vector3.Lerp(a0, a, s / (float)Max), q = Vector3.Lerp(b0, b, s / (float)Max), d = q - p; float k = Mathf.Clamp01(Vector3.Dot(c - p, d) / d.sqrMagnitude), m = (p + d * k - c).sqrMagnitude; if (m < best) { best = m; u = k; } }
                    if (u < 0) continue; Vector3 v = (Vector3.Lerp(a, b, u) - Vector3.Lerp(a0, b0, u)) / dt; Vector2 flat = v; if (l.P.Bomb) { if (v.magnitude < .6f) continue; Share(1, l.I, 2); C.Host.Buzz(0, 1, .4f); C.Host.Buzz(1, 1, .4f); Bang(l); boom = true; Say("BOOM! That was a bomb", Red); return; }
                    if (flat.magnitude < CutSpeed) continue; bool good = l.P.Hand == side && Vector2.Angle(flat, Dirs[round.Items[l.I].Dir]) < 65; Share(1, l.I, good ? 1 : 0); C.Host.Buzz(h, good ? .8f : .35f, .06f); Cut(l, good, flat.normalized);
                }
            }
            seen = true;
        }
        void Cut(Live l, bool good, Vector2 dir)
        {
            up.Remove(l); l.P.T.gameObject.SetActive(false); Vector3 at = l.P.T.localPosition; var it = round.Items[l.I]; Color c = good ? it.Hand == 0 ? Mat.Red : Mat.Blue : Mat.Hex(0x55556a); Vector3 side = new Vector3(-dir.y, dir.x);
            foreach (int s in new[] { -1, 1 }) { var h = halves[halfNext = (halfNext + 1) % halves.Length]; h.Age = 0; h.T.localPosition = at + side * (s * Size * .26f); h.T.localRotation = Quaternion.LookRotation(Vector3.forward, side); h.T.localScale = Vector3.one; h.V = side * (s * .75f) + (Vector3)dir * .9f + Vector3.back * .5f; h.W = (Vector3)dir * (s * 260); h.T.gameObject.SetActive(true); Kit.Tint(h.R, c * .75f, good ? .35f : 0); }
            if (good) { sliced++; earned += it.Prize; if (IsNear) { CutSound(it.Hand == 0 ? "cut_l" : "cut_r", board.TransformPoint(at)); if (it.Prize >= 500) C.Sfx.Play(it.Prize >= 1500 ? "slot_win" : "plinko_mid", board.TransformPoint(at), .8f); C.Flyer(board.TransformPoint(at + Vector3.back * .12f), "+x" + (it.Prize / 1000f).ToString("0.00"), it.Prize >= 500 ? .085f : .045f); } } else { missed++; if (IsNear) CutSound("cut_bad", board.TransformPoint(at)); }
            Show();
        }
        /// <summary>The game's own cut sound. A good cut starts with a silent lead-in of 0.18 s, made for hitting the beat, which is skipped here.</summary>
        void CutSound(string kind, Vector3 at)
        {
            bool bad = kind == "cut_bad"; string n = kind + Random.Range(1, bad ? 5 : 6); if (Kit.Sound(n) == null) { if (bad) C.Sfx.Play("mole_miss", at, .7f); else C.Sfx.Play("slice" + Random.Range(1, 3), at, .8f, Random.Range(.96f, 1.05f)); return; }
            var s = C.Sfx.Play(n, at, bad ? .5f : .65f); if (s != null && !bad) s.time = .18f;
        }
        void Bang(Live l) { up.Remove(l); l.P.T.gameObject.SetActive(false); if (IsNear) { C.Sfx.Play("explode", l.P.T.position, .7f); C.Burst(l.P.T.position, 1, Mat.Hex(0xff5a20), Mat.Hex(0xffc04a)); } score.text = "<color=#ff5a70>BOOM!</color>"; }
        void Update()
        {
            foreach (var h in halves) { if (h == null || h.Age > .7f) continue; float dt = Mathf.Min(Time.deltaTime, .05f); h.Age += dt; if (h.Age > .7f) { h.T.gameObject.SetActive(false); continue; } h.V += Vector3.down * (2.4f * dt); h.T.localPosition += h.V * dt; h.T.Rotate(h.W * dt, Space.Self); h.T.localScale = Vector3.one * (1 - h.Age / .7f); }
        }
    }
}
