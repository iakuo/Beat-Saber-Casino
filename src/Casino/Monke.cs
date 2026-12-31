using System;
using UnityEngine;

namespace BeatGamesCasino
{
    /// <summary>
    /// Moving with your arms. The hands work exactly as in Gorilla Tag, see GorillaLocomotion.cs. This part stands in for the rigidbody of the original: gravity, solid
    /// walls and a body that hangs low enough for the arms to reach the floor. The left stick stands you up for the tables, until you push off again.
    /// </summary>
    public partial class Casino
    {
        const float Belly = .17f; float floaty; /* until when an admin has turned gravity down */ float Pull { get { return Time.time < floaty ? 2.6f : 9.81f; } } GorillaLocomotion ape; bool monkeOn; float tall = .55f, low, nextPat; static readonly RaycastHit[] feel = new RaycastHit[24];
        public bool Monke { get { return Set.MonkeFound && Set.Monke && !Host.Mouse; } }
        /// <summary>How high the eyes hang over the floor while swinging: low enough to push with bent elbows.</summary>
        float Low { get { return Mathf.Clamp(Set.MonkeHeight, .35f, .9f); } }
        /// <summary>The nearest solid thing on a ball's way. Loose things and buttons don't count.</summary>
        bool Bump(Vector3 from, float r, Vector3 move, out RaycastHit hit) { return Bump(from, r, move, move.magnitude, out hit); }
        bool Bump(Vector3 from, float r, Vector3 way, float len, out RaycastHit hit)
        {
            hit = default(RaycastHit); float m = way.magnitude; if (m < 1e-7f || len <= 0) return false; way /= m; int n = r > 0 ? Physics.SphereCastNonAlloc(from, r, way, feel, len, 1 << Kit.Layer, QueryTriggerInteraction.Ignore) : Physics.RaycastNonAlloc(from, way, feel, len, 1 << Kit.Layer, QueryTriggerInteraction.Ignore); bool any = false; for (int i = 0; i < n; i++) if (feel[i].distance > 0 && feel[i].rigidbody == null && feel[i].collider.transform.IsChildOf(Hall) && (!any || feel[i].distance < hit.distance)) { hit = feel[i]; any = true; } return any;
        }
        /// <summary>Moves the body as far as it can go, sliding along what is in the way.</summary>
        Vector3 Body(Vector3 move)
        {
            Vector3 head = Host.Head.position, done = Vector3.zero; for (int k = 0; k < 3 && move.sqrMagnitude > 1e-10f; k++) { RaycastHit a, b; float len = move.magnitude; Vector3 dir = move / len, low = Chest; bool x = Bump(head + done, Belly, dir * (len + .01f), out a), y = Bump(head + done + low, Belly, dir * (len + .01f), out b); if (!x && !y) { done += move; break; } var h = !y || x && a.distance <= b.distance ? a : b; float go = Mathf.Clamp(h.distance - .01f, 0, len); done += dir * go; move = Vector3.ProjectOnPlane(dir * (len - go), h.normal); }
            Vector3 p = Hall.InverseTransformPoint(head), q = Hall.InverseTransformPoint(head + done), e = InArena ? Here.Clamp(q) : InPit ? Pit.Clamp(q) : Restroom.Clamp(q, p, Min, Max); float top = InArena ? Playground.Y + Here.H - .3f : InPit ? Pit.Y + Pit.H - .2f : Restroom.In(e) ? Restroom.H - .2f : Max.y - .7f; e.y = Mathf.Min(q.y, Mathf.Max(p.y, top)); return Hall.TransformPoint(e) - head;
        }
        SphereCollider skull; Vector3 clear; float clearAt = -9; static readonly Collider[] around = new Collider[32];
        Vector3 Chest { get { return Vector3.down * Mathf.Max(.1f, Mathf.Min(tall, Low) - .42f); } }
        /// <summary>Leaning into a wall moves the body back instead of letting the head in. First along the way the head went, so even a quick lean can't get through, then out of anything it still touches.</summary>
        void KeepOut()
        {
            Vector3 head = Host.Head.position, at = head; if (Time.time - clearAt < .25f && (head - clear).sqrMagnitude < 2.25f)
            {
                at = clear; Vector3 move = head - clear; for (int k = 0; k < 3 && move.sqrMagnitude > 1e-10f; k++) { RaycastHit h; float len = move.magnitude; Vector3 dir = move / len; if (!Bump(at, Belly * .8f, dir * (len + .01f), out h)) { at += move; break; } float go = Mathf.Clamp(h.distance - .01f, 0, len); at += dir * go; move = Vector3.ProjectOnPlane(dir * (len - go), h.normal); }
            }
            if (skull == null) { var g = new GameObject("monke head") { layer = 2 }; g.transform.SetParent(transform, false); skull = g.AddComponent<SphereCollider>(); skull.isTrigger = true; } const float R = Belly + .003f; skull.radius = R; skull.transform.localScale = Vector3.one;
            for (int k = 0; k < 4; k++)
            {
                bool any = false; for (int part = 0; part < 2; part++) { int n = Physics.OverlapSphereNonAlloc(at + (part == 0 ? Vector3.zero : Chest), R, around, 1 << Kit.Layer, QueryTriggerInteraction.Ignore); for (int i = 0; i < n; i++) { var c = around[i]; if (c.attachedRigidbody != null || !c.transform.IsChildOf(Hall)) continue; Vector3 dir; float deep; if (!Physics.ComputePenetration(skull, at + (part == 0 ? Vector3.zero : Chest), Quaternion.identity, c, c.transform.position, c.transform.rotation, out dir, out deep) || deep < 1e-4f) continue; at += dir * (deep + .001f); any = true; } } if (!any) break;
            }
            Vector3 back = at - head; if (back.sqrMagnitude < 1e-10f) return; Host.MoveRig(back); rigY += back.y;
        }
        void Shift(Vector3 d) { d = Body(d); Host.MoveRig(d); rigY += d.y; }
        /// <summary>How high the ground under the body is, in the world.</summary>
        float Ground() { RaycastHit h; Vector3 head = Host.Head.position; float floor = Hall.position.y + (InArena ? Playground.Y : InPit ? Pit.Floor(HeadLocal(Hall)) : 0); return Bump(head, Belly * .8f, Vector3.down * 7, out h) ? Mathf.Max(floor, h.point.y) : floor; }
        void Swing(float dt)
        {
            if (ape == null) ape = new GorillaLocomotion(() => Host.Head.position, i => { var t = Host.Hand(i); return t != null ? Reach(t) : (Vector3?)null; }, d => { Vector3 was = Host.Head.position; Shift(d); return Host.Head.position - was; }, Bump, (Vector3 f, Vector3 way, float len, out RaycastHit hit) => Bump(f, 0, way, len, out hit));
            ape.Base = Hall.position.y + (InArena ? Playground.Y : InPit ? Pit.Y + Pit.Deep : 0); dt = Mathf.Max(dt, .001f); if (!monkeOn) { monkeOn = true; tall = low = Low; clearAt = -9; KeepOut(); ape.InitializeValues(); } else KeepOut();
            if (low != Low) tall = low = Low; float full = Mathf.Max(low, Host.Head.position.y - Hall.position.y - rigY), up = Host.Stick(0).y; bool lift = Mathf.Abs(up) > .6f; if (lift) tall = Mathf.Clamp(tall + up * dt * 1.1f, low, full); tall = Mathf.Min(tall, full);
            if (rising) { ape.Velocity.y = Mathf.Min(8.5f, Mathf.Max(ape.Velocity.y, 0) + (Pull + 16) * dt); if (!(ape.Touching[0] || ape.Touching[1])) airUntil = Mathf.Max(airUntil, Time.time + .05f); } if (fling > 0) { ape.Velocity.y = fling; fling = 0; airUntil = Time.time + .25f; } // a mushroom: the hands let go for a moment
            // through the air, as the physics engine does it for the original
            bool holding = ape.Touching[0] || ape.Touching[1]; Vector3 v = ape.Velocity + Vector3.down * (Pull * dt), was = Host.Head.position; Shift(v * dt); Vector3 flown = Host.Head.position - was, real = flown / dt;
            if (v.y > 0 && real.y < v.y * .5f) v.y = 0; if (Mathf.Abs(real.x) < Mathf.Abs(v.x) * .5f) v.x = real.x; if (Mathf.Abs(real.z) < Mathf.Abs(v.z) * .5f) v.z = real.z;
            // the body rests on what is under it
            float sink = Ground() + tall - Host.Head.position.y; if (sink > -.002f)
            {
                if (v.y < -2.5f) { Host.Buzz(0, .2f, .04f); Host.Buzz(1, .2f, .04f); } if (sink > 0) { float rise = holding ? 0 : Mathf.Min(sink, Mathf.Max(2.6f * dt, sink * (1 - Mathf.Exp(-dt * 18)))); RaycastHit roof; if (rise > 0 && Bump(Host.Head.position, Belly * .8f, Vector3.up * rise, out roof)) rise = Mathf.Max(0, roof.distance - .01f); if (rise > 0) { Host.MoveRig(Vector3.up * rise); rigY += rise; } }
                if (v.y < 0) v.y = 0; flown.y = Mathf.Max(0, flown.y); float slow = Mathf.Exp(-dt * 7); v.x *= slow; v.z *= slow;
            }
            ape.Velocity = v; ape.MaxArm = Blades && InArena ? 2.2f : 1.5f; float quick = TagIt ? 1.08f : 1; ape.MaxJumpSpeed = 6.5f * quick; ape.JumpMultiplier = 1.1f * quick; if (Time.time < airUntil) ape.LetGo();
            else
            {
                bool l = ape.Touching[0], r = ape.Touching[1]; ape.Update(dt, flown); for (int i = 0; i < 2; i++)
                {
                    if (!ape.Touching[i]) continue; Vector3 at = ape.HandPosition(i); bool flat = ape.Normal[i].y > .7f; if (!lift && flat && at.y < Ground() + .25f) tall = Mathf.MoveTowards(tall, low, dt * 3); // pushing off the floor again brings you back down
                    if ((i == 0 ? l : r) || Time.time < nextPat) continue; nextPat = Time.time + .07f; float hard = Mathf.Clamp01(Vector3.Distance(at, reached[i]) / dt * .22f); Host.Buzz(i, .25f + hard * .4f, .03f); if (flat) Sfx.Play("step" + UnityEngine.Random.Range(1, 5), at, .15f + hard * .75f, UnityEngine.Random.Range(1, 1.15f)); // the only step sound here: a hand on the ground, louder the harder it lands
                }
            }
            for (int i = 0; i < 2; i++) reached[i] = ape.HandPosition(i); clear = Host.Head.position; clearAt = Time.time;
        }
        readonly Vector3[] reached = new Vector3[2];
        /// <summary>Turns the player, and the speed the hands have built up with it.</summary>
        void Turn(float degrees) { Host.TurnRig(degrees); if (ape != null && monkeOn) ape.Turn(degrees); }
        /// <summary>Back on your feet: the view returns to standing height, smoothly.</summary>
        void Stand(float dt) { monkeOn = false; float want = InArena ? Playground.Y : InPit ? Pit.Floor(HeadLocal(Hall)) : 0; if (Mathf.Abs(want - rigY) > 1e-4f) LiftTo(Mathf.MoveTowards(rigY, want, dt * 2.6f)); }
        /// <summary>Speed and hold, for the checks.</summary>
        public Vector3 Swinging { get { return ape != null ? ape.Velocity : Vector3.zero; } } public bool Holding { get { return ape != null && (ape.Touching[0] || ape.Touching[1]); } } public float RigY { get { return rigY; } }
    }
}
