using System;
using System.IO;
using System.IO.Compression;
using UnityEngine;

namespace BeatGamesCasino
{
    /// <summary>
    /// The fridge from Jumpscare Saber, knee high, on a robot vacuum. It hides in the casino until somebody finds it, and from then on drives after them the way those
    /// vacuums do: turn on the spot, drive straight on, bump into the furniture, turn away and try again. A click tells it to stay or to come.
    /// </summary>
    public class Fridge : MonoBehaviour
    {
        /// <summary>The model, packed by tools/bake_fridge.py.</summary>
        public static Func<byte[]> Data; static Mesh[] parts; static Mesh disc; const float Size = .3f, R = .2f, Near = 1.15f; static readonly Vector3 Shoulder = new Vector3(.41f, 1.45f, 0), Den = new Vector3(14.04f, 0, 17.9f);
        Casino c; Func<Vector3> owner; Transform body, armR, armL, pupils; Hit hit; TMPro.TextMeshPro say; float sayOff; bool mine; public bool Following { get; private set; } public bool Lost { get { return mine && !c.Set.FridgeFound; } }
        float yaw, speed, back, away, turnTo, stuck, spin, wag, nextHint, nextBump, grown = 1, best; Vector3 lastGoal; static readonly RaycastHit[] hits = new RaycastHit[16]; static readonly Collider[] near = new Collider[16];

