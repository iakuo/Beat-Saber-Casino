using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;

namespace BeatGamesCasino
{
    /// <summary>What the further rooms of Monke Land have in common: a dark box round them, and ways to make rock.</summary>
    public abstract class Room : Playground
    {
        protected static Color Side(float x, float wide) { return Color.Lerp(Mat.Red, Mat.Blue, Mathf.InverseLerp(-wide, wide, x)); }
        /// <summary>Smooth noise from 0 to 1.</summary>
        protected static float Noise(float x, float y) { return Mathf.Clamp01(Mathf.PerlinNoise(x + 57.3f, y + 91.7f)); }
        /// <summary>One flat triangle that looks towards a direction.</summary>
        protected static void Tri(MB b, Vector3 p, Vector3 q, Vector3 r, Vector3 toward) { Vector3 n = Vector3.Cross(q - p, r - p); if (n.sqrMagnitude < 1e-9f) return; n.Normalize(); if (Vector3.Dot(n, toward) < 0) n = -n; b.Poly(n, p, q, r); }
        protected static void Quad(MB b, Vector3 p, Vector3 q, Vector3 r, Vector3 s, Vector3 toward) { Tri(b, p, q, r, toward); Tri(b, p, r, s, toward); }
        /// <summary>Night all round, so that no gap ever shows what is behind the scenes, and walls that hold.</summary>
        protected void Hull(int stars, Color night)
        {
            float X = Me.HX, D = Me.HZ, T = Me.H; var b = new MB { K = new Mat(night, .1f, 0, .12f) }; b.Poly(Vector3.up, new Vector3(-X, -.04f, -D), new Vector3(X, -.04f, -D), new Vector3(X, -.04f, D), new Vector3(-X, -.04f, D)); b.Poly(Vector3.down, new Vector3(-X, T, -D), new Vector3(X, T, -D), new Vector3(X, T, D), new Vector3(-X, T, D)); foreach (int s in new[] { -1, 1 }) { b.Poly(Vector3.right * -s, new Vector3(s * X, -.04f, -D), new Vector3(s * X, -.04f, D), new Vector3(s * X, T, D), new Vector3(s * X, T, -D)); b.Poly(Vector3.forward * -s, new Vector3(-X, -.04f, s * D), new Vector3(X, -.04f, s * D), new Vector3(X, T, s * D), new Vector3(-X, T, s * D)); }
            for (int i = 0; i < stars; i++) { float x = Rnd(-X + 1, X - 1), z = Rnd(-D + 1, D - 1), s = Rnd(.02f, .07f); b.K = Mat.Neon(i % 9 == 0 ? Mat.Red : i % 7 == 0 ? Mat.Blue : Color.white, Rnd(.5f, 1)); b.Poly(Vector3.down, new Vector3(x - s, T - .02f, z), new Vector3(x, T - .02f, z + s), new Vector3(x + s, T - .02f, z), new Vector3(x, T - .02f, z - s)); }
            Fin(b, "shell"); Solid(new Vector3(0, -.5f, 0), new Vector3(X * 2 + 2, 1, D * 2 + 2)); Solid(new Vector3(0, T + .5f, 0), new Vector3(X * 2 + 2, 1, D * 2 + 2)); foreach (int s in new[] { -1, 1 }) { Solid(new Vector3(s * (X + .5f), T / 2, 0), new Vector3(1, T + 2, D * 2 + 2)); Solid(new Vector3(0, T / 2, s * (D + .5f)), new Vector3(X * 2 + 2, T + 2, 1)); }
        }
        /// <summary>A rough boulder with flat facets. Its mesh is also what the hands feel.</summary>
        protected static void Rock(MB b, Vector3 at, Vector3 size, float seed, Color col, float rough = .3f)
        {
            const int N = 13, M = 8; Func<int, int, Vector3> p = (i, k) => { float a = i % N * Mathf.PI * 2 / N, e = (k / (float)M - .5f) * Mathf.PI; var d = new Vector3(Mathf.Cos(a) * Mathf.Cos(e), Mathf.Sin(e), Mathf.Sin(a) * Mathf.Cos(e)); float n = 1 + rough * (Noise(d.x * 1.7f + seed, d.y * 1.7f + d.z * 1.3f + seed * 2) - .5f) * 2; return at + Vector3.Scale(d * n, size); };
            for (int k = 0; k < M; k++) for (int i = 0; i < N; i++) { Vector3 q = p(i, k), r = p(i + 1, k), s = p(i + 1, k + 1), t = p(i, k + 1), o = (q + r + s + t) / 4 - at; b.K = new Mat(col * (.8f + .35f * Noise(i * 3.1f + seed, k * 2.7f)), .35f); if (k == 0) Tri(b, q, s, t, o); else if (k == M - 1) Tri(b, q, r, s, o); else Quad(b, q, r, s, t, o); }
        }
        /// <summary>Rising air with rings gliding up in it.</summary>
        protected void Lift(float x, float z, float r, float high)
        {
            Lifts.Add(new Vector4(x, z, r, high)); var b = new MB { K = Mat.Black }; b.Cyl(x, .0f, z, r + .15f, .1f, 48, .03f); b.K = Mat.Neon(Mat.Hex(0x9fffe0)); b.Tube(Circle(new Vector3(x, .11f, z), r), .035f, true, 8); for (int i = 0; i < 4; i++) { Vector3 d = Dir(i * 90) * (r * .55f), o = new Vector3(x, .115f, z) + d; Vector3 f = Dir(i * 90), s = Dir(i * 90 + 90) * .22f; b.Poly(Vector3.up, o + s + f * .16f, o - s + f * .16f, o - f * .2f); } Fin(b, "lift"); Solid(new Vector3(x, .05f, z), new Vector3(r * 1.6f, .1f, r * 1.6f));
            var ring = new MB { K = Mat.Neon(Mat.Hex(0x9fffe0), .8f) }; ring.Tube(Circle(Vector3.zero, r, 40), .018f, true, 6); var m = Keep(ring, "lift ring"); for (int i = 0; i < 6; i++) { var g = Put(m, "lift ring", new Vector3(x, 0, z), Quaternion.identity, 1); var u = g.AddComponent<Riser>(); u.High = high; u.At = i / 6f; }
        }
        class Riser : MonoBehaviour { public float High, At; void Update() { At = Mathf.Repeat(At + Time.deltaTime * 3.2f / High, 1); var p = transform.localPosition; p.y = .15f + At * High; transform.localPosition = p; float s = Mathf.Clamp01(At * 8) * Mathf.Clamp01((1 - At) * 6); transform.localScale = new Vector3(Mathf.Max(.02f, s), 1, Mathf.Max(.02f, s)); } }
    }

