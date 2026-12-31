using System.Collections.Generic;
using UnityEngine;

namespace BeatGamesCasino
{
    /// <summary>Red is first in your lobby. Gold, silver and bronze are kept for the global top three.</summary>
    public enum CrownKind { None, Red, Gold, Silver, Bronze }

    public static class Crown
    {
        static readonly Dictionary<CrownKind, Mesh> made = new Dictionary<CrownKind, Mesh>();
        static Color Tone(CrownKind k) { return Mat.Hex(k == CrownKind.Red ? 0xe0182c : k == CrownKind.Gold ? 0xffc23a : k == CrownKind.Silver ? 0xd4dcea : 0xc87a42); }
        /// <summary>About a head wide, standing on its own origin.</summary>
        public static Transform Make(Transform parent, CrownKind k)
        {
            Mesh m; if (!made.TryGetValue(k, out m) || m == null)
            {
                Color c = Tone(k); var metal = new Mat(c, .95f, .6f, .28f); var gem = Mat.Neon(k == CrownKind.Red ? Mat.GoldC : Mat.Hex(0xff3050), .7f); var b = new MB(); const float R = .098f, H = .045f, T = .115f; const int N = 8; b.K = metal;
                for (int i = 0; i < N * 2; i++)
                {   // a band whose top edge zigzags into eight points, seen from both sides
                    float a0 = i * Mathf.PI / N, a1 = (i + 1) * Mathf.PI / N, h0 = i % 2 == 0 ? T : H, h1 = i % 2 == 0 ? H : T, r0 = R + (h0 - H) * .22f, r1 = R + (h1 - H) * .22f; Vector3 d0 = new Vector3(Mathf.Sin(a0), 0, Mathf.Cos(a0)), d1 = new Vector3(Mathf.Sin(a1), 0, Mathf.Cos(a1)), n = (d0 + d1).normalized; Vector3 p0 = d0 * R, p1 = d1 * R, q0 = d0 * r0 + Vector3.up * h0, q1 = d1 * r1 + Vector3.up * h1; b.Poly(n, p0, p1, q1, q0); b.Poly(-n, q0 * .97f, q1 * .97f, p1 * .97f, p0 * .97f);
                }
                b.Tube(Ring(R, .006f), .009f, true, 6); b.Tube(Ring(R * 1.005f, .04f), .005f, true, 6); for (int i = 0; i < N; i++) { float a = i * 2 * Mathf.PI / N; Vector3 d = new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)); b.K = metal; b.Sphere(d * (R + (T - H) * .22f) + Vector3.up * (T + .006f), .0125f, 8); b.K = gem; b.Sphere(d * (R + .003f) + Vector3.up * .023f, .0095f, 8); }
                made[k] = m = b.Build("crown"); m.hideFlags = HideFlags.DontUnloadUnusedAsset;
            }
            return Kit.Go(parent, "crown", m, Kit.Solid).transform;
        }
        static List<Vector3> Ring(float r, float y) { var p = new List<Vector3>(); for (int i = 0; i < 24; i++) { float a = i * Mathf.PI / 12; p.Add(new Vector3(Mathf.Sin(a) * r, y, Mathf.Cos(a) * r)); } return p; }
    }

    public partial class Casino
    {
        string leader; float nextLeader;
        /// <summary>Who has the most Bloqs in the lobby: a player's id, "me", or null while you are alone or the top spot is tied.</summary>
        public string Leader
        {
            get
            {
                if (Time.unscaledTime < nextLeader) return leader; nextLeader = Time.unscaledTime + 1; leader = null; if (!Set.Multiplayer) return null; long top = Wallet.Balance; string who = "me"; int n = 1; foreach (var r in remotes.Values) { if (r.State.Balance < 0 || !r.Fresh || Double(r)) continue; n++; if (r.State.Balance > top) { top = r.State.Balance; who = r.Id; } else if (r.State.Balance == top) who = null; } return leader = n > 1 && top > 0 ? who : null;
            }
        }
        /// <summary>Global rank by player id, 1 to 3. Filled from the global leaderboard.</summary>
        public readonly Dictionary<string, int> GlobalTop = new Dictionary<string, int>();
        public CrownKind CrownFor(string id) { int g; if (GlobalTop.TryGetValue(id, out g) && g >= 1 && g <= 3) return CrownKind.Red + g; /* a global crown outranks the red one */ return Leader == id ? CrownKind.Red : CrownKind.None; }
    }
}
