using UnityEngine;

namespace BeatGamesCasino
{
    /// <summary>Emotes for players without a headset, on the number keys. They only move the head and hands that other players see, so every version of the mod shows them. Your own view stays still.</summary>
    public partial class Casino
    {
        public const int Wave = 1, Applaud = 2, PointAt = 3, Cheer = 4, Dance = 5, Floss = 6, Shrug = 7, Facepalm = 8, Bow = 9, Emotes = 9; const int EmoteEvent = 251; const float ClapEvery = .3f; const int ClapCount = 9;
        static readonly float[] Lasts = { 0, 2.4f, ClapEvery * ClapCount + .1f, 2.2f, 2.8f, 1e9f, 1e9f, 1.8f, 2.6f, 2.4f }; // dances go on until you walk or press the key again
        int emote, clapped; float emoteT, emoteW; readonly Vector3[] emP = new Vector3[2]; readonly Quaternion[] emQ = new Quaternion[2]; Vector3 emHead, emTilt; readonly Transform[] gloves = new Transform[2];
        /// <summary>Which emote is playing, 0 for none.</summary>
        public int Emoting { get { return emote; } }

        void EmoteTick(bool walking, float dt)
        {
            int key = Host.Emote; if (key > 0 && key <= Emotes && !Moving && reach <= 0) { if (key == emote) EmoteStop(); else { EmoteStop(); if (emoteW <= 0) { var turn = Facing(Host.Head.rotation); for (int i = 0; i < 2; i++) { Vector3 p; Quaternion q; Resting(Vector3.zero, Quaternion.identity, i, 0, out p, out q); emP[i] = p; emQ[i] = q; } emHead = emTilt = Vector3.zero; } emote = key; emoteT = 0; clapped = 0; if (key == Applaud) Share(EmoteEvent, new[] { Applaud }); } }
            if (emote > 0) { emoteT += dt; if (emoteT > Lasts[emote] || walking && emote >= Dance || reach > 0) EmoteStop(); }
            emoteW = Mathf.MoveTowards(emoteW, emote > 0 ? 1 : 0, dt * 5); if (emote == 0) return;
            float k = 1 - Mathf.Exp(-dt * Mathf.Lerp(12, 80, emoteT / .4f)); Vector3 body, tilt; EmoteBody(emote, emoteT, out body, out tilt); emHead = Vector3.Lerp(emHead, body, k); emTilt = Vector3.Lerp(emTilt, tilt, k);
            for (int i = 0; i < 2; i++) { Vector3 p, fingers, back; EmoteHand(emote, emoteT, i, out p, out fingers, out back); emP[i] = Vector3.Lerp(emP[i], p, k); emQ[i] = Quaternion.Slerp(emQ[i], Quaternion.LookRotation(fingers, back), k); }
            if (emote == Applaud && (int)(emoteT / ClapEvery) > clapped) { clapped = (int)(emoteT / ClapEvery); if (clapped < ClapCount) ClapSound(Host.Head.position + Facing(Host.Head.rotation) * new Vector3(0, -.25f, .42f)); }
        }
        void EmoteStop() { if (emote == Applaud && emoteT < Lasts[Applaud] - .2f) Share(EmoteEvent, new[] { 0 }); emote = 0; }
        void ClapSound(Vector3 at) { Sfx.Play("dap" + Random.Range(1, 5), at, .35f, Random.Range(1.15f, 1.3f)); }

