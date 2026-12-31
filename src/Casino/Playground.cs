using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;

namespace BeatGamesCasino
{
    /// <summary>
    /// A big Beat Saber forest far below the casino, for people who move with their arms: giant trees with leaves to stand on, rope bridges, a tree house, mushrooms
    /// that throw you, hollow logs, walls to jump between and cliffs made of bars. Like the note pit it is built on the first visit and switched off whenever you are
    /// not in it. The layout comes from a fixed seed, so it is the same for everybody.
    /// </summary>
    public class Playground : MonoBehaviour
    {
        public const float Y = -60, Z = 16, HX = 30, HZ = 30, H = 22; public const int Event = 252; public static readonly Vector3 Start = new Vector3(0, 0, Z + HZ - 3.2f), Gate = new Vector3(9.65f, 0, .36f);
        /// <summary>One room of Monke Land. They stand far apart in a row, and only the one you are in exists for the eye.</summary>
        public class Zone { public string Name; public Vector3 Mid, Start; public float HX, HZ, H; public Vector3 Clamp(Vector3 to) { to.x = Mathf.Clamp(to.x, Mid.x - HX + .3f, Mid.x + HX - .3f); to.z = Mathf.Clamp(to.z, Mid.z - HZ + .3f, Mid.z + HZ - .3f); return to; } }
        public const int Forest = 0, Canyon = 1, Cave = 2, Club = 3, Run = 4; /// <summary>What each room sounds like. The club has its song.</summary>
        public static readonly string[] Loops = { "ambience_forest", "ambience_wind", "ambience_cave", "", "ambience_wind" };
        public static readonly Zone[] Zones = {
            new Zone { Name = "FOREST", Mid = new Vector3(0, Y, Z), Start = new Vector3(0, 0, HZ - 3.2f), HX = HX, HZ = HZ, H = H }, new Zone { Name = "BLOQ CANYON", Mid = new Vector3(0, Y, 116), Start = new Vector3(0, 0, 29), HX = 24, HZ = 34, H = 30 }, new Zone { Name = "CRYSTAL CAVE", Mid = new Vector3(0, Y, 216), Start = new Vector3(0, 0, 16), HX = 31, HZ = 31, H = 18 },
            new Zone { Name = "CLUB 25F", Mid = new Vector3(0, Y, 296), Start = new Vector3(0, 0, 11), HX = 12, HZ = 15, H = 8.5f }, new Zone { Name = "BOMB RUN", Mid = new Vector3(0, Y, 376), Start = new Vector3(0, 17, 11.4f), HX = 21, HZ = 21, H = 27 } };
        public static int ZoneOf(Vector3 hall) { int best = 0; for (int i = 1; i < Zones.Length; i++) if (Mathf.Abs(hall.z - Zones[i].Mid.z) < Mathf.Abs(hall.z - Zones[best].Mid.z)) best = i; return best; }
        /// <summary>A way into another room. To is -1 for the casino.</summary>
        public class Way { public Vector3 P; public float Yaw; public int To; } public readonly List<Way> Ways = new List<Way>();
        /// <summary>Spots with buttons: the laser works there, and so does a touch.</summary>
        public readonly List<Vector3> Desks = new List<Vector3>();
        /// <summary>Columns of rising air: x and z, radius, height.</summary>
        public readonly List<Vector4> Lifts = new List<Vector4>();
        public int Index { get; private set; } protected Zone Me { get { return Zones[Index]; } }
        /// <summary>Every frame while you are in this room. h is your head, seen from the room's middle.</summary>
        public virtual void Tick(Vector3 h, float dt) { }
        /// <summary>You came in.</summary>
        public virtual void Came() { }
        public virtual void Lamps(Action<float, float, float, float, int, float> a) { }
        public virtual bool Tag { get { return true; } }
        protected Casino c; protected readonly List<TextMeshPro> boards = new List<TextMeshPro>(); /// <summary>Tops of the mushrooms.</summary>
        public readonly List<Vector3> Pads = new List<Vector3>(); protected readonly System.Random rnd = new System.Random(11); readonly List<Mesh> made = new List<Mesh>(); readonly List<Vector4> taken = new List<Vector4>();
        class Tree { public Vector3 P; public float Tall, R; public readonly List<Vector2> Decks = new List<Vector2>(); /* height and radius */ public float At(float y) { return R * (Mathf.Lerp(1, .7f, y / Tall) + .8f * Mathf.Exp(-Mathf.Max(0, y) * 2.6f / R)); } }
        static readonly float[,] Plan = { { 0, -2, 17.6f, 1.3f }, { -12, 12, 15, .72f }, { 11, 13, 15.5f, .75f }, { -21, 4, 16, .8f }, { 20.5f, 3, 15.5f, .8f }, { -11.5f, -1, 16.5f, .8f }, { 10.8f, -5, 16, .8f }, { -20, -13, 15.5f, .75f }, { -8, -15, 16.5f, .8f }, { 7.5f, -16.5f, 15.5f, .76f }, { 20, -14, 16.5f, .8f }, { -22, 20, 13.5f, .66f }, { 22, 21, 13.5f, .66f } }; readonly List<Tree> trees = new List<Tree>();
        Mesh[] leaf, crown, cap;

        public static Playground Make(Casino c, int zone = 0) { var g = Kit.Node(c.Hall, "playground", Zones[zone].Mid); var p = (Playground)g.AddComponent(zone == Canyon ? typeof(Canyon) : zone == Cave ? typeof(Cave) : zone == Club ? typeof(Club) : zone == Run ? typeof(BombRun) : typeof(Playground)); p.c = c; p.Index = zone; return p; }
        /// <summary>Builds it piece by piece, so the frames in between stay short.</summary>
        public virtual IEnumerable<Action> Steps()
        {
            for (int i = 0; i < Plan.GetLength(0); i++) trees.Add(new Tree { P = new Vector3(Plan[i, 0], 0, Plan[i, 1]), Tall = Plan[i, 2], R = Plan[i, 3] }); trees[0].Decks.Add(new Vector2(6, 3.9f)); trees[0].Decks.Add(new Vector2(12, 3)); trees[5].Decks.Add(new Vector2(6.4f, 2.1f)); trees[6].Decks.Add(new Vector2(6.4f, 2.1f)); trees[1].Decks.Add(new Vector2(7.2f, 2.1f)); trees[4].Decks.Add(new Vector2(8, 2.1f));
            yield return Parts; yield return Shell; for (int s = 0; s < 4; s++) { int k = s; yield return () => Cliff(k); } yield return Ground; yield return Bridges; yield return Notes; yield return Walls; yield return Logs; yield return Mushrooms; foreach (var t in trees) { var q = t; yield return () => Grow(q); } yield return Grass; yield return Signs;
        }
        public void Board(string s) { foreach (var t in boards) if (t.text != s) t.text = s; }
        protected virtual void OnDestroy() { foreach (var m in made) if (m != null) Destroy(m); }

