using UnityEngine;
using UnityEngine.Rendering;

namespace BeatGamesCasino
{
    /// <summary>What playing with a mouse needs and a headset does not: a crosshair, the counter in a corner of the screen, and a view that can bob along with your steps.</summary>
    public partial class Casino
    {
        Transform aim, aimOn; Camera eye, seen, drawing; bool desk, bobbing; Vector3 bob, eyeWas, seenWas; Quaternion eyeTurn, seenTurn; int foot = 1; float bobSize;

        /// <summary>Called every frame inside, after walking.</summary>
        void Desk()
        {
            if (!Host.Mouse) { DeskOff(); return; } var h = Host.Head; if (bobbing) BobOff(drawing);
            if (!desk) { desk = true; eye = h.GetComponent<Camera>(); Camera.onPreCull += BobOn; Camera.onPostRender += BobOff; RenderPipelineManager.beginCameraRendering += BobOn; RenderPipelineManager.endCameraRendering += BobOff; }
            // as close as the camera can draw, so that walls and tables never cover it
            var v = seen != null && seen.gameObject.activeInHierarchy ? seen : eye; float z = Mathf.Max(.16f, v != null ? v.nearClipPlane * 1.5f : 0), high = z * Mathf.Tan((v != null ? v.fieldOfView : 80) * .5f * Mathf.Deg2Rad), wide = high * (v != null ? v.aspect : 1.78f), k = high * 1.9f;
            if (aim == null)
            {
                aim = Kit.Node(h, "crosshair").transform; var a = new MB { K = Mat.Black }; a.Cyl(0, 0, 0, .0115f, .0004f, 20, .0001f); a.K = Mat.Neon(Color.white, .9f); a.Cyl(0, .0006f, 0, .0072f, .0004f, 20, .0001f); a.Go(aim, "dot").transform.localRotation = Quaternion.Euler(-90, 0, 0);
                var l = new Vector3[28]; for (int i = 0; i < l.Length; i++) l[i] = Quaternion.Euler(0, 0, i * 360f / l.Length) * Vector3.up * .03f; var r = new MB { K = Mat.Neon(Mat.GoldC, .9f) }; r.Tube(l, .0028f, true, 6); aimOn = r.Go(aim, "on something").transform;
            }
            aim.localPosition = new Vector3(0, 0, z); aim.localRotation = Quaternion.identity; aim.localScale = Vector3.one * high; bool show = Set.Crosshair && !Moving; if (aim.gameObject.activeSelf != show) aim.gameObject.SetActive(show); bool over = pointer.Busy(1) || pointer.Near; if (aimOn.gameObject.activeSelf != over) aimOn.gameObject.SetActive(over);
            if (hud.parent != h) hud.SetParent(h, false); hud.localRotation = Quaternion.identity; hud.localScale = Vector3.one * k; hud.localPosition = new Vector3(-wide + .125f * k, -high + .075f * k, z); if (hud.gameObject.activeSelf == Moving) hud.gameObject.SetActive(!Moving);
            ReachTick(); EmoteTick(gaitSize > .3f, Time.deltaTime); ShowHands();
        }
        void DeskOff()
        {
            if (!desk) return; desk = false; Camera.onPreCull -= BobOn; Camera.onPostRender -= BobOff; RenderPipelineManager.beginCameraRendering -= BobOn; RenderPipelineManager.endCameraRendering -= BobOff; if (bobbing) BobOff(drawing); bob = Vector3.zero; seen = null; reachAt = -9; reach = 0; EmoteOff(); if (aim != null) Destroy(aim.gameObject); aim = null; if (hud != null) { hud.SetParent(null, false); hud.localScale = Vector3.one; }
        }
        /// <summary>The way Minecraft does it: a small hop with every step, a lean half as wide to the left and right, and hardly any tilt. Lowest when a footstep sounds.</summary>
        void Bob(bool on, float step, bool run, float dt)
        {
            if (!Host.Mouse || !Set.ViewBobbing) { bob = Vector3.zero; bobSize = 0; return; } bobSize = Mathf.MoveTowards(bobSize, on && !InPit ? run ? .034f : .028f : 0, dt * .1f); float f = Mathf.Clamp01(step);
            bob = Vector3.Lerp(bob, new Vector3(foot * Mathf.Cos(Mathf.PI * f) * .5f, Mathf.Sin(Mathf.PI * f), 0) * bobSize, 1 - Mathf.Exp(-dt * 20));
        }
        // Only the picture moves. The player's real place stays put, so walls, games and other players notice nothing.
        void BobOn(ScriptableRenderContext x, Camera c) { BobOn(c); } void BobOff(ScriptableRenderContext x, Camera c) { BobOff(c); }
        // Camera2 may cover the screen with a first person camera of its own, which trails behind the mouse. While it draws, it looks exactly from the player's eyes, or the crosshair would not show where you point.
        void BobOn(Camera c)
        {
            bool other = c != eye; if (c == null || eye == null || other && !Host.Watches(c)) return; if (bobbing) BobOff(drawing); bobbing = true; drawing = c; var t = eye.transform; eyeWas = t.localPosition; eyeTurn = t.localRotation;
            t.localPosition = eyeWas + eyeTurn * bob; t.localRotation = eyeTurn * Quaternion.Euler(bob.y * 5, 0, bob.x * 6); if (!other) return; seen = c; var w = c.transform; seenWas = w.position; seenTurn = w.rotation; w.SetPositionAndRotation(t.position, t.rotation);
        }
        void BobOff(Camera c)
        {
            if (!bobbing || !ReferenceEquals(c, drawing)) return; bobbing = false; drawing = null; if (eye != null) { eye.transform.localPosition = eyeWas; eye.transform.localRotation = eyeTurn; } if (c != null && c != eye) c.transform.SetPositionAndRotation(seenWas, seenTurn);
        }

