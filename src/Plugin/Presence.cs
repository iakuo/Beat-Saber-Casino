using System;
using System.Reflection;
using HarmonyLib;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace BeatGamesCasino
{
    /// <summary>
    /// Shows the casino on your Discord profile. If the bsrpc mod is running, its status is changed while you are inside and handed back when you leave;
    /// otherwise DiscordCore is used. Without either, this does nothing.
    /// </summary>
    internal static class Presence
    {
        static bool looked, rpc; static object client; static JObject original; static MethodInfo send; static object core, manager; static MethodInfo update, clear; static Type activity; static string shown; static float next;

        public static void Hook()
        {
            if (looked) return; looked = true;
            try
            {
                var c = AccessTools.TypeByName("bsrpc.Discord.DiscordIpcClient"); send = c != null ? AccessTools.Method(c, "UpdateActivity") : null; if (send != null) { new Harmony("BeatGamesCasino.Discord").Patch(send, new HarmonyMethod(typeof(Presence), nameof(Sending))); rpc = true; Plugin.Log.Info("Discord status goes through bsrpc"); return; }
                var m = AccessTools.TypeByName("DiscordCore.DiscordManager"); if (m == null) return; manager = AccessTools.Field(m, "instance").GetValue(null); update = AccessTools.Method("DiscordCore.DiscordInstance:UpdateActivity"); clear = AccessTools.Method("DiscordCore.DiscordInstance:ClearActivity"); activity = update.GetParameters()[0].ParameterType; Plugin.Log.Info("Discord status goes through DiscordCore");
            }
            catch (Exception e) { rpc = false; update = null; Plugin.Log.Warn("Discord status is off: " + e.Message); }
        }
        static bool On(Casino c) { return Plugin.Settings.Discord && c != null && c.Inside; }
        static string text = "";
        static void Sending(object __instance, ref JObject __0)
        {
            try { client = __instance; original = __0 != null ? (JObject)__0.DeepClone() : null; if (text == "") return; var a = __0 != null ? (JObject)__0.DeepClone() : new JObject(); a["details"] = "In the Beat Saber Casino"; a["state"] = text; __0 = a; } catch (Exception e) { Plugin.Log.Debug("Discord status: " + e.Message); }
        }
        public static void Tick(Casino c, bool now = false)
        {
            if (!rpc && update == null || !now && Time.unscaledTime < next) return; next = Time.unscaledTime + 2; bool on = On(c); string s = on ? c.Playing() : ""; if (s == (shown ?? "")) return; if (s != "" && !string.IsNullOrEmpty(shown)) next = Time.unscaledTime + 15; if (s == "" && shown == null) return; shown = text = s;
            try
            {
                if (rpc) { if (client != null) send.Invoke(client, new object[] { original != null ? original.DeepClone() : null }); return; }
                if (core == null) { if (manager == null || !on) return; var make = AccessTools.Method(manager.GetType(), "CreateInstance"); object set = Activator.CreateInstance(make.GetParameters()[0].ParameterType); Action<string, object> f = (n, v) => set.GetType().GetField(n).SetValue(set, v); f("modId", "BeatGamesCasino"); f("modName", "Beat Saber Casino"); f("appId", AccessTools.Field("DiscordCore.DiscordClient:DefaultAppID").GetValue(null)); core = make.Invoke(manager, new[] { set }); }
                if (!on) { clear.Invoke(core, null); return; } object a = Activator.CreateInstance(activity); activity.GetField("Details").SetValue(a, "In the Beat Saber Casino"); activity.GetField("State").SetValue(a, s); update.Invoke(core, new[] { a });
            }
            catch (Exception e) { rpc = false; update = null; Plugin.Log.Warn("Discord status turned off: " + e); }
        }
    }
}