    /// <summary>A deep canyon of layered rock under a striped sun, with buttes, bridges, a saber across the gorge and columns of rising air.</summary>
    public class Canyon : Room
    {
        static readonly float[] Ys = { 0, 4.2f, 8.6f, 13.5f, 19, 25 }, Depth = { 6.4f, 4.9f, 3.4f, 2.1f, .9f };
        static readonly float[,] Buttes = { { -7.5f, 15, 2.3f, 2 }, { 8, 5, 2.5f, 3 }, { -6.5f, -6, 2.6f, 3 }, { 8.5f, -17, 2.4f, 2 }, { 6.8f, 19.5f, 1.3f, 1 }, { -1, -20, 1.6f, 1 } };
        public override IEnumerable<Action> Steps() { yield return () => Hull(200, Mat.Hex(0x140a22)); for (int s = 0; s < 4; s++) { int k = s; yield return () => Cliff_(k); } yield return Floor; yield return Rocks; yield return Things; yield return Boards; }
        static Mat Stone(Vector3 p, float seed) { Color c = Color.Lerp(Side(p.x, 26), Mat.Hex(0xc8623a), .5f); float band = .5f + .5f * Mathf.Sin(p.y * 2.3f + Noise(p.x * .2f, p.z * .2f) * 5); return new Mat(c * (.36f + .2f * band + .1f * Noise(p.x * 1.3f + seed, p.y * 1.3f + p.z)), .3f); }
        void Strata(MB b, int n, bool ring, int levels, Func<int, Vector3> foot, Func<int, Vector3> into, Func<int, int, float> deep)
        {
            for (int i = 0; i < (ring ? n : n - 1); i++) for (int k = 0; k < levels; k++)
            {
                int j = (i + 1) % n; float y0 = Ys[k], y1 = Ys[k + 1], ym = Mathf.Lerp(y0, y1, .5f); Func<int, float, float, Vector3> p = (q, y, d) => foot(q) + into(q) * d + Vector3.up * y; float di = deep(i, k), dj = deep(j, k), bi = .2f + .4f * Noise(i * 1.9f, k * 5), bj = .2f + .4f * Noise(j * 1.9f, k * 5); Vector3 way = into(i) + into(j);
                Vector3 a = p(i, y0, di), c0 = p(j, y0, dj), d0 = p(j, ym, Mathf.Max(.08f, dj - bj)), e = p(i, ym, Mathf.Max(.08f, di - bi)), f = p(j, y1, Mathf.Max(.08f, dj - .1f)), g = p(i, y1, Mathf.Max(.08f, di - .1f)); b.K = Stone((a + c0 + d0 + e) / 4, i); Quad(b, a, c0, d0, e, way); b.K = Stone((d0 + e + f + g) / 4, i + 7); Quad(b, e, d0, f, g, way);
                if (k + 1 < levels) { b.K = new Mat(Color.Lerp(Side(a.x, 26), Mat.Hex(0xe09060), .55f) * .55f, .25f); Quad(b, g, f, p(j, y1, deep(j, k + 1) - .02f), p(i, y1, deep(i, k + 1) - .02f), Vector3.up); b.K = Mat.Neon(Side(a.x, 26), .85f); b.Rod(g + Vector3.up * .01f, f + Vector3.up * .01f, .022f, 5); }
            }
        }
        void Cliff_(int side)
        {
            var turn = Quaternion.Euler(0, side * 90, 0); float half = side % 2 == 0 ? Me.HX : Me.HZ, dist = side % 2 == 0 ? Me.HZ : Me.HX; const float W = 1.6f; int n = Mathf.CeilToInt(half * 2 / W) + 1; int levels = side == 2 ? 2 : 5; // the far end is low, so the sun looks over it
            Func<int, float> along = i => Mathf.Min(-half + i * W, half); var b = new MB(); Strata(b, n, false, levels, i => turn * new Vector3(along(i), 0, dist), i => turn * Vector3.back, (i, k) => { float open = side == 0 ? Mathf.SmoothStep(0, 1, Mathf.InverseLerp(2.6f, 5.5f, Mathf.Abs(along(i)))) : 1; return Mathf.Max(.12f, (Depth[k] + (Noise(i * .45f + side * 13, k * .6f) - .5f) * 2.4f) * open); }); if (side == 2) for (int i = 0; i < n - 1; i++) { Vector3 p = turn * new Vector3(along(i), Ys[2], dist), q = turn * new Vector3(along(i + 1), Ys[2], dist); b.K = new Mat(Color.Lerp(Side(p.x, 26), Mat.Hex(0xe09060), .55f) * .55f, .25f); Quad(b, p, q, q - turn * Vector3.forward * 5.5f, p - turn * Vector3.forward * 5.5f, Vector3.up); } Hold(Fin(b, "canyon wall"));
        }
        /// <summary>Radius of a butte at one of its levels.</summary>
        static float Wide(int n, int i, int k) { float r = Buttes[n, 2]; int top = (int)Buttes[n, 3]; return r + (top - 1 - k) * .95f + (Noise(i * .9f + n * 7, k * 1.7f) - .5f) * .8f; }
        void Rocks()
        {
            for (int n = 0; n < Buttes.GetLength(0); n++)
            {
                int m = n; var at = new Vector3(Buttes[n, 0], 0, Buttes[n, 1]); int top = (int)Buttes[n, 3]; const int Seg = 14; var b = new MB(); Strata(b, Seg, true, top, i => at, i => Dir(i * 360f / Seg), (i, k) => Wide(m, i, k)); float y = Ys[top]; b.K = new Mat(Color.Lerp(Side(at.x, 26), Mat.Hex(0xe09060), .55f) * .6f, .25f); for (int i = 0; i < Seg; i++) { Vector3 p = at + Vector3.up * y + Dir(i * 360f / Seg) * (Wide(m, i, top - 1) - .1f), q = at + Vector3.up * y + Dir((i + 1) * 360f / Seg) * (Wide(m, (i + 1) % Seg, top - 1) - .1f); Tri(b, at + Vector3.up * y, p, q, Vector3.up); b.K = Mat.Neon(Side(at.x, 12)); b.Rod(p + Vector3.up * .01f, q + Vector3.up * .01f, .025f, 5); b.K = new Mat(Color.Lerp(Side(at.x, 26), Mat.Hex(0xe09060), .55f) * .6f, .25f); } Hold(Fin(b, "butte"));
            }
            var r = new MB(); foreach (var q in new[] { new Vector4(3, 9, 1.3f, 1), new Vector4(-2, 6, .9f, 2), new Vector4(13, -6, 1.6f, 3), new Vector4(-13, 3, 1.7f, 4), new Vector4(1.5f, -11, 1.1f, 5), new Vector4(-12, -14, 1.5f, 6), new Vector4(13.5f, 18, 1.4f, 7), new Vector4(3, -26, 1.2f, 8), new Vector4(-4, 26.5f, .8f, 9) }) Rock(r, new Vector3(q.x, q.z * .35f, q.y), new Vector3(q.z * 1.2f, q.z, q.z), q.w * 3.7f, Color.Lerp(Side(q.x, 26), Mat.Hex(0xc8623a), .5f) * .5f); Hold(Fin(r, "boulders"));
        }
        void Floor()
        {
            var b = new MB(); const float C = 2; int nx = (int)(Me.HX * 2 / C), nz = (int)(Me.HZ * 2 / C); Func<int, int, Vector3> p = (i, k) => { float x = -Me.HX + i * C, z = -Me.HZ + k * C, flat = Mathf.Clamp01((new Vector2(x, z - Me.HZ).magnitude - 6) / 4); foreach (var l in Lifts) flat = Mathf.Min(flat, Mathf.Clamp01((new Vector2(x - l.x, z - l.y).magnitude - 3) / 2)); return new Vector3(x, .01f + .55f * Mathf.Clamp01(Noise(x * .17f, z * .17f) * 1.8f - .6f) * flat, z); };
            Lift(13, 23, 1.25f, 16); Lift(-13.5f, -21, 1.25f, 21); Lift(1.5f, -1.5f, 1.25f, 11); for (int i = 0; i < nx; i++) for (int k = 0; k < nz; k++) { Vector3 a = p(i, k); b.K = new Mat(Color.Lerp(Side(a.x, 30), Mat.Hex(0xd08050), .6f) * (.3f + .12f * Noise(i * .7f, k * .7f)), .2f); Quad(b, a, p(i + 1, k), p(i + 1, k + 1), p(i, k + 1), Vector3.up); } Hold(Fin(b, "canyon floor"));
        }
        static Vector3 Top(int n) { return new Vector3(Buttes[n, 0], Ys[(int)Buttes[n, 3]], Buttes[n, 1]); }
        void Things()
        {
            var b = new MB(); foreach (var q in new[] { new[] { 0, 1 }, new[] { 1, 2 }, new[] { 2, 3 } }) { Vector3 a = Top(q[0]), e = Top(q[1]), d = e - a; d.y = 0; d.Normalize(); Span(b, a + d * (Buttes[q[0], 2] - .55f) + Vector3.down * .04f, e - d * (Buttes[q[1], 2] - .55f) + Vector3.down * .04f); }
            { Vector3 a = Top(0), e = new Vector3(-19.6f, Ys[2], 12); Span(b, a + Vector3.left * 1.8f + Vector3.down * .04f, e + Vector3.down * .04f); a = Top(3); e = new Vector3(19.6f, Ys[2], -19); Span(b, a + Vector3.right * 1.9f + Vector3.down * .04f, e + Vector3.down * .04f); }
            // two giant sabers across the gorge, to hang from
            foreach (var s in new[] { new[] { new Vector3(-22, 15.2f, -13), new Vector3(22, 16.4f, -9) }, new[] { new Vector3(22, 11.4f, 17), new Vector3(-22, 12.6f, 21) } }) { b.Saber(s[0], s[1], s[0].x < 0 ? Mat.Red : Mat.Blue, .24f); Vector3 d = s[1] - s[0]; Bar(s[0], s[0] + d * .2f, .39f); Bar(s[0], s[1], .24f); }
            // notes wedged between the rocks
            var n = new[] { new Vector4(-2.5f, 5.2f, 9.5f, 1.5f), new Vector4(1.8f, 7.1f, 11.5f, 1.3f), new Vector4(3.4f, 9.2f, 1.2f, 1.4f), new Vector4(12.6f, 3.2f, -10.5f, 1.8f), new Vector4(13.2f, 6.2f, -7.4f, 1.5f), new Vector4(-12.5f, 6.6f, -1.8f, 1.6f), new Vector4(-13, 10.4f, -8.5f, 1.5f), new Vector4(-1.4f, 9.4f, -14.5f, 1.5f), new Vector4(2.6f, 12.4f, -17.5f, 1.3f), new Vector4(14, 9.8f, 11.5f, 1.6f), new Vector4(-14, 12, 6.4f, 1.4f), new Vector4(0, 17.4f, -2, 1.7f) }; for (int i = 0; i < n.Length; i++) Note(b, n[i], n[i].w, i % 2 == 0 ? Mat.Red : Mat.Blue, i * 37 % 60 - 30, i * 45);
            // an arch over the way in
            var arc = new Vector3[17]; for (int i = 0; i < 17; i++) { float a = i * Mathf.PI / 16; arc[i] = new Vector3(Mathf.Cos(a) * 5.4f, Mathf.Sin(a) * 7.2f - .3f, 26.5f + Mathf.Sin(a * 2) * .5f); } b.K = Stone(new Vector3(0, 3, 26), 3); b.Finger(arc, 1.15f, .85f, Vector3.forward, 11); for (int i = 0; i < 16; i++) Bar(arc[i], arc[i + 1], Mathf.Lerp(1.12f, .83f, i / 15f));
            // the sun, cut into stripes like on an old record sleeve
            for (int i = 0; i < 22; i++) { float y0 = -8.4f + i * .78f, y1 = y0 + (i < 13 ? .24f + i * .042f : .8f); Func<float, float> w = y => Mathf.Sqrt(Mathf.Max(0, 8.6f * 8.6f - y * y)); b.K = Mat.Neon(Color.Lerp(Mat.Hex(0xff2f8a), Mat.Hex(0xffc23a), i / 21f), .82f); float z = -Me.HZ + .12f; b.Poly(Vector3.forward, new Vector3(-w(y0), 14.5f + y0, z), new Vector3(w(y0), 14.5f + y0, z), new Vector3(w(y1), 14.5f + y1, z), new Vector3(-w(y1), 14.5f + y1, z)); }
            Fin(b, "canyon things");
        }
        void Boards() { Way_(new Vector3(0, 0, Me.HZ - .5f), 0, "BACK TO THE FOREST", Forest); Info(new Vector3(-8.2f, 1.6f, 26.3f), -24, 1.6f); Kit.Text(transform, "BLOQ CANYON", new Vector3(0, 3.45f, Me.HZ - .5f), .36f, Mat.Hex(0xffeccb), 6); }
        public override void Lamps(Action<float, float, float, float, int, float> a) { foreach (int s in new[] { -1, 1 }) for (int k = 0; k < 4; k++) a(s * 11, k % 2 == 0 ? 9 : 17, -24 + k * 16, 24, s < 0 ? 0xffb090 : 0xd0c0ff, 1.5f); a(0, 14, -26, 30, 0xff9060, 2.1f); a(0, 22, 0, 34, 0xffd8b8, 1.7f); a(0, 5, 28, 15, 0xffd9b0, 1.3f); a(-8, 24, 12, 24, 0xffd0b0, 1.2f); a(8, 24, -10, 24, 0xe0c8ff, 1.2f); }
    }

