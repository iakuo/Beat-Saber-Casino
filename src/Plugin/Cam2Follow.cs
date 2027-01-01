using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;

namespace BeatGamesCasino
{
    /// <summary>
    /// Camera2 places first person cameras from the head's local pose plus its own copy of the room offset, so it misses the casino moving the
    /// player. This keeps that offset in step, and carries the smoothed camera along so it neither lags nor flies across the map. Optional: does nothing without Camera2.
    /// </summary>
    internal class Cam2Follow
    {
        const BindingFlags BF = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.FlattenHierarchy;
        MethodInfo apply, getPos, getRot; Type follow, view; FieldInfo tPos, tRot; bool looked, on; Vector3 roomPos, lastPos; Quaternion roomRot, lastRot; readonly List<object> smooth = new List<object>();

        void Look()
        {
            looked = true; var a = AppDomain.CurrentDomain.GetAssemblies().FirstOrDefault(x => x.GetName().Name == "Camera2"); if (a == null) return;
            var hook = a.GetType("Camera2.HarmonyPatches.HookRoomAdjust"); view = a.GetType("Camera2.Behaviours.Cam2"); follow = a.GetType("Camera2.Middlewares.Smoothfollow"); var tr = a.GetType("Camera2.Utils.Transformer"); if (hook == null) { Plugin.Log.Warn("This Camera2 version is not supported, its cameras will stay in the menu"); return; }
            apply = hook.GetMethod("ApplyCustom", BF); getPos = hook.GetMethod("get_position", BF); getRot = hook.GetMethod("get_rotation", BF); if (tr != null) { tPos = tr.GetField("position", BF); tRot = tr.GetField("rotation", BF); }
            if (apply == null || getPos == null || getRot == null) { apply = null; Plugin.Log.Warn("This Camera2 version is not supported, its cameras will stay in the menu"); } else Plugin.Log.Info("Camera2 found, its cameras will follow into the casino");
        }
        static object Get(object o, string prop) { if (o == null) return null; for (var t = o.GetType(); t != null; t = t.BaseType) { var m = t.GetMethod("get_" + prop, BF | BindingFlags.DeclaredOnly); if (m != null) return m.Invoke(o, null); } return null; }

        /// <summary>Call before the player is first moved.</summary>
        public void Begin(Transform space)
        {
            Try(() =>
            {
                if (!looked) Look(); if (apply == null) return; roomPos = (Vector3)getPos.Invoke(null, null); roomRot = (Quaternion)getRot.Invoke(null, null); lastPos = space.position; lastRot = space.rotation; smooth.Clear(); on = true;
                if (follow == null || tPos == null || tRot == null) return;
                foreach (var f in UnityEngine.Object.FindObjectsOfType(follow, true)) { var s = Get(Get(f, "settings"), "Smoothfollow"); var x = s == null ? null : s.GetType().GetField("transformer", BF)?.GetValue(s); if (x != null) smooth.Add(x); }
            });
        }
        /// <summary>Call after every move or turn of the play space.</summary>
        public void Moved(Transform space) { if (on) Try(() => { Carry(space); apply.Invoke(null, new object[] { space.position, space.rotation }); }); }
        /// <summary>Call whenever the play space is put back where it was. Following stays on, because walking out moves the player again after this.</summary>
        public void End(Transform space) { if (on) Try(() => { Carry(space); apply.Invoke(null, new object[] { roomPos, roomRot }); }); }

        /// <summary>For FPFC, where the camera moves within its space: only the smoothing has to jump along.</summary>
        public void Shift(Vector3 d) { if (on) Try(() => { foreach (var x in smooth) tPos.SetValue(x, (Vector3)tPos.GetValue(x) + d); }); }

        readonly HashSet<Camera> first = new HashSet<Camera>(); float nextViews;
        /// <summary>For FPFC: whether this is one of Camera2's first person cameras.</summary>
        public bool Shows(Camera c)
        {
            if (!on || view == null) return false; if (Time.unscaledTime > nextViews) { nextViews = Time.unscaledTime + 1; first.Clear(); try { foreach (var v in UnityEngine.Object.FindObjectsOfType(view)) { var s = Get(v, "settings"); var k = Get(v, "UCamera") as Camera; object type = Get(s, "type"); if (k != null && type != null && type.ToString() == "FirstPerson") first.Add(k); } } catch (Exception e) { view = null; Plugin.Log.Warn("Camera2's cameras could not be read: " + e.Message); } } return first.Contains(c);
        }

        void Carry(Transform space)
        {
            Quaternion turn = space.rotation * Quaternion.Inverse(lastRot); foreach (var x in smooth) { tPos.SetValue(x, space.position + turn * ((Vector3)tPos.GetValue(x) - lastPos)); tRot.SetValue(x, turn * (Quaternion)tRot.GetValue(x)); }
            lastPos = space.position; lastRot = space.rotation;
        }
        void Try(Action a) { try { a(); } catch (Exception e) { apply = null; on = false; Plugin.Log.Warn("Camera2 follow turned off: " + e); } }
    }
}
