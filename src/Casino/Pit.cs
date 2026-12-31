using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

#if NEWGAME
using PhysicMaterial = UnityEngine.PhysicsMaterial; using PhysicMaterialCombine = UnityEngine.PhysicsMaterialCombine;
#endif

namespace BeatGamesCasino
{
    /// <summary>
    /// The secret room under the casino: a pit full of notes to wade through and throw. Nothing of it exists until somebody finds it, and it is switched off,
    /// physics included, whenever you are not in it. The notes are drawn as four meshes with a bone for every
    /// note, so a thousand of them cost four draw calls.
    /// </summary>
    public class Pit : MonoBehaviour
    {
        public const int Count = 1000; public const float Y = -10, Z = 16, HX = 3.5f, Ledge = -5, Front = -2.6f, Back = 2.9f, Deep = -.95f, Ramp = 1.3f, H = 3.6f, Size = .26f;
        Casino c; readonly Rigidbody[] rb = new Rigidbody[Count]; readonly Transform[] tr = new Transform[Count]; readonly Dictionary<Collider, int> index = new Dictionary<Collider, int>(Count); readonly List<Mesh> meshes = new List<Mesh>(); float nextRustle, nextBlast; Vector3 lastHead; public int Moving { get { int n = 0; foreach (var r in rb) if (!r.IsSleeping()) n++; return n; } }
        class Fist { public int Note = -1; public bool Down; public readonly Vector3[] P = new Vector3[6]; public readonly float[] T = new float[6]; public int N; } readonly Fist[] fist = { new Fist(), new Fist() }; int thrown = -1; Vector3 lastV; float thrownAt;
        readonly List<Rigidbody> bodies = new List<Rigidbody>(); readonly List<Vector3> want = new List<Vector3>(); static readonly Collider[] near = new Collider[48]; static readonly RaycastHit[] hits = new RaycastHit[48];
        public static Pit Make(Casino c, bool settle = false) { var g = Kit.Node(c.Hall, "note pit", new Vector3(0, Y, Z)); var p = g.AddComponent<Pit>(); p.c = c; p.Shell(); p.Fill(settle); return p; }
        /// <summary>How deep the floor is at a spot, seen from the ledge.</summary>
        static float Depth(float z) { return z < Front ? 0 : Mathf.Lerp(0, Deep, Mathf.Clamp01((z - Front) / Ramp)); }
        /// <summary>The height of the floor under someone, in hall space.</summary>
        public static float Floor(Vector3 hall) { return Y + Depth(hall.z - Z); }
        public static Vector3 Clamp(Vector3 to) { to.x = Mathf.Clamp(to.x, -HX + .35f, HX - .35f); to.z = Mathf.Clamp(to.z, Z + Ledge + .35f, Z + Back - .35f); return to; }
        /// <summary>Notes are in the way, so wading is slow.</summary>
        public static float Slow(Vector3 hall) { return Mathf.Lerp(1, .55f, -Depth(hall.z - Z) / -Deep); }
        void Solid(Vector3 mid, Vector3 size, float tilt = 0) { var g = Kit.Node(transform, "solid", mid); g.transform.localRotation = Quaternion.Euler(tilt, 0, 0); g.AddComponent<BoxCollider>().size = size; }

