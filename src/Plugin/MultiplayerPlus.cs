using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace BeatGamesCasino
{
    /// <summary>
    /// Shows Multiplayer+ room members in the casino. Multiplayer+ already shares every player's head and hands in world space, and the casino is at
    /// the same place for everyone, so avatars only need what already arrives. It has no way to pass on a Notes balance, so that rides in the lowest digits
    /// of your own positions (under a third of a millimetre): same messages, same size, still true positions. Does nothing without Multiplayer+.
    /// </summary>
    internal static class MultiplayerPlus
    {
        class Pose { public bool Inside; public int Balance = -1; public Vector3 H, L, R; public Quaternion Hr, Lr, Rr; public int At; }
        class Purse { public int Seen = -1, Same, Miss, Shown = -1; }
        static readonly ConcurrentDictionary<uint, Purse> purses = new ConcurrentDictionary<uint, Purse>(); static bool stood; static Vector3 sh, sl, sr; static Quaternion shr, slr, srr;
        class Known { public string Id, Name; public Pose Last; }
        static readonly ConcurrentDictionary<uint, Pose> poses = new ConcurrentDictionary<uint, Pose>(); static readonly Dictionary<uint, Known> shown = new Dictionary<uint, Known>(); static readonly List<uint> gone = new List<uint>();
        /// <summary>Somebody is in the casino. Otherwise its packets go by untouched.</summary>
        public static volatile bool Awake;
        static bool looked, on, inRoom; static volatile bool broken; static MethodInfo room, self, find, toVec, toRot; static FieldInfo luid, head, left, right, pos, rot, pLuid, pId, pName;

        public static void Hook()
        {
            if (looked) return; looked = true;
            try
            {
                var a = AppDomain.CurrentDomain.GetAssemblies().FirstOrDefault(x => x.GetName().Name == "BeatSaberPlus_Multiplayer"); if (a == null) return; const string N = "BeatSaberPlus_Multiplayer.Network.";
                Type net = a.GetType(N + "NetworkManager", true), pk = a.GetType(N + "Packets.SMsgRoomPlayerIK", true), node = a.GetType(N + "Types.NodeIKState", true), pd = a.GetType(N + "Types.PlayerData", true);
                room = Need(AccessTools.PropertyGetter(net, "RoomData"), "RoomData"); self = Need(AccessTools.PropertyGetter(net, "SelfPlayer"), "SelfPlayer"); players = AccessTools.PropertyGetter(net, "RoomPlayerCount"); MapRoom.Hook(a); find = Need(AccessTools.Method(net, "TryGetPlayer"), "TryGetPlayer");
                luid = Need(AccessTools.Field(pk, "LUID"), "LUID"); head = Need(AccessTools.Field(pk, "Head"), "Head"); left = Need(AccessTools.Field(pk, "LeftHand"), "LeftHand"); right = Need(AccessTools.Field(pk, "RightHand"), "RightHand");
                pos = Need(AccessTools.Field(node, "Position"), "Position"); rot = Need(AccessTools.Field(node, "Rotation"), "Rotation"); toVec = Need(AccessTools.Method(pos.FieldType, "ToUnity"), "ToUnity"); toRot = Need(AccessTools.Method(rot.FieldType, "ToUnity"), "ToUnity");
                pLuid = Need(AccessTools.Field(pd, "LUID"), "player LUID"); pId = Need(AccessTools.Field(pd, "UserID"), "UserID"); pName = Need(AccessTools.Field(pd, "UserName"), "UserName");
                var receive = Need(AccessTools.Method(net, "Handle_SMsgRoomPlayerIK"), "position handler"); var send = Need(AccessTools.Method(net, "Logic_LocalPlayerIK_Set"), "position sender"); var h = new Harmony("BeatGamesCasino.MultiplayerPlus");
                h.Patch(receive, new HarmonyMethod(typeof(MultiplayerPlus), nameof(Receive))); h.Patch(send, new HarmonyMethod(typeof(MultiplayerPlus), nameof(Send))); on = true; Plugin.Log.Info("Multiplayer+ found, room members will appear in the casino");
            }
            catch (Exception e) { on = false; Plugin.Log.Warn("This Multiplayer+ version is not supported, its players will not appear in the casino: " + e.Message); }
        }
        static MethodInfo players;
        /// <summary>In a Multiplayer+ room with someone else.</summary>
        public static bool Company() { try { return on && room.Invoke(null, null) != null && players != null && Convert.ToInt32(players.Invoke(null, null)) > 1; } catch (Exception) { return false; } }
        /// <summary>The code of the room you are in, or null.</summary>
        public static string Room() { try { object r = on ? room.Invoke(null, null) : null; if (r == null) return null; return AccessTools.Field(r.GetType(), "RoomCode").GetValue(r) as string ?? ""; } catch (Exception) { return null; } }
        static T Need<T>(T x, string what) where T : class { if (x == null) throw new MissingMemberException(what); return x; }

        /// <summary>Casino visitors go to the casino; everyone else carries on to Multiplayer+ as normal. Runs on its network thread, so no Unity objects here.</summary>
        static bool Receive(object[] __args)
        {
            if (broken || !Awake) return true;
            try
            {
                object p = __args[0], h = head.GetValue(p), l = left.GetValue(p), r = right.GetValue(p); uint id = (uint)luid.GetValue(p); Vector3 v = Vec(h), lv = Vec(l), rv = Vec(r); bool inside = v.z < Casino.Spot + 5 && v.z > Casino.Spot - 40 && Mathf.Abs(v.x) < 20.5f || v.y < -30 && v.z < Casino.Spot + 25 && v.z > Casino.Spot - 420 && Mathf.Abs(v.x) < 40 /* the rooms of Monke Land */; int notes = Learn(purses.GetOrAdd(id, _ => new Purse()), v, lv, rv);
                if (inside && notes < 0) { Pose old; poses.TryRemove(id, out old); return false; } // in a casino of another version, which is not ours
                if (!inside) { if (notes >= 0 || poses.ContainsKey(id)) poses[id] = new Pose { At = Environment.TickCount, Balance = notes }; return true; }
                poses[id] = new Pose { Inside = true, Balance = notes, At = Environment.TickCount, H = v, Hr = Rot(h), L = lv, Lr = Rot(l), R = rv, Rr = Rot(r) }; return false;
            }
            catch (Exception e) { broken = true; Plugin.Log.Warn("Multiplayer+ positions could not be read, its players will not appear in the casino: " + e); return true; }
        }
        static Vector3 Vec(object node) { return (Vector3)toVec.Invoke(pos.GetValue(node), null); }
        static Quaternion Rot(object node) { return (Quaternion)toRot.Invoke(rot.GetValue(node), null); }
        /// <summary>Adds your balance. With "See other players" off it adds nothing, and others keep seeing you where you stood before going in.</summary>
        static bool Send(ref Vector3 p_HeadPosition, ref Quaternion p_HeadRotation, ref Vector3 p_LeftHandPosition, ref Quaternion p_LeftHandRotation, ref Vector3 p_RightHandPosition, ref Quaternion p_RightHandRotation)
        {
            if (!Awake && Plugin.Settings.Multiplayer) return true; var c = Casino.I; if (c == null || !c.Inside) { stood = true; sh = p_HeadPosition; shr = p_HeadRotation; sl = p_LeftHandPosition; slr = p_LeftHandRotation; sr = p_RightHandPosition; srr = p_RightHandRotation; }
            if (!Plugin.Settings.Multiplayer) { if (c == null || !c.Inside) return true; if (!stood) return false; p_HeadPosition = sh; p_HeadRotation = shr; p_LeftHandPosition = sl; p_LeftHandRotation = slr; p_RightHandPosition = sr; p_RightHandRotation = srr; return true; }
            if (broken) return true; if (c != null && c.Inside && c.Host.Mouse) { c.DeskHand(p_HeadPosition, p_HeadRotation, 0, out p_LeftHandPosition, out p_LeftHandRotation); c.DeskHand(p_HeadPosition, p_HeadRotation, 1, out p_RightHandPosition, out p_RightHandRotation); c.EmoteHead(ref p_HeadPosition, ref p_HeadRotation); } int notes = Logic.Big.Tiny(Bank.Wallet.Balance); ulong d = (uint)notes | (ulong)Check(notes) << 31;
            p_HeadPosition.x = Put(p_HeadPosition.x, d); p_HeadPosition.y = Put(p_HeadPosition.y, d >> 8); p_LeftHandPosition.x = Put(p_LeftHandPosition.x, d >> 16); p_LeftHandPosition.y = Put(p_LeftHandPosition.y, d >> 24); p_RightHandPosition.x = Put(p_RightHandPosition.x, d >> 32); p_RightHandPosition.y = Put(p_RightHandPosition.y, d >> 40); return true;
        }
        [System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Explicit)] struct Bits { [System.Runtime.InteropServices.FieldOffset(0)] public float F; [System.Runtime.InteropServices.FieldOffset(0)] public uint U; }
        static float Put(float f, ulong d) { var b = new Bits { F = f }; b.U = b.U & ~255u | (uint)(d & 255); return b.F; }
        static ulong Get(float f) { return new Bits { F = f }.U & 255; }
        static readonly uint Salt = 0x5A17C3u ^ ((uint)Plugin.Meets.Major << 20 | (uint)Plugin.Meets.Minor << 10 | (uint)Plugin.Meets.Build) * 40503u; // a balance from another version fails the check
        static uint Check(int notes) { return unchecked(((uint)notes ^ Salt) * 2654435761u) >> 15; } // 17 bits
        /// <summary>Someone without this mod has random digits here, so a balance counts only with a right check and three times in a row.</summary>
        static int Learn(Purse q, Vector3 h, Vector3 l, Vector3 r)
        {
            ulong d = Get(h.x) | Get(h.y) << 8 | Get(l.x) << 16 | Get(l.y) << 24 | Get(r.x) << 32 | Get(r.y) << 40; int notes = (int)(d & 0x7fffffff);
            if ((uint)(d >> 31) != Check(notes)) { if (++q.Miss > 15) { q.Shown = q.Seen = -1; q.Same = 0; } return q.Shown; }
            q.Miss = 0; if (q.Seen == notes) q.Same++; else { q.Seen = notes; q.Same = 1; } if (q.Same >= 3) q.Shown = notes; return q.Shown;
        }

        public static void Tick(Casino c)
        {
            if (!on || c == null || !c.Ready) return;
            try
            {
                if (broken || room.Invoke(null, null) == null) { inRoom = false; if (shown.Count > 0 || !poses.IsEmpty) Clear(c); return; }
                object me = self.Invoke(null, null); if (!inRoom && me != null) { inRoom = true; } uint my = me != null ? (uint)pLuid.GetValue(me) : uint.MaxValue; int now = Environment.TickCount; gone.Clear();
                foreach (var e in poses)
                {
                    var p = e.Value; if (!p.Inside && p.Balance < 0 || e.Key == my || now - p.At > 5000) { gone.Add(e.Key); continue; } Known k;
                    if (!shown.TryGetValue(e.Key, out k)) { var a = new object[] { e.Key, null }; if (!(bool)find.Invoke(null, a) || a[1] == null) continue; shown[e.Key] = k = new Known { Id = "mp+" + e.Key, Name = pName.GetValue(a[1]) as string }; Plugin.Log.Info("Multiplayer+ player with the casino mod joined the board"); }
                    if (k.Last == p) continue; k.Last = p; if (!p.Inside) { c.RemoteState(k.Id, k.Name, new AvatarState { Balance = Logic.Big.Untiny(p.Balance), Station = -1, Hr = Quaternion.identity, Lr = Quaternion.identity, Rr = Quaternion.identity }); continue; }
                    var q = Quaternion.Inverse(c.Hall.rotation); var s = new AvatarState { Inside = true, Balance = Logic.Big.Untiny(p.Balance), Station = -1, H = c.Hall.InverseTransformPoint(p.H), L = c.Hall.InverseTransformPoint(p.L), R = c.Hall.InverseTransformPoint(p.R), Hr = q * p.Hr, Lr = q * p.Lr, Rr = q * p.Rr }; s.Station = c.StationAt(s.H); c.RemoteState(k.Id, k.Name, s);
                }
                foreach (uint id in gone) { Pose x; poses.TryRemove(id, out x); Known k; if (shown.TryGetValue(id, out k)) { shown.Remove(id); c.RemoteLeft(k.Id); } }
            }
            catch (Exception e) { broken = true; Clear(c); Plugin.Log.Warn("Multiplayer+ support turned off: " + e); }
        }
        static void Clear(Casino c) { foreach (var k in shown.Values) c.RemoteLeft(k.Id); shown.Clear(); poses.Clear(); purses.Clear(); }
        /// <summary>The menu was rebuilt, so its casino has none of the old avatars.</summary>
        public static void Forget() { shown.Clear(); }
    }
}
