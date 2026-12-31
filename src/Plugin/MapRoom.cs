using System;
using System.Linq;
using System.Reflection;
using System.Text;
using HarmonyLib;
using UnityEngine;

namespace BeatGamesCasino
{
    /// <summary>
    /// Takes casino visitors to a Multiplayer+ room to play maps. The caller walks out, opens a room, and its code goes to the casino lobby, where others can
    /// say yes. Opening and joining run what Multiplayer+'s own CREATE and JOIN buttons run, so it signs in and connects the way it always does.
    /// </summary>
    internal static class MapRoom
    {
        static MethodInfo flow, present, create, join; static FieldInfo view; static bool can; enum Step { None, Leaving, Opening, Waiting, Hosting } static Step step; static string code; static bool host; static float at, nextSend, until; static Casino wired;
        /// <summary>Stay in the casino lobby from outside, so the call reaches the others.</summary>
        public static bool Holding; public static bool Busy { get { return Holding || step != Step.None; } }

        public static void Hook(Assembly a)
        {
            try
            {
                const string N = "BeatSaberPlus_Multiplayer.UI."; Type f = a.GetType(N + "MultiplayerPViewFlowCoordinator", true), v = a.GetType(N + "MultiplayerPMainView", true); flow = AccessTools.Method(f, "Instance"); present = AccessTools.Method(f, "Present", new[] { typeof(bool) }); view = AccessTools.Field(f, "m_MultiplayerMainView");
                var all = v.GetMethods(BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public); create = all.FirstOrDefault(m => m.Name.Contains("OnCreateRoomButton") && m.GetParameters().Length == 1 && m.GetParameters()[0].ParameterType.IsEnum); join = all.FirstOrDefault(m => m.Name.Contains("OnJoinRoomButton") && m.GetParameters().Length == 1 && m.GetParameters()[0].ParameterType == typeof(string));
                can = flow != null && present != null && view != null && create != null && join != null; Plugin.Log.Info(can ? "Map rooms are available" : "This Multiplayer+ version has no way in for map rooms");
            }
            catch (Exception e) { can = false; Plugin.Log.Warn("Map rooms turned off: " + e.Message); }
        }
        /// <summary>Someone in the lobby calls, or takes it back.</summary>
        public static void Got(Casino c, string id, string name, byte[] b) { if (b.Length == 0 || b.Length > 40 || step != Step.None) return; string s = b[0] == 1 ? Encoding.ASCII.GetString(b, 1, b.Length - 1) : null; if (s != null && !s.All(k => k < 128 && (char.IsLetterOrDigit(k) || k == '-' || k == '_'))) return; c.MapsCalled(id, name, s); }
        static void Send(Action<byte[]> to, string s) { to(s == null ? new byte[] { 2 } : new byte[] { 1 }.Concat(Encoding.ASCII.GetBytes(s)).ToArray()); }

        static void Start(Casino c, string room) { if (step != Step.None || c.Moving) return; string now = MultiplayerPlus.Room(); if (room != null && now != null) { if (now != room) c.Lobbies.MapStatus = "Leave your Multiplayer+ room first"; return; } host = room == null; code = room; Holding = host; step = Step.Leaving; at = Time.unscaledTime; nextSend = 0; c.Lobbies.MapStatus = host ? "Opening a map room..." : "Joining the map room..."; c.Exit(); }
        static void Stop(Casino c, string say) { step = Step.None; Holding = false; c.Lobbies.MapStatus = say; until = Time.unscaledTime + 12; if (say != "") Plugin.Log.Info("Map room: " + say); }

        public static void Tick(Casino c, Action<byte[]> to)
        {
            if (c == null) return; float now = Time.unscaledTime; if (wired != c) { wired = c; if (step != Step.None) Stop(c, ""); if (can) { c.Lobbies.CallMaps = () => Start(c, null); c.Lobbies.JoinMaps = r => Start(c, r); } } if (step == Step.None) { if (c.Lobbies.MapStatus != "" && now > until && until > 0) { c.Lobbies.MapStatus = ""; until = 0; } return; }
            try
            {
                if (host && now > nextSend) { nextSend = now + 4; Send(to, step == Step.Hosting ? code : ""); }
                if (step == Step.Leaving) { if (c.Inside || c.Moving) { if (now - at > 12) Stop(c, "Could not leave the casino"); return; } step = Step.Opening; at = now; if (MultiplayerPlus.Room() == null) present.Invoke(flow.Invoke(null, null), new object[] { false }); return; }
                if (step == Step.Opening) { var v = view.GetValue(flow.Invoke(null, null)) as Behaviour; if (MultiplayerPlus.Room() == null) { if (v == null || !v.isActiveAndEnabled || now - at < .8f) { if (now - at > 8) Give(c, to, "Multiplayer+ did not open"); return; } if (host) create.Invoke(v, new[] { Enum.ToObject(create.GetParameters()[0].ParameterType, 0) }); else join.Invoke(v, new object[] { code }); } step = Step.Waiting; at = now; return; }
                string r = MultiplayerPlus.Room();
                if (step == Step.Waiting) { if (string.IsNullOrEmpty(r)) { if (now - at > 45) Give(c, to, "Multiplayer+ did not connect"); return; } if (!host) { Stop(c, ""); return; } code = r; step = Step.Hosting; at = now; nextSend = 0; Plugin.Log.Info("Map room is open, calling the casino lobby"); return; }
                if (r == null || now - at > 180 || c.Inside) { Send(to, null); Stop(c, ""); } else code = r;
            }
            catch (Exception e) { Plugin.Log.Warn("Map room: " + e); Give(c, to, "Multiplayer+ could not open the room"); }
        }
        static void Give(Casino c, Action<byte[]> to, string why) { if (host) Send(to, null); Stop(c, why); }
    }
}
