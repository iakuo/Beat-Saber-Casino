using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Rendering;

namespace BeatGamesCasino
{
    /// <summary>
    /// The graphics options: shadows, deeper lighting, light beams, mist and the Beat Saber extras. All off unless asked for, and none of them costs anything while off.
    /// Shadows are one depth picture per light, looking straight down. One is redrawn each frame, the ones near you most often.
    /// </summary>
    public class Gfx : MonoBehaviour
    {
        const int Size = 1024, N = 16; RenderTexture map; Material depth; CommandBuffer cb; readonly List<Renderer> cast = new List<Renderer>(); readonly List<Renderer> all = new List<Renderer>(); readonly List<Renderer> pools = new List<Renderer>(); bool flat = true; float nextList; int turn, drawn; float shade, deep, beam, mist; Casino c; Home home; static readonly int From = Shader.PropertyToID("_BGC_From");
        public int LastDraws { get; private set; } public bool Ready { get { return drawn >= N; } }
        public static Gfx Make(Casino c) { var g = c.gameObject.AddComponent<Gfx>(); g.c = c; return g; }
        /// <summary>Every light has to be drawn again, because they moved.</summary>
        public void Moved() { drawn = 0; }
        void LateUpdate()
        {
            var o = c.Set; bool on = c.Inside; float dt = Time.deltaTime * 2.5f; bool shadows = on && o.Shadows && Kit.Depth != null && SystemInfo.supportsShadows; if (shadows) Shadows(); else if (map != null && shade <= 0) Drop();
            shade = Mathf.MoveTowards(shade, shadows && drawn >= N ? 1 : 0, dt); deep = Mathf.MoveTowards(deep, on && o.DeepLight ? 1 : 0, on ? 1 : 9); beam = Mathf.MoveTowards(beam, on && o.LightBeams ? 1 : 0, dt); mist = Mathf.MoveTowards(mist, on && o.Fog ? 1 : 0, dt); Shader.SetGlobalVector("_BGC_Gfx", new Vector4(map != null ? shade : 0, deep, beam, mist));
            if (flat != shade < .5f) { flat = shade < .5f; if (pools.Count == 0) foreach (Transform t in c.Hall) if (t.name == "pool") pools.Add(t.GetComponent<Renderer>()); foreach (var r in pools) if (r != null) r.enabled = flat; } // the painted glow under a lamp would shine through the shadows
            bool want = on && o.BeatSaberExtras; if (want && home == null) home = Home.Make(c); if (home != null && home.gameObject.activeSelf != want) home.gameObject.SetActive(want);
        }
        void Drop() { map.Release(); Destroy(map); map = null; drawn = 0; nextList = 0; cast.Clear(); all.Clear(); }
        void OnDestroy() { if (map != null) Drop(); if (depth != null) Destroy(depth); if (cb != null) cb.Dispose(); Shader.SetGlobalVector("_BGC_Gfx", Vector4.zero); }
        static bool Skip(string n) { return n == "ceiling" || n == "shell" || n == "carpet" || n == "pool" || n == "sign" || n == "line" || n == "ring" || n == "cursor" || n == "cap" || n == "restroom" || n == "beam" || n == "BGC fade"; }
        void List()
        {
            nextList = Time.unscaledTime + 2.5f; c.Hall.GetComponentsInChildren(false, all); cast.Clear(); foreach (var r in all) { if (r is SkinnedMeshRenderer) { cast.Add(r); continue; } var m = r.sharedMaterial; if (m == null || m.shader != Kit.Lit || Skip(r.name) || r.bounds.extents.sqrMagnitude < .0008f || home != null && r.transform.IsChildOf(home.transform)) continue; cast.Add(r); }
        }
        void Shadows()
        {
            if (map == null || !map.IsCreated())
            {
                if (map != null) Destroy(map); map = new RenderTexture(Size, Size, 16, RenderTextureFormat.Shadowmap) { name = "BGC shadows", dimension = TextureDimension.Tex2DArray, volumeDepth = N, filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, useMipMap = false, hideFlags = HideFlags.DontSave }; map.Create(); Shader.SetGlobalTexture("_BGC_Shadow", map); drawn = 0; if (depth == null) depth = new Material(Kit.Depth) { hideFlags = HideFlags.DontSave }; if (cb == null) cb = new CommandBuffer { name = "casino shadows" };
            }
            if (Time.unscaledTime > nextList) List(); cb.Clear(); LastDraws = 0; if (drawn < N) { for (int k = 0; k < 2 && drawn < N; k++) Draw(drawn++); } else { turn++; Draw(turn % 4 != 0 ? Near(turn / 4 * 3 + turn % 4 - 1) : turn / 4 % N); } Graphics.ExecuteCommandBuffer(cb);
        }
        readonly int[] order = new int[N]; readonly float[] key = new float[N];
        /// <summary>Takes turns between the three lights closest to the player.</summary>
        int Near(int k) { Vector3 h = c.HeadLocal(c.Hall); for (int i = 0; i < N; i++) { order[i] = i; Vector3 d = (Vector3)Lights.Local[i] - h; d.y = 0; key[i] = d.sqrMagnitude; } Array.Sort(key, order); return order[k % 3]; }
        void Draw(int i)
        {
            Vector3 l = Lights.Local[i]; float reach = Lights.Range(i); cb.SetRenderTarget(map, 0, CubemapFace.Unknown, i); cb.ClearRenderTarget(true, false, Color.clear); if (l.y < 0) return; cb.SetGlobalVector(From, l); Vector3 w = c.Hall.TransformPoint(l);
            foreach (var r in cast) { if (r == null || !r.enabled || !r.gameObject.activeInHierarchy) continue; var b = r.bounds; if (b.min.y > w.y - .35f) continue; float x = Mathf.Max(0, Mathf.Abs(b.center.x - w.x) - b.extents.x), z = Mathf.Max(0, Mathf.Abs(b.center.z - w.z) - b.extents.z); if (x * x + z * z > reach * reach) continue; cb.DrawRenderer(r, depth, 0, 0); LastDraws++; }
        }
    }