        void Shell()
        {
            var b = new MB(); var dark = new Mat(Mat.Hex(0x15101f), .55f); var floor = new Mat(Mat.Hex(0x0b0a12), .93f); const float X = HX;
            b.K = floor; b.Poly(Vector3.up, new Vector3(-X, 0, Ledge), new Vector3(X, 0, Ledge), new Vector3(X, 0, Front), new Vector3(-X, 0, Front)); b.K = new Mat(Mat.Hex(0x2a1c4a), .3f); Vector3 rn = new Vector3(0, Ramp, -Deep).normalized; b.Poly(rn, new Vector3(-X, 0, Front), new Vector3(X, 0, Front), new Vector3(X, Deep, Front + Ramp), new Vector3(-X, Deep, Front + Ramp)); b.Poly(Vector3.up, new Vector3(-X, Deep, Front + Ramp), new Vector3(X, Deep, Front + Ramp), new Vector3(X, Deep, Back), new Vector3(-X, Deep, Back));
            b.K = dark; b.Poly(Vector3.down, new Vector3(-X, H, Ledge), new Vector3(X, H, Ledge), new Vector3(X, H, Back), new Vector3(-X, H, Back)); b.Poly(Vector3.back, new Vector3(-X, Deep, Back), new Vector3(X, Deep, Back), new Vector3(X, H, Back), new Vector3(-X, H, Back)); b.Poly(Vector3.forward, new Vector3(-X, 0, Ledge), new Vector3(X, 0, Ledge), new Vector3(X, H, Ledge), new Vector3(-X, H, Ledge)); foreach (int s in new[] { -1, 1 }) b.Poly(Vector3.right * -s, new Vector3(s * X, Deep, Ledge), new Vector3(s * X, Deep, Back), new Vector3(s * X, H, Back), new Vector3(s * X, H, Ledge));
            // padded walls round the pit, a rolled edge on top
            foreach (int s in new[] { -1, 1 }) { Color col = s < 0 ? Mat.Red : Mat.Blue; b.K = new Mat(col * .32f + Mat.Hex(0x120810) * .6f, .25f).As(2); b.At(s * X, 0, (Front + Back) / 2, 0, s * 90); b.Plate(new Vector3(0, -.12f, -.05f), Back - Front - .1f, 1.5f, .1f, .05f, .04f); b.Origin(); b.K = Mat.Leather; b.Rod(new Vector3(s * (X - .07f), .66f, Front), new Vector3(s * (X - .07f), .66f, Back - .02f), .07f, 16); b.Sphere(new Vector3(s * (X - .07f), .66f, Front), .07f, 16); b.K = Mat.Neon(col); b.Rod(new Vector3(s * (X - .03f), .78f, Ledge + .05f), new Vector3(s * (X - .03f), .78f, Back - .05f), .014f, 10); b.Rod(new Vector3(s * (X - .02f), .02f, Ledge + .05f), new Vector3(s * (X - .02f), .02f, Front - .1f), .012f, 10); }
            b.K = new Mat(Mat.Hex(0x2a1c4a) * .9f, .25f).As(2); b.Plate(new Vector3(0, -.12f, Back - .05f), X * 2 - .1f, 1.5f, .1f, .05f, .04f); b.K = Mat.Leather; b.Rod(new Vector3(-X + .07f, .66f, Back - .07f), new Vector3(X - .07f, .66f, Back - .07f), .07f, 16); b.Rod(new Vector3(-X, .035f, Front), new Vector3(X, .035f, Front), .075f, 16);
            // the glowing frames of a Beat Saber stage, one behind the other
            for (int i = 0; i < 5; i++) { float z = Ledge + .8f + i * 1.6f; b.K = Mat.Neon(Color.Lerp(Mat.Red, Mat.Blue, i / 4f)); b.Tube(new[] { new Vector3(-X + .05f, .85f, z), new Vector3(-X + .05f, H - .5f, z), new Vector3(-X + .5f, H - .05f, z), new Vector3(X - .5f, H - .05f, z), new Vector3(X - .05f, H - .5f, z), new Vector3(X - .05f, .85f, z) }, .022f, false, 12); }
            b.Note(new Vector3(-1.33f, 2.0f, Back - .3f), .55f, Mat.Red, 0); b.Note(new Vector3(1.33f, 2.0f, Back - .3f), .55f, Mat.Blue, 0); b.K = Mat.Neon(Mat.GoldC, .9f); b.Tube(MB.Rounded(new Vector3(0, 2.0f, Back - .03f), 3.9f, 1.25f, .16f), .016f, true, 10);
            // the pipe you came out of
            b.K = Mat.Chrome; b.Lathe(new Vector3(0, H - .55f, Ledge + .9f), 36, new Vector2(.36f, 0), new Vector2(.42f, .02f), new Vector2(.42f, .1f), new Vector2(.37f, .13f), new Vector2(.37f, .55f)); b.Lathe(new Vector3(0, H - .55f, Ledge + .9f), 36, new Vector2(.34f, .5f), new Vector2(.34f, .02f), new Vector2(.36f, 0)); b.K = Mat.Black; b.Poly(Vector3.down, Ring(.35f, H - .06f, Ledge + .9f)); b.K = Mat.Neon(Mat.Hex(0x9fd8ff), .8f); b.Tube(Ring(.425f, H - .49f, Ledge + .9f), .01f, true, 8);
            foreach (float x in new[] { -1.75f, 1.75f }) foreach (float z in new[] { -1.2f, 1.3f }) { b.K = Mat.Gold; b.Lathe(new Vector3(x, H - .05f, z), 28, new Vector2(.2f, .05f), new Vector2(.22f, .02f), new Vector2(.21f, 0), new Vector2(.19f, 0)); b.K = Mat.Neon(Mat.Hex(0xfff0dc)); b.Round(new Vector3(x, H - .05f, z), 28, 1, 1, 0, 360, 0, new Vector2(0, -.05f), new Vector2(.12f, -.033f), new Vector2(.19f, .002f)); }
            foreach (int s in new[] { -1, 1 }) { b.K = Mat.Chrome; b.Lathe(new Vector3(s * 2.55f, 0, Front - .35f), 24, new Vector2(.16f, 0), new Vector2(.15f, .02f), new Vector2(.03f, .04f), new Vector2(.03f, 1.0f)); b.K = Mat.Black; b.At(s * 2.55f, 1.06f, Front - .36f, 38); b.Box(0, 0, .02f, .52f, .24f, .03f, .012f); b.K = Mat.Neon(s < 0 ? Mat.Red : Mat.Blue, .9f); b.Tube(MB.Rounded(new Vector3(0, 0, .002f), .5f, .22f, .02f), .004f, true, 8); b.Origin(); }
            b.Go(transform, "shell"); Kit.Text(transform, "NOTE PIT", new Vector3(0, 2.0f, Back - .1f), .33f, Mat.Hex(0xffeccb), 1.75f); for (int k = 0; k < 2; k++) { var t = Kit.Node(transform, "stand", new Vector3(k == 0 ? -2.55f : 2.55f, 1.06f, Front - .36f)); t.transform.localRotation = Quaternion.Euler(38, 0, 0); if (k == 0) Btn.Make(t.transform, "BACK UP", Vector3.zero, .4f, .13f, Mat.Hex(0x5a3fb0), () => c.UsePit(false), .05f); else Btn.Make(t.transform, "BLAST", Vector3.zero, .4f, .13f, Mat.Hex(0xe68214), Blast, .05f); }
            float len = Mathf.Sqrt(Ramp * Ramp + Deep * Deep); Solid(new Vector3(0, -.5f, (Ledge + Front) / 2), new Vector3(X * 2 + 1, 1, Front - Ledge)); Solid(new Vector3(0, Deep / 2, Front + Ramp / 2) - rn * .25f, new Vector3(X * 2 + 1, .5f, len + .1f), Mathf.Atan2(-Deep, Ramp) * Mathf.Rad2Deg); Solid(new Vector3(0, Deep - .5f, .5f), new Vector3(X * 2 + 1, 1, Back - Front + 1)); Solid(new Vector3(0, H + .5f, -1), new Vector3(X * 2 + 1, 1, 10)); Solid(new Vector3(0, 1, Back + .5f), new Vector3(X * 2 + 1, 6, 1)); Solid(new Vector3(0, 1, Ledge - .5f), new Vector3(X * 2 + 1, 6, 1)); foreach (int s in new[] { -1, 1 }) Solid(new Vector3(s * (X + .5f), 1, -1), new Vector3(1, 6, 9)); Solid(new Vector3(0, .05f, Front), new Vector3(X * 2, .1f, .14f));
        }
        static Vector3[] Ring(float r, float y, float z) { var p = new Vector3[36]; for (int i = 0; i < 36; i++) { float a = i * Mathf.PI / 18; p[i] = new Vector3(Mathf.Sin(a) * r, y, z + Mathf.Cos(a) * r); } return p; }