    /// <summary>A dark cave full of glowing crystals. High up in its back wall is a hole that leads somewhere.</summary>
    public class Cave : Room
    {
        const float Turn = 200, HoleY = 7.6f; static Vector3 Out { get { return Dir(Turn); } } static readonly Vector4[] Pillars = { new Vector4(-8, 0, 4, 1.7f), new Vector4(9, 0, 6, 1.5f), new Vector4(3, 0, -9, 1.9f), new Vector4(-11, 0, -8, 1.4f), new Vector4(14, 0, -7, 1.6f) }; readonly List<Vector4> glow = new List<Vector4>();
        public override IEnumerable<Action> Steps() { yield return () => Hull(0, Mat.Hex(0x06050c)); yield return Rockface; yield return Floor; yield return Columns; yield return Ledges; yield return Crystals; yield return Hole; yield return Boards; }
        static float Reach(float deg) { float a = deg * Mathf.Deg2Rad; return 22.4f + 3.6f * (Noise(Mathf.Cos(a) * 1.6f + 3, Mathf.Sin(a) * 1.6f) - .5f); }
        static Vector3 Face(float deg, float s) { float e = s * Mathf.PI / 2, a = deg * Mathf.Deg2Rad; Vector3 d = Dir(deg); float bump = (Noise(Mathf.Cos(a) * 5 + s * 4, Mathf.Sin(a) * 5 + s * 3) - .5f) * 2.4f * Mathf.Clamp01(s * 5); return d * (Reach(deg) * Mathf.Pow(Mathf.Max(0, Mathf.Cos(e)), .6f) - bump * (1 - s)) + Vector3.up * (15.5f * Mathf.Pow(Mathf.Sin(e), .85f) - bump * s * Mathf.Clamp01((1 - s) * 5) - .3f); }
        static Color Stone(Vector3 p) { return Color.Lerp(Mat.Hex(0x3a3560), Side(p.x, 26), .2f) * (.55f + .5f * Noise(p.x * .9f + p.y, p.z * .9f)); }
        // The way to the club: one patch of the wall is left out and the patches around it are drawn towards its edge, so the opening is clean and joins the tunnel without a gap.
        const int N = 84, M = 18; const float Gap = 1.45f, Bore = 1.15f; static readonly int HoleI = Mathf.FloorToInt(Turn / 360 * N); static int holeK = -1;
        static int HoleK { get { if (holeK < 0) { float best = 99; for (int k = 0; k < M; k++) { float d = Mathf.Abs((Face(Turn, k / (float)M).y + Face(Turn, (k + 1) / (float)M).y) / 2 - HoleY); if (d < best) { best = d; holeK = k; } } } return holeK; } }
        static Vector3 Aside { get { return Dir(Turn + 90); } }
        static Vector3 Wall(int i, int k)
        {
            Vector3 p = Face(i % N * 360f / N, k / (float)M); float x = i - HoleI - .5f, y = k - HoleK - .5f, far = Mathf.Max(Mathf.Abs(x), Mathf.Abs(y)); if (far > 3) return p; float w = far < 1 ? 1 : far < 2 ? .7f : .35f, px = Vector3.Dot(p, Aside), py = p.y - HoleY;
            return p + Aside * ((Mathf.Sign(x) * (Gap + Mathf.Abs(x) - .5f) - px) * w) + Vector3.up * ((Mathf.Sign(y) * (Gap + Mathf.Abs(y) - .5f) - py) * w);
        }
        void Rockface()
        {
            var b = new MB(); Vector3 mid = new Vector3(0, 5, 0); for (int i = 0; i < N; i++) for (int k = 0; k < M; k++)
            {
                if (i == HoleI && k == HoleK) continue; Vector3 p = Wall(i, k), q = Wall(i + 1, k), r = Wall(i + 1, k + 1), t = Wall(i, k + 1), o = (p + q + r + t) / 4; b.K = new Mat(Stone(o), .45f); if (k == M - 1) Tri(b, p, q, r, mid - o); else Quad(b, p, q, r, t, mid - o);
            }
            for (int i = 0; i < 46; i++) { float deg = Rnd(0, 360), s = Rnd(.5f, .93f); Vector3 p = Face(deg, s) + Vector3.up * .25f; float len = Rnd(.8f, 3), r = Rnd(.16f, .42f); b.K = new Mat(Stone(p) * 1.1f, .5f); for (int k = 0; k < 7; k++) { Vector3 u = p + Dir(k * 51.4f) * r, v = p + Dir(k * 51.4f + 51.4f) * r; Tri(b, u, v, p + Vector3.down * len, Dir(k * 51.4f + 25)); } } Hold(Fin(b, "cave"));
        }
        void Floor()
        {
            var b = new MB(); const float C = 1.7f; int n = Mathf.CeilToInt(54 / C); Func<int, int, Vector3> p = (i, k) => { float x = -27 + i * C, z = -27 + k * C, flat = Mathf.Clamp01((new Vector2(x, z - 18).magnitude - 4) / 4), r = new Vector2(x, z).magnitude; float pool = Mathf.Clamp01((new Vector2(x - 6, z + 1).magnitude - 6.2f) / 2); return new Vector3(x, .02f + .75f * Mathf.Clamp01(Noise(x * .21f, z * .21f) * 1.7f - .5f) * flat * pool + Mathf.Clamp01((r - 18) / 6) * .5f * flat, z); };
            for (int i = 0; i < n; i++) for (int k = 0; k < n; k++) { Vector3 a = p(i, k); b.K = new Mat(Stone(a) * .75f, .4f); Quad(b, a, p(i + 1, k), p(i + 1, k + 1), p(i, k + 1), Vector3.up); } Hold(Fin(b, "cave floor")); var w = new MB { K = new Mat(Mat.Hex(0x1c9fc8) * .7f, .98f, 0, .42f) }; w.Poly(Vector3.up, Circle(new Vector3(6, .035f, -1), 3.9f, 56)); w.K = Mat.Neon(Mat.Hex(0x6fe8ff), .7f); w.Tube(Circle(new Vector3(6, .03f, -1), 3.9f, 72), .03f, true, 6); Fin(w, "pool"); glow.Add(new Vector4(6, 2, -1, 0x3fd0ff));
        }
        void Columns()
        {
            var b = new MB(); foreach (var q in Pillars) { const int N = 13, M = 14; Func<int, int, Vector3> p = (i, k) => { float y = k * 16f / M, m = Mathf.Abs(y - 7) / 8, a = i % N * 360f / N; return new Vector3(q.x, y - .2f, q.z) + Dir(a) * (q.w * (.62f + .95f * m * m) * (.82f + .4f * Noise(i % N * 1.7f + q.x, k * .8f))); }; for (int i = 0; i < N; i++) for (int k = 0; k < M; k++) { Vector3 o = (p(i, k) + p(i + 1, k + 1)) / 2; b.K = new Mat(Stone(o) * 1.15f, .45f); Quad(b, p(i, k), p(i + 1, k), p(i + 1, k + 1), p(i, k + 1), Dir((i + .5f) * 360f / N)); } } Hold(Fin(b, "pillars"));
        }
        void Ledges()
        {
            // steps in the rock that wind up along the wall to the hole, and shelves round the pillars
            var b = new MB(); for (int i = 0; i < 9; i++) { float deg = 118 + i * 9.4f; Vector3 p = Dir(deg) * (Reach(deg) - 2.2f - i * .13f) + Vector3.up * (.8f + i * .72f); Rock(b, p, new Vector3(1.35f, .42f, 1.35f), i * 2.3f, Stone(p) * 1.35f, .22f); } foreach (var q in new[] { new Vector4(-8, 3.4f, 4, 0), new Vector4(-8, 6.3f, 4, 2.1f), new Vector4(9, 4.2f, 6, 1), new Vector4(3, 3.2f, -9, 3), new Vector4(3, 6.6f, -9, 5), new Vector4(-11, 4.8f, -8, 4), new Vector4(14, 3.6f, -7, 6), new Vector4(14, 6.9f, -7, 3.6f) }) { Vector3 p = new Vector3(q.x, q.y, q.z) + new Vector3(Mathf.Cos(q.w), 0, Mathf.Sin(q.w)) * 1.7f; Rock(b, p, new Vector3(1.5f, .4f, 1.5f), q.w * 5 + 1, Stone(p) * 1.35f, .22f); } Hold(Fin(b, "ledges"));
            var s = new MB(); Vector3 u = new Vector3(-8, 6.45f, 4), v = new Vector3(9, 4.4f, 6), d = (v - u); d.y = 0; d.Normalize(); Span(s, u + d * 1.35f, v - d * 1.3f); u = new Vector3(3, 6.75f, -9); v = new Vector3(14, 7.05f, -7); d = v - u; d.y = 0; d.Normalize(); Span(s, u + d * 1.4f, v - d * 1.3f); Fin(s, "cave bridges");
        }
        void Crystal(MB b, Vector3 p, Vector3 up, float len, float r, Color col)
        {
            b.X = Matrix4x4.TRS(p, Quaternion.FromToRotation(Vector3.up, up), Vector3.one); b.K = new Mat(col * .62f, .97f, .1f, .34f); var low = new Vector3[6]; var top = new Vector3[6]; for (int i = 0; i < 6; i++) { low[i] = Dir(i * 60) * (r * .78f) + Vector3.down * .3f; top[i] = Dir(i * 60) * r + Vector3.up * (len * (.7f + .05f * (i % 3))); } Vector3 tip = Vector3.up * len + Dir(40) * r * .2f; for (int i = 0; i < 6; i++) { int j = (i + 1) % 6; Vector3 n = Dir(i * 60 + 30); Quad(b, low[i], low[j], top[j], top[i], n); b.K = new Mat(Color.Lerp(col, Color.white, .25f) * .8f, .97f, .1f, .5f); Tri(b, top[i], top[j], tip, n + Vector3.up); b.K = new Mat(col * .62f, .97f, .1f, .34f); } b.K = Mat.Neon(Color.Lerp(col, Color.white, .35f), .9f); for (int i = 0; i < 6; i++) b.Rod(top[i], tip, .012f, 4); b.Origin(); Bar(p, p + up * (len * .82f), r * .86f);
        }
        void Crystals()
        {
            Color[] tone = { Mat.Red, Mat.Blue, Mat.Hex(0xb050ff), Mat.Hex(0x35e0c0) }; for (int part = 0; part < 2; part++)
            {
                var b = new MB(); for (int i = part * 11; i < part * 11 + 11; i++) { float deg = i * 32.7f + 14; if (Mathf.Abs(Mathf.DeltaAngle(deg, 0)) < 17) continue; bool wall = i % 3 == 1; Color col = tone[i % 4]; Vector3 at, up; if (wall) { float s = .2f + .035f * (i % 9); at = Face(deg, s) + Dir(deg) * .55f + Vector3.up * .35f; up = (-Dir(deg) + Vector3.up * .3f).normalized; if ((at - Out * 21 - Vector3.up * HoleY).magnitude < 4) continue; } else { at = Dir(deg) * (12 + i * 5 % 8); at.y = .1f; if (Pillars.Any(q => new Vector2(q.x - at.x, q.z - at.z).magnitude < 3) || new Vector2(at.x - 6, at.z + 1).magnitude < 4.6f) continue; up = Vector3.up; }
                    int n = 4 + i % 3; for (int k = 0; k < n; k++) { Vector3 o = Vector3.Cross(up, Mathf.Abs(up.y) > .8f ? Vector3.right : Vector3.up).normalized; o = Quaternion.AngleAxis(k * 360f / n + i * 20, up) * o; float len = k == 0 ? Rnd(2, 3.4f) : Rnd(.7f, 1.8f); Crystal(b, at + (k == 0 ? Vector3.zero : o * Rnd(.35f, .6f)), (up + o * (k == 0 ? .08f : Rnd(.35f, .75f))).normalized, len, len * .13f + .04f, col); } if (glow.Count < 12) glow.Add(new Vector4(at.x + up.x * 1.6f, at.y + up.y * 1.6f + .6f, at.z + up.z * 1.6f, ToInt(col))); }
                Fin(b, "crystals");
            }
        }
        static int ToInt(Color c) { Color32 k = Color.Lerp(c, Color.white, .15f); return k.r << 16 | k.g << 8 | k.b; }
        void Hole()
        {
            // a tunnel in one piece: a funnel from the edge of the opening, a round bore, and a wall at the end. What you see is what the hands feel.
            const int Seg = 16, Rings = 7; const float r1 = 29.4f; Vector3[] edge = { Wall(HoleI, HoleK), Wall(HoleI + 1, HoleK), Wall(HoleI + 1, HoleK + 1), Wall(HoleI, HoleK + 1) }; float r0 = edge.Max(q => Vector3.Dot(q, Out)) + .7f; Color rock = Mat.Hex(0x4a4180);
            Func<float, float, float, Vector3> at = (deg, rad, deep) => Out * deep + Aside * (Mathf.Sin(deg * Mathf.Deg2Rad) * rad) + Vector3.up * (HoleY + Mathf.Cos(deg * Mathf.Deg2Rad) * rad);
            Func<float, Vector3> rim = deg => { float x = Mathf.Sin(deg * Mathf.Deg2Rad), y = Mathf.Cos(deg * Mathf.Deg2Rad), m = Mathf.Max(Mathf.Abs(x), Mathf.Abs(y)); x /= m; y /= m; return Vector3.Lerp(Vector3.Lerp(edge[0], edge[1], (x + 1) / 2), Vector3.Lerp(edge[3], edge[2], (x + 1) / 2), (y + 1) / 2); };
            var b = new MB(); for (int i = 0; i < Seg; i++)
            {
                float a0 = i * 360f / Seg, a1 = (i + 1) * 360f / Seg; Vector3 axis = Out * r0 + Vector3.up * HoleY, p = rim(a0), q = rim(a1), u = at(a0, Bore, r0), v = at(a1, Bore, r0); b.K = new Mat(rock * (.75f + .3f * Noise(i * 1.7f, 4)), .4f); Quad(b, p, q, v, u, axis - Out * 2 - (p + q + u + v) / 4);
                for (int k = 0; k < Rings; k++) { float d0 = Mathf.Lerp(r0, r1, k / (float)Rings), d1 = Mathf.Lerp(r0, r1, (k + 1) / (float)Rings); Vector3 o = Out * ((d0 + d1) / 2) + Vector3.up * HoleY; p = at(a0, Bore, d0); q = at(a1, Bore, d0); b.K = new Mat(rock * (.55f + .4f * Noise(i * 1.9f + 7, k * 2.3f)), .4f); Quad(b, p, q, at(a1, Bore, d1), at(a0, Bore, d1), o - (p + q) / 2); }
                b.K = new Mat(Mat.Hex(0x2a1240), .6f, 0, .25f); Tri(b, Out * r1 + Vector3.up * HoleY, at(a0, Bore, r1), at(a1, Bore, r1), -Out);
                Vector3 mid = at((a0 + a1) / 2, 1.42f, (r0 + r1) / 2 + .15f); Solid(mid, new Vector3(.62f, .4f, r1 - r0), Quaternion.LookRotation(Out, at((a0 + a1) / 2, 1, 0) - Vector3.up * HoleY)); // thick rock behind the thin wall
            }
            Solid(Out * (r1 + .3f) + Vector3.up * HoleY, new Vector3(3, 3, .5f), Quaternion.LookRotation(Out)); Hold(Fin(b, "tunnel"));
            // boulders round the opening and a step below it, all clear of the way in
            Vector3 mouth = Out * (r0 - .9f) + Vector3.up * HoleY; var s = new MB(); foreach (var q in new[] { new Vector4(-2.7f, -.2f, .8f, 1), new Vector4(2.75f, .3f, .85f, 2), new Vector4(-1.7f, 2.55f, .75f, 3), new Vector4(1.6f, 2.6f, .75f, 4) }) Rock(s, mouth + Aside * q.x + Vector3.up * q.y, Vector3.one * q.z, q.w * 4.1f, Mat.Hex(0x3a3560) * .8f); { // the step: flat on top, level with the opening
                Vector3 m0 = mouth + Vector3.down * Gap - Out * .7f; const int E = 14; Func<int, float, float, Vector3> e = (i, wide, low) => { float t = i % E * Mathf.PI * 2 / E, n = wide * (.92f + .16f * Noise(i % E * 1.3f, 9)); return m0 + Aside * (Mathf.Sin(t) * 1.75f * n) + Out * (Mathf.Cos(t) * 1.55f * n) + Vector3.down * low; }; for (int i = 0; i < E; i++) { Vector3 n = e(i, 1, 0) + e(i + 1, 1, 0) - m0 * 2; s.K = new Mat(Mat.Hex(0x4a4180) * (.8f + .3f * Noise(i, 3)), .35f); Tri(s, m0, e(i, 1, 0), e(i + 1, 1, 0), Vector3.up); Quad(s, e(i, 1, 0), e(i + 1, 1, 0), e(i + 1, .8f, .3f), e(i, .8f, .3f), n); Quad(s, e(i, .8f, .3f), e(i + 1, .8f, .3f), e(i + 1, .3f, .75f), e(i, .3f, .75f), n + Vector3.down); Tri(s, m0 + Vector3.down * .75f, e(i, .3f, .75f), e(i + 1, .3f, .75f), Vector3.down); } } Hold(Fin(s, "tunnel rocks"));
            var g = new MB(); Crystal(g, mouth + Aside * -2.05f + Vector3.down * 1.9f - Out * .8f, (Vector3.up - Aside * .16f).normalized, 2.5f, .26f, Mat.Hex(0xb050ff)); Crystal(g, mouth + Aside * 2.1f + Vector3.down * 1.9f - Out * .7f, (Vector3.up + Aside * .16f).normalized, 2, .22f, Mat.Hex(0xff3fd0));
            g.K = Mat.Neon(Mat.Hex(0xff3fd0), .8f); for (int k = 0; k < 4; k++) { float d = Mathf.Lerp(r0 + .1f, r1 - 1.6f, k / 3f); g.Tube(Enumerable.Range(0, Seg).Select(i => at(i * 360f / Seg, Bore - .012f, d)).ToArray(), .018f, true, 6); }
            Vector3 end = Out * (r1 - .06f) + Vector3.up * HoleY; g.At(end.x, end.y, end.z, 0, Turn); for (int i = 0; i < 4; i++) { g.K = Mat.Neon(i % 2 == 0 ? Mat.Red : Mat.Blue, 1 - i * .15f); g.Tube(MB.Rounded(Vector3.zero, 1.5f - i * .35f, 1.5f - i * .35f, .7f - i * .16f), .024f, true, 10); } g.Origin(); Fin(g, "hidden way"); Ways.Add(new Way { P = Out * (r1 - .2f) + Vector3.up * (HoleY - Bore), Yaw = Turn, To = Club });
        }
        void Boards() { var b = new MB(); Rock(b, new Vector3(0, 1.1f, 20.8f), new Vector3(2.4f, 2.6f, 1.1f), 3, Mat.Hex(0x3a3560) * .8f, .15f); Hold(Fin(b, "gate rock")); Way_(new Vector3(0, 0, 19.35f), 0, "BACK TO THE FOREST", Forest); Info(new Vector3(-4.2f, 1.6f, 18.6f), -20, 1.6f); Kit.Text(transform, "CRYSTAL CAVE", new Vector3(4.1f, 2.1f, 18.7f), .3f, Mat.Hex(0xffeccb), 4, TextAlignmentOptions.Center, Quaternion.Euler(0, 20, 0)); Kit.Text(transform, "What is that humming in the back wall?", new Vector3(4.1f, 1.7f, 18.7f), .1f, Mat.Hex(0xb9a7ff), 4, TextAlignmentOptions.Center, Quaternion.Euler(0, 20, 0)); }
        public override void Lamps(Action<float, float, float, float, int, float> a) { a(0, 5, 17, 13, 0xffd9b0, 1.1f); a(0, 11, 0, 26, 0x9a90ff, .9f); Vector3 t = Out * 24.6f + Vector3.up * (HoleY + .4f); a(t.x, t.y, t.z, 7, 0xe070ff, 1.5f); foreach (var g in glow) a(g.x, g.y, g.z, 11, (int)g.w, 1.35f); }
        public override void Tick(Vector3 h, float dt) { float d = (h - Out * 19 - Vector3.up * HoleY).magnitude; if (Vector3.Dot(h, Out) > 19) d = 0; if (d < 13) c.Club.Want(.75f * Mathf.InverseLerp(13, 1, d), true); }
    }