    /// <summary>Pieces of the game itself around the hall: note lanes with sabers at the end, light rings, lasers, crossed sabers and the 8x multiplier.</summary>
    public class Home : MonoBehaviour
    {
        const int Lane = 9; const float Far = 28.6f, Cut = 3.4f, Speed = 1.7f, Y = 2.98f, X = 6.02f;
        class Item { public Transform T; public Renderer Whole; public GameObject A, B; public float At; public bool Bomb; } readonly List<Item> items = new List<Item>(); readonly List<Transform> rings = new List<Transform>(), lasers = new List<Transform>(); Transform[] blade; float[] swing; Transform fill; readonly List<Renderer> dots = new List<Renderer>();

        public static Home Make(Casino c)
        {
            var g = Kit.Node(c.Hall, "beat saber extras"); var q = g.AddComponent<Home>(); var t = g.transform; var b = new MB(); q.blade = new Transform[2]; q.swing = new float[2];
            var bomb = Bomb().Build("bomb"); for (int s = 0; s < 2; s++)
            {
                float x = s == 0 ? -X : X; Color col = s == 0 ? Mat.Red : Mat.Blue; b.K = Mat.Neon(col, .85f); foreach (int k in new[] { -1, 1 }) b.Rod(new Vector3(x + k * .24f, Y - .26f, Cut - .5f), new Vector3(x + k * .24f, Y - .26f, Far), .008f, 8); b.K = Mat.Black; for (float z = Cut + 1; z < Far; z += 2) b.Rod(new Vector3(x - .24f, Y - .262f, z), new Vector3(x + .24f, Y - .262f, z), .005f, 6); b.K = Mat.Gold; for (int k = 0; k < 5; k++) foreach (int e in new[] { -1, 1 }) b.Rod(new Vector3(x + e * .24f, Y - .26f, 5 + k * 5.6f), new Vector3(x + e * .24f, k == 0 ? 4.95f : 5.2f, 5 + k * 5.6f), .004f, 6);
                var whole = new MB().Note(Vector3.zero, .27f, col).Build("lane note"); var half = Half(col).Build("half note");
                for (int i = 0; i < Lane; i++) { bool bm = i % 5 == 3; var n = Kit.Node(t, "lane item").transform; var it = new Item { T = n, At = (i + s * .5f) * (Far - Cut) / Lane, Bomb = bm }; it.Whole = Kit.Go(n, "note", bm ? bomb : whole, Kit.Solid).GetComponent<Renderer>(); if (!bm) { it.A = Kit.Go(n, "half", half, Kit.Solid); it.B = Kit.Go(n, "half", half, Kit.Solid); } n.localPosition = new Vector3(x, Y, Far); n.localRotation = Quaternion.Euler(0, 0, new[] { 0, 90, 180, -90, 45, 0, -45, 180, 135 }[i]); q.items.Add(it); }
                var m = new MB(); m.Saber(new Vector3(0, 0, 0), new Vector3(0, .95f, 0), col, .015f); q.blade[s] = m.Go(t, "lane saber").transform; q.blade[s].localPosition = new Vector3(x + (s == 0 ? -.5f : .5f), Y - .1f, Cut - .02f);
            }
            for (int i = 0; i < 4; i++) { var m = new MB(); float r = .82f + .06f * (i % 2); var sq = MB.Rounded(Vector3.zero, r * 2, r * 2, .12f); m.K = Mat.Black; m.Tube(sq, .035f, true, 10); m.K = Mat.Neon(i % 2 == 0 ? Mat.Red : Mat.Blue); m.Tube(MB.Rounded(Vector3.back * .036f, r * 2, r * 2, .12f), .012f, true, 8); m.Tube(MB.Rounded(Vector3.forward * .036f, r * 2, r * 2, .12f), .012f, true, 8); var n = m.Go(t, "ring").transform; n.localPosition = new Vector3(0, 3.72f, new[] { 11.75f, 12.1f, 15.3f, 15.65f }[i]); q.rings.Add(n); }
            for (int s = -1; s < 2; s += 2) for (int i = 0; i < 5; i++) { var m = new MB { K = Mat.Neon(s < 0 ? Mat.Red : Mat.Blue, .9f) }; m.Rod(Vector3.zero, Vector3.up * 2.3f, .009f, 8); var n = m.Go(t, "beam").transform; n.localPosition = new Vector3(s * 7.4f, 2.62f, 31.55f); q.lasers.Add(n); b.K = Mat.Black; if (i == 0) { b.Sphere(new Vector3(s * 7.4f, 2.62f, 31.6f), .07f, 18); } }
            foreach (int s in new[] { -1, 1 }) { Vector3 o = new Vector3(s * 9.65f, 2.72f, .24f), d = new Vector3(.62f, .72f, 0), e = new Vector3(-.62f, .72f, 0); b.Saber(o - d, o + d, Mat.Red, .02f); b.Saber(o - e + Vector3.forward * .05f, o + e + Vector3.forward * .05f, Mat.Blue, .02f); b.K = Mat.Gold; b.Rod(o + Vector3.back * .1f, o + Vector3.forward * .075f, .018f, 12); } // crossed on the wall by the entrance
            // the multiplier ring from the game, above the way out
            var at = new Vector3(0, 3.78f, .3f); b.At(at.x, at.y, at.z, 0, 180); b.K = Mat.Black; b.Plate(Vector3.zero, .9f, .9f, .449f, .04f, .02f); b.Origin(); var text = Kit.Text(t, "<size=70%>x</size>8", at + Vector3.forward * .008f, .2f, Color.white, .6f, TextAlignmentOptions.Center, Quaternion.Euler(0, 180, 0)); for (int i = 0; i < 24; i++) { float a = i * Mathf.PI / 12, a1 = a + Mathf.PI / 12 * .7f; var m = new MB { K = new Mat(Color.white, .3f) }; m.Tube(new[] { P(a), P((a + a1) / 2), P(a1) }, .014f, false, 8); var n = m.Go(t, "dot"); n.transform.localPosition = at + Vector3.forward * .015f; q.dots.Add(n.GetComponent<Renderer>()); }
            b.Go(t, "extras"); return q;
        }
        static Vector3 P(float a) { return new Vector3(-Mathf.Sin(a) * .36f, Mathf.Cos(a) * .36f, 0); }
        /// <summary>The left half of a note, with the glowing cut face the game shows.</summary>
        static MB Half(Color col) { var b = new MB { K = new Mat(col * .55f, .85f, .2f, .06f) }; const float s = .27f; b.Box(new Vector3(-s / 4, 0, 0), new Vector3(s / 2, s, s), s * .12f); b.K = Mat.Neon(Color.Lerp(col, Color.white, .4f), .95f); b.Box(new Vector3(-.001f, 0, 0), new Vector3(.004f, s * .8f, s * .8f), .001f); return b; }
        static MB Bomb()
        {
            var b = new MB { K = new Mat(Mat.Hex(0x15151b), .8f, .4f) }; b.Sphere(Vector3.zero, .1f, 22); for (int i = 0; i < 18; i++) { float y = 1 - (i + .5f) / 9, r = Mathf.Sqrt(1 - y * y), a = i * 2.39996f; Vector3 d = new Vector3(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r); b.X = Matrix4x4.TRS(d * .092f, Quaternion.FromToRotation(Vector3.up, d), Vector3.one); b.Round(Vector3.zero, 10, 1, 1, 0, 360, 0, new Vector2(.022f, 0), new Vector2(.01f, .025f), new Vector2(0, .062f)); } return b.Origin();
        }
        void Update()
        {
            float t = Time.time, dt = Mathf.Min(Time.deltaTime, .05f); foreach (var i in items)
            {
                i.At += dt * Speed; float len = Far - Cut, z = Far - i.At; bool cut = !i.Bomb && i.At > len; float over = i.At - len; Vector3 p = i.T.localPosition; if (i.At > len + 1.5f) { i.At -= len + 1.5f; z = Far - i.At; cut = false; over = i.At - len; }
                if (i.Whole.enabled == cut) { i.Whole.enabled = !cut; if (cut) swing[p.x < 0 ? 0 : 1] = 1; } float grow = Kit.Ease(i.At / 1.2f) * (i.Bomb ? Kit.Ease((len + 1.4f - i.At) / .7f) : 1); i.T.localScale = Vector3.one * Mathf.Max(.001f, grow); i.T.localPosition = new Vector3(p.x, Y, z); if (i.Bomb) { i.T.Rotate(20 * dt, 34 * dt, 0, Space.Self); continue; } if (i.A.activeSelf != cut) { i.A.SetActive(cut); i.B.SetActive(cut); } if (!cut) continue;
                float u = Mathf.Clamp01(over / Speed / .75f), side = u * .5f, small = Mathf.Max(.001f, 1 - u * u); i.A.transform.localPosition = new Vector3(-side, 0, 0); i.A.transform.localRotation = Quaternion.Euler(0, u * 70, u * 50); i.A.transform.localScale = Vector3.one * small; i.B.transform.localPosition = new Vector3(side, 0, 0); i.B.transform.localRotation = Quaternion.Euler(0, 0, 180) * Quaternion.Euler(0, u * 70, u * 50); i.B.transform.localScale = Vector3.one * small;
            }
            for (int s = 0; s < 2; s++) { swing[s] = Mathf.MoveTowards(swing[s], 0, dt * 2.6f); float o = s == 0 ? -1 : 1, k = Mathf.Sin(swing[s] * Mathf.PI); blade[s].localRotation = Quaternion.Euler(-14 + k * 30, 0, o * (12 - k * 92)); }
            for (int i = 0; i < rings.Count; i++) rings[i].localRotation = Quaternion.Euler(0, 0, t * (i < 2 ? 9 : -9) + i * 14 + Mathf.Sin(t * .3f) * 25); for (int i = 0; i < lasers.Count; i++) { int k = i % 5; float s = i < 5 ? 1 : -1; lasers[i].localRotation = Quaternion.Euler(0, 0, s * ((k - 2) * 21 + Mathf.Sin(t * .45f + k * .5f) * 16)); }
            float full = Mathf.Repeat(t * 3, 34); for (int i = 0; i < dots.Count; i++) Kit.Tint(dots[i], i < full ? Color.white : new Color(.2f, .2f, .24f), i < full ? .9f : 0);
        }
    }
}
