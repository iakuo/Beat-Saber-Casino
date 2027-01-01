using UnityEngine;

namespace BeatGamesCasino
{
    /// <summary>Your own Beat Saber avatar, seen from your own eyes. On by default without a headset, off by default with one. Nothing of it exists while it is off or you are outside.</summary>
    public partial class Casino
    {
        /// <summary>The layer that Camera2 and avatar mods keep for third person cameras.</summary>
        public const int ThirdPerson = 3;
        IBody own; byte[] ownLook; float nextOwn; bool headHidden;
        /// <summary>Your avatar is there, hands and all, so nothing else should draw your hands.</summary>
        public bool OwnBody { get; private set; }

        void SelfTick()
        {
            if (!(Host.Mouse ? Set.DesktopBody : Set.HeadsetBody) || !Set.BeatAvatars || Bodies == null || MyLook == null) { if (own != null || headHidden) SelfOff(); return; }
            if (Time.unscaledTime > nextOwn)
            {
                nextOwn = Time.unscaledTime + .5f; byte[] want = MyLook(); if (want != null) want = Dress(want);
                if (want == null) { if (own != null) SelfOff(); } else if (own == null) { ownLook = want; try { own = Bodies(Hall, want); own.Own(); } catch (System.Exception e) { nextOwn = Time.unscaledTime + 20; Host.Log("own avatar: " + e.Message); } } else if (!Dresser.Same(ownLook, want)) own.Look(ownLook = want);
            }
            bool on = own != null && own.Ready && !Moving; OwnBody = on; if (own != null) own.Show(on); if (headHidden != on) Host.HideHead(headHidden = on); if (!on) return;
            // the eyes sit at the front of a head, so the body stands a little behind them
            var s = Snapshot(); var h = Host.Head; Quaternion to = Quaternion.Inverse(Hall.rotation); Vector3 p; Quaternion q; if (!Host.Mouse) for (int i = 0; i < 2; i++) if (Host.Palm(i) == null) { Resting(h.position, h.rotation, i, 0, out p, out q); p = Hall.InverseTransformPoint(p); q = to * q; if (i == 0) { s.L = p; s.Lr = q; } else { s.R = p; s.Rr = q; } }
            own.Pose(Hall.InverseTransformPoint(h.position - Facing(h.rotation) * Vector3.forward * .09f), to * h.rotation, s.L, s.Lr, s.R, s.Rr);
        }
        void SelfOff() { if (own != null) own.Destroy(); own = null; ownLook = null; nextOwn = 0; OwnBody = false; if (headHidden) Host.HideHead(headHidden = false); }
    }
}