    /// <summary>The secret club: a dance floor, a DJ, and one song.</summary>
    public class Club : Room
    {
        readonly Renderer[] tiles = new Renderer[4], bars = new Renderer[24]; readonly Transform[] bar = new Transform[24]; readonly List<Transform> beams = new List<Transform>(), cones = new List<Transform>(); Transform ball; TextMeshPro song; Btn get; float nextText; Renderer strips;
        public override bool Tag { get { return false; } }
        public override IEnumerable<Action> Steps() { yield return () => Hull(0, Mat.Hex(0x0a0814)); yield return Walls; yield return Stage; yield return Speakers; yield return Lights_; yield return Lounge; yield return People; yield return Boards; }
        void Walls()
        {
            float X = Me.HX - .1f, D = Me.HZ - .1f, T = Me.H - .1f; var b = new MB { K = new Mat(Mat.Hex(0x0b0a12), .93f) }; b.Poly(Vector3.up, new Vector3(-X, .004f, -D), new Vector3(X, .004f, -D), new Vector3(X, .004f, D), new Vector3(-X, .004f, D)); b.K = new Mat(Mat.Hex(0x14101f), .5f); b.Poly(Vector3.down, new Vector3(-X, T, -D), new Vector3(X, T, -D), new Vector3(X, T, D), new Vector3(-X, T, D)); foreach (int s in new[] { -1, 1 })
            {
                b.K = new Mat(Mat.Hex(0x1a1428), .4f); b.Poly(Vector3.right * -s, new Vector3(s * X, 0, -D), new Vector3(s * X, 0, D), new Vector3(s * X, T, D), new Vector3(s * X, T, -D)); b.Poly(Vector3.forward * -s, new Vector3(-X, 0, s * D), new Vector3(X, 0, s * D), new Vector3(X, T, s * D), new Vector3(-X, T, s * D)); Color col = s < 0 ? Mat.Red : Mat.Blue;
                for (int i = 0; i < 7; i++) { float z = -12 + i * 4; b.At(s * X, 0, z, 0, s * 90); b.K = new Mat(col * .3f + Mat.Hex(0x120810) * .6f, .25f).As(2); b.Plate(new Vector3(0, 1.7f, -.08f), 3.3f, 2.6f, .12f, .06f, .04f); b.K = Mat.Neon(col); b.Tube(MB.Rounded(new Vector3(0, 1.7f, -.07f), 3.55f, 2.85f, .2f), .018f, true, 8); b.K = Mat.Neon(col, .9f); foreach (float x in new[] { -.55f, 0, .55f }) b.Tube(new[] { new Vector3(x - .22f, 5.9f, -.03f), new Vector3(x + .22f, 5.9f, -.03f), new Vector3(x, 5.55f, -.03f) }, .016f, true, 6); b.Origin(); }
                // the end walls: big neon arrows and velvet
                foreach (int e in new[] { -1, 1 }) { b.At(e * 6.3f, 0, s * D, 0, s > 0 ? 0 : 180); Color q = (e < 0) == (s > 0) ? Mat.Red : Mat.Blue; b.K = new Mat(q * .3f + Mat.Hex(0x120810) * .6f, .25f).As(2); b.Plate(new Vector3(0, 1.7f, -.08f), 4.2f, 2.6f, .12f, .06f, .04f); b.K = Mat.Neon(q); b.Tube(MB.Rounded(new Vector3(0, 1.7f, -.07f), 4.45f, 2.85f, .2f), .018f, true, 8); for (int i = 0; i < 3; i++) { float r = 1.5f - i * .4f; b.K = Mat.Neon(q, 1 - i * .2f); b.Tube(new[] { new Vector3(-r, 5.6f + r * .5f, -.05f), new Vector3(r, 5.6f + r * .5f, -.05f), new Vector3(0, 5.6f - r * .55f, -.05f) }, .035f - i * .006f, true, 8); } b.Origin(); }
                // a gallery along each side, to climb to
                b.K = Mat.Dark; b.Box(s * (X - 1.1f), 3.55f, 1.5f, 2.2f, .2f, 22, .03f); Solid(new Vector3(s * (X - 1.1f), 3.55f, 1.5f), new Vector3(2.2f, .2f, 22)); b.K = Mat.Neon(col); b.Box(s * (X - 2.21f), 3.55f, 1.5f, .02f, .05f, 21.9f, .005f); for (int i = 0; i <= 10; i++) { float z = -9.4f + i * 2.18f; b.K = Mat.Chrome; b.Rod(new Vector3(s * (X - 2.1f), 3.6f, z), new Vector3(s * (X - 2.1f), 4.45f, z), .025f, 8); } if (true) { Vector3 p = new Vector3(s * (X - 2.1f), 4.45f, -9.4f), q = new Vector3(s * (X - 2.1f), 4.45f, 12.4f); b.K = Mat.Chrome; b.Rod(p, q, .03f, 10); Bar(p, q, .035f); } foreach (float z in new[] { -9, 1.5f, 12 }) { b.K = Mat.Black; b.Cyl(s * (X - 2), 0, z, .13f, 3.46f, 20); Bar(new Vector3(s * (X - 2), 0, z), new Vector3(s * (X - 2), 3.4f, z), .13f); }
            }
            Fin(b, "club");
            // the dance floor: four sets of tiles that glow in turn
            for (int g = 0; g < 4; g++) { var t = new MB(); for (int i = 0; i < 8; i++) for (int k = 0; k < 8; k++) { if ((i % 2 + k % 2 * 2 + (i / 2 + k / 2) % 2) % 4 != g) continue; float x = (i - 3.5f) * 1.25f, z = (k - 3.5f) * 1.25f; t.K = new Mat(Color.white, .9f); t.Box(x, .03f, z, 1.17f, .05f, 1.17f, .02f); } tiles[g] = Fin(t, "dance floor").GetComponent<Renderer>(); } Solid(new Vector3(0, .025f, 0), new Vector3(10.1f, .06f, 10.1f));
        }
        void Stage()
        {
            float z = -Me.HZ + 3.2f; var b = new MB { K = Mat.Dark }; b.Box(0, .4f, z, 9, .8f, 5.4f, .04f); Solid(new Vector3(0, .4f, z), new Vector3(9, .8f, 5.4f)); b.K = Mat.Neon(Mat.Hex(0xff3fd0)); b.Box(0, .78f, z + 2.71f, 8.8f, .025f, .02f, .005f); foreach (int s in new[] { -1, 1 }) { b.K = Mat.Black; b.Box(s * 3.2f, .2f, z + 3, 1.6f, .4f, .7f, .03f); Solid(new Vector3(s * 3.2f, .2f, z + 3), new Vector3(1.6f, .4f, .7f)); }
            // the desk: two decks and a mixer
            float y = 1.82f, dz = z + 1.3f; b.K = Mat.Black; b.Box(0, 1.3f, dz, 3.1f, 1, .95f, .05f); Solid(new Vector3(0, 1.3f, dz), new Vector3(3.1f, 1, .95f)); b.K = Mat.Neon(Mat.GoldC); b.Tube(MB.Rounded(new Vector3(0, 1.3f, 0), 2.85f, .8f, .1f).ConvertAll(v => new Vector3(v.x, v.y, dz + .485f)), .016f, true, 8); foreach (int s in new[] { -1, 1 }) { b.K = new Mat(Mat.Hex(0x22222c), .8f, .3f); b.Box(s * .95f, y, dz, .82f, .06f, .72f, .015f); b.K = Mat.Chrome; b.Cyl(s * .95f - .05f, y + .03f, dz, .29f, .02f, 40, .004f); b.K = Mat.Black; b.Cyl(s * .95f - .05f, y + .05f, dz, .27f, .008f, 40, .002f); b.K = s < 0 ? Mat.NeonR : Mat.NeonB; b.Cyl(s * .95f - .05f, y + .058f, dz, .085f, .003f, 28, .001f); b.K = Mat.Chrome; b.Rod(new Vector3(s * .95f + .33f, y + .09f, dz - .25f), new Vector3(s * .95f + .12f, y + .075f, dz + .14f), .008f, 8); b.Cyl(s * .95f + .33f, y + .03f, dz - .25f, .03f, .06f, 16); } b.K = new Mat(Mat.Hex(0x15151c), .8f); b.Box(0, y + .01f, dz, .62f, .08f, .72f, .012f); for (int i = 0; i < 4; i++) { b.K = Mat.Chrome; for (int k = 0; k < 3; k++) b.Cyl(-.2f + i * .133f, y + .05f, dz - .22f + k * .13f, .018f, .025f, 14, .003f); b.K = Mat.Neon(i % 2 == 0 ? Mat.Red : Mat.Blue); b.Box(-.2f + i * .133f, y + .056f, dz + .24f, .03f, .015f, .05f, .003f); }
            b.At(-3.6f, 1.35f, z + 1.8f, 0, 180); b.Note(Vector3.zero, 1.05f, Mat.Red); b.At(3.6f, 1.35f, z + 1.8f, 0, 180); b.Note(Vector3.zero, 1.05f, Mat.Blue, 180); b.Origin(); Solid(new Vector3(-3.6f, 1.35f, z + 1.8f), Vector3.one * 1.05f); Solid(new Vector3(3.6f, 1.35f, z + 1.8f), Vector3.one * 1.05f); Fin(b, "stage");
            var one = new MB { K = new Mat(Color.white, .5f) }; one.Box(0, .5f, 0, .27f, 1, .06f, .01f); var m = Keep(one, "bar"); for (int i = 0; i < 24; i++) { var g = Put(m, "bar", new Vector3((i - 11.5f) * .36f, 1.5f, -Me.HZ + .25f), Quaternion.identity, 1); bar[i] = g.transform; bars[i] = g.GetComponent<Renderer>(); }
        }
        void Speakers()
        {
            var b = new MB(); var cone = new MB { K = new Mat(Mat.Hex(0x1c1c22), .35f) }; cone.Lathe(Vector3.zero, 36, new Vector2(1, .02f), new Vector2(.9f, .05f), new Vector2(.35f, -.22f), new Vector2(.3f, -.12f), new Vector2(0, -.06f)); var m = Keep(cone, "speaker cone"); foreach (int s in new[] { -1, 1 }) for (int k = 0; k < 3; k++)
            {
                Vector3 o = new Vector3(s * 6.4f, .95f + k * 1.72f, -Me.HZ + 4.4f); b.K = Mat.Black; b.Box(o, new Vector3(2.1f, 1.68f, 1.5f), .05f); Solid(o, new Vector3(2.1f, 1.68f, 1.5f)); b.K = Mat.Neon(s < 0 ? Mat.Red : Mat.Blue); b.Tube(MB.Rounded(Vector3.zero, 1.95f, 1.53f, .1f).ConvertAll(v => o + new Vector3(v.x, v.y, .757f)), .012f, true, 6); foreach (int e in new[] { -1, 1 }) { b.K = Mat.Chrome; b.Tube(MB.Rounded(Vector3.zero, k == 2 ? .62f : .86f, k == 2 ? .62f : .86f, .45f).ConvertAll(v => o + new Vector3(v.x + e * .47f, v.y, .757f)), .02f, true, 8); var g = Put(m, "speaker cone", o + new Vector3(e * .47f, 0, .752f), Quaternion.Euler(90, 0, 0), k == 2 ? .3f : .42f); cones.Add(g.transform); }
            }
            Fin(b, "speakers");
        }
        void Lights_()
        {
            // a truss to swing along, with beams and a mirror cube
            float T = 6.2f; var b = new MB { K = Mat.Chrome }; foreach (float z in new[] { -6, 0, 6 }) { Vector3 p = new Vector3(-Me.HX + .2f, T, z), q = new Vector3(Me.HX - .2f, T, z); foreach (var o in new[] { new Vector3(0, .18f, -.18f), new Vector3(0, .18f, .18f), new Vector3(0, -.12f, 0) }) b.Rod(p + o, q + o, .028f, 8); for (int i = 0; i < 40; i++) { float x = p.x + i * (q.x - p.x) / 40, w = (q.x - p.x) / 80; b.Rod(new Vector3(x, T - .12f, z), new Vector3(x + w, T + .18f, z - .18f), .011f, 5); b.Rod(new Vector3(x + w, T + .18f, z + .18f), new Vector3(x + w * 2, T - .12f, z), .011f, 5); } Bar(p, q, .16f); } b.K = Mat.Black; b.Rod(new Vector3(0, Me.H - .1f, 0), new Vector3(0, 5.75f, 0), .015f, 6); Fin(b, "truss");
            foreach (int s in new[] { -1, 1 }) for (int i = 0; i < 5; i++) { var m = new MB { K = Mat.Neon(i % 2 == 0 ? Mat.Red : Mat.Blue, .85f) }; m.Rod(Vector3.zero, Vector3.down * 5.4f, .012f, 6); beams.Add(Fin(m, "beam").transform); beams[beams.Count - 1].localPosition = new Vector3((i - 2) * 3.4f, T - .15f, s * 6); }
            var d = new MB(); const int N = 7; float a = .92f / N; for (int f = 0; f < 6; f++) { var q = f < 4 ? Quaternion.Euler(0, f * 90, 0) : Quaternion.Euler(f == 4 ? 90 : -90, 0, 0); for (int i = 0; i < N; i++) for (int k = 0; k < N; k++) { Vector3 o = q * new Vector3((i - N / 2) * a, (k - N / 2) * a, -.46f), n = q * new Vector3(Rnd(-.12f, .12f), Rnd(-.12f, .12f), -1).normalized, u = q * Vector3.right * a * .47f, v = q * Vector3.up * a * .47f; d.K = new Mat(Mat.Hex(0xe8ecff), .99f, 1, .05f); d.Poly(n, o - u - v, o + u - v, o + u + v, o - u + v); } } d.K = Mat.Black; d.Box(Vector3.zero, Vector3.one * .905f, .05f); var g = Fin(d, "mirror cube"); g.transform.localPosition = new Vector3(0, 5.2f, 0); g.transform.localRotation = Quaternion.Euler(35, 0, 45); ball = g.transform;
            var n0 = new MB { K = Mat.Neon(Color.white) }; for (int i = 0; i < 5; i++) { float z = -8 + i * 4.5f; n0.Tube(new[] { new Vector3(-Me.HX + .15f, 3.8f, z), new Vector3(-Me.HX + .15f, Me.H - .8f, z), new Vector3(-Me.HX + .8f, Me.H - .15f, z), new Vector3(Me.HX - .8f, Me.H - .15f, z), new Vector3(Me.HX - .15f, Me.H - .8f, z), new Vector3(Me.HX - .15f, 3.8f, z) }, .03f, false, 8); } strips = Fin(n0, "neon frames").GetComponent<Renderer>();
        }
        void Lounge()
        {
            var b = new MB(); foreach (int s in new[] { -1, 1 }) for (int k = 0; k < 2; k++) { Vector3 o = new Vector3(s * (Me.HX - .85f), 0, 1 + k * 4.4f); b.At(o.x, 0, o.z, 0, s * 90); b.K = new Mat((s < 0 ? Mat.Red : Mat.Blue) * .35f, .4f).As(2); b.Box(0, .27f, 0, 2.8f, .34f, .9f, .09f); b.Box(0, .72f, .36f, 2.8f, .7f, .22f, .09f); foreach (int e in new[] { -1, 1 }) b.Box(e * 1.38f, .46f, 0, .24f, .5f, .95f, .09f); b.K = Mat.Gold; foreach (int e in new[] { -1, 1 }) b.Rod(new Vector3(e * 1.25f, 0, -.3f), new Vector3(e * 1.25f, .12f, -.3f), .03f, 10); b.Origin(); Solid(new Vector3(o.x, .22f, o.z), new Vector3(.95f, .44f, 2.9f)); Solid(new Vector3(o.x + s * .36f, .6f, o.z), new Vector3(.25f, 1, 2.9f)); }
            // a small bar with lit bottles
            Vector3 c0 = new Vector3(Me.HX - 1.15f, 0, 10.6f); b.K = Mat.Walnut; b.Box(c0.x - .5f, .52f, c0.z, .6f, 1.04f, 4, .04f); b.K = Mat.Marble; b.Box(c0.x - .52f, 1.07f, c0.z, .8f, .06f, 4.15f, .015f); Solid(new Vector3(c0.x - .5f, .55f, c0.z), new Vector3(.8f, 1.1f, 4.1f)); b.K = Mat.Neon(Mat.GoldC); b.Box(c0.x - .815f, .9f, c0.z, .015f, .025f, 3.8f, .004f); for (int k = 0; k < 2; k++) { b.K = Mat.Dark; b.Box(c0.x + .85f, 1.3f + k * .55f, c0.z, .3f, .035f, 3.8f, .008f); for (int i = 0; i < 13; i++) { Color q = Color.HSVToRGB(i * .137f % 1, .7f, 1); b.K = new Mat(q * .7f, .95f, 0, .3f); b.Lathe(new Vector3(c0.x + .85f, 1.318f + k * .55f, c0.z - 1.7f + i * .285f), 16, new Vector2(0, 0), new Vector2(.05f, 0), new Vector2(.052f, .2f), new Vector2(.018f, .27f), new Vector2(.018f, .34f), new Vector2(0, .34f)); } } Fin(b, "lounge");
        }
        void People() { Dancer.Make(transform, new Vector3(0, .8f, -Me.HZ + 3.55f), 180, Mat.GoldC, 2, this); foreach (var q in new[] { new Vector4(-2.6f, 1.2f, 30, 0), new Vector4(2.2f, -.6f, 200, 1), new Vector4(-1.2f, -2.8f, 160, 0), new Vector4(3.4f, 2.9f, -40, 1), new Vector4(-3.7f, 3.4f, 100, 1), new Vector4(.4f, 3.2f, 10, 0) }) Dancer.Make(transform, new Vector3(q.x, .055f, q.y), q.z, q.w == 0 ? Mat.Red : Mat.Blue, (int)q.w, this); }
        void Boards()
        {
            Way_(new Vector3(0, 0, Me.HZ - .35f), 0, "BACK TO THE CAVE", Cave); var n = new MB(); n.At(0, 0, -Me.HZ + .3f, 0, 180); Neon(n, "CLUB", new Vector3(0, 6.42f, 0), 4.9f, 1.5f, Mat.Hex(0xff1430)); Neon(n, "25F", new Vector3(0, 4.62f, 0), 4.9f, 1.5f, Mat.Hex(0x0a7cff)); n.Origin(); Fin(n, "club sign"); var g = Kit.Node(transform, "song board", new Vector3(0, 1.38f, -Me.HZ + 5.95f), Quaternion.Euler(0, 180, 0)).transform; g.localPosition = new Vector3(-2.7f, 1.3f, Me.HZ - .35f); g.localRotation = Quaternion.identity; var b = new MB(); b.Sign(Vector3.zero, 2.4f, 1.1f, Mat.Hex(0xff3fd0)); b.Go(g, "board"); Kit.Solidify(g, new Vector3(0, 0, .08f), new Vector3(2.45f, 1.15f, .12f)); song = Kit.Text(g, "", new Vector3(0, .17f, -.03f), .11f, Color.white, 2.2f); song.rectTransform.sizeDelta = new Vector2(2.2f, .7f); get = Btn.Make(g, "GET THE SONG", new Vector3(0, -.34f, -.02f), 1.5f, .22f, Mat.Hex(0x19c37d), () => c.Club.Fetch(), .1f); get.gameObject.SetActive(false); Desks.Add(g.localPosition);
        }
        /// <summary>A word in bent neon tubes with cut corners, lettered like the game's logo: tall, one word red, one blue, both equally wide.</summary>
        static void Neon(MB b, string word, Vector3 at, float wide, float high, Color col)
        {
            float gap = .4f, w = (wide - gap * (word.Length - 1)) / word.Length, c0 = .24f, m = high / 2, k = c0 * .75f, h = high; for (int i = 0; i < word.Length; i++)
            {
                Vector2[][] s; switch (word[i])
                {
                    case 'C': s = new[] { new[] { new Vector2(w, h * .7f), new Vector2(w, h - c0), new Vector2(w - c0, h), new Vector2(c0, h), new Vector2(0, h - c0), new Vector2(0, c0), new Vector2(c0, 0), new Vector2(w - c0, 0), new Vector2(w, c0), new Vector2(w, h * .3f) } }; break;
                    case 'L': s = new[] { new[] { new Vector2(0, h), Vector2.zero, new Vector2(w, 0) } }; break;
                    case 'U': s = new[] { new[] { new Vector2(0, h), new Vector2(0, c0), new Vector2(c0, 0), new Vector2(w - c0, 0), new Vector2(w, c0), new Vector2(w, h) } }; break;
                    case 'B': s = new[] { new[] { new Vector2(0, m), Vector2.zero, new Vector2(w - c0, 0), new Vector2(w, c0), new Vector2(w, m - k), new Vector2(w - k, m), new Vector2(w, m + k), new Vector2(w, h - c0), new Vector2(w - c0, h), new Vector2(0, h), new Vector2(0, m) }, new[] { new Vector2(.12f, m), new Vector2(w - k - .1f, m) } }; break;
                    case '2': s = new[] { new[] { new Vector2(0, h * .72f), new Vector2(0, h - c0), new Vector2(c0, h), new Vector2(w - c0, h), new Vector2(w, h - c0), new Vector2(w, m + c0), new Vector2(w - c0, m), new Vector2(c0, m), new Vector2(0, m - c0), Vector2.zero, new Vector2(w, 0) } }; break;
                    case '5': s = new[] { new[] { new Vector2(w, h), new Vector2(0, h), new Vector2(0, m), new Vector2(w - c0, m), new Vector2(w, m - c0), new Vector2(w, c0), new Vector2(w - c0, 0), new Vector2(c0, 0), new Vector2(0, c0), new Vector2(0, h * .28f) } }; break;
                    default: s = new[] { new[] { new Vector2(w, h), new Vector2(0, h), Vector2.zero }, new[] { new Vector2(.12f, m), new Vector2(w * .8f, m) } }; break; // F
                }
                Vector3 o = at + Vector3.right * (-wide / 2 + i * (w + gap)); foreach (var q in s) { b.K = Mat.Neon(col, .95f); b.Tube(q.Select(v => o + new Vector3(v.x, v.y, 0)).ToArray(), .1f, false, 12); b.K = Mat.Neon(Color.Lerp(col, Color.white, .35f)); b.Tube(q.Select(v => o + new Vector3(v.x, v.y, -.075f)).ToArray(), .04f, false, 8); }
            }
        }
        public float Beat { get { return c.Club.Beat; } } public float Bass { get { return c.Club.Now == ClubSong.State.Playing ? c.Club.Bass : 0; } } public bool Loud { get { return c.Club.Now == ClubSong.State.Playing; } }
        public override void Lamps(Action<float, float, float, float, int, float> a) { a(0, 5.5f, 0, 14, 0xffe0ff, 1.3f); foreach (int s in new[] { -1, 1 }) { a(s * 8, 5, -8, 11, s < 0 ? 0xff5070 : 0x5090ff, 1.5f); a(s * 8, 5, 5, 11, s < 0 ? 0xff5070 : 0x5090ff, 1.4f); a(s * 9, 2, 0, 7, s < 0 ? 0xff5070 : 0x5090ff, .9f); } a(0, 4, -11, 9, 0xffc890, 1.5f); a(0, 4, 12, 9, 0xffd9b0, 1.2f); a(9.5f, 2.8f, 10.6f, 5, 0xffc890, 1); }
        public override void Tick(Vector3 h, float dt)
        {
            var s = c.Club; s.Want(1); float beat = s.Beat, bass = Bass; // everything swells over four beats, about once a second. Never quicker, so nothing flashes
            for (int g = 0; g < 4; g++) { float w = .5f + .5f * Mathf.Sin((beat / 4 + g * .25f) * Mathf.PI * 2); Color q = Color.Lerp(g % 2 == 0 ? Mat.Red : Mat.Blue, Color.HSVToRGB(Mathf.Repeat(beat * .006f + g * .22f, 1), .8f, 1), .45f); Kit.Tint(tiles[g], q * (.35f + .5f * w), .22f + .45f * w); } Kit.Tint(strips, Color.HSVToRGB(Mathf.Repeat(beat * .008f, 1), .7f, 1) * .8f, 0);
            for (int i = 0; i < 24; i++) { int k = i < 12 ? 11 - i : i - 12; float v = Loud ? s.Bars[Mathf.Min(23, k * 2)] : .12f + .08f * Mathf.Sin(beat * .4f + i * .5f); bar[i].localScale = new Vector3(1, .12f + v * 2.7f, 1); Kit.Tint(bars[i], Color.Lerp(Mat.Hex(0xff3fd0), i < 12 ? Mat.Red : Mat.Blue, Mathf.Abs(i - 11.5f) / 11.5f) * .85f, .6f + .25f * v); } foreach (var x in cones) x.localPosition = new Vector3(x.localPosition.x, x.localPosition.y, -Me.HZ + 5.152f + bass * .035f);
            for (int i = 0; i < beams.Count; i++) beams[i].localRotation = Quaternion.Euler(Mathf.Sin(beat * .055f + i * 1.3f) * 34, 0, Mathf.Sin(beat * .043f + i * 2.1f) * 40); ball.localRotation = Quaternion.Euler(0, beat * 3.2f % 360, 0) * Quaternion.Euler(35, 0, 45); if (Time.unscaledTime < nextText) return; nextText = Time.unscaledTime + .3f;
            bool miss = s.Now == ClubSong.State.Missing || s.Now == ClubSong.State.Failed; if (get.gameObject.activeSelf != miss) get.gameObject.SetActive(miss); get.On = c.FetchSong != null; string say = !c.Set.Music ? "The DJ is on a break\n<size=65%>Turn on music in the pause menu, under MUSIC</size>" : s.Now == ClubSong.State.Playing ? "<color=#ffc04a>NOW PLAYING</color>\nReality Check Through The Skull\n<size=65%>DM DOKURO   ·   !bsr 25f</size>" : s.Now == ClubSong.State.Missing ? "The DJ needs map <color=#ffc04a>!bsr 25f</color>\n<size=65%>You don't have it. Get it from BeatSaver? It also goes into your maps</size>" : s.Now == ClubSong.State.Failed || s.Now == ClubSong.State.Fetching ? "<size=80%>" + s.Note + "</size>" : "The DJ is looking for the record..."; if (song.text != say) song.text = say;
        }
    }