        float gait, gaitSize;
        /// <summary>How far the arms have swung, -1 to 1, in time with the steps. 0 when standing.</summary>
        public float ArmSwing { get { return !Host.Mouse ? 0 : foot * Mathf.Cos(Mathf.PI * gait) * gaitSize; } }
        void Gait(bool on, float step, bool run, float dt) { gait = Mathf.Clamp01(step); gaitSize = Mathf.MoveTowards(gaitSize, on ? run ? 1 : .7f : 0, dt * 4); }
        /// <summary>Where a hand hangs when there is no controller for it. Works in any space, as long as its up is up.</summary>
        public static void Resting(Vector3 head, Quaternion look, int i, float swing, out Vector3 p, out Quaternion q)
        {
            Vector3 f = look * Vector3.forward; f.y = 0; var turn = f.sqrMagnitude < .01f ? Quaternion.identity : Quaternion.LookRotation(f); float s = i == 0 ? swing : -swing; p = head + turn * new Vector3(i == 0 ? -.24f : .24f, -.62f + s * s * .05f, .14f + s * .2f); q = turn * Quaternion.Euler(25 - s * 30, 0, 0);
        }

        // ---- a dap without a headset: the right hand swings out, to the nearest hand of somebody in front of you if there is one
        const float ReachOut = .18f, ReachHold = .14f, ReachBack = .3f; float reachAt = -9, reach; Vector3 reachTo; Remote partner; int partnerHand;
        bool Reaching { get { return Host.Mouse && Time.time - reachAt < ReachOut + ReachHold; } }
        static Quaternion Facing(Quaternion look) { Vector3 f = look * Vector3.forward; f.y = 0; return f.sqrMagnitude < .01f ? Quaternion.identity : Quaternion.LookRotation(f); }
        void ReachTick()
        {
            var h = Host.Head; if (Host.Slap && !Moving && !(Menu != null && Menu.Open) && Time.time - reachAt > ReachOut + ReachHold + ReachBack)
            {
                reachAt = Time.time; partner = null; float best = 1.5f; Vector3 eyes = HeadLocal(Hall), ahead = Hall.InverseTransformDirection(Facing(h.rotation) * Vector3.forward); mine[1].Reset();
                foreach (var r in remotes.Values) { if (!r.Shown) continue; Vector3 d = r.State.H - eyes; d.y = 0; if (d.sqrMagnitude > .04f && Vector3.Angle(d, ahead) > 55) continue; r.Armed[2] = r.Armed[3] = true; r.Peak[2] = r.Peak[3] = 0; for (int k = 0; k < 2; k++) { float m = (r.HandAt(k) - eyes).magnitude; if (m < best) { best = m; partner = r; partnerHand = k; } } }
            }
            float t = Time.time - reachAt; if (t >= ReachOut + ReachHold + ReachBack) { reach = 0; partner = null; return; }
            reach = Mathf.SmoothStep(0, 1, t < ReachOut ? t / ReachOut : 1 - (t - ReachOut - ReachHold) / ReachBack); var turn = Facing(h.rotation);
            if (t < ReachOut + ReachHold) { bool there = partner != null && partner.Shown && (partner.HandAt(partnerHand) - HeadLocal(Hall)).sqrMagnitude < 1.7f * 1.7f; reachTo = Quaternion.Inverse(turn) * ((there ? Hall.TransformPoint(partner.HandAt(partnerHand)) : h.TransformPoint(.1f, -.14f, .62f)) - h.position); }
        }
        /// <summary>Something a game puts in the right hand of a player with a mouse.</summary>
        public Transform Grip;
        /// <summary>Where a hand of someone with a mouse is right now: hanging, swinging along with the steps, doing an emote, or held out for a dap.</summary>
        public void DeskHand(Vector3 head, Quaternion look, int i, out Vector3 p, out Quaternion q)
        {
            Resting(head, look, i, ArmSwing, out p, out q); if (i == 1 && Grip != null && Grip.gameObject.activeInHierarchy) { p = Grip.position; q = Grip.rotation; return; } var turn = Facing(look); if (emoteW > 0) { float w = Mathf.SmoothStep(0, 1, emoteW); p = Vector3.Lerp(p, head + turn * emP[i], w); q = Quaternion.Slerp(q, turn * emQ[i], w); } if (i == 0 || reach <= 0) return; p = Vector3.Lerp(p, head + turn * reachTo, reach); q = Quaternion.Slerp(q, turn * Quaternion.Euler(-30, 0, 0), reach);
        }
    }
}
