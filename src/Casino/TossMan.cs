using System;
using System.Collections.Generic;
using UnityEngine;

#if NEWGAME
using PhysicMaterial = UnityEngine.PhysicsMaterial; using PhysicMaterialCombine = UnityEngine.PhysicsMaterialCombine;
#endif

namespace BeatGamesCasino
{
    /// <summary>Tells the toss man when something bumps into one of his bones.</summary>
    public class BodyPart : MonoBehaviour
    {
        public TossMan Man; public int Bone;
        void OnCollisionEnter(Collision c) { var g = c.rigidbody != null ? c.rigidbody.GetComponent<Grab>() : null; if (g != null && !g.Held && TossMan.IsNote(g)) Man.Struck(Bone, c.contactCount > 0 ? c.GetContact(0).point : transform.position, Man.Incoming(g, -c.relativeVelocity)); }
    }

    /// <summary>
    /// The guest by the Note Toss. Hit him with a note and he goes down as a proper ragdoll, lies there for a moment, gets back on his feet and walks back to his spot.
    /// </summary>
    public class TossMan : Guest
    {
        public enum State { Standing, Down, Rising, Walking }
        public const int Event = 253; const float Least = 1.5f; // metres per second
        static readonly int[] Solid = { Figure.Hips, Figure.Chest, Figure.HeadB, Figure.UpperL, Figure.UpperR, Figure.LowerL, Figure.LowerR, Figure.ThighL, Figure.ThighR, Figure.ShinL, Figure.ShinR };
        static readonly float[] Weight = { 9, 13, 4.5f, 2, 2, 1.6f, 1.6f, 6, 6, 3.6f, 3.6f };
        readonly Rigidbody[] rb = new Rigidbody[Figure.Bones]; readonly Collider[] col = new Collider[Figure.Bones]; readonly List<ConfigurableJoint> joints = new List<ConfigurableJoint>(); static PhysicMaterial cloth;
        public State Now { get; private set; } public int Falls { get; private set; } float since, still, nextTold, stride; Vector3 pos; float yaw; Figure.Stance crouch; readonly Vector3[] p0 = new Vector3[Figure.Bones], p1 = new Vector3[Figure.Bones]; readonly Quaternion[] q0 = new Quaternion[Figure.Bones], q1 = new Quaternion[Figure.Bones]; readonly Vector3[] last = new Vector3[6];
        public Figure Body { get { return f; } } public Rigidbody Part(int i) { return rb[i]; } public Vector3 Place { get { return pos; } }

        public static new TossMan Make(Transform hall, float x, float z, float yaw, Color c)
        {
            var g = Kit.Node(hall, "toss man", new Vector3(x, 0, z), Quaternion.Euler(0, yaw, 0)); var q = g.AddComponent<TossMan>(); q.f = new Figure(g.transform, c, false); q.ph = x * 3 + z; q.Tick(0); q.Flesh(); return q;
        }
        public static bool IsNote(Grab g) { return g.name == "loose note"; }
        void Flesh()
        {
            if (cloth == null) cloth = new PhysicMaterial("casino cloth") { dynamicFriction = .75f, staticFriction = .85f, bounciness = .04f, frictionCombine = PhysicMaterialCombine.Maximum, hideFlags = HideFlags.DontUnloadUnusedAsset };
            for (int i = 0; i < Solid.Length; i++)
            {
                int k = Solid[i]; var g = f.Bone[k].gameObject; var part = g.AddComponent<BodyPart>(); part.Man = this; part.Bone = k; Collider c;
                if (k == Figure.HeadB) { var s = g.AddComponent<SphereCollider>(); s.radius = .118f; s.center = new Vector3(0, .005f, 0); c = s; }
                else if (k == Figure.Chest) { var s = g.AddComponent<CapsuleCollider>(); s.direction = 0; s.radius = .118f; s.height = .34f; s.center = new Vector3(0, -.12f, 0); c = s; }
                else if (k == Figure.Hips) { var s = g.AddComponent<CapsuleCollider>(); s.direction = 0; s.radius = .108f; s.height = .32f; s.center = new Vector3(0, .05f, 0); c = s; }
                else { bool arm = k >= Figure.UpperL && k <= Figure.LowerR, low = k == Figure.LowerL || k == Figure.LowerR, shin = k >= Figure.ShinL; float l = arm ? low ? Figure.Low + .11f : Figure.Up : shin ? Figure.Shin + .07f : Figure.Thigh, r = arm ? .043f : shin ? .056f : .07f; var s = g.AddComponent<CapsuleCollider>(); s.direction = 2; s.radius = r; s.height = l + r; s.center = new Vector3(0, 0, l / 2); c = s; }
                c.sharedMaterial = cloth; col[k] = c; var b = g.AddComponent<Rigidbody>(); b.mass = Weight[i]; b.isKinematic = true; b.interpolation = RigidbodyInterpolation.None; b.drag = .08f; b.angularDrag = .6f; b.solverIterations = 14; b.solverVelocityIterations = 4; b.maxDepenetrationVelocity = 2.5f; b.maxAngularVelocity = 18; rb[k] = b;
            }
            for (int i = 0; i < Solid.Length; i++) for (int j = i + 1; j < Solid.Length; j++) { int a = Solid[i], b = Solid[j]; if (Near(a, b)) Physics.IgnoreCollision(col[a], col[b]); } Physics.IgnoreCollision(col[Figure.ThighL], col[Figure.ThighR]);
        }
        /// <summary>Parts that overlap by nature: neighbours, and neighbours of neighbours.</summary>
        static bool Near(int a, int b) { Func<int, int> up = k => k < 0 ? -1 : Figure.Parent[k]; int pa = up(a), pb = up(b); return pa == b || pb == a || pa == pb && pa >= 0 || up(pa) == b || up(pb) == a; }