    /// <summary>Somebody dancing in the club, or the DJ.</summary>
    public class Dancer : MonoBehaviour
    {
        Figure f; float ph; int kind; Club room;
        public static void Make(Transform parent, Vector3 at, float yaw, Color c, int kind, Club room) { var g = Kit.Node(parent, "dancer", at, Quaternion.Euler(0, yaw, 0)); var d = g.AddComponent<Dancer>(); d.room = room; d.kind = kind; d.ph = at.x * 1.7f + at.z; d.f = new Figure(g.transform, c, false); d.f.Pose(Figure.Idle(0, 0)); }
        void Update()
        {
            float b = room.Beat / 2 + Mathf.Sin(ph) * .06f, up = Mathf.Abs(Mathf.Sin(b * Mathf.PI / 2)), sway = Mathf.Sin(b * Mathf.PI / 2 + ph); var s = Figure.Idle(Time.time + ph, 0); s.Hip.y -= .03f + .035f * (1 - up); s.Hip.x += sway * .045f; s.HipR = Quaternion.Euler(0, sway * 9, -sway * 3); s.ChestR = Quaternion.Euler(-4 - 3 * up, -sway * 12, sway * 3); s.HeadR = Quaternion.Euler(-6 + 10 * up, sway * 6, 0);
            if (kind == 2) { float r = Mathf.Sin(b * Mathf.PI) * .03f; s.L = new Vector3(-.33f, 1.13f, -.5f + r); s.R = new Vector3(.36f, 1.13f + .3f * Mathf.Clamp01(Mathf.Sin(b * .2f) * 3 - 1.5f), -.48f); s.Lr = Quaternion.Euler(-8, 10, 0); s.Rr = Quaternion.Euler(-8, -10, 0); }
            else { float arms = Mathf.Clamp01(Mathf.Sin(b * .13f + ph) * 2 + .6f); Vector3 l0 = new Vector3(-.29f - .03f * sway, 1.02f + .05f * up, -.24f), r0 = new Vector3(.29f - .03f * sway, 1.02f + .05f * (1 - up), -.24f), l1 = new Vector3(-.3f + .07f * sway, 1.66f + .09f * up, -.2f), r1 = new Vector3(.3f + .07f * sway, 1.66f + .09f * up, -.2f); s.L = Vector3.Lerp(l0, l1, arms); s.R = Vector3.Lerp(r0, r1, kind == 1 ? arms * .1f : arms); s.Lr = Quaternion.Euler(Mathf.Lerp(20, 75, arms), 0, 0); s.Rr = Quaternion.Euler(Mathf.Lerp(20, 75, kind == 1 ? arms * .1f : arms), 0, 0); } f.Pose(s);
        }
    }

