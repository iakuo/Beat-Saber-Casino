using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace BeatGamesCasino
{
    /// <summary>Surface description stored in vertex data, so nearly everything shares one material.</summary>
    public struct Mat
    {
        public Color c; public float gloss, metal, glow; /// <summary>A pattern the shader draws: 0 plain, 1 wood grain, 2 padded velvet, 3 marble.</summary>
        public int kind;
        public Mat(Color c, float gloss = .35f, float metal = 0, float glow = 0) { this.c = c; this.gloss = gloss; this.metal = metal; this.glow = glow; kind = 0; }
        public Mat As(int k) { var m = this; m.kind = k; return m; }
        public static Color Hex(int h) { return new Color((h >> 16 & 255) / 255f, (h >> 8 & 255) / 255f, (h & 255) / 255f); }
        public static readonly Color DefaultRed = Hex(0xff2846), DefaultBlue = Hex(0x1e96ff), GoldC = Hex(0xffc04a);
        /// <summary>The left and right note colours. Set before building; meshes keep the colour they were made with.</summary>
        public static Color Red = DefaultRed, Blue = DefaultBlue;
        public static Mat NeonR { get { return new Mat(Red, 0, 0, 1); } } public static Mat NeonB { get { return new Mat(Blue, 0, 0, 1); } }
        public static readonly Mat Black = new Mat(Hex(0x0d0c14), .75f), Dark = new Mat(Hex(0x1b1828), .6f), Wood = new Mat(Hex(0x6b3a1e), .72f).As(1), Walnut = new Mat(Hex(0x4a2716), .6f).As(1), Marble = new Mat(Hex(0x1a1720), .92f).As(3), Cream = new Mat(Hex(0xe8dfd0), .9f).As(3), Leather = new Mat(Hex(0x22131a), .45f),
            Gold = new Mat(Hex(0xe0b04e), .8f, 1), Chrome = new Mat(Hex(0xc4c8d6), .9f, 1), White = new Mat(Hex(0xf0f0f6), .5f), NeonW = new Mat(Hex(0xfff1dc), 0, 0, 1);
        public static Mat Neon(Color c, float glow = 1) { return new Mat(c, 0, 0, glow); }
    }

    /// <summary>Mesh builder. Local convention everywhere: the player is on the -Z side looking towards +Z.</summary>
    public class MB
    {
        readonly List<Vector3> v = new List<Vector3>(), n = new List<Vector3>(); readonly List<Color> c = new List<Color>();
        readonly List<Vector2> t = new List<Vector2>(), g = new List<Vector2>(); readonly List<int> tr = new List<int>();
        public Matrix4x4 X = Matrix4x4.identity; public Mat K = Mat.Dark;
        static readonly Vector2 Z2 = Vector2.zero; readonly List<BoneWeight> bw = new List<BoneWeight>(); /// <summary>Set for skinned meshes: which bones move a point.</summary>
        public Func<Vector3, BoneWeight> Weigh;

        public MB At(float x, float y, float z, float rx = 0, float ry = 0, float rz = 0) { X = Matrix4x4.TRS(new Vector3(x, y, z), Quaternion.Euler(rx, ry, rz), Vector3.one); return this; }
        public MB Origin() { X = Matrix4x4.identity; return this; }
        int V(Vector3 p, Vector3 nn, Vector2 uv) { v.Add(X.MultiplyPoint3x4(p)); n.Add(X.MultiplyVector(nn).normalized); var q = Kit.Lin(K.c); c.Add(new Color(q.r, q.g, q.b, K.glow)); t.Add(K.kind > 0 && uv == Z2 ? new Vector2(16 + K.kind, 0) : uv); g.Add(new Vector2(K.gloss, K.metal)); if (Weigh != null) bw.Add(Weigh(v[v.Count - 1])); return v.Count - 1; }

        /// <summary>For models that come ready made: points one by one, then the corners of the triangles.</summary>
        public void Raw(Vector3 p, Vector3 nn) { V(p, nn, Z2); } public void Raw(int corner) { tr.Add(corner); }
        public MB Poly(Vector3 nn, params Vector3[] p) { return Poly(nn, p, null); }
        public MB Poly(Vector3 nn, Vector3[] p, Vector2[] uv)
        {
            nn.Normalize(); int s = v.Count; for (int k = 0; k < p.Length; k++) V(p[k], nn, uv != null ? uv[k] : Z2);
            bool flip = false; for (int k = 2; k < p.Length; k++) { float d = Vector3.Dot(Vector3.Cross(p[k - 1] - p[0], p[k] - p[0]), nn); if (Mathf.Abs(d) > 1e-10f) { flip = d < 0; break; } }
            for (int k = 2; k < p.Length; k++) { tr.Add(s); tr.Add(flip ? s + k : s + k - 1); tr.Add(flip ? s + k - 1 : s + k); }
            return this;
        }
        void Smooth(Vector3 a, Vector3 b, Vector3 d, Vector3 e, Vector3 na, Vector3 nb, Vector3 nd, Vector3 ne)
        {
            int s = v.Count; V(a, na, Z2); V(b, nb, Z2); V(d, nd, Z2); V(e, ne, Z2);
            bool f = Vector3.Dot(Vector3.Cross(b - a, d - a) + Vector3.Cross(d - a, e - a), na + nb + nd + ne) < 0;
            tr.AddRange(f ? new[] { s, s + 2, s + 1, s, s + 3, s + 2 } : new[] { s, s + 1, s + 2, s, s + 2, s + 3 });
        }
        /// <summary>Textured rectangle facing -Z, centred at p.</summary>
        public MB Face(Vector3 p, float w, float h, Rect uv)
        {
            w /= 2; h /= 2; return Poly(Vector3.back, new[] { p + new Vector3(-w, -h), p + new Vector3(-w, h), p + new Vector3(w, h), p + new Vector3(w, -h) },
                new[] { new Vector2(uv.xMin, uv.yMin), new Vector2(uv.xMin, uv.yMax), new Vector2(uv.xMax, uv.yMax), new Vector2(uv.xMax, uv.yMin) });
        }
        public MB Face(Vector3 p, float w, float h) { return Face(p, w, h, new Rect(0, 0, 1, 1)); }
        public MB Face(float x, float y, float z, float w, float h) { return Face(new Vector3(x, y, z), w, h, new Rect(0, 0, 1, 1)); }
        public MB Box(float x, float y, float z, float sx, float sy, float sz, float b = .012f) { return Box(new Vector3(x, y, z), new Vector3(sx, sy, sz), b); }
        void Tri(Vector3 a, Vector3 b, Vector3 d, Vector3 na, Vector3 nb, Vector3 nd) { int s = v.Count; V(a, na, Z2); V(b, nb, Z2); V(d, nd, Z2); bool f = Vector3.Dot(Vector3.Cross(b - a, d - a), na + nb + nd) < 0; tr.Add(s); tr.Add(f ? s + 2 : s + 1); tr.Add(f ? s + 1 : s + 2); }
        static Vector3 Axis(int a, float s) { Vector3 r = Vector3.zero; r[a] = s; return r; }
        /// <summary>Box with rounded edges, which is what catches the light. The bevels carry the normals of the faces they join, so they shade as a curve.</summary>
        public MB Box(Vector3 p, Vector3 s, float b = .012f)
        {
            Vector3 h = s / 2; b = Mathf.Min(b, Mathf.Min(h.x, Mathf.Min(h.y, h.z)) * .9f); Vector3 i = h - Vector3.one * b;
            for (int a = 0; a < 3; a++)
                for (int sg = -1; sg <= 1; sg += 2)
                {
                    int u = (a + 1) % 3, w = (a + 2) % 3; Vector3 nn = Axis(a, sg);
                    Func<float, float, Vector3> q = (x, y) => { Vector3 r = Vector3.zero; r[a] = sg * h[a]; r[u] = x * i[u]; r[w] = y * i[w]; return p + r; };
                    Poly(nn, q(-1, -1), q(1, -1), q(1, 1), q(-1, 1));
                    if (b < .0005f) continue;
                    for (int s2 = -1; s2 <= 1; s2 += 2)
                    {
                        Vector3 n2 = Axis(u, s2); Func<bool, float, Vector3> e = (first, y) => { Vector3 r = Vector3.zero; r[a] = sg * (first ? h[a] : i[a]); r[u] = s2 * (first ? i[u] : h[u]); r[w] = y * i[w]; return p + r; };
                        Smooth(e(true, -1), e(true, 1), e(false, 1), e(false, -1), nn, nn, n2, n2);
                    }
                }
            if (b >= .0005f) for (int k = 0; k < 8; k++) { var d = new Vector3((k & 1) * 2 - 1, (k >> 1 & 1) * 2 - 1, (k >> 2) * 2 - 1); Vector3 m = Vector3.Scale(d, i); Tri(p + m + Vector3.right * d.x * b, p + m + Vector3.up * d.y * b, p + m + Vector3.forward * d.z * b, Vector3.right * d.x, Vector3.up * d.y, Vector3.forward * d.z); }
            return this;
        }
        /// <summary>A slender leaf with a fold down the middle and a pointed tip, visible from both sides.</summary>
        public void Blade(Vector3 p, Vector3 dir, Vector3 along, float len, float w)
        {
            const int N = 4; Vector3 s = Vector3.Cross(dir, Vector3.up).normalized, up = Vector3.Cross(s, dir).normalized; if (up.y < 0) up = -up; Vector3 a = p; for (int i = 1; i <= N; i++) { float t0 = (i - 1f) / N, t = i / (float)N; Vector3 c = p + dir * (len * t) - Vector3.up * (len * .5f * t * t); float w0 = w * Mathf.Sin(Mathf.PI * (.14f + .86f * t0)), w1 = i == N ? 0 : w * Mathf.Sin(Mathf.PI * (.14f + .86f * t)); Vector3 fold = -up * .3f; foreach (int f in new[] { 1, -1 }) foreach (int k in new[] { 1, -1 }) { Vector3 nn = (up + s * (k * .28f)) * f, m = up * f; Smooth(a, c, c + (s * k + fold) * w1, a + (s * k + fold) * w0, m, m, nn, nn); } a = c; }
        }
        /// <summary>Enough sides for a circle of this radius to look round from close up. Very low counts are meant as cut stones and stay.</summary>
        static int Sides(int seg, float r) { return seg <= 6 ? seg : Mathf.Max(seg, Mathf.Min(64, Mathf.CeilToInt(24 * Mathf.Sqrt(r / .1f)))); }
        static float Widest(Vector2[] pr) { float r = 0; foreach (var q in pr) r = Mathf.Max(r, q.x); return r; }
        /// <summary>Spins a profile of (radius, height) around Y at p. Smooth around, crisp along the profile.</summary>
        public MB Lathe(Vector3 p, int seg, params Vector2[] pr)
        {
            if (pr.Length > 2 && pr[0].x < 1e-5f && pr[pr.Length - 1].x < 1e-5f && pr[0].y > pr[pr.Length - 1].y) { pr = (Vector2[])pr.Clone(); Array.Reverse(pr); } // a closed shape written from top to bottom would come out inside out
            seg = Sides(seg, Widest(pr)); for (int k = 1; k < pr.Length; k++)
            {
                Vector2 a = pr[k - 1], b = pr[k], d = b - a; if (d.sqrMagnitude < 1e-10f) continue; var nn = new Vector2(d.y, -d.x).normalized;
                for (int s = 0; s < seg; s++)
                {
                    float t0 = s * Mathf.PI * 2 / seg, t1 = (s + 1) * Mathf.PI * 2 / seg; Vector3 d0 = new Vector3(Mathf.Sin(t0), 0, Mathf.Cos(t0)), d1 = new Vector3(Mathf.Sin(t1), 0, Mathf.Cos(t1));
                    Smooth(p + d0 * a.x + Vector3.up * a.y, p + d1 * a.x + Vector3.up * a.y, p + d1 * b.x + Vector3.up * b.y, p + d0 * b.x + Vector3.up * b.y, d0 * nn.x + Vector3.up * nn.y, d1 * nn.x + Vector3.up * nn.y, d1 * nn.x + Vector3.up * nn.y, d0 * nn.x + Vector3.up * nn.y);
                }
            }
            return this;
        }
        /// <summary>Like Lathe, but the profile is drawn as one smooth curve, and it can be oval or only part of the way round (degrees, 180 is the front).</summary>
        public MB Round(Vector3 p, int seg, float sx, float sz, float from, float to, float grow, params Vector2[] pr) { return Curve(p, seg, 3, sx, sz, from, to, grow, pr); }
        /// <summary>A strip lying on a rounded body, a little above it. Its left and right edges, in degrees, change smoothly with height.</summary>
        public MB Band(float sx, float sz, float grow, Func<float, float> from, Func<float, float> to, float y0, float y1, params Vector2[] pr)
        {
            Func<float, float> rad = y => { int i = 0; while (i < pr.Length - 2 && pr[i + 1].y < y) i++; float f = Mathf.InverseLerp(pr[i].y, pr[i + 1].y, y); Vector2 a = pr[Mathf.Max(0, i - 1)], b = pr[i], c = pr[i + 1], d = pr[Mathf.Min(pr.Length - 1, i + 2)]; return .5f * (2 * b.x + (c.x - a.x) * f + (2 * a.x - 5 * b.x + 4 * c.x - d.x) * f * f + (3 * b.x - a.x - 3 * c.x + d.x) * f * f * f); };
            const int R = 22, C = 10; Func<int, int, Vector3> P = (k, j) => { float y = Mathf.Lerp(y0, y1, k / (float)R), a = Mathf.Lerp(from(y), to(y), j / (float)C) * Mathf.Deg2Rad, r = rad(y) + grow; return new Vector3(Mathf.Sin(a) * r * sx, y, Mathf.Cos(a) * r * sz); };
            Func<int, int, Vector3> N = (k, j) => { Vector3 p = P(k, j); float e = (rad(p.y + .006f) - rad(p.y - .006f)) / .012f; return new Vector3(p.x / (sx * sx), 0, p.z / (sz * sz)).normalized + Vector3.down * e; };
            for (int k = 0; k < R; k++) for (int j = 0; j < C; j++) Smooth(P(k, j), P(k, j + 1), P(k + 1, j + 1), P(k + 1, j), N(k, j).normalized, N(k, j + 1).normalized, N(k + 1, j + 1).normalized, N(k + 1, j).normalized); return this;
        }
        /// <summary>Round with a chosen number of steps between two profile points.</summary>
        public MB Curve(Vector3 p, int seg, int Sub, float sx, float sz, float from, float to, float grow, params Vector2[] pr)
        {
            if (pr.Length > 2 && pr[0].x < 1e-5f && pr[pr.Length - 1].x < 1e-5f && pr[0].y > pr[pr.Length - 1].y) { pr = (Vector2[])pr.Clone(); Array.Reverse(pr); } int m = (pr.Length - 1) * Sub + 1; var q = new Vector2[m]; for (int k = 0; k < m; k++) { int i = Mathf.Min(k / Sub, pr.Length - 2); float f = k / (float)Sub - i; Vector2 a = pr[Mathf.Max(0, i - 1)], b = pr[i], c = pr[i + 1], d = pr[Mathf.Min(pr.Length - 1, i + 2)]; q[k] = .5f * (2 * b + (c - a) * f + (2 * a - 5 * b + 4 * c - d) * f * f + (3 * b - a - 3 * c + d) * f * f * f); }
            var nn = new Vector2[m]; for (int k = 0; k < m; k++) { Vector2 d = q[Mathf.Min(m - 1, k + 1)] - q[Mathf.Max(0, k - 1)]; nn[k] = new Vector2(d.y, -d.x).normalized; } seg = Sides(seg, Widest(pr) * Mathf.Max(sx, sz)); int n0 = Mathf.Max(2, Mathf.RoundToInt(seg * (to - from) / 360));
            Func<int, int, Vector3> P = (k, s) => { float a = Mathf.Lerp(from, to, s / (float)n0) * Mathf.Deg2Rad, r = Mathf.Max(0, q[k].x) + grow; return p + new Vector3(Mathf.Sin(a) * r * sx, q[k].y, Mathf.Cos(a) * r * sz); }, N = (k, s) => { float a = Mathf.Lerp(from, to, s / (float)n0) * Mathf.Deg2Rad; return new Vector3(Mathf.Sin(a) * nn[k].x / sx, nn[k].y, Mathf.Cos(a) * nn[k].x / sz).normalized; };
            for (int k = 1; k < m; k++) for (int s = 0; s < n0; s++) Smooth(P(k - 1, s), P(k - 1, s + 1), P(k, s + 1), P(k, s), N(k - 1, s), N(k - 1, s + 1), N(k, s + 1), N(k, s)); return this;
        }
        /// <summary>A slab seen from the side: front is the curved front edge as (z, y) from bottom to top, back is a flat plane.</summary>
        public MB Side(IList<Vector2> front, float back, float x0, float x1)
        {
            int m = front.Count; var nn = new Vector2[m - 1]; for (int k = 1; k < m; k++) { Vector2 d = front[k] - front[k - 1]; nn[k - 1] = new Vector2(-d.y, d.x).normalized; }
            for (int k = 1; k < m; k++)
            {
                Vector2 a = front[k - 1], b = front[k]; foreach (float x in new[] { x0, x1 }) Poly(x == x0 ? Vector3.left : Vector3.right, new Vector3(x, a.y, a.x), new Vector3(x, b.y, b.x), new Vector3(x, b.y, back), new Vector3(x, a.y, back));
                Vector2 e = nn[k - 1], na = k > 1 && Vector2.Dot(e, nn[k - 2]) > .8f ? (e + nn[k - 2]).normalized : e, nb = k < m - 1 && Vector2.Dot(e, nn[k]) > .8f ? (e + nn[k]).normalized : e; Vector3 A = new Vector3(0, na.y, na.x), B = new Vector3(0, nb.y, nb.x); Smooth(new Vector3(x0, a.y, a.x), new Vector3(x1, a.y, a.x), new Vector3(x1, b.y, b.x), new Vector3(x0, b.y, b.x), A, A, B, B);
            }
            Vector2 t = front[m - 1], o = front[0]; Poly(Vector3.forward, new Vector3(x0, o.y, back), new Vector3(x1, o.y, back), new Vector3(x1, t.y, back), new Vector3(x0, t.y, back)); Poly(Vector3.down, new Vector3(x0, o.y, o.x), new Vector3(x1, o.y, o.x), new Vector3(x1, o.y, back), new Vector3(x0, o.y, back)); return Poly(Vector3.up, new Vector3(x0, t.y, t.x), new Vector3(x1, t.y, t.x), new Vector3(x1, t.y, back), new Vector3(x0, t.y, back));
        }
        const int Arc = 8;
        /// <summary>Points of a rounded rectangle in the XY plane.</summary>
        public static List<Vector3> Rounded(Vector3 p, float w, float h, float r) { var o = new List<Vector3>(); r = Mathf.Max(.0004f, Mathf.Min(r, Mathf.Min(w, h) / 2 - .0005f)); for (int c = 0; c < 4; c++) for (int i = 0; i <= Arc; i++) { float a = (c * 90 + i * 90f / Arc) * Mathf.Deg2Rad; o.Add(p + new Vector3((c == 0 || c == 3 ? 1 : -1) * (w / 2 - r) + Mathf.Cos(a) * r, (c < 2 ? 1 : -1) * (h / 2 - r) + Mathf.Sin(a) * r, 0)); } return o; }
        /// <summary>Rounded plate with a softly rolled front edge. p is the middle of its front face, which looks along -Z.</summary>
        public MB Plate(Vector3 p, float w, float h, float r, float depth, float bevel = .008f)
        {
            bevel = Mathf.Min(bevel, Mathf.Min(w, h) * .24f); r = Mathf.Max(r, bevel); var f = Rounded(p, w - bevel * 2, h - bevel * 2, r - bevel); var o = Rounded(p + Vector3.forward * bevel, w, h, r); Poly(Vector3.back, f.ToArray()); Poly(Vector3.forward, Rounded(p + Vector3.forward * (bevel + depth), w, h, r).ToArray()); Vector3 d = Vector3.forward * depth;
            Func<int, Vector3> side = k => { float a = (k / (Arc + 1) * 90 + k % (Arc + 1) * 90f / Arc) * Mathf.Deg2Rad; return new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0); };
            for (int k = 0; k < f.Count; k++) { int j = (k + 1) % f.Count; if ((o[j] - o[k]).sqrMagnitude < 1e-10f) continue; Vector3 a = side(k), b = side(j); Smooth(f[k], f[j], o[j], o[k], Vector3.back, Vector3.back, b, a); Smooth(o[k], o[j], o[j] + d, o[k] + d, a, b, b, a); } return this;
        }
        /// <summary>Brass frame with a row of warm bulbs, the casino sign look.</summary>
        public MB Bulbs(Vector3 p, float w, float h, float r, float gap = .075f, float size = .011f)
        {
            var o = Rounded(p, w, h, r); K = Mat.Neon(Mat.Hex(0xffd9a0), .95f); float left = 0; for (int k = 0; k < o.Count; k++) { Vector3 a = o[k], d = o[(k + 1) % o.Count] - a; float l = d.magnitude; for (; left < l; left += gap) Sphere(a + d * (left / Mathf.Max(l, 1e-5f)), size, 6); left -= l; } return this;
        }
        /// <summary>A dark sign with a brass rim and bulbs all round. p is the middle of the front.</summary>
        public MB Sign(Vector3 p, float w, float h, Color tone, bool bulbs = true)
        {
            K = Mat.Gold; Plate(p + Vector3.forward * .012f, w + .05f, h + .05f, .06f, .05f, .012f); K = new Mat(Color.Lerp(tone * .16f, Mat.Hex(0x0c0a10), .45f), .8f, 0, .1f); Plate(p, w - .02f, h - .02f, .045f, .012f, .003f); if (bulbs) Bulbs(p + Vector3.back * .002f, w + .012f, h + .012f, .05f); return this;
        }
        /// <summary>Upright cylinder with chamfered rims, base at y.</summary>
        public MB Cyl(float x, float y, float z, float r, float h, int seg = 24, float b = .006f) { b = Mathf.Min(b, Mathf.Min(r, h / 2) * .8f); return Lathe(new Vector3(x, y, z), seg, new Vector2(0, 0), new Vector2(r - b, 0), new Vector2(r, b), new Vector2(r, h - b), new Vector2(r - b, h), new Vector2(0, h)); }
        /// <summary>The same path with every sharp corner turned into an arc, so nothing drawn along it can pinch or cut into itself. want is the radius of the bend.</summary>
        public static List<Vector3> Bend(IList<Vector3> path, float want, bool closed = false)
        {
            var p = new List<Vector3>(); foreach (var q in path) if (p.Count == 0 || (q - p[p.Count - 1]).sqrMagnitude > 1e-8f) p.Add(q); if (closed && p.Count > 1 && (p[0] - p[p.Count - 1]).sqrMagnitude < 1e-8f) p.RemoveAt(p.Count - 1);
            int n = p.Count; var o = new List<Vector3>(); if (n < 3) return p;
            for (int k = 0; k < n; k++)
            {
                if (!closed && (k == 0 || k == n - 1)) { o.Add(p[k]); continue; } Vector3 a = p[(k + n - 1) % n] - p[k], b = p[(k + 1) % n] - p[k]; float turn = 180 - Vector3.Angle(a, b); if (turn < 12) { o.Add(p[k]); continue; }
                float t = Mathf.Min(want * Mathf.Tan(Mathf.Min(turn, 170) * .5f * Mathf.Deg2Rad), Mathf.Min(a.magnitude, b.magnitude) * .48f); Vector3 s = p[k] + a.normalized * t, e = p[k] + b.normalized * t, mid = (a.normalized + b.normalized).normalized; float half = (180 - turn) * .5f * Mathf.Deg2Rad; Vector3 c = p[k] + mid * (t / Mathf.Cos(half)); int m = Mathf.Max(2, Mathf.CeilToInt(turn / 8));
                for (int i = 0; i <= m; i++) o.Add(c + Vector3.Slerp(s - c, e - c, i / (float)m));
            }
            return o;
        }
        /// <summary>Bend for a side profile.</summary>
        public static List<Vector2> Bend(IList<Vector2> path, float want) { var l = new List<Vector3>(); foreach (var q in path) l.Add(q); var o = new List<Vector2>(); foreach (var q in Bend(l, want)) o.Add(q); return o; }
        /// <summary>Round tube along a path. Corners are rounded and the ring is carried along the path without twisting.</summary>
        public MB Tube(IList<Vector3> line, float r, bool closed, int seg = 8)
        {
            var path = Bend(line, r * 3.2f, closed); int cnt = path.Count; if (cnt < 2) return this; seg = Mathf.Max(seg, Mathf.Min(20, 6 + Mathf.RoundToInt(r * 200))); var dir = new Vector3[cnt]; var side = new Vector3[cnt];
            for (int k = 0; k < cnt; k++) { Vector3 a = path[closed ? (k + cnt - 1) % cnt : Mathf.Max(0, k - 1)], b = path[closed ? (k + 1) % cnt : Mathf.Min(cnt - 1, k + 1)]; Vector3 i = (path[k] - a).normalized, o = (b - path[k]).normalized; dir[k] = (i + o).normalized; }
            side[0] = Vector3.Cross(Mathf.Abs(dir[0].y) > .9f ? Vector3.right : Vector3.up, dir[0]).normalized; for (int k = 1; k < cnt; k++) side[k] = Vector3.ProjectOnPlane(Quaternion.FromToRotation(dir[k - 1], dir[k]) * side[k - 1], dir[k]).normalized;
            float twist = closed ? Vector3.SignedAngle(Vector3.ProjectOnPlane(Quaternion.FromToRotation(dir[cnt - 1], dir[0]) * side[cnt - 1], dir[0]), side[0], dir[0]) : 0; var ring = new Vector3[cnt][]; var nr = new Vector3[cnt][];
            for (int k = 0; k < cnt; k++) { Vector3 s = Quaternion.AngleAxis(twist * k / cnt, dir[k]) * side[k], u = Vector3.Cross(dir[k], s); ring[k] = new Vector3[seg]; nr[k] = new Vector3[seg]; for (int j = 0; j < seg; j++) { float a = j * Mathf.PI * 2 / seg; nr[k][j] = s * Mathf.Cos(a) + u * Mathf.Sin(a); ring[k][j] = path[k] + nr[k][j] * r; } }
            for (int k = 0; k < (closed ? cnt : cnt - 1); k++) for (int j = 0; j < seg; j++) { int k2 = (k + 1) % cnt, j2 = (j + 1) % seg; Smooth(ring[k][j], ring[k][j2], ring[k2][j2], ring[k2][j], nr[k][j], nr[k][j2], nr[k2][j2], nr[k2][j]); }
            if (!closed) { Poly(-dir[0], ring[0]); Poly(dir[cnt - 1], ring[cnt - 1]); }
            return this;
        }
        /// <summary>A finger: a tube with a round tip and always the same number of points for the same path length, so one pose can be blended into another. side0 is a direction across it at the root.</summary>
        public MB Finger(Vector3[] p, float r0, float r1, Vector3 side0, int seg = 10)
        {
            int m = p.Length, all = m + 3; var ring = new Vector3[all][]; var nr = new Vector3[all][]; Vector3 s = side0, last = Vector3.zero;
            for (int k = 0; k < all; k++)
            {
                int q = Mathf.Min(k, m - 1); Vector3 d = (p[Mathf.Min(m - 1, q + 1)] - p[Mathf.Max(0, q - 1)]).normalized; if (k > 0 && k < m) s = Quaternion.FromToRotation(last, d) * s; last = d; s = Vector3.ProjectOnPlane(s, d).normalized; Vector3 u = Vector3.Cross(d, s); float r = Mathf.Lerp(r0, r1, q / (m - 1f)), a = k < m ? 0 : (k - m + 1) * 30 * Mathf.Deg2Rad, w = r * Mathf.Max(.002f, Mathf.Cos(a)); ring[k] = new Vector3[seg]; nr[k] = new Vector3[seg];
                for (int j = 0; j < seg; j++) { float b = j * Mathf.PI * 2 / seg; Vector3 o = s * Mathf.Cos(b) + u * Mathf.Sin(b); nr[k][j] = o * Mathf.Cos(a) + d * Mathf.Sin(a); ring[k][j] = p[q] + d * (r * Mathf.Sin(a)) + o * w; }
            }
            for (int k = 0; k < all - 1; k++) for (int j = 0; j < seg; j++) { int j2 = (j + 1) % seg; Smooth(ring[k][j], ring[k][j2], ring[k + 1][j2], ring[k + 1][j], nr[k][j], nr[k][j2], nr[k + 1][j2], nr[k + 1][j]); }
            return this;
        }
        /// <summary>A thin cloth, visible from both sides. f gives a point for u and v from 0 to 1.</summary>
        public MB Sheet(Func<float, float, Vector3> f, int nu, int nv, float thick)
        {
            Func<int, int, Vector3> N = (i, j) => { float u = i / (float)nu, w = j / (float)nv, e = .01f; Vector3 q = Vector3.Cross(f(u + e, w) - f(u - e, w), f(u, w + e) - f(u, w - e)); return q.sqrMagnitude < 1e-16f ? Vector3.up : (q * 1e6f).normalized; };
            for (int side = -1; side <= 1; side += 2) { float g = side; Func<int, int, Vector3> P = (i, j) => f(i / (float)nu, j / (float)nv) + N(i, j) * (g * thick / 2); for (int i = 0; i < nu; i++) for (int j = 0; j < nv; j++) Smooth(P(i, j), P(i + 1, j), P(i + 1, j + 1), P(i, j + 1), N(i, j) * g, N(i + 1, j) * g, N(i + 1, j + 1) * g, N(i, j + 1) * g); } return this;
        }
        public int Count { get { return v.Count; } }
        /// <summary>How far this mesh's points lie from another one built the same way.</summary>
        public void Diff(MB from, out Vector3[] dv, out Vector3[] dn) { if (from.v.Count != v.Count) throw new InvalidOperationException("hand shapes differ in points"); dv = new Vector3[v.Count]; dn = new Vector3[v.Count]; for (int i = 0; i < dv.Length; i++) { dv[i] = v[i] - from.v[i]; dn[i] = n[i] - from.n[i]; } }
        public MB Rod(Vector3 a, Vector3 b, float r, int seg = 8) { return Tube(new[] { a, b }, r, false, seg); }
        public MB Sphere(Vector3 p, float r, int seg = 14)
        {
            seg = Mathf.Max(seg, r > .03f ? 18 : seg);             int h = seg / 2; Func<int, int, Vector3> d = (i, j) => { float a = i * Mathf.PI / h, b = j * Mathf.PI * 2 / seg; return new Vector3(Mathf.Sin(a) * Mathf.Sin(b), Mathf.Cos(a), Mathf.Sin(a) * Mathf.Cos(b)); };
            for (int i = 0; i < h; i++) for (int j = 0; j < seg; j++) { Vector3 a = d(i, j), b = d(i, j + 1), e = d(i + 1, j + 1), f = d(i + 1, j); Smooth(p + a * r, p + b * r, p + e * r, p + f * r, a, b, e, f); }
            return this;
        }
        /// <summary>Convex outline in XZ extruded from y0 to y1.</summary>
        public MB Prism(IList<Vector2> o, float y0, float y1, bool smooth = false)
        {
            int m = o.Count; var top = new Vector3[m]; var bot = new Vector3[m]; Vector2 mid = Vector2.zero; foreach (var q in o) mid += q / m;
            for (int k = 0; k < m; k++) { top[k] = new Vector3(o[k].x, y1, o[k].y); bot[k] = new Vector3(o[k].x, y0, o[k].y); }
            Poly(Vector3.up, top); Poly(Vector3.down, bot);
            var face = new Vector3[m]; for (int k = 0; k < m; k++) { Vector2 e = o[(k + 1) % m] - o[k]; var nn = new Vector2(e.y, -e.x).normalized; if (Vector2.Dot(nn, (o[k] + o[(k + 1) % m]) / 2 - mid) < 0) nn = -nn; face[k] = new Vector3(nn.x, 0, nn.y); }
            for (int k = 0; k < m; k++) { int j = (k + 1) % m; if (face[k] == Vector3.zero) continue; Vector3 pf = face[(k + m - 1) % m], nf = face[j], a = Vector3.Dot(pf, face[k]) > .7f ? pf + face[k] : face[k], b = Vector3.Dot(nf, face[k]) > .7f ? nf + face[k] : face[k]; Smooth(bot[k], bot[j], top[j], top[k], a.normalized, b.normalized, b.normalized, a.normalized); }
            return this;
        }
        /// <summary>A Beat Saber note: chamfered cube with a glowing arrow on the -Z side.</summary>
        public MB Note(Vector3 p, float s, Color col, float spin = 0)
        {
            K = new Mat(col * .55f, .85f, .2f, .06f); Box(p, Vector3.one * s, s * .13f); K = Mat.NeonW; float h = s / 2; Vector3 o = p + Vector3.back * (h + .001f * s); Quaternion q = Quaternion.Euler(0, 0, spin);
            return Poly(Vector3.back, o + q * new Vector3(-h * .62f, h * .62f), o + q * new Vector3(h * .62f, h * .62f), o + q * new Vector3(0, h * .02f));
        }
        /// <summary>A lit saber from handle to tip.</summary>
        public MB Saber(Vector3 a, Vector3 b, Color col, float r)
        {
            Vector3 d = (b - a).normalized; float l = (b - a).magnitude; K = Mat.Black; Rod(a, a + d * l * .2f, r * 1.6f, 10); K = Mat.Chrome; Rod(a + d * l * .185f, a + d * l * .205f, r * 1.9f, 10); K = Mat.Neon(Color.Lerp(col, Color.white, .25f)); return Rod(a + d * l * .205f, b, r, 10);
        }
        public Mesh Build(string name = "bgc")
        {
            var m = new Mesh { name = name, indexFormat = v.Count > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16 };
            m.SetVertices(v); m.SetNormals(n); m.SetColors(c); m.SetUVs(0, t); m.SetUVs(1, g); m.SetTriangles(tr, 0); if (bw.Count == v.Count && v.Count > 0) m.boneWeights = bw.ToArray(); m.RecalculateBounds(); return m;
        }
        public GameObject Go(Transform parent, string name = "mesh", Material mat = null) { return Kit.Go(parent, name, Build(name), mat ?? Kit.Solid); }
    }

    /// <summary>Shared materials, assets and object helpers.</summary>
    public static class Kit
    {
        /// <summary>Raw shader inputs are not converted by Unity, so do it here when the game renders in linear space.</summary>
        public static Color Lin(Color c) { return QualitySettings.activeColorSpace == ColorSpace.Linear ? c.linear : c; }
        public static Material Solid, Glow, Shadow; public static TMP_FontAsset Font; public static Material FontMaterial; public static int Layer;
        static readonly Dictionary<string, Texture2D> tex = new Dictionary<string, Texture2D>(); static readonly Dictionary<string, AudioClip> snd = new Dictionary<string, AudioClip>(); static readonly Dictionary<string, Material> mats = new Dictionary<string, Material>();
        static Shader lit { get { return Lit; } set { Lit = value; } } static readonly List<UnityEngine.Object> owned = new List<UnityEngine.Object>(); public static Shader Fade, Lit, Depth, Trip; public static Cubemap Env;

        public static void Load(IEnumerable<UnityEngine.Object> assets)
        {
            Shader soft = null; mats.Clear(); tex.Clear(); snd.Clear();
            foreach (var a in assets)
            {
                if (a is Texture2D) tex[a.name] = (Texture2D)a; else if (a is AudioClip) snd[a.name] = (AudioClip)a; else if (a is Cubemap) Env = (Cubemap)a;
                else if (a is Shader) { if (a.name == "BGC/Lit") lit = (Shader)a; else if (a.name == "BGC/Soft") soft = (Shader)a; else if (a.name == "BGC/Fade") Fade = (Shader)a; else if (a.name == "BGC/Depth") Depth = (Shader)a; else if (a.name == "BGC/Trip") Trip = (Shader)a; }
            }
            if (lit == null || soft == null || Fade == null) throw new InvalidOperationException("casino assets are incomplete");
            Solid = new Material(lit) { name = "BGC Solid" }; Glow = new Material(soft) { name = "BGC Glow" }; Shadow = new Material(soft) { name = "BGC Shadow", renderQueue = 2990 }; Shadow.SetFloat("_Dst", 10); Shadow.SetColor("_Color", new Color(0, 0, 0, 1));
            foreach (var m in new[] { Solid, Glow, Shadow }) m.hideFlags = HideFlags.DontUnloadUnusedAsset;
            if (Env != null) Shader.SetGlobalTexture("_BGC_Env", Env);
        }
        public static void AddSound(string n, AudioClip c) { snd[n] = c; }
        public static AudioClip Sound(string n) { AudioClip c; return snd.TryGetValue(n, out c) ? c : null; }
        public static Material Textured(string n)
        {
            Material m; if (mats.TryGetValue(n, out m) && m != null) return m;
            Texture2D t; if (!tex.TryGetValue(n, out t)) throw new InvalidOperationException("missing texture " + n);
            m = new Material(lit) { name = "BGC " + n, mainTexture = t, hideFlags = HideFlags.DontUnloadUnusedAsset }; Texture2D bump; if (tex.TryGetValue(n + "_n", out bump)) { m.SetTexture("_Bump", bump); m.EnableKeyword("BGC_CARPET"); } return mats[n] = m;
        }
        public static GameObject Node(Transform parent, string name, Vector3 pos = default(Vector3), Quaternion? rot = null) { var g = new GameObject(name) { layer = Layer }; g.transform.SetParent(parent, false); g.transform.localPosition = pos; g.transform.localRotation = rot ?? Quaternion.identity; return g; }
        public static GameObject Go(Transform parent, string name, Mesh m, Material mat)
        {
            var g = Node(parent, name); g.AddComponent<MeshFilter>().sharedMesh = m; var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = mat; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false;
            r.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off; r.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off; return g;
        }
        /// <summary>World-space text facing -Z. h is the letter height in metres.</summary>
        public static TextMeshPro Text(Transform parent, string s, Vector3 pos, float h, Color col, float width = 1, TextAlignmentOptions al = TextAlignmentOptions.Center, Quaternion? rot = null)
        {
            var g = Node(null, "text"); var t = g.AddComponent<TextMeshPro>(); // must be active while the font is assigned, so attach to the parent last
            if (Font != null) t.font = Font; if (FontMaterial != null) t.fontSharedMaterial = FontMaterial;
            t.rectTransform.sizeDelta = new Vector2(width, h * 8); float cap = t.font != null && t.font.faceInfo.pointSize > 0 ? t.font.faceInfo.capLine / t.font.faceInfo.pointSize : .7f; t.fontSize = t.fontSizeMax = h * 10.8f / Mathf.Clamp(cap, .4f, .9f); t.fontSizeMin = t.fontSize * .35f; t.enableAutoSizing = true; // same letter height in any font, shrinking only if too wide
            t.alignment = al; t.color = col; t.enableWordWrapping = false; t.richText = true; t.text = s; t.raycastTarget = false; g.transform.SetParent(parent, false); g.transform.localPosition = pos; g.transform.localRotation = rot ?? Quaternion.identity; return t;
        }
        public static void Pool(Transform parent, Vector3 pos, float w, float d, Material mat, Color c)
        {
            var b = new MB { K = new Mat(c, 0, 0, c.a) }; b.At(pos.x, pos.y, pos.z, 90).Face(0, 0, 0, w, d); b.Go(parent, "pool", mat);
        }
        public static BoxCollider Solidify(Transform t, Vector3 c, Vector3 s) { var b = t.gameObject.AddComponent<BoxCollider>(); b.center = c; b.size = s; return b; }
        public static readonly MaterialPropertyBlock Block = new MaterialPropertyBlock();
        public static void Tint(Renderer r, Color c, float glow) { Block.Clear(); Block.SetColor("_Color", c); Block.SetFloat("_Glow", glow); r.SetPropertyBlock(Block); }
        public static float Ease(float x) { x = Mathf.Clamp01(x); return x * x * (3 - 2 * x); }
        /// <summary>A number the way signs and boards show it: every digit below a million, then short, like 2.5B. Rounded down, so it never shows more than there is.</summary>
        public static string N(System.Numerics.BigInteger v) { return Logic.Short.N(v); }
        public static string Full(long v) { return v.ToString("N0", System.Globalization.CultureInfo.InvariantCulture); }
    }

    public static class Lights
    {
        static readonly Vector4[] P = new Vector4[16], C = new Vector4[16]; static int n;
        public static void Begin() { n = 0; for (int i = 0; i < 16; i++) { P[i] = new Vector4(0, -999, 0, 1); C[i] = Vector4.zero; } }
        public static void Add(Vector3 world, float range, Color c, float power) { if (n < 16) { c = Kit.Lin(c); P[n] = new Vector4(world.x, world.y, world.z, 1 / (range * range)); C[n++] = new Vector4(c.r, c.g, c.b) * power; } }
        /// <summary>The lights in casino space, and how far one reaches.</summary>
        public static readonly Vector4[] Local = new Vector4[16]; public static float Range(int i) { return 1 / Mathf.Sqrt(P[i].w); }
        static readonly Vector4[] cones = new Vector4[20]; static int coneN;
        /// <summary>Lamps that throw a visible beam: where the shade ends, and how wide it is there.</summary>
        public static void Beams(IList<Vector4> lamps) { coneN = Mathf.Min(20, lamps.Count); for (int i = 0; i < 20; i++) cones[i] = i < coneN ? lamps[i] : new Vector4(0, -999, 0, 0); Shader.SetGlobalVectorArray("_BGC_Lamp", cones); Shader.SetGlobalFloat("_BGC_Lamps", coneN); }
        static readonly Vector4[] T = new Vector4[16];
        /// <summary>Adds a glow of one colour to every light. k 0 puts the room back.</summary>
        public static void Boost(Color c, float k) { c = Kit.Lin(c); for (int i = 0; i < 16; i++) { float m = Mathf.Max(C[i].x, C[i].y, C[i].z) * k; T[i] = C[i] + new Vector4(c.r, c.g, c.b) * m; } Shader.SetGlobalVectorArray("_BGC_LCol", T); }
        /// <summary>Shifts every light toward a moving rainbow. k is how much, 0 puts the room back.</summary>
        public static void Tint(float turn, float k) { for (int i = 0; i < 16; i++) { float m = Mathf.Max(C[i].x, C[i].y, C[i].z); Color c = Color.HSVToRGB(Mathf.Repeat(turn + i * .13f, 1), .75f, 1); T[i] = Vector4.Lerp(C[i], new Vector4(c.r, c.g, c.b) * m, k); } Shader.SetGlobalVectorArray("_BGC_LCol", T); }
        public static void End(Color sky, Color ground, Transform box, Vector3 min, Vector3 max, Vector3 probe)
        {
            Shader.SetGlobalVectorArray("_BGC_LPos", P); Shader.SetGlobalVectorArray("_BGC_LCol", C); Shader.SetGlobalVector("_BGC_Sky", Kit.Lin(sky)); Shader.SetGlobalVector("_BGC_Ground", Kit.Lin(ground));
            Shader.SetGlobalMatrix("_BGC_W2C", box.worldToLocalMatrix); for (int i = 0; i < 16; i++) Local[i] = P[i].y < -900 ? new Vector4(0, -999, 0, 0) : (Vector4)box.InverseTransformPoint(P[i]); Shader.SetGlobalVectorArray("_BGC_LHall", Local); Shader.SetGlobalVector("_BGC_BoxMin", min); Shader.SetGlobalVector("_BGC_BoxMax", max); Shader.SetGlobalVector("_BGC_BoxPos", probe);
        }
    }
}