        // ---- being hit. How the note flew decides everything: the collision itself only tells what was left of it afterwards, so its flight is noted down before every physics step
        readonly Dictionary<Grab, Vector3[]> flight = new Dictionary<Grab, Vector3[]>();
        void FixedUpdate() { var l = Casino.I != null ? Casino.I.Lounge : null; if (l == null) return; foreach (var g in l.Notes) { if (g == null) continue; Vector3[] m; if (!flight.TryGetValue(g, out m)) flight[g] = m = new Vector3[1]; m[0] = g.Body.isKinematic ? Vector3.zero : g.Body.velocity; } }
        public Vector3 Incoming(Grab g, Vector3 fallback) { Vector3[] m; return flight.TryGetValue(g, out m) && m[0].sqrMagnitude > .25f ? m[0] : fallback; }
        public void Struck(int bone, Vector3 point, Vector3 v)
        {
            if (v.magnitude < Least || Now == State.Down && since < .15f) return; Fall(bone, point, v); if (Time.time < nextTold) return; nextTold = Time.time + .4f; var h = Casino.I.Hall; Vector3 p = h.InverseTransformPoint(point), d = h.InverseTransformVector(v); Casino.I.Share(Event, new[] { bone, (int)(p.x * 1000), (int)(p.y * 1000), (int)(p.z * 1000), (int)(d.x * 100), (int)(d.y * 100), (int)(d.z * 100) });
        }
        /// <summary>Someone else hit him with a note.</summary>
        public void Told(int[] d) { if (d.Length < 7 || d[0] < 0 || d[0] >= Figure.Bones || rb[d[0]] == null || Time.time < nextTold) return; nextTold = Time.time + .4f; var h = Casino.I.Hall; Vector3 p = new Vector3(d[1], d[2], d[3]) / 1000f; if ((p - pos - transform.localPosition).sqrMagnitude > 25) return; Fall(d[0], h.TransformPoint(p), Vector3.ClampMagnitude(h.TransformVector(new Vector3(d[4], d[5], d[6]) / 100f), 12)); }
        /// <summary>
        /// He goes the way the note was going, as hard as it was thrown. Where it lands turns him: a head shot throws him on his back, a shoulder spins him round,
        /// a low one takes his feet away. A lob only makes him sink down.
        /// </summary>
        void Fall(int bone, Vector3 point, Vector3 v)
        {
            v = Vector3.ClampMagnitude(v, 15); float speed = v.magnitude, hard = Mathf.InverseLerp(Least, 11, speed); Vector3 way = v / Mathf.Max(speed, .01f);
            if (Now != State.Down) { Falls++; Now = State.Down; since = still = 0; Limp(); foreach (int k in Solid) { rb[k].isKinematic = false; rb[k].velocity = rb[k].angularVelocity = Vector3.zero; } Casino.I.Sfx.Play("bump", f.Bone[Figure.Chest].position, .3f + hard * .5f, 1 - hard * .3f); }
            Vector3 mid = Vector3.zero; float all = 0; foreach (int k in Solid) { mid += rb[k].worldCenterOfMass * rb[k].mass; all += rb[k].mass; } mid /= all;
            Vector3 carry = v * Mathf.Lerp(.1f, .3f, hard); carry.y = Mathf.Clamp(carry.y + hard * .9f, -1, 3.2f); Vector3 turn = Vector3.ClampMagnitude(Vector3.Cross(point - mid, v) * Mathf.Lerp(.5f, 1.05f, hard), 7.5f); // like one stiff body being hit at that spot
            foreach (int k in Solid) { rb[k].velocity += carry + Vector3.Cross(turn, rb[k].worldCenterOfMass - mid); rb[k].angularVelocity += turn; }
            float m = rb[bone].mass; rb[bone].AddForceAtPosition(way * (Mathf.Min(m, 5) * speed * .55f), point, ForceMode.Impulse); foreach (int k in Solid) rb[k].WakeUp(); // and the part it hit gives way first
        }
        void Limp()
        {
            foreach (int k in Solid)
            {
                int up = Figure.Parent[k]; if (up < 0) continue; var j = rb[k].gameObject.AddComponent<ConfigurableJoint>(); joints.Add(j); j.connectedBody = rb[up]; j.autoConfigureConnectedAnchor = false; j.anchor = k == Figure.Chest ? new Vector3(0, Figure.HipY * .5f, 0) : k == Figure.HeadB ? new Vector3(0, -.13f, 0) : Vector3.zero; j.connectedAnchor = f.Bone[up].InverseTransformPoint(f.Bone[k].TransformPoint(j.anchor)); j.axis = Vector3.right; j.secondaryAxis = Vector3.up; j.xMotion = j.yMotion = j.zMotion = ConfigurableJointMotion.Locked; j.angularXMotion = j.angularYMotion = j.angularZMotion = ConfigurableJointMotion.Limited; j.enableCollision = false; j.enablePreprocessing = false; j.projectionMode = JointProjectionMode.PositionAndRotation; j.projectionDistance = .03f; j.projectionAngle = 12;
                bool hinge = k == Figure.LowerL || k == Figure.LowerR || k == Figure.ShinL || k == Figure.ShinR; float lo = -40, hi = 40, y = 25, z = 25;
                if (hinge) { float now = Flex(k); lo = now - (k >= Figure.ShinL ? 135 : 140); hi = now - 2; y = z = 4; } else if (k == Figure.UpperL || k == Figure.UpperR) { lo = -80; hi = 80; y = 65; z = 40; } else if (k == Figure.ThighL || k == Figure.ThighR) { lo = -75; hi = 45; y = 30; z = 20; } else if (k == Figure.Chest) { lo = -28; hi = 38; y = 22; z = 22; }
                j.lowAngularXLimit = new SoftJointLimit { limit = Mathf.Max(-177, lo) }; j.highAngularXLimit = new SoftJointLimit { limit = Mathf.Min(177, Mathf.Max(hi, lo + 1)) }; j.angularYLimit = new SoftJointLimit { limit = y }; j.angularZLimit = new SoftJointLimit { limit = z }; float stiff = k == Figure.Chest || k == Figure.HeadB ? 14 : 3; j.rotationDriveMode = RotationDriveMode.Slerp; j.slerpDrive = new JointDrive { positionSpring = stiff, positionDamper = stiff * .22f, maximumForce = 60 }; // a little muscle left, or he folds up like paper
            }
        }
        /// <summary>How far an elbow or knee is bent, in degrees. Straight is 0.</summary>
        public float Flex(int k) { return Vector3.SignedAngle(f.Bone[Figure.Parent[k]].forward, f.Bone[k].forward, f.Bone[Figure.Parent[k]].right); }
        void Stiff() { foreach (var j in joints) if (j != null) DestroyImmediate(j); joints.Clear(); foreach (int k in Solid) if (rb[k] != null && !rb[k].isKinematic) { rb[k].velocity = rb[k].angularVelocity = Vector3.zero; rb[k].isKinematic = true; } }
        void OnDisable() { if (Now == State.Standing) return; Stiff(); Now = State.Standing; pos = Vector3.zero; yaw = 0; Tick(0); }