    /// <summary>
    /// Three floors made of bombs. What you touch blows up a moment later, so keep moving: the last one who has not fallen to the bottom wins. Everyone decides about
    /// their own fall and tells the others; which bombs were touched is shared as well.
    /// </summary>
    public class BombRun : Room
    {
        const int N = 13, Floors = 3, All = N * N * Floors; const float S = 1.06f, Fuse = .55f; static readonly float[] High = { 17, 11.5f, 6 }; const float In = 9.6f, OutR = 13.6f, Deck = 17;
        readonly Mesh[] row = new Mesh[N * Floors]; readonly Vector3[][] whole = new Vector3[N * Floors][]; readonly List<Vector3> work = new List<Vector3>(); readonly BoxCollider[] col = new BoxCollider[All]; readonly float[] fuse = new float[All]; readonly bool[] gone = new bool[All]; readonly List<int> lit = new List<int>(), tell = new List<int>(); readonly List<Transform> hot = new List<Transform>(); int per; float nextTell, nextSay, nextStart, startAt = -1, began, nextSound, endAt, came, best; int round, count = -1; bool running, alive, fell; int starters;
        class Rival { public string Name; public int Round = -1; public bool Alive, Running; public float Seen; } readonly Dictionary<int, Rival> rivals = new Dictionary<int, Rival>(); readonly List<KeyValuePair<int, string>> here = new List<KeyValuePair<int, string>>(); string last = "";
        public override bool Tag { get { return false; } } public bool Running { get { return running; } } public bool Alive { get { return alive; } } public int Round { get { return round; } } public int Left { get { int n = 0; foreach (bool g in gone) if (!g) n++; return n; } }
        public override IEnumerable<Action> Steps() { yield return () => Hull(140, Mat.Hex(0x0c0a1c)); yield return Balcony; for (int f = 0; f < Floors; f++) { int k = f; yield return () => Tiles(k); } yield return Below; yield return Boards; }
        static Vector3 Spot(int i) { int f = i / (N * N), r = i / N % N, q = i % N; return new Vector3((q - N / 2) * S, High[f], (r - N / 2) * S); }
        /// <summary>One bomb in its holder: a dark plate with a round hole, the bomb sitting in it, its spikes just above.</summary>
        static void Piece(MB b, Vector3 o, Color edge)
        {
            const int M = 16; const float h = S / 2 - .012f, R = .44f, T = -.16f; b.K = new Mat(Mat.Hex(0x23203a), .7f); Func<int, float, float, Vector3> ring = (i, r, y) => { float a = i * Mathf.PI * 2 / M; return o + new Vector3(Mathf.Sin(a) * r, y, Mathf.Cos(a) * r); }; Func<int, Vector3> sq = i => { float a = i * Mathf.PI * 2 / M; float x = Mathf.Sin(a), z = Mathf.Cos(a), k = h / Mathf.Max(Mathf.Abs(x), Mathf.Abs(z)); return o + new Vector3(x * k, 0, z * k); };
            for (int i = 0; i < M; i++) { b.K = new Mat(Mat.Hex(0x23203a), .7f); Vector3 p = sq(i), q = sq(i + 1); b.Poly(Vector3.up, p, q, ring(i + 1, R, 0), ring(i, R, 0)); b.K = Mat.Neon(edge, .75f); b.Poly(Vector3.up, ring(i, R, .003f), ring(i + 1, R, .003f), ring(i + 1, R + .028f, .003f), ring(i, R + .028f, .003f)); } b.K = new Mat(Mat.Hex(0x17152a), .6f); foreach (var d in new[] { Vector3.right, Vector3.left, Vector3.forward, Vector3.back }) { Vector3 s = new Vector3(d.z, 0, -d.x) * h, e = o + d * h; b.Poly(d, e - s, e + s, e + s + Vector3.up * T, e - s + Vector3.up * T); }
            Vector3 mid = o + Vector3.down * .37f; const float B = .43f; for (int k = 0; k < 8; k++) for (int i = 0; i < M; i++) { float e0 = Mathf.PI / 2 - k * Mathf.PI / 8, e1 = e0 - Mathf.PI / 8; Vector3 p = ring(i, Mathf.Cos(e0) * B, Mathf.Sin(e0) * B) + mid - o, q = ring(i + 1, Mathf.Cos(e0) * B, Mathf.Sin(e0) * B) + mid - o, r = ring(i + 1, Mathf.Cos(e1) * B, Mathf.Sin(e1) * B) + mid - o, t = ring(i, Mathf.Cos(e1) * B, Mathf.Sin(e1) * B) + mid - o; b.K = new Mat(Mat.Hex(0x15151d), .92f, .45f); Vector3 n = ((p + q + r + t) / 4 - mid).normalized; if (k == 0) b.Poly(n, p, r, t); else if (k == 7) b.Poly(n, p, q, r); else b.Poly(n, p, q, r, t); }
            for (int k = 0; k < 12; k++) { float y = 1 - 2 * (k + .3f) / 12, a = k * 2.39996f, w = Mathf.Sqrt(Mathf.Max(0, 1 - y * y)); var d = new Vector3(Mathf.Cos(a) * w, y, Mathf.Sin(a) * w); Vector3 u = Vector3.Cross(d, Mathf.Abs(d.y) > .9f ? Vector3.right : Vector3.up).normalized * .05f, v = Vector3.Cross(d, u), tip = mid + d * (B + (y > .5f ? .075f : .16f)), f = mid + d * (B - .02f); b.K = k % 2 == 0 ? Mat.Chrome : Mat.Neon(Mat.Hex(0xff3030), .8f); Vector3[] c0 = { f + u, f + v, f - u, f - v }; for (int i = 0; i < 4; i++) { Vector3 g = (c0[i] + c0[(i + 1) % 4]) / 2 - f; b.Poly((g.normalized + d * .3f).normalized, c0[i], c0[(i + 1) % 4], tip); } }
        }
        void Tiles(int f)
        {
            for (int r = 0; r < N; r++) { var b = new MB(); for (int q = 0; q < N; q++) { int i = f * N * N + r * N + q; Piece(b, Spot(i), (q + r) % 2 == 0 ? Mat.Red : Mat.Blue); if (per == 0) per = b.Count; var g = Kit.Node(transform, "bomb tile", Spot(i) + Vector3.down * .08f); col[i] = g.AddComponent<BoxCollider>(); col[i].size = new Vector3(S, .16f, S); } var o = Fin(b, "bomb floor"); int k = f * N + r; row[k] = o.GetComponent<MeshFilter>().sharedMesh; row[k].MarkDynamic(); whole[k] = row[k].vertices; } if (hot.Count == 0) { var h = new MB { K = Mat.Neon(Mat.Hex(0xff4020)) }; h.Lathe(Vector3.zero, 20, new Vector2(.45f, -.2f), new Vector2(.45f, .004f), new Vector2(.38f, .05f), new Vector2(.22f, .1f), new Vector2(0, .12f)); var m = Keep(h, "lit bomb"); for (int i = 0; i < 40; i++) { var g = Put(m, "lit bomb", Vector3.zero, Quaternion.identity, 1); g.SetActive(false); hot.Add(g.transform); } }
        }
        void Balcony()
        {
            var b = new MB(); float mid = (In + OutR) / 2, w = OutR - In; for (int s = 0; s < 4; s++)
            {
                var turn = Quaternion.Euler(0, s * 90, 0); Vector3 o = turn * new Vector3(0, Deck - .15f, mid); b.At(o.x, o.y, o.z, 0, s * 90); b.K = Mat.Dark; b.Box(0, 0, 0, In * 2 + w * 2 - (s % 2 == 0 ? 0 : w * 2), .3f, w, .03f); b.K = Mat.Neon(s % 2 == 0 ? Mat.Hex(0xb050ff) : s == 1 ? Mat.Blue : Mat.Red); b.Box(0, .1f, -w / 2 - .005f, In * 2, .04f, .02f, .004f); b.Origin(); Solid(o, new Vector3(In * 2 + w * 2 - (s % 2 == 0 ? 0 : w * 2), .3f, w), turn);
                foreach (float y in new[] { .45f, .9f }) { Vector3 p = turn * new Vector3(-In, Deck + y, In + .12f), q = turn * new Vector3(In, Deck + y, In + .12f); b.K = Mat.Chrome; b.Rod(p, q, .03f, 8); Bar(p, q, .035f); } for (int i = 0; i <= 8; i++) { Vector3 p = turn * new Vector3(-In + i * In / 4, Deck, In + .12f); b.K = Mat.Chrome; b.Rod(p, p + Vector3.up * .9f, .025f, 8); } Vector3 wall = turn * new Vector3(0, Deck + 3, OutR + .1f); Solid(wall, new Vector3(OutR * 2 + .4f, 6.5f, .2f), turn); b.At(wall.x, 0, wall.z, 0, s * 90); b.K = new Mat(Mat.Hex(0x1a1630), .5f); b.Box(0, Deck + 1.35f, 0, OutR * 2, 3, .16f, .02f); b.K = Mat.Neon(s == 1 ? Mat.Blue : s == 3 ? Mat.Red : Mat.Hex(0xb050ff)); b.Box(0, Deck + 2.87f, -.07f, OutR * 2, .04f, .03f, .006f); b.Origin();
            }
            foreach (float x in new[] { -1, 1 }) foreach (float z in new[] { -1, 1 }) { b.K = Mat.Black; b.Cyl(x * (OutR - 1), 0, z * (OutR - 1), .35f, Deck - .3f, 24); } Fin(b, "balcony");
        }
        void Below()
        {
            var b = new MB { K = new Mat(Mat.Hex(0x2a0a10), .3f, 0, .25f) }; b.Poly(Vector3.up, new Vector3(-20, .01f, -20), new Vector3(20, .01f, -20), new Vector3(20, .01f, 20), new Vector3(-20, .01f, 20)); b.K = Mat.Neon(Mat.Hex(0xff5020), .8f); for (int i = -9; i <= 9; i++) { b.Box(i * 2, .02f, 0, .04f, .02f, 38, .004f); b.Box(0, .02f, i * 2, 38, .02f, .04f, .004f); } Fin(b, "bottom"); foreach (var q in new[] { new Vector4(-17, 9, -12, 3), new Vector4(17, 14, -6, 2.4f), new Vector4(16.5f, 6, 13, 3.4f), new Vector4(-16.5f, 17, 9, 2), new Vector4(0, 23.5f, 0, 2.6f) }) { var g = Put(BombMesh(), "bomb", q, Quaternion.Euler(q.x * 9, q.z * 13, 0), q.w); g.AddComponent<Spinner>().Rate = new Vector3(0, 14, 0); }
        }
        void Boards()
        {
            Way_(new Vector3(0, Deck, OutR - .15f), 0, "BACK TO THE FOREST", Forest); Info(new Vector3(-3.5f, Deck + 1.5f, OutR - .12f), 0, 1.9f); var g = Kit.Node(transform, "how", new Vector3(3.5f, Deck + 1.5f, OutR - .12f)).transform; var b = new MB(); b.Sign(Vector3.zero, 2.7f, 1.9f, Mat.Hex(0xd83a50)); b.Go(g, "board"); var t = Kit.Text(g, "<size=140%><color=#ffc04a>BOMB RUN</color></size>\nThe floor is made of bombs.\nWhatever you touch blows up.\nKeep moving, there are three floors.\nLast monke standing wins!", Vector3.back * .03f, .12f, Color.white, 2.5f); t.rectTransform.sizeDelta = new Vector2(2.5f, 1.6f);
        }
        public override void Lamps(Action<float, float, float, float, int, float> a) { foreach (int x in new[] { -1, 1 }) foreach (int z in new[] { -1, 1 }) { a(x * 8, 22, z * 8, 18, x < 0 ? 0xffc0c8 : 0xc0d4ff, 1.7f); a(x * 7, 14.6f, z * 7, 13, 0xffe0d0, 1.4f); a(x * 7, 8.9f, z * 7, 13, 0xd8d0ff, 1.4f); } a(0, 2.5f, 0, 22, 0xff5030, 1.6f); a(0, 21, 14, 12, 0xffd9b0, 1.1f); }