        /// <summary>Hand i, seen from the head of someone looking along z: where it is, where the fingers point and where the back of the hand faces.</summary>
        static void EmoteHand(int e, float t, int i, out Vector3 p, out Vector3 fingers, out Vector3 back)
        {
            float s = i == 0 ? -1 : 1, a; Quaternion q; Resting(Vector3.zero, Quaternion.identity, i, 0, out p, out q); fingers = q * Vector3.forward; back = q * Vector3.up;
            switch (e)
            {
                case Wave: if (i == 0) break; a = Mathf.Sin(t * 10); p = new Vector3(.32f + a * .07f, .0f, .36f); fingers = new Vector3(a * .5f, 1, .05f); back = Vector3.back; break;
                case Applaud: a = Mathf.Abs(Mathf.Sin(Mathf.PI * t / ClapEvery)); p = new Vector3(s * (.028f + .12f * a), -.25f, .42f); fingers = new Vector3(s * .15f * a, .7f, .7f); back = new Vector3(s, 0, 0); break;
                case PointAt: if (i == 0) break; p = new Vector3(.16f, -.12f, .62f); fingers = Vector3.forward; back = new Vector3(.5f, 1, 0); break;
                case Cheer: a = Mathf.Abs(Mathf.Sin(t * 8)); p = new Vector3(s * .33f, .2f + a * .12f, .24f); fingers = new Vector3(s * .25f, 1, 0); back = Vector3.back; break;
                case Dance: a = Mathf.Sin(t * 7.5f) * s; p = new Vector3(s * .27f + Mathf.Sin(t * 3.75f) * .06f, -.27f + a * .13f, .34f); fingers = new Vector3(-s * .25f, .55f + a * .3f, 1); back = new Vector3(s, .4f, 0); break;
                case Floss: a = Mathf.Sin(t * 9); bool front = Mathf.Sin(t * 4.5f) > 0 == (i == 1); p = new Vector3(s * .1f + a * .34f, -.58f, (front ? 1 : -1) * .2f * Mathf.Sqrt(Mathf.Abs(Mathf.Sin(t * 4.5f)))); fingers = new Vector3(a * .6f, -1, .15f); back = Vector3.forward; break;
                case Shrug: p = new Vector3(s * .38f, -.3f, .24f); fingers = new Vector3(s, .25f, .55f); back = new Vector3(0, -1, 0); break;
                case Facepalm: if (i == 0) break; p = new Vector3(.03f, -.07f, .2f); fingers = new Vector3(-.45f, 1, 0); back = Vector3.forward; break;
                case Bow: if (i == 0) { p = new Vector3(-.2f, -.6f, -.16f); break; } p = new Vector3(.03f, -.5f, .4f); fingers = new Vector3(-1, 0, .1f); back = Vector3.forward; break;
            }
        }
        /// <summary>How the head moves along, as others see it: an offset, and a tilt in degrees.</summary>
        static void EmoteBody(int e, float t, out Vector3 move, out Vector3 tilt)
        {
            move = tilt = Vector3.zero; switch (e)
            {
                case Wave: tilt.z = -5; break;
                case Cheer: move.y = Mathf.Abs(Mathf.Sin(t * 8)) * .06f; tilt.x = -8; break;
                case Dance: move = new Vector3(Mathf.Sin(t * 3.75f) * .08f, -Mathf.Abs(Mathf.Sin(t * 3.75f)) * .06f, 0); tilt = new Vector3(Mathf.Sin(t * 7.5f) * 5, Mathf.Sin(t * 3.75f) * 10, -Mathf.Sin(t * 3.75f) * 7); break;
                case Floss: move.x = -Mathf.Sin(t * 9) * .06f; tilt.z = Mathf.Sin(t * 9) * 4; break;
                case Shrug: move.y = -.02f; tilt.z = 12; break;
                case Facepalm: move.y = -.03f; tilt = new Vector3(22, Mathf.Sin(t * 5) * 9, 0); break;
                case Bow: float k = Mathf.SmoothStep(0, 1, t / .5f) * Mathf.SmoothStep(0, 1, (2.3f - t) / .5f); move = new Vector3(0, -.22f, .2f) * k; tilt.x = 48 * k; break;
            }
        }
        /// <summary>Moves the head that others see along with an emote. Works in any space, as long as its up is up.</summary>
        public void EmoteHead(ref Vector3 p, ref Quaternion q) { if (emoteW <= 0) return; float w = Mathf.SmoothStep(0, 1, emoteW); p += Facing(q) * (emHead * w); q = q * Quaternion.Euler(emTilt * w); }

        /// <summary>Your own hands while they do something, if your avatar is not there to show them.</summary>
        void ShowHands()
        {
            var h = Host.Head; for (int i = 0; i < 2; i++)
            {
                bool on = !OwnBody && (emoteW > 0 || i == 1 && reach > 0); var g = gloves[i]; if (g == null) { if (!on) continue; var b = new MB(); Figure.Glove(b, i); g = gloves[i] = b.Go(Hall, "my hand").transform; } if (g.gameObject.activeSelf != on) g.gameObject.SetActive(on); if (!on) continue;
                Vector3 p; Quaternion q; DeskHand(h.position, h.rotation, i, out p, out q); g.SetPositionAndRotation(p, q * Quaternion.Euler(0, 180, 0));
            }
        }
        void EmoteOff() { emote = 0; emoteW = 0; foreach (var g in gloves) if (g != null) Destroy(g.gameObject); gloves[0] = gloves[1] = null; }

        /// <summary>Someone else applauds: the claps are played here at their hands. The number of it tells an older one apart.</summary>
        void RemoteEmote(Remote r, int[] d) { if (d.Length < 1) return; if (d[0] != Applaud) { r.Applause = 0; return; } if (r.Applause == 0 && (r.State.H - HeadLocal(Hall)).sqrMagnitude < 144) { r.Applause = Time.time; StartCoroutine(Applause(r, r.Applause)); } }
        System.Collections.IEnumerator Applause(Remote r, float id)
        {
            for (int k = 1; k < ClapCount; k++) { float next = id + k * ClapEvery; while (Time.time < next) yield return null; if (!Inside || r.Applause != id || !r.Shown) break; ClapSound(Hall.TransformPoint((r.HandAt(0) + r.HandAt(1)) / 2)); } if (r.Applause == id) r.Applause = 0;
        }
    }
}