        // ---- the notes
        void Fill(bool settle)
        {
            var slip = new PhysicMaterial("casino notes") { dynamicFriction = .28f, staticFriction = .3f, bounciness = .12f, frictionCombine = PhysicMaterialCombine.Average, hideFlags = HideFlags.DontUnloadUnusedAsset };
            var root = Kit.Node(transform, "notes").transform; for (int i = 0; i < Count; i++)
            {
                var g = Kit.Node(root, "pit note"); tr[i] = g.transform; var k = g.AddComponent<BoxCollider>(); k.size = Vector3.one * Size * .97f; k.sharedMaterial = slip; index[k] = i; var r = rb[i] = g.AddComponent<Rigidbody>(); r.mass = .25f; r.drag = .15f; r.angularDrag = .35f; r.sleepThreshold = .035f; r.solverIterations = 4; r.solverVelocityIterations = 1; r.maxDepenetrationVelocity = 1.6f; r.maxAngularVelocity = 14;
                if (settle) { int n = i; float s = Size * 1.18f; int nx = 20, nz = 12; tr[i].localPosition = new Vector3((n % nx - (nx - 1) / 2f) * s * 1.05f, .1f + n / (nx * nz) * s * 1.1f, Front + Ramp + .35f + n / nx % nz * s * 1.05f); tr[i].localRotation = UnityEngine.Random.rotation; } else Home(i);
            }
            const int Each = 250; for (int g = 0; g < Count / Each; g++)
            {
                var b = new MB(); var bones = new Transform[Each]; var bind = new Matrix4x4[Each]; for (int i = 0; i < Each; i++) { int n = i; bones[i] = tr[g * Each + i]; bind[i] = Matrix4x4.identity; b.Weigh = _ => new BoneWeight { boneIndex0 = n, weight0 = 1 }; b.Note(Vector3.zero, Size, Color.white); }
                var m = b.Build("pit notes"); m.bindposes = bind; meshes.Add(m); var k = Kit.Node(root, "note mesh").AddComponent<SkinnedMeshRenderer>(); k.sharedMesh = m; k.bones = bones; k.rootBone = root; k.sharedMaterial = Kit.Solid; k.quality = SkinQuality.Bone1; k.updateWhenOffscreen = false; k.localBounds = new Bounds(Vector3.zero, new Vector3(9, 9, 13)); k.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; k.receiveShadows = false; k.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off; k.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off; k.skinnedMotionVectors = false;
            }
            var rnd = new System.Random(7); for (int i = 0; i < Count; i++) share[i] = i; for (int i = Count - 1; i > 0; i--) { int k = rnd.Next(i + 1), t = share[i]; share[i] = share[k]; share[k] = t; } Dye(); Player(null);
        }
        // ---- colors: everyone in the casino gets an equal share of notes in their own two colors, all mixed up
        readonly int[] share = new int[Count]; readonly List<Color32> dye = new List<Color32>(), fresh = new List<Color32>(); float nextDye; public int Colors { get { return dye.Count; } }
        void Dye()
        {
            nextDye = Time.time + .7f; fresh.Clear(); fresh.Add(Mat.Red); fresh.Add(Mat.Blue); c.PitColors(fresh); bool same = fresh.Count == dye.Count; for (int i = 0; same && i < dye.Count; i++) same = fresh[i].r == dye[i].r && fresh[i].g == dye[i].g && fresh[i].b == dye[i].b; if (same) return; dye.Clear(); dye.AddRange(fresh);
            var lin = new Color[dye.Count]; for (int i = 0; i < lin.Length; i++) { Color q = Kit.Lin((Color)dye[i] * .8f); q.a = .16f; lin[i] = q; } int each = Count / meshes.Count; for (int g = 0; g < meshes.Count; g++) { var v = meshes[g].colors; int per = v.Length / each; for (int i = 0; i < each; i++) { var q = lin[share[g * each + i] % lin.Length]; for (int k = 0; k < per - 3; k++) v[i * per + k] = q; } meshes[g].colors = v; } // the last three points are the white arrow
        }
        /// <summary>Every note as it lay after settling, so the pit is at rest when you arrive.</summary>
        static byte[] rest;
        void Home(int i)
        {
            if (rest == null) rest = Convert.FromBase64String(PitRest.Data); int o = i * 14 % Math.Max(14, rest.Length - rest.Length % 14); Func<int, float> f = k => BitConverter.ToInt16(rest, o + k * 2); tr[i].localPosition = new Vector3(f(0), f(1), f(2)) / 4000f; tr[i].localRotation = new Quaternion(f(3), f(4), f(5), f(6)).normalized; rb[i].velocity = rb[i].angularVelocity = Vector3.zero; rb[i].Sleep();
        }
        public string Bake() { var o = new byte[Count * 14]; for (int i = 0; i < Count; i++) { Vector3 p = tr[i].localPosition * 4000; Quaternion q = tr[i].localRotation; float[] v = { p.x, p.y, p.z, q.x * 32000, q.y * 32000, q.z * 32000, q.w * 32000 }; for (int k = 0; k < 7; k++) BitConverter.GetBytes((short)Mathf.RoundToInt(Mathf.Clamp(v[k], -32000, 32000))).CopyTo(o, i * 14 + k * 2); } return Convert.ToBase64String(o); }
        /// <summary>A body and two hands that push the notes away, for you or for someone else.</summary>
        void Player(string who)
        {
            for (int k = 0; k < 3; k++) { var g = Kit.Node(transform, k == 0 ? "wader" : "wader hand", Vector3.down * 40); if (k == 0) { var s = g.AddComponent<CapsuleCollider>(); s.radius = .2f; s.height = 1.5f; } else g.AddComponent<SphereCollider>().radius = .075f; var r = g.AddComponent<Rigidbody>(); r.isKinematic = true; r.interpolation = RigidbodyInterpolation.None; bodies.Add(r); want.Add(Vector3.down * 40); }
        }
        readonly List<Vector3> others = new List<Vector3>();
        void Update()
        {
            if (Time.time > nextDye) Dye(); Vector3 h = c.HeadLocal(transform); Put(0, h, transform.InverseTransformPoint(HandAt(0)), transform.InverseTransformPoint(HandAt(1))); others.Clear(); c.PitPeople(others); int n = others.Count / 3; while (bodies.Count < (n + 1) * 3 && bodies.Count < 33) Player(null); for (int i = 1; i * 3 < bodies.Count; i++) if (i <= n) { Vector3 o = new Vector3(0, -Y, -Z); Put(i, others[i * 3 - 3] + o, others[i * 3 - 2] + o, others[i * 3 - 1] + o); } else Put(i, Vector3.down * 40, Vector3.down * 40, Vector3.down * 40);
            Vector3 m = h - lastHead; lastHead = h; float v = m.magnitude / Mathf.Max(.001f, Time.deltaTime); if (h.z > Front - .1f && v > .35f && v < 9 && Time.time > nextRustle) { nextRustle = Time.time + UnityEngine.Random.Range(.07f, .16f); c.Sfx.Play("dice_hit", transform.TransformPoint(h + new Vector3(UnityEngine.Random.Range(-.5f, .5f), -1, UnityEngine.Random.Range(-.5f, .5f))), Mathf.Clamp(v * .14f, .08f, .34f), UnityEngine.Random.Range(.55f, .8f)); }
            if (thrown >= 0) { Vector3 now = rb[thrown].velocity; if ((now - lastV).magnitude > 1.6f) c.Sfx.Play("dice_hit", tr[thrown].position, Mathf.Clamp01((now - lastV).magnitude * .16f), UnityEngine.Random.Range(.7f, .9f)); lastV = now; if (Time.time - thrownAt > 3) thrown = -1; }
        }
        Vector3 HandAt(int i) { var t = c.Host.Mouse ? null : c.Host.Hand(i); return t != null ? t.position : c.Host.Head.position + Vector3.down * .7f; }
        void Put(int i, Vector3 head, Vector3 l, Vector3 r) { want[i * 3] = head + Vector3.down * .95f; want[i * 3 + 1] = l; want[i * 3 + 2] = r; }
        void FixedUpdate()
        {
            for (int i = 0; i < bodies.Count; i++) { Vector3 to = transform.TransformPoint(want[i]), now = bodies[i].position; float d = (to - now).magnitude; if (d > 1.2f) { bodies[i].position = to; continue; } bodies[i].MovePosition(Vector3.MoveTowards(now, to, 5 * Time.fixedDeltaTime)); }
            for (int i = 0; i < Count; i += 1) if ((i + Time.frameCount) % 90 == 0 && tr[i].localPosition.y < Deep - 1) Home(i);
        }
        /// <summary>Picking up, holding and throwing notes. Either reach for one or point at one.</summary>
        public void Hands(Pointer pointer)
        {
            var host = c.Host; for (int i = 0; i < 2; i++)
            {
                var hand = host.Hand(i); if (hand == null) continue; var f = fist[i]; bool d = host.Trigger(i), edge = d && !f.Down; f.Down = d; Vector3 hold = hand.position + hand.forward * (host.Mouse ? .95f : .13f) + (host.Mouse ? Vector3.down * .15f : Vector3.zero); f.P[f.N % 6] = hold; f.T[f.N++ % 6] = Time.time;
                if (f.Note < 0) { if (edge && !pointer.Busy(i)) { int n = Find(hand, hold, host.Mouse); if (n >= 0) { if (fist[1 - i].Note == n) fist[1 - i].Note = -1; f.Note = n; rb[n].isKinematic = true; host.Buzz(i, .4f, .03f); c.Sfx.Play("chip3", hold, .35f, .7f); } } }
                if (f.Note < 0) continue; int k = f.Note; float e = 1 - Mathf.Exp(-Time.deltaTime * 22); tr[k].position = Vector3.Lerp(tr[k].position, hold, e); tr[k].rotation = Quaternion.Slerp(tr[k].rotation, hand.rotation, e); if (d) continue;
                f.Note = -1; int a = f.N % 6, z = (f.N - 1) % 6; float t = f.T[z] - f.T[a]; Vector3 v = f.N > 6 && t > .001f ? (f.P[z] - f.P[a]) / t : Vector3.zero; if (host.Mouse) v += hand.forward * 6; rb[k].isKinematic = false; rb[k].velocity = Vector3.ClampMagnitude(v * 1.15f, 13) * c.ThrowPower; rb[k].angularVelocity = UnityEngine.Random.insideUnitSphere * 5; thrown = k; thrownAt = Time.time; lastV = rb[k].velocity;
            }
        }
        int Find(Transform hand, Vector3 at, bool mouse)
        {
            int best = -1; float d = 9; if (!mouse) { int n = Physics.OverlapSphereNonAlloc(at, .2f, near, 1 << Kit.Layer, QueryTriggerInteraction.Ignore); for (int i = 0; i < n; i++) { int k; if (!index.TryGetValue(near[i], out k)) continue; float q = (near[i].transform.position - at).sqrMagnitude; if (q < d) { d = q; best = k; } } if (best >= 0) return best; }
            int m = Physics.SphereCastNonAlloc(hand.position, .05f, hand.forward, hits, 7, 1 << Kit.Layer, QueryTriggerInteraction.Ignore); for (int i = 0; i < m; i++) { int k; if (!index.TryGetValue(hits[i].collider, out k) || hits[i].distance <= 0 || hits[i].distance >= d) continue; d = hits[i].distance; best = k; } return best;
        }
        /// <summary>Blows the notes in the middle into the air.</summary>
        public void Blast()
        {
            if (Time.time < nextBlast) return; nextBlast = Time.time + 5; var o = new Vector3(0, Deep, .8f); c.Sfx.Play("explode", transform.TransformPoint(o), .45f, 1.25f); for (int i = 0; i < Count; i++) { if (rb[i].isKinematic) continue; Vector3 d = tr[i].localPosition - o; float r = new Vector2(d.x, d.z).magnitude; if (r > 2.3f) continue; float k = 1 - r / 2.3f; rb[i].AddForce(new Vector3(d.x * .9f, UnityEngine.Random.Range(2f, 6.2f) * (.35f + k), d.z * .9f), ForceMode.VelocityChange); rb[i].AddTorque(UnityEngine.Random.insideUnitSphere * 6, ForceMode.VelocityChange); } for (int i = 0; i < 2; i++) c.Host.Buzz(i, .7f, .12f);
        }
        void OnDisable() { foreach (var f in fist) { if (f.Note >= 0 && rb[f.Note] != null) rb[f.Note].isKinematic = false; f.Note = -1; f.Down = false; } thrown = -1; }
        /// <summary>Puts back whatever was thrown out of the pit.</summary>
        public void Sweep() { for (int i = 0; i < Count; i++) { Vector3 p = tr[i].localPosition; if (p.z < Front || p.y > .6f || p.y < Deep) Home(i); } }
        void OnDestroy() { foreach (var m in meshes) Destroy(m); }
    }

