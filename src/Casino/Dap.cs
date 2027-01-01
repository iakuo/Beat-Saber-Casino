using System;
using UnityEngine;

namespace BeatGamesCasino
{
    /// <summary>A short burst of light and sparks where two hands clap together. A few are kept and reused.</summary>
    public class DapBurst : MonoBehaviour
    {
        const int N = 20; const float Life = .55f; readonly Transform[] bit = new Transform[N]; readonly Renderer[] skin = new Renderer[N]; readonly Vector3[] vel = new Vector3[N]; Transform flash, ring; float age, size; static Mesh spark;
        public static DapBurst Make(Transform hall)
        {
            var g = Kit.Node(hall, "dap"); var q = g.AddComponent<DapBurst>(); if (spark == null) { spark = new MB { K = new Mat(Color.white, .5f) }.Box(0, 0, 0, .011f, .011f, .05f, .003f).Build("dap spark"); spark.hideFlags = HideFlags.DontUnloadUnusedAsset; }
            for (int i = 0; i < N; i++) { var s = Kit.Go(g.transform, "spark", spark, Kit.Solid); q.bit[i] = s.transform; q.skin[i] = s.GetComponent<Renderer>(); }
            q.flash = Kit.Node(g.transform, "flash").transform; Kit.Pool(q.flash, Vector3.zero, .5f, .5f, Kit.Glow, new Color(1, .85f, .6f, 1)); q.flash.GetChild(0).localRotation = Quaternion.Euler(-90, 0, 0);
            var p = new System.Collections.Generic.List<Vector3>(); for (int i = 0; i < 40; i++) { float a = i * Mathf.PI / 20; p.Add(new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)) * .1f); } var b = new MB { K = Mat.NeonW }; b.At(0, 0, 0, -90); b.Tube(p, .003f, true, 6); q.ring = b.Go(g.transform, "ring").transform; g.SetActive(false); return q;
        }
        public void Fire(Vector3 at, float power, Color a, Color b)
        {
            transform.localPosition = at; transform.localRotation = Quaternion.identity; age = 0; size = Mathf.Lerp(.75f, 1.4f, power);
            for (int i = 0; i < N; i++) { Vector3 d = UnityEngine.Random.onUnitSphere; vel[i] = d * UnityEngine.Random.Range(.7f, 1.9f) * size; bit[i].localPosition = d * .03f; bit[i].localScale = Vector3.one; Kit.Tint(skin[i], i % 5 == 0 ? Color.white : i % 2 == 0 ? a : b, 1); }
            gameObject.SetActive(true); Update();
        }
        void Update()
        {
            float dt = Mathf.Min(Time.deltaTime, .05f); age += dt; float k = age / Life; if (k >= 1 || Casino.I == null) { gameObject.SetActive(false); return; } var look = Quaternion.LookRotation(transform.position - Casino.I.Host.Head.position + Vector3.forward * 1e-4f);
            for (int i = 0; i < N; i++) { vel[i] = vel[i] * Mathf.Exp(-dt * 3.2f) + Vector3.down * (2.2f * dt); bit[i].localPosition += vel[i] * dt; if (vel[i].sqrMagnitude > 1e-6f) bit[i].localRotation = Quaternion.LookRotation(vel[i]); bit[i].localScale = Vector3.one * (1 - k) * size; }
            float f = Mathf.Max(0, 1 - age / .16f); flash.rotation = look; flash.localScale = Vector3.one * (f * size); float r = age / .28f; ring.gameObject.SetActive(r < 1); ring.rotation = look; ring.localScale = Vector3.one * (Mathf.Lerp(.2f, 2.2f, Kit.Ease(Mathf.Clamp01(r))) * size);
        }
    }

    public partial class Casino
    {
        /// <summary>How fast two hands must close in on each other, in metres per second, and how near counts as touching.</summary>
        public const float DapSpeed = 1.5f, DapReach = .15f; const float Apart = .27f; const int DapEvent = 254;
        /// <summary>Speed of a hand measured from its owner's head, so walking or turning into someone is not a dap.</summary>
        class HandSpeed { Vector3 last, v; bool has; public Vector3 V { get { return v; } } public void Reset() { has = false; v = Vector3.zero; } public void Tick(Vector3 fromHead, float dt) { if (has && dt > 1e-5f) { Vector3 n = (fromHead - last) / dt; if (n.sqrMagnitude < 144) v = Vector3.Lerp(v, n, 1 - Mathf.Exp(-dt * 40)); } has = true; last = fromHead; } }
        readonly HandSpeed[] mine = { new HandSpeed(), new HandSpeed() }; readonly DapBurst[] bursts = new DapBurst[4]; int burstNext; Vector3 dapAt; float dapTime = -9; bool dapTold; public int Daps { get; private set; }

        void DapTick()
        {
            if (Moving || !Set.Multiplayer || remotes.Count == 0) { mine[0].Reset(); mine[1].Reset(); return; } float dt = Time.deltaTime; Vector3 head = HeadLocal(Hall); bool turning = Mathf.Abs(Host.Stick(1).x) > .2f;
            for (int i = 0; i < 2; i++)
            {
                Vector3 p; if (Host.Mouse) { Quaternion way; DeskHand(Host.Head.position, Host.Head.rotation, i, out p, out way); p = Hall.InverseTransformPoint(p); } else { var h = Host.Palm(i); if (h == null) continue; p = Hall.InverseTransformPoint(h.position); } if (turning || Host.Mouse && (i == 0 || !Reaching) /* arms that swing along while walking are no dap */) mine[i].Reset(); mine[i].Tick(p - head, dt);
                foreach (var r in remotes.Values)
                {
                    if (!r.Shown) continue; for (int k = 0; k < 2; k++)
                    {
                        Vector3 q = r.HandAt(k), d = q - p; float m = d.magnitude; int s = i * 2 + k; if (m > Apart) { r.Armed[s] = true; r.Peak[s] = 0; if (m > .8f) continue; }
                        float closing = m > .03f ? Vector3.Dot(mine[i].V - r.Speed[k].V, d / m) : (mine[i].V - r.Speed[k].V).magnitude; r.Peak[s] = Mathf.Max(closing, r.Peak[s] - dt * 12); // the fastest moment of the swing, not the instant of contact, when the hands are already slowing
                        if (m > DapReach || !r.Armed[s]) continue; if (r.Peak[s] < DapSpeed) { r.Armed[s] = false; continue; } r.Armed[s] = false; Vector3 at = (p + q) / 2; float speed = r.Peak[s];
                        if (!Clap(at, speed, r)) continue; Host.Buzz(i, 1, .12f); Share(DapEvent, new[] { (int)(at.x * 1000), (int)(at.y * 1000), (int)(at.z * 1000), (int)(speed * 100) });
                    }
                }
            }
        }
        /// <summary>Plays one dap. Both people and their games notice the same clap, so a second one at the same place and time is dropped.</summary>
        bool Clap(Vector3 at, float speed, Remote with, bool told = false)
        {
            if (Time.time - dapTime < (told ? .75f : dapTold ? .5f : .3f) && (at - dapAt).sqrMagnitude < .8f * .8f) return false; dapTold = told; dapTime = Time.time; dapAt = at; Daps++; float power = Mathf.InverseLerp(DapSpeed, 5, speed); Sfx.Play("dap" + UnityEngine.Random.Range(1, 5), Hall.TransformPoint(at), Mathf.Lerp(.65f, 1, power), UnityEngine.Random.Range(.95f, 1.06f));
            Burst(Hall.TransformPoint(at), power, with.State.Look ? (Color)with.State.A : Mat.Red, with.State.Look ? (Color)with.State.B : Mat.Blue); return true;
        }
        /// <summary>Sparks and a flash at a spot in the hall.</summary>
        public void Burst(Vector3 world, float power, Color x, Color y) { var b = bursts[burstNext = (burstNext + 1) % bursts.Length]; if (b == null) b = bursts[burstNext] = DapBurst.Make(Hall); b.Fire(Hall.InverseTransformPoint(world), power, x, y); }
        /// <summary>A small prize that floats up and fades.</summary>
        public void Flyer(Vector3 at, string s, float size) { if (Inside) StartCoroutine(FlyerCo(at, s, size)); }
        System.Collections.IEnumerator FlyerCo(Vector3 at, string s, float size) { var t = Kit.Text(Hall, s, Vector3.zero, size, Mat.GoldC, 1); for (float k = 0; k < .8f; k += Time.deltaTime) { t.transform.position = at + Vector3.up * (Kit.Ease(k / .8f) * .22f); t.transform.rotation = Quaternion.LookRotation(t.transform.position - Host.Head.position); t.alpha = Mathf.Clamp01(2.4f - k * 3); yield return null; } Destroy(t.gameObject); }
        void RemoteDap(Remote r, int[] d)
        {
            if (d.Length < 4 || Time.time < r.NextDap) return; r.NextDap = Time.time + .25f; var at = new Vector3(d[0], d[1], d[2]) / 1000f; if ((at - HeadLocal(Hall)).sqrMagnitude > 144 || (at - r.State.H).sqrMagnitude > 4) return; // too far to notice, or not where that player is
            if (!Clap(at, Mathf.Clamp(d[3] / 100f, DapSpeed, 6), r, true)) return; for (int i = 0; i < 2; i++) { var h = Host.Palm(i); if (h != null && (Hall.InverseTransformPoint(h.position) - at).sqrMagnitude < .45f * .45f) Host.Buzz(i, 1, .12f); }
        }
    }
}
