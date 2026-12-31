using System;
using System.Linq;
using System.Reflection;
using SiraUtil.Tools.FPFC;
using UnityEngine;

namespace BeatGamesCasino
{
    /// <summary>Walks SiraUtil's FPFC camera. It writes its own position back every frame, so that stored position is what has to change.</summary>
    internal class FlyCam
    {
        const BindingFlags BF = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;
        Transform cam; Behaviour ctl; object state; PropertyInfo pos, yaw, pitch, speed; Vector3 pos0; float yaw0, pitch0; bool held;

        bool Find(Transform head)
        {
            if (ctl != null && cam == head) return true; cam = head; ctl = head.GetComponents<MonoBehaviour>().FirstOrDefault(x => x != null && x.GetType().FullName == "SiraUtil.Tools.FPFC.SimpleCameraController"); if (ctl == null) return false;
            var f = ctl.GetType().GetField("targetCameraState", BF); state = f != null ? f.GetValue(ctl) : null; speed = ctl.GetType().GetProperty("MoveSensitivity", BF); if (state != null) { pos = state.GetType().GetProperty("Position", BF); yaw = state.GetType().GetProperty("Yaw", BF); pitch = state.GetType().GetProperty("Pitch", BF); }
            if (pos != null && yaw != null && pitch != null && speed != null) return true; ctl = null; Plugin.Log.Warn("This SiraUtil version's FPFC camera is not known, moving the play space instead"); return false;
        }
        /// <summary>Remembers the spot in the menu. False if there is nothing to steer.</summary>
        public bool Save(Transform head) { if (!Find(head)) return false; pos0 = (Vector3)pos.GetValue(state); yaw0 = (float)yaw.GetValue(state); pitch0 = (float)pitch.GetValue(state); return true; }
        /// <summary>Returns the move as the camera's parent sees it.</summary>
        public Vector3 Move(Vector3 world) { if (ctl == null) return Vector3.zero; Vector3 d = cam.parent != null ? cam.parent.InverseTransformVector(world) : world; Put((Vector3)pos.GetValue(state) + d); return d; }
        public void Turn(float d) { if (ctl == null) return; yaw.SetValue(state, (float)yaw.GetValue(state) + d); }
        public Vector3 Restore() { if (ctl == null) return Vector3.zero; Vector3 d = pos0 - (Vector3)pos.GetValue(state); yaw.SetValue(state, yaw0); pitch.SetValue(state, pitch0); Put(pos0); return d; }
        void Put(Vector3 p) { pos.SetValue(state, p); if (ctl.isActiveAndEnabled) cam.localPosition = p; }
        /// <summary>Stops SiraUtil's own flying while the casino does the walking, or the camera would go through walls.</summary>
        public void Hold(bool on, IFPFCSettings s) { if (held == on) return; if (ctl == null) { held = false; return; } held = on; speed.SetValue(ctl, on || s == null ? 0f : s.MoveSensitivity); }
    }
}