        static bool Load()
        {
            if (parts != null && parts[0] != null) return true; byte[] z = Data != null ? Data() : null; if (z == null) return false; using (var r = new BinaryReader(new DeflateStream(new MemoryStream(z), CompressionMode.Decompress)))
            {
                var mats = new Mat[r.ReadByte()]; for (int i = 0; i < mats.Length; i++) { string n = new string(r.ReadChars(r.ReadByte())); Color k = new Color32(r.ReadByte(), r.ReadByte(), r.ReadByte(), 255); mats[i] = n == "Chrome" ? Mat.Chrome : n == "Enamel" ? new Mat(k, .85f) : n == "Eye" || n == "Teeth" ? new Mat(k, .8f, 0, .12f) : n == "Pupil" ? new Mat(k, .95f) : new Mat(k, .4f); }
                var p = new Mesh[r.ReadByte()]; for (int i = 0; i < p.Length; i++)
                {
                    int nv = r.ReadUInt16(), nt = r.ReadUInt16(); var b = new MB(); Vector3 pivot = i == 1 ? Vector3.Scale(Shoulder, new Vector3(-1, 1, 1)) : i == 2 ? Shoulder : Vector3.zero; for (int k = 0; k < nv; k++) { b.K = mats[r.ReadByte()]; var at = new Vector3(r.ReadInt16(), r.ReadInt16(), r.ReadInt16()) / 4000f - pivot; b.Raw(at, new Vector3(r.ReadSByte(), r.ReadSByte(), r.ReadSByte()) / 127f); }
                    for (int k = 0; k < nt * 3; k++) b.Raw(r.ReadUInt16()); p[i] = b.Build("fridge " + i);
                }
                parts = p;
            }
            var d = new MB { K = Mat.Black }; d.Cyl(0, .012f, 0, R, .055f, 40, .012f); d.K = Mat.Dark; d.Cyl(0, .066f, 0, R - .03f, .008f, 40, .003f); d.K = Mat.Neon(Mat.Hex(0x7fe8d0)); var ring = new Vector3[40]; for (int i = 0; i < 40; i++) { float a = i * Mathf.PI / 20; ring[i] = new Vector3(Mathf.Sin(a) * (R + .001f), .04f, Mathf.Cos(a) * (R + .001f)); } d.Tube(ring, .005f, true, 6); d.K = Mat.Neon(Mat.Hex(0x7dff9a)); d.Sphere(new Vector3(0, .072f, R - .045f), .008f, 10); disc = d.Build("robot vacuum"); return true;
        }
        /// <param name="owner">Where the head of the one it belongs to is, in the hall.</param>
        public static Fridge Make(Casino c, bool mine, Func<Vector3> owner)
        {
            try { if (!Load()) return null; } catch (Exception e) { c.Host.Log("fridge: " + e.Message); parts = null; return null; }
            var g = Kit.Go(c.Hall, "fridge", disc, Kit.Solid); var f = g.AddComponent<Fridge>(); f.c = c; f.mine = mine; f.owner = owner; f.body = Kit.Node(g.transform, "body", new Vector3(0, .07f, 0)).transform; f.body.localScale = Vector3.one * Size; Kit.Go(f.body, "fridge body", parts[0], Kit.Solid); f.armR = Kit.Go(f.body, "arm", parts[1], Kit.Solid).transform; f.armR.localPosition = Vector3.Scale(Shoulder, new Vector3(-1, 1, 1)); f.armL = Kit.Go(f.body, "arm", parts[2], Kit.Solid).transform; f.armL.localPosition = Shoulder; f.pupils = Kit.Go(f.body, "pupils", parts[3], Kit.Solid).transform;
            f.hit = Hit.On(g, new Vector3(0, .36f, 0), new Vector3(.42f, .68f, .34f), _ => f.Clicked()); f.hit.Live = mine; if (mine) f.Reset(); else { f.Following = true; f.Hop(); } return f;
        }
        /// <summary>Back to where it hides, or behind you if it is yours. Called when you walk in.</summary>
        public void Reset() { Following = mine ? c.Set.FridgeFound && c.Set.Fridge : true; back = away = speed = stuck = spin = 0; if (Following) Hop(); else { transform.localPosition = Den; yaw = -90; grown = 1; Place(); } }
        void Clicked()
        {
            if (!mine || (c.Host.Head.position - transform.position).sqrMagnitude > 9) return; bool first = !c.Set.FridgeFound; spin = 1; Following = first || !Following; c.Set.FridgeFound = true; c.Set.Fridge = Following; stuck = back = away = 0; Vector3 at = transform.position + Vector3.up * .4f; if (first) { c.Sfx.Play("jackpot", at, .5f); c.Burst(at, .6f, Mat.Hex(0x7fe8d0), Mat.GoldC); Say("FRIDGE!\n<size=55%>It follows you now.\nClick it to make it stay</size>", 7); } else { c.Sfx.Play("tap", at, .5f, Following ? 1.7f : 1.1f); Say(Following ? "COMING!" : "STAYING", 1.6f); }
        }
        void Say(string s, float secs) { if (say == null) say = Kit.Text(transform, "", Vector3.zero, .07f, Mat.GoldC, 1.4f); say.text = s; say.gameObject.SetActive(true); sayOff = Time.time + secs; }
        /// <summary>Whether it would stand in something here.</summary>
        bool Free(Vector3 at) { int n = Physics.OverlapSphereNonAlloc(c.Hall.TransformPoint(at + Vector3.up * .3f), R, near, 1 << Kit.Layer, QueryTriggerInteraction.Ignore); for (int i = 0; i < n; i++) if (near[i].attachedRigidbody == null && near[i].transform.IsChildOf(c.Hall)) return false; return (Restroom.Clamp(at, at, Casino.Min, Casino.Max) - at).sqrMagnitude < .0001f; }
        /// <summary>It was left behind too far: it turns up near its owner again, out of their sight if there is room.</summary>
        void Hop()
        {
            Vector3 o = owner(); o.y = 0; Vector3 look = mine ? c.Hall.InverseTransformDirection(c.Host.Head.forward) : Vector3.forward; float a0 = Mathf.Atan2(-look.x, -look.z) * Mathf.Rad2Deg; for (int i = 0; i < 24; i++) { float a = (a0 + (i % 2 == 0 ? 1 : -1) * (i / 2 % 8) * 22) * Mathf.Deg2Rad, d = 1.5f - i / 8 * .35f; Vector3 at = o + new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)) * d; if (!Free(at)) continue; transform.localPosition = at; Vector3 f = o - at; yaw = Mathf.Atan2(f.x, f.z) * Mathf.Rad2Deg; break; } grown = 0; stuck = back = away = speed = 0; best = 99; Place();
        }
        void Place() { transform.localRotation = Quaternion.Euler(0, yaw + spin * spin * 720, 0); transform.localScale = Vector3.one * Mathf.Max(.01f, Kit.Ease(grown)); }
        /// <summary>How far it can drive that way before it touches something.</summary>
        float Clear(Vector3 dir, float len)
        {
            int n = Physics.SphereCastNonAlloc(transform.position + Vector3.up * .3f, R, c.Hall.TransformDirection(dir), hits, len + .02f, 1 << Kit.Layer, QueryTriggerInteraction.Ignore); float d = len; for (int i = 0; i < n; i++) if (hits[i].rigidbody == null && hits[i].distance > 0 && hits[i].distance - .015f < d && hits[i].collider.transform.IsChildOf(c.Hall)) d = Mathf.Max(0, hits[i].distance - .015f); return d;
        }
        void Update()
        {
            if (c == null || !c.Inside) return; float dt = Mathf.Min(Time.deltaTime, .05f), now = Time.time; Vector3 p = transform.localPosition, o = owner(); bool here = o.y > -1 && o.y < 6; o.y = 0; float dist = (o - p).magnitude; if (grown < 1) grown = Mathf.MoveTowards(grown, 1, dt * 2.5f); if (spin > 0) spin = Mathf.MoveTowards(spin, 0, dt * 1.1f);
            if (Following && here && !c.Moving)
            {
                if (dist > 9 || stuck > 5) { Hop(); p = transform.localPosition; } else if (back > 0) { float d = Clear(Forward(-1), .5f * dt); p += Forward(-1) * d; back -= dt; if (back <= 0) turnTo = yaw + (UnityEngine.Random.value < .5f ? -1 : 1) * UnityEngine.Random.Range(40f, 105f); }
                else
                {
                    bool dodge = away > 0; float want = dodge ? turnTo : dist > .05f ? Mathf.Atan2(o.x - p.x, o.z - p.z) * Mathf.Rad2Deg : yaw, off = Mathf.DeltaAngle(yaw, want); bool go = dodge || dist > (speed > 0 ? Near : Near + .35f); if (go || Mathf.Abs(off) > 50) yaw += Mathf.Clamp(off, -190 * dt, 190 * dt); float top = !go || Mathf.Abs(off) > 14 ? 0 : dodge ? .9f : Mathf.Clamp(dist * .9f, .7f, 4.2f); speed = Mathf.MoveTowards(speed, top, dt * (top < speed ? 9 : 3.5f));
                    if (speed > 0) { float step = speed * dt, d = Clear(Forward(1), step); p += Forward(1) * d; if (d < step - .0005f) { if (now > nextBump && dist < 12) { nextBump = now + .4f; c.Sfx.Play("bump", transform.position, mine ? .16f : .06f, 1.7f); } wag = 1; speed = 0; back = .28f; away = UnityEngine.Random.Range(.7f, 1.7f); } else if (dodge) away -= dt; }
                    if (go && dist > best - .02f) stuck += dt; else stuck = 0; best = go ? Mathf.Min(best + dt * .08f, dist) : 99;
                }
                p = Restroom.Clamp(p, transform.localPosition, Casino.Min, Casino.Max); p.y = 0; transform.localPosition = p;
            }
            else speed = 0; Place(); hit.Live = mine && dist < 3;
            // hanging arms would be out of character: it keeps its T-pose and only wobbles
            wag = Mathf.MoveTowards(wag, 0, dt * 1.6f); float w = Mathf.Sin(now * 21) * 16 * wag + Mathf.Sin(now * 2.3f) * 3 + speed * 2; armR.localRotation = Quaternion.Euler(0, 0, -w); armL.localRotation = Quaternion.Euler(0, 0, w); body.localRotation = Quaternion.Euler(-speed * 1.6f + Mathf.Sin(now * 21) * 4 * wag, 0, Mathf.Sin(now * 9) * speed * .5f); Vector3 e = transform.InverseTransformDirection(c.Hall.TransformDirection(owner() - transform.localPosition - Vector3.up * .5f)).normalized; pupils.localPosition = Vector3.Lerp(pupils.localPosition, new Vector3(Mathf.Clamp(e.x, -.7f, .7f) * .032f, Mathf.Clamp(e.y, -.7f, .7f) * .03f, 0), dt * 9);
            if (say != null && say.gameObject.activeSelf) { if (now > sayOff) say.gameObject.SetActive(false); else { say.transform.position = transform.position + Vector3.up * 1.02f; Vector3 v = say.transform.position - c.Host.Head.position; if (v.sqrMagnitude > .01f) say.transform.rotation = Quaternion.LookRotation(v); } }
            if (Lost && now > nextHint) { nextHint = now + 11; if (dist < 6) c.Sfx.Play("tick", transform.position, .3f, 1.9f); } // a faint beep, for those who listen
        }
        Vector3 Forward(float s) { float a = yaw * Mathf.Deg2Rad; return new Vector3(Mathf.Sin(a) * s, 0, Mathf.Cos(a) * s); }
    }

    public partial class Casino
    {
        Fridge fridge; public Fridge Pet { get { return fridge; } }
        /// <summary>Behind the derby stands a fridge.</summary>
        public void MakePet() { fridge = Fridge.Make(this, true, () => HeadLocal(Hall)); }
        /// <summary>What others see on you besides your avatar: 1 the suit, 2 the fridge that follows you.</summary>
        public int Extras { get { return (Set.Suit ? 1 : 0) | (Set.FridgeFound && Set.Fridge ? 2 : 0); } }
    }
}