        // ---- building blocks: what you see and what you can hold are always the same shape
        protected float Rnd(float a, float b) { return a + (b - a) * (float)rnd.NextDouble(); }
        static Color Leafy(int side) { return Color.Lerp(side == 0 ? Mat.Red : Mat.Blue, Mat.Hex(0x23806a), .3f); }
        protected static readonly Mat Bark = new Mat(Mat.Hex(0x4a3152), .3f).As(1), Plank = new Mat(Mat.Hex(0x7a4a30), .4f).As(1);
        protected GameObject Fin(MB b, string name) { var m = b.Build(name); made.Add(m); return Kit.Go(transform, name, m, Kit.Solid); }
        protected Mesh Keep(MB b, string name) { var m = b.Build(name); made.Add(m); return m; }
        protected GameObject Put(Mesh m, string name, Vector3 at, Quaternion turn, float size) { var g = Kit.Go(transform, name, m, Kit.Solid); g.transform.localPosition = at; g.transform.localRotation = turn; g.transform.localScale = Vector3.one * size; return g; }
        protected static void Hold(GameObject g) { g.AddComponent<MeshCollider>().sharedMesh = g.GetComponent<MeshFilter>().sharedMesh; }
        protected void Solid(Vector3 mid, Vector3 size, Quaternion? turn = null) { Kit.Node(transform, "solid", mid, turn).AddComponent<BoxCollider>().size = size; }
        protected void Bar(Vector3 a, Vector3 b, float r) { var k = Kit.Node(transform, "bar", (a + b) / 2, Quaternion.FromToRotation(Vector3.up, b - a)).AddComponent<CapsuleCollider>(); k.radius = r; k.height = (b - a).magnitude + r * 2; }
        /// <summary>Something is here, so no branch may grow into it.</summary>
        protected void Take(Vector3 p, float r) { taken.Add(new Vector4(p.x, p.y, p.z, r)); }
        bool Free(Vector3 p, float r) { if (Mathf.Abs(p.x) > HX - 3 || Mathf.Abs(p.z) > HZ - 3) return false; foreach (var t in taken) if ((p - (Vector3)t).sqrMagnitude < (r + t.w) * (r + t.w)) return false; return true; }
        protected static Vector3 Dir(float deg) { float a = deg * Mathf.Deg2Rad; return new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)); }
        protected static Vector3[] Circle(Vector3 p, float r, int n = 48) { var o = new Vector3[n]; for (int i = 0; i < n; i++) o[i] = p + Dir(i * 360f / n) * r; return o; }
        /// <summary>A smooth line through some points.</summary>
        protected static Vector3[] Line(int n, params Vector3[] p)
        {
            var o = new Vector3[n]; for (int k = 0; k < n; k++) { float t = k / (n - 1f) * (p.Length - 1); int i = Mathf.Min((int)t, p.Length - 2); float f = t - i; Vector3 b = p[i], q = p[i + 1], a = i > 0 ? p[i - 1] : b * 2 - q, d = i + 2 < p.Length ? p[i + 2] : q * 2 - b; o[k] = .5f * (2 * b + (q - a) * f + (2 * a - 5 * b + 4 * q - d) * f * f + (3 * b - a - 3 * q + d) * f * f * f); } return o;
        }
        protected void Note(MB b, Vector3 p, float s, Color col, float yaw, float spin = 0) { b.At(p.x, p.y, p.z, 0, yaw); b.Note(Vector3.zero, s, col, spin); b.Origin(); Solid(p, Vector3.one * s, Quaternion.Euler(0, yaw, 0)); Take(p, s * .87f); }
        /// <summary>A Beat Saber wall: dark coloured block with glowing edges.</summary>
        void Wall(MB b, Vector3 p, Vector3 s, float yaw, Color col)
        {
            b.At(p.x, p.y, p.z, 0, yaw); b.K = new Mat(col * .34f, .85f, 0, .1f); b.Box(Vector3.zero, s, .02f); b.K = Mat.Neon(col); Vector3 h = s / 2; b.Tube(new[] { new Vector3(-h.x, h.y, -h.z), new Vector3(h.x, h.y, -h.z), new Vector3(h.x, h.y, h.z), new Vector3(-h.x, h.y, h.z) }, .025f, true, 6);
            foreach (int x in new[] { -1, 1 }) foreach (int z in new[] { -1, 1 }) b.Rod(new Vector3(x * h.x, -h.y, z * h.z), new Vector3(x * h.x, h.y - .03f, z * h.z), .025f, 6); b.Origin(); Solid(p, s, Quaternion.Euler(0, yaw, 0)); for (float y = .6f; y < s.y; y += 1.4f) foreach (float z in new[] { -.35f, 0, .35f }) Take(new Vector3(p.x, y, p.z) + Dir(yaw) * (z * s.z), .9f);
        }

        /// <summary>The shapes that are used many times: a leaf to stand on, a tree crown and a mushroom cap, in both colours.</summary>
        void Parts()
        {
            leaf = new Mesh[2]; crown = new Mesh[2]; cap = new Mesh[2]; for (int s = 0; s < 2; s++)
            {
                Color col = Leafy(s), raw = s == 0 ? Mat.Red : Mat.Blue; var b = new MB { K = new Mat(col * .5f, .5f, 0, .05f) }; b.Curve(Vector3.zero, 48, 2, 1, 1, 0, 360, 0, new Vector2(0, -.15f), new Vector2(.5f, -.13f), new Vector2(.88f, -.05f), new Vector2(1, .03f), new Vector2(.93f, .1f), new Vector2(.6f, .125f), new Vector2(0, .13f)); b.K = Mat.Neon(raw); b.Tube(Circle(Vector3.up * .117f, .8f), .013f, true, 8); b.K = Mat.NeonW; b.Poly(Vector3.up, new Vector3(-.3f, .137f, .24f), new Vector3(.3f, .137f, .24f), new Vector3(0, .137f, -.08f)); leaf[s] = Keep(b, "leaf");
                // a crown: a few round clumps, with small leaves sticking out all over
                b = new MB(); var r = new System.Random(5 + s); var clumps = new List<Vector4> { new Vector4(0, .15f, 0, 1.35f), new Vector4(.1f, 1.05f, -.05f, 1.0f) }; for (int i = 0; i < 5; i++) { Vector3 d = Dir(i * 72 + s * 30) * 1.35f; clumps.Add(new Vector4(d.x, i % 2 * .25f - .15f, d.z, .95f + i % 3 * .1f)); }
                for (int i = 0; i < clumps.Count; i++) { Vector3 o = clumps[i]; float R = clumps[i].w; b.K = new Mat(col * (.3f + .06f * (i % 3)), .25f); b.Sphere(o, R, 22); for (int k = 0; k < 84; k++) { float y = 1 - 2 * (k + .5f) / 84, a = k * 2.39996f, q = Mathf.Sqrt(1 - y * y); var n = new Vector3(Mathf.Cos(a) * q, y, Mathf.Sin(a) * q); Vector3 at = o + n * (R * .97f); bool deep = false; for (int j = 0; j < clumps.Count; j++) deep |= j != i && (at - (Vector3)clumps[j]).magnitude < clumps[j].w; if (deep) continue; Vector3 side = Vector3.Cross(n, Mathf.Abs(n.y) > .8f ? Vector3.right : Vector3.up).normalized, dir = (n * .55f + Quaternion.AngleAxis((float)r.NextDouble() * 360, n) * side * .8f).normalized; b.K = new Mat(col * (.42f + .3f * (float)r.NextDouble()), .4f); b.Blade(at, dir, n, .42f + .2f * (float)r.NextDouble(), .125f); } } crown[s] = Keep(b, "crown");
                b = new MB { K = new Mat(raw * .62f, .7f, 0, .08f) }; b.Round(Vector3.zero, 48, 1, 1, 0, 360, 0, new Vector2(0, .02f), new Vector2(.5f, 0), new Vector2(.9f, -.08f), new Vector2(1, 0), new Vector2(.93f, .2f), new Vector2(.7f, .42f), new Vector2(.38f, .56f), new Vector2(0, .6f)); b.K = Mat.NeonW; for (int i = 0; i < 7; i++) b.Sphere(Dir(i * 51.4f) * .93f + Vector3.up * .2f, .065f, 16); for (int i = 0; i < 5; i++) b.Sphere(Dir(i * 72 + 20) * .7f + Vector3.up * .42f, .085f, 16); b.Sphere(Vector3.up * .57f, .1f, 16); cap[s] = Keep(b, "mushroom cap");
            }
        }
        void Shell()
        {
            const float X = HX, D = HZ; var b = new MB { K = new Mat(Mat.Hex(0x1a4238), .15f) }; for (int i = 0; i < 6; i++) for (int k = 0; k < 6; k++) { float x = -X + i * 10, z = -D + k * 10; b.Poly(Vector3.up, new Vector3(x, 0, z), new Vector3(x + 10, 0, z), new Vector3(x + 10, 0, z + 10), new Vector3(x, 0, z + 10)); } b.K = new Mat(Mat.Hex(0x0a0a1c), .1f, 0, .12f); b.Poly(Vector3.down, new Vector3(-X, H, -D), new Vector3(X, H, -D), new Vector3(X, H, D), new Vector3(-X, H, D)); foreach (int s in new[] { -1, 1 }) { b.Poly(Vector3.right * -s, new Vector3(s * X, 0, -D), new Vector3(s * X, 0, D), new Vector3(s * X, H, D), new Vector3(s * X, H, -D)); b.Poly(Vector3.forward * -s, new Vector3(-X, 0, s * D), new Vector3(X, 0, s * D), new Vector3(X, H, s * D), new Vector3(-X, H, s * D)); }
            // stars, a moon, and lasers over the tree tops
            for (int i = 0; i < 240; i++) { float x = Rnd(-X + 1, X - 1), z = Rnd(-D + 1, D - 1), s = Rnd(.02f, .065f); b.K = Mat.Neon(i % 9 == 0 ? Mat.Red : i % 7 == 0 ? Mat.Blue : Color.white, Rnd(.5f, 1)); b.Poly(Vector3.down, new Vector3(x - s, H - .02f, z), new Vector3(x, H - .02f, z + s), new Vector3(x + s, H - .02f, z), new Vector3(x, H - .02f, z - s)); }
            b.K = Mat.Neon(Mat.Hex(0xfff0dc), .85f); b.Poly(Vector3.down, Circle(new Vector3(15, H - .03f, -9), 2.1f)); b.K = Mat.Neon(Mat.Hex(0xb9a7ff), .8f); b.Tube(Circle(new Vector3(15, H - .06f, -9), 2.7f), .04f, true, 8); foreach (int s in new[] { -1, 1 }) for (int i = 0; i < 4; i++) { b.K = Mat.Neon(s < 0 ? Mat.Red : Mat.Blue, .9f); b.Rod(new Vector3(s * (X - .1f), 13.5f, -21 + i * 13), new Vector3(s * 4, H - .1f, -25 + i * 13), .035f, 8); }
            // the runway from the gate into the forest
            b.K = Mat.Black; b.Box(0, .004f, 17, 2.2f, .012f, 21, .003f); foreach (int s in new[] { -1, 1 }) { b.K = Mat.Neon(s < 0 ? Mat.Red : Mat.Blue); b.Box(s * 1.1f, .012f, 17, .035f, .016f, 21, .003f); } b.K = Mat.Neon(Color.white, .8f); for (int i = 0; i < 6; i++) b.Poly(Vector3.up, new Vector3(-.28f, .0115f, 25 - i * 3), new Vector3(.28f, .0115f, 25 - i * 3), new Vector3(0, .0115f, 24.65f - i * 3)); Fin(b, "shell");
            Solid(new Vector3(0, -.5f, 0), new Vector3(X * 2 + 2, 1, D * 2 + 2)); Solid(new Vector3(0, H + .5f, 0), new Vector3(X * 2 + 2, 1, D * 2 + 2)); foreach (int s in new[] { -1, 1 }) { Solid(new Vector3(s * (X + .5f), H / 2, 0), new Vector3(1, H + 2, D * 2 + 2)); Solid(new Vector3(0, H / 2, s * (D + .5f)), new Vector3(X * 2 + 2, H + 2, 1)); }
        }
        /// <summary>One side of the clearing: bars of different heights, like the ones that dance to a song, with a lit edge on top. They make steps to climb.</summary>
        void Cliff(int side)
        {
            var turn = Quaternion.Euler(0, side * 90, 0); var b = new MB(); for (int i = -22; i <= 22; i++)
            {
                float x = i * 1.2f; if (Mathf.Abs(x) < (side == 0 ? 6 : 2)) continue; float h = Mathf.Clamp(5.6f + 2.6f * Mathf.Sin(i * .47f + side * 1.7f) + 1.9f * Mathf.Sin(i * 1.31f + side), 2, 10.5f), d = 1.5f + .5f * Mathf.Sin(i * 2.3f + side) + .35f * Mathf.Sin(i * .9f); Color col = Color.Lerp(Mat.Red, Mat.Blue, Mathf.InverseLerp(-HX, HX, (turn * new Vector3(x, 0, HZ)).x)); Vector3 p = turn * new Vector3(x, h / 2 - .05f, HZ - d / 2);
                b.At(p.x, p.y, p.z, 0, side * 90); b.K = new Mat(Color.Lerp(col * .34f, Mat.Hex(0x2a2146), .5f), .55f); b.Box(0, 0, 0, 1.14f, h + .1f, d, .035f); b.K = Mat.Neon(col); b.Box(0, h / 2 + .05f, -d / 2 + .09f, 1.0f, .02f, .05f, .008f); Solid(p, new Vector3(1.14f, h + .1f, d), turn);
            }
            Vector3 q = turn * new Vector3(HX - 1.75f, 5.95f, HZ - 1.75f); b.At(q.x, q.y, q.z, 0, side * 90); b.K = new Mat(Mat.Hex(0x1c1630), .55f); b.Box(0, 0, 0, 3.5f, 12, 3.5f, .05f); b.K = Mat.Neon(Mat.Hex(0xb050ff)); b.Tube(MB.Rounded(Vector3.zero, 3.1f, 3.1f, .2f).ConvertAll(v => new Vector3(v.x, 6.01f, v.y)), .025f, true, 8); Solid(q, new Vector3(3.5f, 12, 3.5f), turn); b.Origin(); Fin(b, "cliff");
        }
        void Ground()
        {
            foreach (var h in new[] { new Vector4(-14.5f, 2, 19.5f, 4.4f), new Vector4(13.5f, 1.8f, 21.8f, 4.2f), new Vector4(-14, 2.3f, -21.5f, 4.3f), new Vector4(14.5f, 1.9f, -22, 4) }) { var b = new MB { K = new Mat(Mat.Hex(0x215244), .15f) }; float R = h.w, T = h.y; b.Round(Vector3.zero, 64, 1, 1, 0, 360, 0, new Vector2(R, -.06f), new Vector2(R * .9f, T * .1f), new Vector2(R * .7f, T * .4f), new Vector2(R * .45f, T * .74f), new Vector2(R * .2f, T * .95f), new Vector2(0, T)); var g = Fin(b, "hill"); g.transform.localPosition = new Vector3(h.x, 0, h.z); Hold(g); Take(new Vector3(h.x, 0, h.z), R * .75f); hills.Add(h); }
        }
        readonly List<Vector4> hills = new List<Vector4>();
        /// <summary>How high the ground is, hills included.</summary>
        float Land(float x, float z) { foreach (var h in hills) { float r = new Vector2(x - h.x, z - h.z).magnitude / h.w; if (r < 1) { float[] a = { 1, .95f, .74f, .4f, .1f, -.03f }, k = { 0, .2f, .45f, .7f, .9f, 1 }; for (int i = 0; i < 5; i++) if (r <= k[i + 1]) return h.y * Mathf.Lerp(a[i], a[i + 1], Mathf.InverseLerp(k[i], k[i + 1], r)); } } return 0; }

        // ---- the tree house: round decks, and rope bridges between them
        void Bridges()
        {
            var b = new MB(); var gaps = new Dictionary<Tree, List<Vector2>>(); foreach (var t in trees) gaps[t] = new List<Vector2>(); int[,] way = { { 0, 0, 5, 0 }, { 0, 0, 6, 0 }, { 0, 0, 1, 0 }, { 6, 0, 4, 0 } }; for (int i = 0; i < way.GetLength(0); i++)
            {
                Tree s = trees[way[i, 0]], e = trees[way[i, 2]]; Vector2 ds = s.Decks[way[i, 1]], de = e.Decks[way[i, 3]]; Vector3 d = e.P - s.P; d.Normalize(); float yaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg; gaps[s].Add(new Vector2(ds.x, yaw)); gaps[e].Add(new Vector2(de.x, yaw + 180)); Span(b, s.P + d * (ds.y + .02f) + Vector3.up * (ds.x - .05f), e.P - d * (de.y + .02f) + Vector3.up * (de.x - .05f));
            }
            foreach (var t in trees) foreach (var d in t.Decks) Deck(b, t, d.x, d.y, gaps[t]); Fin(b, "tree house");
        }
        protected void Span(MB b, Vector3 a, Vector3 e)
        {
            float len = (e - a).magnitude, sag = len * .07f; Vector3 flat = e - a; flat.y = 0; float yaw = Mathf.Atan2(flat.x, flat.z) * Mathf.Rad2Deg; Vector3 side = Quaternion.Euler(0, yaw, 0) * Vector3.right; Func<float, Vector3> at = t => Vector3.Lerp(a, e, t) + Vector3.down * (sag * 4 * t * (1 - t)); int n = Mathf.RoundToInt(len / .36f);
            for (int i = 0; i < n; i++) { float t = (i + .5f) / n; Vector3 p = at(t), s = at(t + .01f) - at(t - .01f); float pitch = -Mathf.Atan2(s.y, new Vector2(s.x, s.z).magnitude) * Mathf.Rad2Deg; b.K = Plank; b.At(p.x, p.y, p.z, pitch, yaw); b.Box(0, 0, 0, 1.3f, .07f, .29f, .015f); b.Origin(); Solid(p, new Vector3(1.3f, .07f, .36f), Quaternion.Euler(pitch, yaw, 0)); if (i % 3 == 0) Take(p + Vector3.up * .5f, 1.2f); }
            foreach (int k in new[] { -1, 1 }) { b.K = Mat.Leather; var low = new Vector3[17]; var top = new Vector3[17]; for (int i = 0; i < 17; i++) { low[i] = at(i / 16f) + side * (k * .6f) + Vector3.down * .055f; top[i] = at(i / 16f) + side * (k * .68f) + Vector3.up * .8f; } b.Tube(low, .026f, false, 8); b.Tube(top, .032f, false, 8); for (int i = 0; i < 16; i += 2) Bar(top[i], top[i + 2], .032f); for (int i = 1; i < 16; i += 2) b.Rod(low[i], top[i], .014f, 6); }
        }
        void Deck(MB b, Tree t, float y, float R, List<Vector2> gaps)
        {
            var disc = new MB { K = Plank }; disc.Cyl(0, -.18f, 0, R, .18f, 64, .025f); disc.K = Mat.Neon(Mat.Hex(0x8affd0), .9f); disc.Tube(Circle(Vector3.down * .09f, R + .005f, 72), .022f, true, 8); var g = Fin(disc, "deck"); g.transform.localPosition = t.P + Vector3.up * y; Hold(g); for (int i = 0; i < 10; i++) Take(t.P + Dir(i * 36) * (R * .7f) + Vector3.up * (y + .5f), 1.5f);
            for (int i = 0; i < 8; i++) { Vector3 d = Dir(i * 45 + 22), p = t.P + d * (t.At(y - 1.5f) * .9f) + Vector3.up * (y - 1.5f), q = t.P + d * (R - .45f) + Vector3.up * (y - .2f); b.K = Bark; b.Rod(p, q, .065f, 12); Bar(p, q, .065f); }
            int n = Mathf.RoundToInt(R * 2 * Mathf.PI / 1.15f); Func<int, bool> open = i => { foreach (var o in gaps) if (Mathf.Abs(o.x - y) < .5f && Mathf.Abs(Mathf.DeltaAngle(i * 360f / n, o.y)) < 46 / R) return true; return false; }; Func<int, Vector3> post = i => t.P + Dir(i * 360f / n) * (R - .14f) + Vector3.up * y;
            for (int i = 0; i < n; i++) { if (open(i)) continue; Vector3 p = post(i); b.K = Bark; b.Rod(p + Vector3.down * .05f, p + Vector3.up * .82f, .04f, 12); b.K = Mat.Neon(i % 2 == 0 ? Mat.Red : Mat.Blue); b.Sphere(p + Vector3.up * .87f, .055f, 18); Bar(p, p + Vector3.up * .87f, .045f); if (open((i + 1) % n)) continue; Vector3 q = post((i + 1) % n), u = Vector3.up * .74f; b.K = Mat.Leather; b.Tube(Line(7, p + u, (p + q) / 2 + u + Vector3.down * .09f, q + u), .024f, false, 8); Bar(p + u, q + u + Vector3.down * .04f, .03f); }
        }
        /// <summary>A pile of huge notes with a bomb on top, and spirals of floating notes up to the pile and the two decks.</summary>
        void Notes()
        {
            var o = new Vector3(0, 0, -22.4f); var b = new MB(); for (int i = 0; i < 4; i++) { int x = i % 2 * 2 - 1, z = i / 2 * 2 - 1; Note(b, o + new Vector3(x * 1.35f, 1.1f, z * 1.35f), 2.2f, x * z > 0 ? Mat.Red : Mat.Blue, x * z > 0 ? 6 : -5, i * 90); } Note(b, o + Vector3.up * 3.3f, 2.2f, Mat.Red, 45); Note(b, o + Vector3.up * 5.15f, 1.5f, Mat.Blue, 10, 180); var g = Put(BombMesh(), "bomb", o + Vector3.up * 6.72f, Quaternion.identity, 1.7f); g.AddComponent<SphereCollider>().radius = .5f; Take(o + Vector3.up * 6.7f, 1.2f);
            for (int i = 0; i < 9; i++) { float a = i * 41 + 20; Note(b, o + Dir(a) * 4.2f + Vector3.up * (1.3f + i * .62f), .85f, i % 2 == 0 ? Mat.Blue : Mat.Red, a + 180, i * 90); }
            var m = trees[0]; for (int i = 0; i < 10; i++) { float a = 180 - (9 - i) * 26; Note(b, m.P + Dir(a) * 5.05f + Vector3.up * (.75f + i * .56f), .8f, i % 2 == 0 ? Mat.Red : Mat.Blue, a + 180, i * 90); } for (int i = 0; i < 9; i++) { float a = 215 + i * 30; Note(b, m.P + Dir(a) * 4.45f + Vector3.up * (7.1f + i * .57f), .75f, i % 2 == 0 ? Mat.Blue : Mat.Red, a + 180, i * 90); } Fin(b, "notes");
        }
        void Walls()
        {
            var b = new MB(); foreach (int s in new[] { -1, 1 }) { Color col = s < 0 ? Mat.Red : Mat.Blue; Vector3 e = Quaternion.Euler(0, 20, 0) * Vector3.right * s; Wall(b, new Vector3(-6, 3.5f, 20) + e, new Vector3(.35f, 7, 4.6f), 20, col); e = Quaternion.Euler(0, 90, 0) * Vector3.right * s; Wall(b, new Vector3(0, 3.5f, -11.8f) + e, new Vector3(.35f, 7, 4.2f), 90, col); e = Quaternion.Euler(0, -35, 0) * Vector3.right * s; Wall(b, new Vector3(-25, 4, -4.5f) + e, new Vector3(.35f, 8, 4.4f), -35, col); }
            Wall(b, new Vector3(4, .9f, 18), new Vector3(.35f, 1.8f, 2.6f), 30, Mat.Blue); Wall(b, new Vector3(-3.6f, .9f, 12.5f), new Vector3(.35f, 1.8f, 2.6f), -25, Mat.Red); Wall(b, new Vector3(4.4f, .9f, 5.6f), new Vector3(.35f, 1.8f, 2.6f), 70, Mat.Blue); Wall(b, new Vector3(-16.5f, .9f, -8.6f), new Vector3(.35f, 1.8f, 2.6f), 60, Mat.Red);
            // sabers stuck in the ground, to climb and slide down
            foreach (var q in new[] { new[] { 25.5f, -8, 24, -1.5f }, new[] { 26.4f, -1.5f, 25.6f, -8 }, new[] { -26.2f, 9, -25, 15 }, new[] { -27f, 15, -26, 9 }, new[] { 25.6f, 9.5f, 26.4f, 15.5f } }) { Vector3 f = new Vector3(q[0], -.4f, q[1]), t = new Vector3(q[2], 9.5f, q[3]); bool red = q[0] < 0 == q[1] < 10; b.Saber(f, t, red ? Mat.Red : Mat.Blue, .17f); Vector3 d = (t - f).normalized; float l = (t - f).magnitude; Bar(f, f + d * l * .19f, .272f); Bar(f, t, .17f); for (float k = 0; k < l; k += 1.2f) Take(f + d * k, .5f); } Fin(b, "walls");
        }
        void Logs()
        {
            foreach (var q in new[] { new Vector4(-15.5f, 0, -5, 25), new Vector4(15.2f, 0, -1.2f, 45), new Vector4(3.5f, 0, 23.2f, 90), new Vector4(-1, 0, -17, 80) })
            {
                if (q.z > 20) continue; float L = q.x < -2 ? 6 : q.x < 2 ? 4.4f : 5; var turn = Quaternion.Euler(0, q.w, 0); Vector3 o = new Vector3(q.x, .94f, q.z); var b = new MB { K = Bark }; b.At(o.x, o.y, o.z, 90, q.w); b.Lathe(Vector3.zero, 48, new Vector2(1, -L / 2 + .05f), new Vector2(1, L / 2 - .05f), new Vector2(.97f, L / 2 - .01f), new Vector2(.95f, L / 2), new Vector2(.87f, L / 2), new Vector2(.85f, L / 2 - .02f), new Vector2(.85f, -L / 2 + .02f), new Vector2(.87f, -L / 2), new Vector2(.95f, -L / 2), new Vector2(.97f, -L / 2 + .01f), new Vector2(1, -L / 2 + .05f));
                b.K = Mat.Neon(Mat.Hex(0x8affa0)); foreach (int s in new[] { -1, 1 }) b.Tube(Circle(Vector3.up * (s * L / 2), .91f), .022f, true, 8); b.Origin(); Fin(b, "log"); for (int i = 0; i < 16; i++) { var r = turn * Quaternion.AngleAxis(i * 22.5f, Vector3.forward); Solid(o + r * Vector3.up * .925f, new Vector3(.385f, .15f, L), r); } for (float k = -L / 2; k <= L / 2; k += 1) Take(o + turn * Vector3.forward * k, 1.3f);
            }
        }
        void Mushrooms()
        {
            var b = new MB(); int n = 0; foreach (var q in new[] { new Vector4(6.4f, 1.3f, 9, 1.25f), new Vector4(-7, 1.1f, 7, 1.15f), new Vector4(-14, 1.6f, -11.3f, 1.3f), new Vector4(13.6f, 1.3f, -11.6f, 1.2f), new Vector4(25, 1.8f, -20.5f, 1.35f), new Vector4(-25.5f, 1.4f, -20, 1.25f), new Vector4(17.3f, 1.2f, 13.5f, 1.15f), new Vector4(-17.4f, 1.5f, 11.6f, 1.25f), new Vector4(-4.6f, 1, -9.6f, 1), new Vector4(26, 1.5f, 5, 1.2f) })
            {
                Vector3 p = new Vector3(q.x, 0, q.z); b.K = new Mat(Mat.Hex(0xd8cfe6), .4f); b.Round(p, 32, 1, 1, 0, 360, 0, new Vector2(.36f, -.06f), new Vector2(.25f, .18f), new Vector2(.19f, q.y * .55f), new Vector2(.24f, q.y + .08f)); Bar(p, p + Vector3.up * (q.y - .1f), .2f); var g = Put(cap[n++ % 2], "mushroom", p + Vector3.up * q.y, Quaternion.Euler(0, n * 40, 0), q.w); Hold(g); Pads.Add(p + Vector3.up * (q.y + .3f * q.w)); Take(p + Vector3.up * q.y, q.w + .5f); Take(p + Vector3.up * (q.y + 2.2f), .9f); // room to fly
            }
            Fin(b, "mushroom stems");
        }

        // ---- trees
        void Grow(Tree t)
        {
            int side = t.P.x < 0 || t == trees[0] ? 0 : 1; var b = new MB { K = Bark }; var pr = new List<Vector2>(); for (int i = 0; i <= 22; i++) { float y = i < 10 ? i * i * .03f - .08f : Mathf.Lerp(2.35f, t.Tall, (i - 9) / 13f); pr.Add(new Vector2(t.At(y), y)); } b.Curve(t.P, 40, 1, 1, 1, 0, 360, 0, pr.ToArray()); float cut = t.Tall / 5; Bar(t.P, t.P + Vector3.up * .5f, t.At(.55f)); for (int i = 0; i < 5; i++) Bar(t.P + Vector3.up * (i * cut + (i == 0 ? .5f : 0)), t.P + Vector3.up * ((i + 1) * cut), t.At((i + .5f) * cut));
            for (int i = 0; i < 5; i++)
            {   // roots that run out over the ground and dive into it
                float a = i * 72 + t.P.x * 13; Vector3 d = Dir(a), s = Dir(a + 90) * (i % 2 == 0 ? 1 : -1); var p = Line(14, t.P + d * (t.R * .9f) + Vector3.up * (t.R * .95f), t.P + d * (t.R * 1.75f) + Vector3.up * (t.R * .38f), t.P + d * (t.R * 2.6f) + s * (t.R * .3f) + Vector3.up * .06f, t.P + d * (t.R * 3.5f) + s * (t.R * .7f) + Vector3.down * .22f); b.Finger(p, t.R * .27f, t.R * .1f, Vector3.Cross(d, Vector3.up), 16); Bar(p[0], p[5], t.R * .22f); Bar(p[5], p[10], t.R * .16f);
            }
            for (float y = 1.8f; y < t.Tall - 2.5f; y += 2.6f) { if (t.Decks.Exists(d => Mathf.Abs(d.x - .1f - y) < .5f)) continue; b.K = Mat.Neon((side == 0) ? Mat.Red : Mat.Blue, .9f); b.Tube(Circle(t.P + Vector3.up * y, t.At(y) + .012f, 56), .03f, true, 8); }
            float turn = Rnd(0, 360), top = t.Tall - 3.6f, first = t == trees[0] ? 8.2f : 2.3f; int n = 0; for (float y = first; y < top; y += t == trees[0] ? 1.3f : 1.45f)
            {
                turn += 137.5f; for (int tries = 0; tries < 16; tries++)
                {
                    float a = turn + tries * 47, R = Rnd(1.15f, 1.6f), L = t.At(y) + Rnd(2.3f, 3.6f); Vector3 d = Dir(a), root = t.P + Vector3.up * y, tip = root + d * L + Vector3.up * .85f, at = tip + Vector3.up * (.11f * R + .05f); if (!Free(at, R * .95f) || !Free(at + Vector3.up * .8f, .6f) || !Free(root + d * (L * .62f) + Vector3.up * .5f, .35f)) continue;
                    b.K = Bark; var p = Line(15, root + d * (t.At(y) * .4f) + Vector3.down * .12f, root + d * (L * .45f) + Vector3.up * .22f, root + d * (L * .8f) + Vector3.up * .62f, tip); float r0 = .15f + t.R * .11f; b.Finger(p, r0, .1f, Vector3.Cross(d, Vector3.up), 18); Bar(p[0], p[5], r0 * .92f); Bar(p[5], p[10], r0 * .75f); Bar(p[10], p[14], .11f);
                    Vector3 f = p[8], w = (d * .6f + Dir(a + (n % 2 == 0 ? 75 : -75)) * .8f + Vector3.up * .35f).normalized; b.Finger(Line(8, f, f + w * .4f + Vector3.up * .04f, f + w * .8f), .05f, .022f, Vector3.Cross(w, Vector3.up).normalized, 10); for (int k = 0; k < 9; k++) { b.K = new Mat(Leafy(side) * Rnd(.45f, .75f), .4f); Vector3 g = (w * .6f + Dir(k * 80 + a) * .7f + Vector3.up * Rnd(-.1f, .5f)).normalized; b.Blade(f + w * (.45f + .04f * k), g, w, Rnd(.24f, .36f), .055f); }
                    var pad = Put(leaf[(side + n) % 2], "leaf", at, Quaternion.Euler(0, a, 0), R); Hold(pad); Take(at, R * .95f); Take(root + d * (L * .6f) + Vector3.up * .4f, .4f); n++; break;
                }
            }
            Fin(b, "tree"); float size = t == trees[0] ? 1.9f : t.R * 2.15f; var c0 = Put(crown[side], "crown", t.P + Vector3.up * t.Tall, Quaternion.Euler(0, t.P.z * 31, 0), size); foreach (var q in new[] { new Vector4(0, .15f, 0, 1.35f), new Vector4(.1f, 1.05f, -.05f, 1) }) { var s = c0.AddComponent<SphereCollider>(); s.center = q; s.radius = q.w; } for (int i = 0; i < 5; i++) { Vector3 d = Dir(i * 72 + side * 30) * 1.35f; var s = c0.AddComponent<SphereCollider>(); s.center = new Vector3(d.x, i % 2 * .25f - .15f, d.z); s.radius = .95f + i % 3 * .1f; } Take(t.P + Vector3.up * t.Tall, size * 2.2f);
        }
        void Grass()
        {
            var b = new MB(); for (int i = 0; i < 1000; i++)
            {
                float x = Rnd(-HX + 3, HX - 3), z = Rnd(-HZ + 3, HZ - 3); if (Mathf.Abs(x) < 1.5f && z > 5) continue; bool bad = false; foreach (var t in trees) bad |= new Vector2(x - t.P.x, z - t.P.z).magnitude < t.R * 1.7f; if (bad) continue; float y = Land(x, z) - .02f; foreach (var q in taken) bad |= y < .1f && q.y < 1.1f && q.w > 1 && new Vector2(x - q.x, z - q.z).magnitude < 1.25f; if (bad) continue; /* not through a log, a wall or a big note */ Color col = Color.Lerp(Mat.Hex(0x2f8a70), x < 0 ? Mat.Red : Mat.Blue, Rnd(0, .35f)); int n = rnd.Next(5, 9); float s = Rnd(.6f, 1.25f);
                for (int k = 0; k < n; k++) { Vector3 o = Dir(k * 360f / n + i * 40), w = Dir(k * 360f / n + i * 40 + 90) * (.034f * s), f = new Vector3(x, y, z) + o * .05f; float l = Rnd(.24f, .5f) * s, bend = Rnd(.25f, .6f); b.K = new Mat(col * Rnd(.6f, 1), .3f); Vector3 m = f + (Vector3.up + o * bend * .5f).normalized * l * .55f, tip = f + (Vector3.up + o * bend * 1.3f).normalized * l; foreach (int g in new[] { -1, 1 }) { Vector3 up = (Vector3.up * 1.2f + o * g).normalized, e = o * (g * .0015f); b.Poly(o * g - Vector3.up * .3f * g, new[] { f - w * .7f + e, f + w * .7f + e, m + w + e, m - w + e }, null); b.Poly(o * g - Vector3.up * .5f * g, new[] { m - w + e, m + w + e, tip }, null); } }
            }
            Fin(b, "grass");
        }
        void Signs()
        {
            Way_(new Vector3(0, 0, HZ - .3f), 0, "BACK TO THE CASINO", -1); Way_(new Vector3(HX - .3f, 0, 0), 90, "BLOQ CANYON", Canyon); Way_(new Vector3(-HX + .3f, 0, 0), -90, "CRYSTAL CAVE", Cave); Way_(new Vector3(0, 0, -HZ + .3f), 180, "BOMB RUN", Run); Info(new Vector3(3.6f, 2.35f, HZ - .3f), 0, 1.5f); Modes(new Vector3(3.6f, .95f, HZ - .3f)); LobbyBoard.Make(transform, new Vector3(-3.55f, -.3f, HZ - .42f), 0, true); Desks.Add(new Vector3(-3.5f, 1, HZ)); Desks.Add(new Vector3(3.6f, 1, HZ));
            Kit.Text(transform, "MONKE LAND", new Vector3(0, 4.3f, HZ - .1f), .9f, Mat.Hex(0xffeccb), 10);
        }
        /// <summary>A portal to another room, where the wall behind it is in the direction of yaw.</summary>
        protected void Way_(Vector3 at, float yaw, string title, int to, string sub = "Point and pull the trigger, or crawl in") { Portal(transform, at, yaw, title, sub, () => c.Go(to)); Ways.Add(new Way { P = at, Yaw = yaw, To = to }); }
        /// <summary>The board that says who is here and what is going on.</summary>
        protected void Info(Vector3 at, float yaw, float high)
        {
            var g = Kit.Node(transform, "info", at, Quaternion.Euler(0, yaw, 0)).transform; var k = new MB(); k.Sign(Vector3.zero, 2.7f, high, Mat.Hex(0xb050ff)); k.Go(g, "board"); Kit.Solidify(g, new Vector3(0, 0, .08f), new Vector3(2.75f, high + .05f, .12f)); var t = Kit.Text(g, "", Vector3.back * .03f, .1f, Color.white, 2.5f); t.rectTransform.sizeDelta = new Vector2(2.45f, high - .2f); t.enableWordWrapping = true; boards.Add(t);
        }
        /// <summary>Which game is played here, and which saber you hold in saber mode.</summary>
        void Modes(Vector3 at)
        {
            var g = Kit.Node(transform, "modes", at).transform; var k = new MB(); k.Sign(Vector3.zero, 2.7f, .82f, Mat.Hex(0x3fe0ff)); k.Go(g, "board"); Kit.Solidify(g, new Vector3(0, 0, .08f), new Vector3(2.75f, .87f, .12f)); Btn hands = null, blades = null; hands = Btn.Make(g, "BOMB TAG", new Vector3(-.85f, .2f, -.02f), .8f, .2f, Mat.Hex(0x5a3fb0), () => c.SetBlades(false), .085f); blades = Btn.Make(g, "SABER MODE", new Vector3(0, .2f, -.02f), .84f, .2f, Mat.Hex(0x2a80e0), () => c.SetBlades(true), .085f); Btn.Make(g, "BOMB RUN", new Vector3(.86f, .2f, -.02f), .8f, .2f, Mat.Hex(0xd83a50), () => c.Go(Run), .085f);
            Kit.Text(g, "YOUR SABER", new Vector3(-.92f, -.08f, -.02f), .06f, Mat.Hex(0xa8b4e0), .7f); Btn.Make(g, "<", new Vector3(-.42f, -.08f, -.02f), .16f, .15f, Mat.Hex(0x3a3f66), () => c.NextSaber(-1), .08f); var name = Kit.Text(g, "", new Vector3(.38f, -.08f, -.02f), .07f, Mat.GoldC, 1.35f); name.enableWordWrapping = false; name.overflowMode = TextOverflowModes.Ellipsis; Btn.Make(g, ">", new Vector3(1.18f, -.08f, -.02f), .16f, .15f, Mat.Hex(0x3a3f66), () => c.NextSaber(1), .08f); var note = Kit.Text(g, "", new Vector3(0, -.29f, -.02f), .052f, Color.white, 2.5f);
            ModeText = () => { hands.Lit = !c.Blades; blades.Lit = c.Blades; string s = c.SaberName, n = c.Blades ? "Your sabers are your hands: push off with the blades. Touch with a blade to tag" : "Saber mode swaps everyone's hands for sabers. Anyone can switch the game"; if (name.text != s) name.text = s; if (note.text != n) note.text = n; };
        }
        public Action ModeText;
        static Mesh bomb;
        /// <summary>A bomb one unit across, spikes not counted.</summary>
        public static Mesh BombMesh()
        {
            if (bomb != null) return bomb; var m = new MB { K = new Mat(Mat.Hex(0x14141c), .9f, .4f) }; m.Sphere(Vector3.zero, .5f, 24); for (int k = 0; k < 18; k++) { float y = 1 - 2 * (k + .5f) / 18, a = k * 2.39996f, q = Mathf.Sqrt(1 - y * y); var d = new Vector3(Mathf.Cos(a) * q, y, Mathf.Sin(a) * q); m.K = Mat.Chrome; m.Rod(d * .45f, d * .68f, .035f, 8); m.K = Mat.Neon(Mat.Hex(0xff2020)); m.Sphere(d * .69f, .045f, 10); } bomb = m.Build("tag bomb"); bomb.hideFlags = HideFlags.DontUnloadUnusedAsset; return bomb;
        }
        /// <summary>A round gateway against a wall. Its front looks along -Z. Returns the small line on its sign.</summary>
        public static TextMeshPro Portal(Transform parent, Vector3 at, float yaw, string title, string sub, Action click)
        {
            var g = Kit.Node(parent, "portal", at, Quaternion.Euler(0, yaw, 0)).transform; var b = new MB { K = Mat.Black }; var mid = new Vector3(0, 1.02f, 0); b.Plate(mid, 2, 2, 1, .24f, .03f); for (int i = 0; i < 5; i++) { float r = .95f - i * .17f; b.K = Mat.Neon(i % 2 == 0 ? Mat.Red : Mat.Blue, 1 - i * .12f); b.Tube(MB.Rounded(mid + Vector3.back * .012f, r * 2, r * 2, r), .026f - i * .003f, true, 10); }
            b.Sign(new Vector3(0, 2.4f, 0), 2.6f, .5f, Mat.Hex(0xb050ff)); b.Go(g, "gate"); Kit.Text(g, title, new Vector3(0, 2.47f, -.012f), .17f, Mat.Hex(0xffeccb), 2.4f); var t = Kit.Text(g, sub, new Vector3(0, 2.27f, -.012f), .075f, Color.white, 2.4f);
            var n = Kit.Node(g, "sign note", mid + Vector3.back * .3f); var m = new MB(); m.Note(Vector3.zero, .34f, Mat.Red); m.At(0, 0, 0, 0, 180); m.Note(Vector3.zero, .3399f, Mat.Red); m.Origin(); m.Go(n.transform, "note"); n.AddComponent<Spinner>().Rate = new Vector3(0, 40, 0);
            Hit.On(Kit.Node(g, "portal hit"), mid + Vector3.back * .1f, new Vector3(1.9f, 1.9f, .3f), _ => click()); return t;
        }
    }

    public partial class Casino
    {
        // ---- which room you are in: 0 the hall, 1 the note pit, 2 Monke Land, which has rooms of its own
        int place, zone; public bool InPit { get { return place == 1; } } public bool InArena { get { return place == 2; } } public bool Below { get { return place != 0; } } readonly Playground[] arenas = new Playground[Playground.Zones.Length]; public Playground Arena { get { return arenas[zone]; } } public int ArenaZone { get { return zone; } } Playground.Zone Here { get { return Playground.Zones[zone]; } }
        /// <summary>No laser or cursor on the hands: in Monke Land, unless there is something to press.</summary>
        public bool Bare { get { return InArena && !(Menu != null && Menu.Open) && !(call != null && call.gameObject.activeSelf) && !AtDesk; } } bool AtDesk { get { if (Arena == null) return false; Vector3 h = HeadLocal(Arena.transform); foreach (var d in Arena.Desks) if ((h - d).sqrMagnitude < 20) return true; return false; } }
        public static int PlaceOf(Vector3 hall) { return hall.y < -15 ? 2 : hall.y < -3 ? 1 : 0; }
        /// <summary>Someone at this spot is in the same room as you.</summary>
        bool SameRoom(Vector3 hall) { return PlaceOf(hall) == place && (place != 2 || Playground.ZoneOf(hall) == zone); }
        /// <summary>Switches between the hall and a room below. While you are down there the hall is not drawn, and while you are not the room does not exist for you.</summary>
        void SetPlace(int to, int room_ = 0)
        {
            if (place == to && (to != 2 || zone == room_)) return; if (place != 0)
            {
                (place == 1 ? Notes.gameObject : Arena.gameObject).SetActive(false); if (place == 2) { TagEnd(); if (to != 2) Unblade(); } foreach (var r in unseen) if (r != null) r.forceRenderingOff = false; unseen.Clear(); place = 0;
            }
            Transform room = null; if (to == 1) { if (Notes == null) Notes = Pit.Make(this); else Notes.Sweep(); room = Notes.transform; } else if (to == 2) { zone = room_; if (Arena == null) { var p = Playground.Make(this, zone); foreach (var step in p.Steps()) step(); arenas[zone] = p; } room = Arena.transform; }
            place = to; monkeOn = false; fling = 0; if (room != null) { foreach (Transform t in Hall) { if (t == room || Menu != null && t == Menu.transform || t.name == "figure" || t.name == "avatar") continue; foreach (var r in t.GetComponentsInChildren<Renderer>()) if (!r.forceRenderingOff) { r.forceRenderingOff = true; unseen.Add(r); } } room.gameObject.SetActive(true); }
            LiftTo(to == 1 ? Pit.Y : to == 2 ? Playground.Y : 0); if (to == 2) { TagBegin(); Arena.Came(); } if (Inside) LightHall();
        }
        void ArenaLights(Action<float, float, float, float, int, float> a)
        {
            if (zone != 0) { Vector3 o = Here.Mid; Arena.Lamps((x, y1, z1, r, col, p) => a(o.x + x, o.y + y1, o.z + z1, r, col, p)); return; }
            const float y = Playground.Y, z = Playground.Z; for (int i = -1; i <= 1; i++) for (int k = -1; k <= 1; k++) a(i * 19, y + 19, z + k * 19, 29, i == 0 ? 0xf0e4ff : 0xdfe6ff, 1.75f); foreach (int k in new[] { -1, 1 }) { a(-22, y + 4, z + k * 13, 21, Soft(Mat.Red), 1.7f); a(22, y + 4, z + k * 13, 21, Soft(Mat.Blue), 1.7f); } a(0, y + 4, z + 20, 16, 0xffd9b0, 1.3f); a(0, y + 9, z - 2, 16, 0xffc890, 1.4f); a(0, y + 4, z - 20, 16, 0xc8a8ff, 1.4f);
        }
        void ArenaSky() { if (zone == Playground.Cave) Lights.End(new Color(.2f, .2f, .32f), new Color(.16f, .13f, .24f), Hall, Min, Max, Probe); else if (zone == Playground.Club) Lights.End(new Color(.2f, .17f, .28f), new Color(.18f, .13f, .25f), Hall, Min, Max, Probe); else Lights.End(new Color(.48f, .45f, .62f), new Color(.36f, .3f, .46f), Hall, Min, Max, Probe); }

        // ---- the way in and out
        GameObject gate;
        // Three small bananas hang in three of the palms. Taking all of them in one visit unlocks monke movement. Nothing in the menus tells about it.
        int bananas; readonly List<GameObject> fruit = new List<GameObject>(); static readonly Vector3[] Trees = { new Vector3(-13.55f, 1.1f, .85f), new Vector3(13.6f, 1.12f, 21.2f), new Vector3(-5.45f, 1.1f, 31.2f) };
        void MakeBananas()
        {
            var b = new MB { K = new Mat(Mat.Hex(0xe8bf2a), .45f) }; var p = new Vector3[11]; for (int i = 0; i < 11; i++) { float a = Mathf.Lerp(-52, 52, i / 10f) * Mathf.Deg2Rad; p[i] = new Vector3(.075f - Mathf.Cos(a) * .075f, Mathf.Sin(a) * .075f, 0); }
            b.Finger(new[] { p[0], p[1], p[2] }, .007f, .0135f, Vector3.forward, 14); b.Finger(new[] { p[2], p[3], p[4], p[5], p[6], p[7], p[8] }, .0135f, .0135f, Vector3.forward, 14); b.Finger(new[] { p[8], p[9], p[10] }, .0135f, .006f, Vector3.forward, 14); b.K = new Mat(Mat.Hex(0x4a3a14), .2f); b.Finger(new[] { p[10], p[10] + new Vector3(.008f, .009f, 0), p[10] + new Vector3(.013f, .02f, 0) }, .0045f, .0038f, Vector3.forward, 10); b.Sphere(p[0], .0062f, 12); var mesh = b.Build("banana");
            foreach (var t in Trees)
            {
                Vector3 inward = new Vector3(-Mathf.Sign(t.x), 0, t.z > 16 ? -1 : 1).normalized; var g = Kit.Go(Hall, "banana", mesh, Kit.Solid); g.transform.localPosition = t + inward * (t.x < -6 ? .46f : t.x > 0 ? .56f : .36f) + Vector3.up * (t.x > 0 ? .16f : .12f); g.transform.localRotation = Quaternion.Euler(12, t.x * 40, 18); fruit.Add(g);
                Hit.On(g, new Vector3(.02f, 0, 0), new Vector3(.09f, .16f, .07f), _ => Banana(g)); g.SetActive(!Set.MonkeFound);
            }
        }
        void Banana(GameObject g)
        {
            if (!g.activeSelf || (Host.Head.position - g.transform.position).sqrMagnitude > 6.5f) return; /* only from close by */ g.SetActive(false); bananas++; Vector3 at = g.transform.position; bool all = bananas >= fruit.Count; Sfx.Play(all ? "jackpot" : "tap", at, all ? .5f : .6f, all ? 1 : .8f + bananas * .2f);
            string say = bananas == 1 ? "monke?" : !all ? "monke??" : Host.Mouse ? "MONKE UNLOCKED\n<size=55%>It needs VR controllers</size>" : "MONKE!\n<size=55%>Push off with your hands. It can be rough if you get motion sick.\nTurn it off in the pause menu, under GENERAL</size>";
            var t = Kit.Text(Hall, say, Vector3.zero, all ? .09f : .05f, Mat.GoldC, 1.6f); t.transform.position = at + Vector3.up * .35f + (Host.Head.position - at) * .25f; t.transform.rotation = Quaternion.LookRotation(t.transform.position - Host.Head.position); Destroy(t.gameObject, all ? 9 : 2.5f); if (all) { Set.MonkeFound = true; Set.Monke = !Host.Mouse; }
        }
        /// <summary>Hides monke mode again. The bananas are back at once, and you with your feet on the casino's floor.</summary>
        public void ForgetMonke() { Set.Monke = Set.MonkeFound = false; Regrow(); }
        /// <summary>Leaving the casino hangs them all back.</summary>
        void Regrow() { if (Set.MonkeFound) return; bananas = 0; foreach (var g in fruit) if (g != null) g.SetActive(true); }
        public void MakeGate() { MakeBananas(); gate = Playground.Portal(Hall, Playground.Gate, 180, "MONKE LAND", "Point and pull the trigger, or crawl in", () => UseArena(true)).transform.parent.gameObject; gate.name = "monke gate"; gate.SetActive(false); }
        /// <summary>Goes to Monke Land, or back. Only people who move with their arms get in.</summary>
        public void UseArena(bool down) { if (InArena != down) Go(down ? Playground.Forest : -1); }
        /// <summary>Goes to a room of Monke Land, or to the casino with -1.</summary>
        public void Go(int to)
        {
            if (!Inside || Moving || InPit || to < 0 && !InArena || InArena && to == zone || to >= 0 && !Monke) return; StartCoroutine(GoCo(to));
        }
        IEnumerator GoCo(int to)
        {
            Moving = true; pointer.Reset(); if (Menu != null && Menu.Open) Menu.Close(); int from = InArena ? zone : -1; if (from < 0) { foreach (var s in Stations) { s.Leave(); s.Near(false); } current = null; } Sfx.Play("race", Host.Head.position, .5f, to >= 0 ? .8f : 1.2f); yield return Fade(1, .35f); yield return null;
            if (to >= 0 && arenas[to] == null) { var p = Playground.Make(this, to); foreach (var step in p.Steps()) { try { step(); } catch (Exception e) { Host.Log("monke land: " + e); } yield return null; } p.gameObject.SetActive(false); arenas[to] = p; }
            SetPlace(to < 0 ? 0 : 2, Mathf.Max(0, to)); if (to < 0) HeadTo(Hall.TransformPoint(Playground.Gate + Vector3.forward * 2.1f)); else { var way = Arena.Ways.Find(w => w.To == from); if (way == null) Land(Here.Start, 180); else Land(way.P + Quaternion.Euler(0, way.Yaw, 0) * Vector3.back * 2.2f, way.Yaw + 180); } yield return null; lastHead = Host.Head.position; yield return Fade(0, .4f); Moving = false; pointer.Reset();
        }
        /// <summary>Puts you on a spot of this room, looking in a direction. The height is that of the floor there.</summary>
        void Land(Vector3 local, float yaw)
        {
            float now = Mathf.Atan2(Host.Head.forward.x, Host.Head.forward.z) * Mathf.Rad2Deg, want = Hall.eulerAngles.y + yaw; Host.TurnRig(Mathf.DeltaAngle(now, want)); HeadTo(Arena.transform.TransformPoint(local)); LiftTo(Here.Mid.y + local.y); monkeOn = false; Physics.SyncTransforms(); if (Monke) { float down = Host.Head.position.y - (Arena.transform.TransformPoint(local).y + Low); Host.MoveRig(Vector3.down * down); rigY -= down; }
        }
        /// <summary>Moves you inside this room with a blink.</summary>
        IEnumerator Blink(Vector3 local, float yaw) { Moving = true; yield return Fade(1, .15f); Land(local, yaw); yield return null; lastHead = Host.Head.position; Moving = false; yield return Fade(0, .25f); }
        public void Jump(Vector3 local, float yaw) { if (!Moving) StartCoroutine(Blink(local, yaw)); }

        // ---- bomb tag. Everyone decides about themselves and tells the others, so nobody has to run the game: whoever has the lowest number only starts the rounds
        const int Many = 4; /* from this many on, the bomb spreads instead of moving on */ bool tagIt; int tagStarted, tagRound, tagPass, tagWins; float tagSince, tagSafe, tagTell, tagWait, tagNext, tagPassed, tagBoard, fling, nextFling, airUntil; readonly List<Remote> peers = new List<Remote>(); readonly Transform[] tagBombs = new Transform[2]; TextMeshPro tagText;
        public bool TagIt { get { return InArena && tagIt; } }
        void TagBegin() { tagIt = false; tagStarted = tagRound = tagPass = tagWins = 0; tagWait = 0; tagTell = 0; tagBoard = 0; tagSafe = Time.time + 2; Peers(); }
        void TagEnd() { if (tagIt) { tagIt = false; TagSay(); } peers.Clear(); foreach (var r in remotes.Values) r.Bomb(false); foreach (var t in tagBombs) if (t != null) t.gameObject.SetActive(false); if (tagText != null) tagText.text = ""; }
        void TagSay() { tagTell = Time.time + 1.2f; Share(Playground.Event, new[] { 0, tagRound, tagIt ? 1 : 0, bladeTurn, Blades ? 1 : 0 }); }
        void Shout(string s) { Vector3 f = Vector3.ProjectOnPlane(Host.Head.forward, Vector3.up).normalized, at = Host.Head.position + f * 1.6f; StartCoroutine(Popup(at, Quaternion.LookRotation(f.sqrMagnitude > .1f ? f : Vector3.forward), s)); }
        void BecomeIt() { tagIt = true; tagSince = Time.time; Sfx.Play("explode", Host.Head.position, .35f, 1.5f); for (int i = 0; i < 2; i++) Host.Buzz(i, 1, .25f); Shout("YOU'RE THE BOMB!\n<size=55%>Touch someone</size>"); }
        void StartRound(int round, int key)
        {
            tagRound = tagStarted = round; tagPass = 0; tagIt = false; tagWait = 0; tagSafe = 0; foreach (var r in remotes.Values) { r.TagRound = round; r.TagOn = r.State.Key == key; } if (key == SeatKey) BecomeIt(); else { var r = peers.Find(x => x.State.Key == key); Sfx.Play("plinko_high", Host.Head.position, .6f); Shout((r != null ? r.Name + " IS" : "SOMEONE IS") + " THE BOMB!\n<size=55%>Run</size>"); } TagSay(); tagBoard = 0;
        }
        void RemoteTag(Remote r, int[] d)
        {
            if (!InArena || d.Length < 3 || d[1] < 0 || d[1] > 1000000 || PlaceOf(r.State.H) != 2) return; if (d[0] == 0 && d.Length >= 5) HearBlades(d[3], d[4] == 1); if (d[0] == 3) { HearBlades(d[1], d[2] == 1); return; } if (!SameRoom(r.State.H)) return; if (d[0] >= 4) { var run = Arena as BombRun; if (run != null) run.Heard(r.State.Key, r.Name, d); return; } if (!Arena.Tag) return; switch (d[0])
            {
                case 0: if (d[1] > tagRound) { tagRound = d[1]; tagIt = false; } r.TagRound = d[1]; r.TagOn = d[2] == 1;
                    if (r.TagOn && tagPass != 0 && r.State.Key == tagPass && d[1] == tagRound) { tagPass = 0; if (Time.time - tagPassed > 3) break; tagWins++; tagBoard = 0; Sfx.Play("win_small", Host.Head.position, .6f); if (tagIt && peers.Count + 1 < Many) { tagIt = false; tagSafe = Time.time + 2; TagSay(); Shout("PASSED IT ON!\n<size=55%>Now run</size>"); } } break;
                case 1: if (d[2] != SeatKey || d[1] != tagRound) return; if (!tagIt && Time.time > tagSafe) BecomeIt(); TagSay(); tagBoard = 0; break;
                case 2: if (d[1] > tagRound || d[1] == tagRound && tagStarted != d[1]) /* someone else's news of this round can arrive first */ StartRound(d[1], d[2]); break;
            }
        }
        void Peers() { peers.Clear(); foreach (var r in remotes.Values) if (r.Shown && r.State.Key > 0 && SameRoom(r.State.H)) peers.Add(r); }
        /// <summary>Who else is in this room, by number and name.</summary>
        public void Others(List<KeyValuePair<int, string>> to) { to.Clear(); foreach (var r in peers) to.Add(new KeyValuePair<int, string>(r.State.Key, r.Name)); }
        bool rising; readonly Collider[] pressed = new Collider[8]; readonly Hit[] under = new Hit[2]; float nextTouch;
        /// <summary>Near the boards, buttons can simply be touched.</summary>
        void Touch()
        {
            bool desk = AtDesk; for (int i = 0; i < 2; i++)
            {
                var hand = Host.Hand(i); Hit on = null; if (desk && hand != null) { int n = Physics.OverlapSphereNonAlloc(hand.position + hand.forward * .03f, .035f, pressed, 1 << Kit.Layer, QueryTriggerInteraction.Collide); for (int k = 0; k < n && on == null; k++) { Hit h; if (pressed[k].TryGetComponent(out h) && h.Live && !h.Dead && h.GetComponent<Btn>() != null) on = h; } }
                if (on != null && on != under[i] && Time.time > nextTouch) { nextTouch = Time.time + .3f; Host.Buzz(i, .7f, .04f); if (on.Click != null) on.Click(Vector3.zero); } under[i] = on;
            }
        }
        void ArenaTick()
        {
            if (place == 0 && gate != null && gate.activeSelf != Monke) gate.SetActive(Monke); /* nobody else gets to see it */ if (Moving || place == 1) return; Vector3 h = HeadLocal(Hall); if (place == 0) { if (Monke && gate != null && Mathf.Abs(h.x - Playground.Gate.x) < .75f && h.y < 1.75f && h.z < .85f) UseArena(true); return; }
            float now = Time.time, dt = Mathf.Min(Time.deltaTime, .05f); if (!Monke) { UseArena(false); return; } Vector3 me = h - Here.Mid;
            foreach (var w in Arena.Ways) { Vector3 q = Quaternion.Euler(0, -w.Yaw, 0) * (me - w.P); if (Mathf.Abs(q.x) < .75f && q.y > -.3f && q.y < 1.75f && q.z > -.55f && q.z < .6f) { Go(w.To); return; } }
            foreach (var p in Arena.Pads) { Vector3 q = me - p; if (now > nextFling && q.x * q.x + q.z * q.z < 1.1f && q.y > 0 && q.y < 1.25f) { nextFling = now + .8f; fling = 10.5f; Sfx.Play("mole_pop", Host.Head.position, .8f, .6f); Host.Buzz(0, .7f, .1f); Host.Buzz(1, .7f, .1f); } }
            rising = false; foreach (var l in Arena.Lifts) if (new Vector2(me.x - l.x, me.z - l.y).magnitude < l.z && me.y < l.w) rising = true; Peers(); BladeTick(); Touch(); Arena.Tick(me, dt); if (!Arena.Tag) { foreach (var r in remotes.Values) r.Bomb(false); return; }
            int n = peers.Count + 1, its = tagIt ? 1 : 0; bool first = true; foreach (var r in peers) { if (r.TagOn && r.TagRound == tagRound) its++; if (r.State.Key < SeatKey) first = false; } foreach (var r in remotes.Values) r.Bomb(r.Shown && r.TagOn && r.TagRound == tagRound && peers.Contains(r)); if (n < 2 && tagIt) { tagIt = false; tagBoard = 0; }
            // rounds: start when nobody is the bomb, when everybody is, or when a small group has more than one
            bool all = its == n, over = n > 1 && (its == 0 || all || n < Many && its > 1); tagWait = over ? tagWait + Time.deltaTime : 0; if (first && over && tagWait > (all ? 5 : 3.5f)) { int pick = UnityEngine.Random.Range(0, n), key = pick == 0 ? SeatKey : peers[pick - 1].State.Key, round = tagRound + 1; Share(Playground.Event, new[] { 2, round, key }); StartRound(round, key); }
            if (n > 1 && now > tagTell) TagSay(); if (tagIt && now - tagSince > 1 && now > tagNext) for (int i = 0; i < 2; i++)
            {
                var hand = Host.Hand(i); if (hand == null) continue; Remote hit = null; for (int k = 0; k < (Blades ? 7 : 1) && hit == null; k++) { Vector3 p = Hall.InverseTransformPoint(hand.position + hand.forward * (k * .13f)); foreach (var r in peers) if (!(r.TagOn && r.TagRound == tagRound) && r.Touched(p)) { hit = r; break; } } if (hit == null) continue;
                tagNext = now + .5f; tagPass = hit.State.Key; tagPassed = now; Host.Buzz(i, 1, .15f); Sfx.Play("dap1", hand.position, .8f); Share(Playground.Event, new[] { 1, tagRound, tagPass }); break;
            }
            for (int i = 0; i < 2; i++) { var hand = Host.Hand(i); bool on = tagIt && hand != null; if (tagBombs[i] == null) { if (!on) continue; tagBombs[i] = Kit.Go(Hall, "hand bomb", Playground.BombMesh(), Kit.Solid).transform; tagBombs[i].localScale = Vector3.one * .075f; } if (tagBombs[i].gameObject.activeSelf != on) tagBombs[i].gameObject.SetActive(on); if (on) { tagBombs[i].position = hand.position + hand.right * (i == 0 ? -.085f : .085f); tagBombs[i].Rotate(0, 90 * Time.deltaTime, 0); } }
            if (now < tagBoard) return; tagBoard = now + .5f; if (tagText == null) tagText = Kit.Text(hud, "", new Vector3(0, .038f, -.002f), .02f, Color.white, .4f); string s = n < 2 ? (Blades ? "Saber tag" : "Bomb tag") + " starts when a second monke gets here" : all && n > 1 ? "EVERYONE IS A BOMB! New round soon" : its == 0 ? "New round soon" : n < Many ? "BOMB TAG: the bomb passes on with a touch" : "BOMB TAG: everyone who is touched becomes a bomb";
            tagText.text = n < 2 ? "" : tagIt ? "<color=#ff5050>YOU'RE THE BOMB</color>" : its > 0 ? "<color=#8affa0>RUN!</color>" : ""; s += "\n\n" + (tagIt ? "<color=#ff5050>You: BOMB</color>" : "You") + "   (" + tagWins + " tagged)"; foreach (var r in peers.OrderBy(x => x.State.Key)) s += "\n" + (r.TagOn && r.TagRound == tagRound ? "<color=#ff5050>" + r.Name + ": BOMB</color>" : r.Name); Arena.Board(s); if (Arena.ModeText != null) Arena.ModeText();
        }
    }
}