        // ---- the game
        public override void Came() { running = alive = false; startAt = -1; rivals.Clear(); lit.Clear(); tell.Clear(); came = Time.time; nextStart = Time.time + 6; count = -1; last = ""; Fill(); }
        void Fill()
        {
            lit.Clear(); foreach (var h in hot) h.gameObject.SetActive(false); for (int i = 0; i < All; i++) { fuse[i] = 0; if (gone[i]) { gone[i] = false; col[i].enabled = true; } } for (int k = 0; k < row.Length; k++) if (row[k] != null) row[k].vertices = whole[k];
        }
        void Light(int i, bool mine) { if (i < 0 || i >= All || gone[i] || fuse[i] > 0) return; fuse[i] = Time.time + Fuse; lit.Add(i); if (mine) tell.Add(i); }
        void Pop(int i)
        {
            gone[i] = true; col[i].enabled = false; int k = i / N, q = i % N; row[k].GetVertices(work); Vector3 at = work[q * per]; for (int v = q * per; v < (q + 1) * per; v++) work[v] = at; row[k].SetVertices(work); if (Time.time < nextSound) return; nextSound = Time.time + .06f; Vector3 w = transform.TransformPoint(Spot(i)); if ((w - c.Host.Head.position).sqrMagnitude < 150) { c.Burst(w, .35f, Mat.Hex(0xff8a30), Mat.GoldC); c.Sfx.Play("explode", w, .22f, UnityEngine.Random.Range(1.5f, 1.9f)); }
        }
        /// <summary>The bomb under a point, or -1.</summary>
        static int At(Vector3 p, float above, float below) { for (int f = 0; f < Floors; f++) { float y = p.y - High[f]; if (y > above || y < -below) continue; int q = Mathf.RoundToInt(p.x / S) + N / 2, r = Mathf.RoundToInt(p.z / S) + N / 2; return q < 0 || r < 0 || q >= N || r >= N ? -1 : f * N * N + r * N + q; } return -1; }
        void Call(int r, bool first) { round = r; startAt = Time.time + 4; running = false; alive = false; count = 4; Fill(); if (first) c.Share(Event, new[] { 7, r, 0 }); }
        void Say() { nextSay = Time.time + 1; c.Share(Event, new[] { 4, round, alive ? 1 : 0, running ? 1 : 0 }); }
        public void Heard(int key, string name, int[] d)
        {
            Rival r; if (!rivals.TryGetValue(key, out r)) rivals[key] = r = new Rival(); r.Name = name; r.Seen = Time.time; switch (d[0])
            {
                case 4: if (d.Length < 4) return; r.Round = d[1]; r.Alive = d[2] == 1; r.Running = d[3] == 1; if (d[1] > round) { round = d[1]; if (r.Running) { running = true; alive = false; startAt = -1; began = Time.time; starters = 2; } } break; // came in the middle of a round: watch
                case 5: if (d[1] == round) for (int k = 2; k < d.Length; k++) for (int s = 0; s < 3; s++) { int i = (d[k] >> s * 10 & 1023) - 1; if (i >= 0) Light(i, false); } break;
                case 7: if (d[1] > round || d[1] == round && startAt < 0 && !running) Call(d[1], false); break;
            }
        }
        public override void Tick(Vector3 h, float dt)
        {
            float now = Time.time; c.Others(here); bool first = true; int left = alive ? 1 : 0; string who = ""; foreach (var o in here) { if (o.Key < c.SeatKey) first = false; Rival r; if (rivals.TryGetValue(o.Key, out r) && r.Round == round && r.Alive && now - r.Seen < 4) { left++; who = r.Name; } }
            // a new round: whoever has the lowest number calls it, once the others have had time to say what is going on
            if (startAt < 0 && !running && now > nextStart && now - came > 3 && first) Call(round + 1, true);
            if (startAt > 0)
            {
                int n = Mathf.CeilToInt(startAt - now); if (n != count && n > 0) { count = n; c.Sfx.Play("tick", c.Host.Head.position, .8f); c.Say(n + (n == 4 ? "\n<size=50%>GET READY</size>" : "")); } if (now < startAt) goto board; startAt = -1; running = alive = true; fell = false; began = now; starters = here.Count + 1; float a = c.SeatKey % 360; c.Jump(Vector3.up * High[0] + Dir(a) * 4, a + 180); c.Sfx.Play("race", c.Host.Head.position, .6f, 1.2f); c.Say("GO!"); Say();
            }
            for (int i = lit.Count - 1; i >= 0; i--) if (now > fuse[lit[i]]) { Pop(lit[i]); lit.RemoveAt(i); } int shown = 0; for (int i = 0; i < lit.Count && shown < hot.Count; i++) { var g = hot[shown++]; g.gameObject.SetActive(true); g.localPosition = Spot(lit[i]); g.localScale = Vector3.one * (1 + .08f * Mathf.Sin((fuse[lit[i]] - now) * 12)); } for (int i = shown; i < hot.Count; i++) if (hot[i].gameObject.activeSelf) hot[i].gameObject.SetActive(false);
            if (running && alive && now - began > 1.8f)
            {
                int under = At(h, 1.05f, .1f); Light(under, true); if (under < 0 || gone[under]) for (int i = 0; i < 8; i++) Light(At(h + Dir(i * 45) * .5f, 1.05f, .1f), true); // leaning on the edge of a hole counts as standing on what is round it
                for (int i = 0; i < 2; i++) { Vector3 p; if (c.HandDown(i, out p)) Light(At(transform.InverseTransformPoint(p), .3f, .35f), true); } if (h.y < 3.2f) { alive = false; fell = true; best = Mathf.Max(best, now - began); Say(); c.Sfx.Play("lose", c.Host.Head.position, .7f); c.Say("OUT!\n<size=50%>" + (now - began).ToString("0") + " seconds</size>"); c.Jump(Me.Start, 180); }
            }
            else if (!alive && h.y < Deck - 1.5f && !c.Moving) c.Jump(Me.Start, 180); // whoever is not playing belongs on the balcony
            if (tell.Count > 0 && now > nextTell) { nextTell = now + .08f; int n = Mathf.Min(tell.Count, 18); var d = new int[2 + (n + 2) / 3]; d[0] = 5; d[1] = round; for (int i = 0; i < n; i++) d[2 + i / 3] |= tell[i] + 1 << i % 3 * 10; tell.RemoveRange(0, n); c.Share(Event, d); }
            if (running && now - began > 4 && (starters > 1 ? left <= 1 : left == 0)) { running = false; nextStart = now + 7; if (starters > 1) { last = alive ? "YOU WON" : left == 1 ? who + " won" : "Nobody was left"; if (alive) { c.Sfx.Play("jackpot", c.Host.Head.position, .7f); c.Say("YOU WIN!"); best = Mathf.Max(best, now - began); c.Jump(Me.Start, 180); } else c.Say(last.ToUpperInvariant()); } else last = fell ? "You lasted " + (now - began).ToString("0") + " s" : ""; alive = false; Say(); }
            if (now > nextSay && here.Count > 0) Say();
            board: string s = running ? "<color=#8affa0>" + left + " still running</color>\n" + (now - began).ToString("0") + " s" : startAt > 0 ? "Starting..." : "Next round soon"; if (last != "" && !running) s = "<color=#ffc04a>" + last + "</color>\n" + s; s += "\n\n<size=75%>" + (here.Count == 0 ? "Alone it is practice. " : here.Count + 1 + " monkes here. ") + (best > 0 ? "Your best: " + best.ToString("0") + " s" : "") + "</size>"; Board(s);
        }
    }

    public partial class Casino
    {
        /// <summary>Big words in front of you.</summary>
        public void Say(string s) { Shout(s); }
        /// <summary>Where a hand holds on to something in Monke Land.</summary>
        public bool HandDown(int i, out Vector3 p) { p = Vector3.zero; if (ape == null || !monkeOn || !ape.Touching[i]) return false; p = ape.HandPosition(i); return true; }
    }
}