    public partial class Casino
    {
        public Pit Notes { get; private set; } float rigY; Vector3 pitFrom; readonly List<Renderer> unseen = new List<Renderer>();
        /// <summary>Goes down to the secret room, or back up.</summary>
        public void UsePit(bool down) { if (Inside && !this.Moving && !InArena && InPit != down) StartCoroutine(PitCo(down)); }
        IEnumerator PitCo(bool down)
        {
            Moving = true; pointer.Reset(); if (Menu != null && Menu.Open) Menu.Close(); if (down) { foreach (var s in Stations) { s.Leave(); s.Near(false); } current = null; pitFrom = HeadLocal(Hall); } Sfx.Play("flush", Host.Head.position, .7f, down ? .72f : 1.3f); bool ride = down && Set.DrainSpin; if (ride) yield return Swirl(); else yield return Fade(1, .35f); yield return null; SetPit(down); if (ride) LiftTo(Pit.Y + 1.55f); HeadTo(Hall.TransformPoint(down ? new Vector3(0, 0, Pit.Z + Pit.Ledge + .9f) : pitFrom)); yield return null; lastHead = Host.Head.position; if (ride) yield return Drop(); else yield return Fade(0, .4f); lastHead = Host.Head.position; Moving = false; pointer.Reset();
        }
        // Down the drain: two turns while sinking into a pipe, and a last one while dropping out of the other end. You come out facing the notes.
        GameObject drain; const float Sink = 5.2f;
        IEnumerator Swirl()
        {
            if (drain == null)
            {
                const float R = .75f; var b = new MB { K = new Mat(Mat.Hex(0x14304a), .9f) }; b.Lathe(Vector3.zero, 48, new Vector2(R, 4), new Vector2(R, -14)); b.Poly(Vector3.down, Ring(R, 4)); foreach (int k in new[] { 0, 1, 2 }) { var p = new Vector3[220]; for (int i = 0; i < p.Length; i++) { float a = i * .2f + k * Mathf.PI * 2 / 3; p[i] = new Vector3(Mathf.Sin(a) * (R - .03f), 4 - i * 18f / (p.Length - 1), Mathf.Cos(a) * (R - .03f)); } b.K = Mat.Neon(k == 0 ? Mat.Hex(0xe8fbff) : k == 1 ? Mat.Hex(0x59c8ff) : Mat.Blue, .9f); b.Tube(p, .028f, false, 8); }
                drain = b.Go(Hall, "drain");
            }
            yield return Fade(1, .18f); foreach (Transform t in Hall) { if (t == drain.transform || t.name == "figure" || t.name == "avatar") continue; foreach (var r in t.GetComponentsInChildren<Renderer>()) if (!r.forceRenderingOff) { r.forceRenderingOff = true; unseen.Add(r); } } // only the pipe is left to see
            Vector3 h = HeadLocal(Hall); drain.transform.localPosition = new Vector3(h.x, 0, h.z); drain.SetActive(true); vig = Set.Vignette ? .85f : 0; float from = rigY, was = 0; for (int i = 0; i < 2; i++) Host.Buzz(i, .5f, .3f);
            const float T = 2.1f; for (float t = 0; t < T;) { yield return null; t = Mathf.Min(T, t + Mathf.Min(Time.deltaTime, .05f)); float k = t / T, turn = 720 * k * k; Host.TurnRig(turn - was); was = turn; LiftTo(from - Sink * k * k * k); drain.transform.localRotation = Quaternion.Euler(0, -t * 260, 0); SetFade(Mathf.Max(1 - Mathf.InverseLerp(0, .12f, k), Mathf.InverseLerp(.82f, 1, k))); }
            drain.SetActive(false);
        }
        static Vector3[] Ring(float r, float y) { var o = new Vector3[48]; for (int i = 0; i < 48; i++) { float a = i * Mathf.PI / 24; o[i] = new Vector3(Mathf.Sin(a) * r, y, Mathf.Cos(a) * r); } return o; }
        IEnumerator Drop()
        {
            Vector3 f = Hall.InverseTransformDirection(Host.Head.forward); float all = 360 + Mathf.DeltaAngle(Mathf.Atan2(f.x, f.z) * Mathf.Rad2Deg, 0);
            const float T = 1.15f; float from = rigY, was = 0; Sfx.Play("bubbles", Host.Head.position, .5f, 1.2f); for (float t = 0; t < T;) { yield return null; t = Mathf.Min(T, t + Mathf.Min(Time.deltaTime, .05f)); float k = t / T, turn = all * (1 - (1 - k) * (1 - k)); Host.TurnRig(turn - was); was = turn; float fall = Mathf.Min(1, k * k * 1.7f); LiftTo(Mathf.Lerp(from, Pit.Y, fall)); SetFade(1 - Mathf.InverseLerp(0, .3f, k)); }
            LiftTo(Pit.Y); vig = 0; SetFade(0); Host.Buzz(0, .6f, .1f); Host.Buzz(1, .6f, .1f); Sfx.Play("dice_throw", Host.Head.position + Vector3.down, .5f, .6f);
        }
        void SetPit(bool down) { SetPlace(down ? 1 : 0); }
        void LiftTo(float y) { Host.MoveRig(Vector3.up * (y - rigY)); rigY = y; }
        void PitLights(Action<float, float, float, float, int, float> a) { foreach (float x in new[] { -1.75f, 1.75f }) foreach (float z in new[] { -1.2f, 1.3f }) a(x, Pit.Y + 3.4f, Pit.Z + z, 6.5f, 0xffe9d2, 1.7f); a(-3.2f, Pit.Y + 1.2f, Pit.Z, 5, Soft(Mat.Red), 1.4f); a(3.2f, Pit.Y + 1.2f, Pit.Z, 5, Soft(Mat.Blue), 1.4f); a(0, Pit.Y + 2.8f, Pit.Z - 4, 4, 0x9fd8ff, .7f); }
        /// <summary>The note colors of everyone else in the casino, in the same order for as long as they stay.</summary>
        public void PitColors(List<Color32> to) { var ids = new List<string>(); foreach (var r in remotes) if (r.Value.State.Inside && r.Value.State.Look && r.Value.Fresh && !Double(r.Value)) ids.Add(r.Key); ids.Sort(string.CompareOrdinal); foreach (string id in ids) { to.Add(remotes[id].State.A); to.Add(remotes[id].State.B); } }
        /// <summary>Head and hands of everyone else who is in the pit, in the hall's space.</summary>
        public void PitPeople(List<Vector3> to) { foreach (var r in remotes.Values) if (r.Shown && PlaceOf(r.State.H) == 1) { to.Add(r.State.H); to.Add(r.State.L); to.Add(r.State.R); } }
    }
}