        // ---- every frame
        protected override void Tick(float dt)
        {
            float t = Time.time + ph; since += dt; if (rb[Figure.Hips] != null && dt > 0) Swatted(dt);
            if (Now == State.Down) { Extremities(); still = rb[Figure.Hips].velocity.magnitude < .25f && rb[Figure.Chest].velocity.magnitude < .3f ? still + dt : 0; if (since > 1.4f && still > .7f || since > 6 || f.Bone[Figure.Hips].localPosition.y < -1) Rise(); return; }
            if (Now == State.Rising)
            {
                float a = Kit.Ease(since / 1.05f), b = Kit.Ease((since - .95f) / 1.15f); var stand = Figure.Moved(Figure.Idle(t, 0), pos, Quaternion.Euler(0, yaw, 0)); var s = Figure.Mix(crouch, stand, b); f.Solve(s, p1, q1); if (a >= 1) { f.Pose(s); if (since > 2.15f) { Now = State.Walking; since = 0; stride = 0; } return; }
                Quaternion[] q = q1; for (int i = 0; i < Figure.Bones; i++) q[i] = Quaternion.Slerp(q0[i], q[i], a); int[] order = { Figure.Hips, Figure.Chest, Figure.HeadB, Figure.UpperL, Figure.UpperR, Figure.LowerL, Figure.LowerR, Figure.HandL, Figure.HandR, Figure.ThighL, Figure.ThighR, Figure.ShinL, Figure.ShinR, Figure.FootL, Figure.FootR };
                foreach (int i in order) { int up = Figure.Parent[i]; Vector3 off0 = up < 0 ? p0[i] : Quaternion.Inverse(q0[up]) * (p0[i] - p0[up]); Vector3 at = up < 0 ? Vector3.Lerp(p0[i], p1[i], a) : Vector3.zero; if (up >= 0) at = f.Bone[up].localPosition + q[up] * Vector3.Lerp(off0, Rest[i], a); f.Bone[i].localPosition = at; f.Bone[i].localRotation = q[i]; }
                return;
            }
            if (Now == State.Walking) { Walk(t, dt); return; } f.Pose(Figure.Moved(Chat(t, dt), pos, Quaternion.Euler(0, yaw, 0)));
        }
        /// <summary>Where each bone sits on its parent once he is in the crouch, taken from the crouch itself.</summary>
        readonly Vector3[] Rest = new Vector3[Figure.Bones];
        void Extremities() { for (int i = 0; i < 2; i++) { Transform l = f.Bone[Figure.LowerL + i], s = f.Bone[Figure.ShinL + i], h = f.Bone[Figure.HandL + i], o = f.Bone[Figure.FootL + i]; h.localRotation = l.localRotation * hand[i]; h.localPosition = l.localPosition + l.localRotation * new Vector3(0, 0, Figure.Low) - h.localRotation * new Vector3(0, 0, .042f); o.localRotation = s.localRotation * foot[i]; o.localPosition = s.localPosition + s.localRotation * new Vector3(0, 0, Figure.Shin); } }
        static readonly Quaternion[] hand = { Quaternion.Euler(0, 180, 0), Quaternion.Euler(0, 180, 0) }, foot = { Quaternion.LookRotation(new Vector3(0, -.94f, .34f), new Vector3(0, -.34f, -.94f)), Quaternion.LookRotation(new Vector3(0, -.94f, .34f), new Vector3(0, -.34f, -.94f)) };
        void Rise()
        {
            Stiff(); Now = State.Rising; since = 0; for (int i = 0; i < Figure.Bones; i++) { p0[i] = f.Bone[i].localPosition; q0[i] = f.Bone[i].localRotation; }
            // he gets up facing the way his head lies, unless that leaves him inside something
            Vector3 hip = p0[Figure.Hips], up = p0[Figure.HeadB] - hip; up.y = 0; if (up.sqrMagnitude < .01f) up = q0[Figure.Hips] * Vector3.back; float want = Quaternion.LookRotation(-up).eulerAngles.y; Vector3 at = new Vector3(hip.x, 0, hip.z); for (int k = 0; k < 14 && !Free(at); k++) at = Vector3.MoveTowards(at, Vector3.zero, .15f); pos = at; yaw = want;
            crouch = new Figure.Stance { Hip = new Vector3(0, .36f, .1f), HipR = Quaternion.Euler(-30, 0, 0), ChestR = Quaternion.Euler(-52, 0, 0), HeadR = Quaternion.Euler(-18, 0, 0), L = new Vector3(-.2f, .06f, -.42f), R = new Vector3(.2f, .06f, -.42f), Lr = Quaternion.Euler(4, 12, 0), Rr = Quaternion.Euler(4, -12, 0), FootL = new Vector3(-.12f, 0, -.05f), FootR = new Vector3(.12f, 0, .02f), FootLr = Quaternion.Euler(0, 9, 0), FootRr = Quaternion.Euler(0, -12, 0) }; crouch = Figure.Moved(crouch, pos, Quaternion.Euler(0, yaw, 0));
            f.Solve(crouch, p1, q1); for (int i = 0; i < Figure.Bones; i++) { int u = Figure.Parent[i]; Rest[i] = u < 0 ? Vector3.zero : Quaternion.Inverse(q1[u]) * (p1[i] - p1[u]); }
        }
        static readonly Collider[] around = new Collider[16];
        bool Free(Vector3 local) { Vector3 w = transform.TransformPoint(local); int n = Physics.OverlapCapsuleNonAlloc(w + Vector3.up * .45f, w + Vector3.up * 1.5f, .24f, around, 1 << Kit.Layer, QueryTriggerInteraction.Ignore); for (int i = 0; i < n; i++) if (around[i].attachedRigidbody == null) return false; return true; }
        void Walk(float t, float dt)
        {
            Vector3 way = -pos; way.y = 0; float left = way.magnitude; if (left > .06f)
            {
                float face = Mathf.Atan2(-way.x, -way.z) * Mathf.Rad2Deg, off = Mathf.Abs(Mathf.DeltaAngle(yaw, face)); yaw = Mathf.MoveTowardsAngle(yaw, face, dt * 210); float v = .95f * Mathf.Clamp01(1.25f - off / 60) * Mathf.Clamp(left * 2.2f, .3f, 1), go = Mathf.Min(left, v * dt); pos += way / left * go; stride += Mathf.Max(go, off > 8 ? dt * .35f : 0); if (since > 14) pos = Vector3.zero; f.Pose(Figure.Moved(Gait(stride, Mathf.Clamp01(v / .6f + off / 120), t), pos, Quaternion.Euler(0, yaw, 0))); return;
            }
            pos = Vector3.zero; float rest = Mathf.Abs(Mathf.DeltaAngle(yaw, 0)); yaw = Mathf.MoveTowardsAngle(yaw, 0, dt * 170); if (rest > .5f) { stride += dt * .4f; settle = 1; f.Pose(Figure.Moved(Gait(stride, Mathf.Clamp01(rest / 40), t), pos, Quaternion.Euler(0, yaw, 0))); return; }
            yaw = 0; settle -= dt * 2.5f; f.Pose(Figure.Mix(Chat(t, dt), Gait(stride, 0, t), Kit.Ease(settle))); if (settle <= 0) { Now = State.Standing; since = 0; }
        }
        float settle = 1;
        /// <summary>One step cycle. Each foot stays put on the floor while the body passes over it, then swings forward.</summary>
        static Figure.Stance Gait(float dist, float k, float t)
        {
            const float Step = .56f; var s = Figure.Idle(t, 0); float c = dist / (2 * Step); Func<float, Vector3> step = ph => { float u = Mathf.Repeat(c + ph, 1); return u < .5f ? new Vector3(0, 0, Mathf.Lerp(-Step / 2, Step / 2, u * 2)) : new Vector3(0, Mathf.Sin((u - .5f) * 2 * Mathf.PI) * .09f, Mathf.Lerp(Step / 2, -Step / 2, Kit.Ease((u - .5f) * 2))); }; Vector3 a = step(0) * k, b = step(.5f) * k; s.FootL += a; s.FootR += b; float w = a.z - b.z; s.Hip.y -= .012f * k + Mathf.Abs(w) * .05f; s.HipR = Quaternion.Euler(0, w * 14, 0); s.ChestR = Quaternion.Euler(-4 * k, -w * 12, 0); s.L += new Vector3(.01f, Mathf.Abs(w) * .05f, -w * .42f); s.R += new Vector3(-.01f, Mathf.Abs(w) * .05f, w * .42f); s.HeadR = Quaternion.Euler(-3 * k, 0, 0); return s;
        }
        /// <summary>A note still in someone's hand counts as well, if it is swung at him.</summary>
        void Swatted(float dt)
        {
            var l = Casino.I.Lounge; if (l == null || dt < 1e-4f) return; for (int i = 0; i < l.Notes.Count && i < last.Length; i++)
            {
                var g = l.Notes[i]; Vector3 at = g.transform.position, v = (at - last[i]) / dt; last[i] = at; if (!g.Held || Now == State.Down || v.magnitude < Least + .5f || v.magnitude > 20) continue; foreach (int k in Solid) if ((col[k].ClosestPoint(at) - at).sqrMagnitude < .1f * .1f) { Struck(k, at, v); break; }
            }
        }
    }
}
