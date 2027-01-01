using System;
using LiteNetLib.Utils;
using UnityEngine;
using Zenject;

#if NEWGAME
using NetPlayer = IBeatSaberConnectedPlayer; using NetSession = IBeatSaberMultiplayerSessionManager; using NetChannel = NetworkMessageType;
#else
using NetPlayer = IConnectedPlayer; using NetSession = IMultiplayerSessionManager; using NetChannel = MultiplayerSessionManager.MessageType;
#endif

namespace BeatGamesCasino
{
    /// <summary>Shares casino presence with other lobby players who have the mod. Players without it skip these packets.</summary>
    internal class CasinoNet : ICasinoNet, INetworkPacketSubSerializer<NetPlayer>, IInitializable, ITickable, IDisposable
    {
        const byte Protocol = 4; /* 3 was every version before 1.6.0 */ const NetChannel Channel = (NetChannel)201; const float Rate = 1 / 12f;
        [InjectOptional] readonly NetSession session = null; public Casino Casino; float next, nextOpen; bool was; SteamLobby open; bool openBroken; readonly NetDataWriter writer = new NetDataWriter(); float mixed = -99; public string Lobby { get { return Time.unscaledTime - mixed < 12 ? "Someone here has another mod version, so you can't see each other" : openBroken ? "Steam is not available" : open != null ? open.Status : ""; } }

        internal class Packet : INetSerializable
        {
            public byte Kind; public AvatarState S; public int Station; public int[] D = new int[0]; public byte[] T = new byte[0]; public bool Valid, Other; // Other: sent by another version of the mod. kind 0 pose, 1 table result, 2 what is on a table, 3 loose things in the lounge, 4 avatar look, 5 voice, 6 host perk, 7 global leaderboard, 8 call to play maps
            static void Pos(NetDataWriter w, Vector3 v) { for (int i = 0; i < 3; i++) w.Put((short)Mathf.Clamp(v[i] * 1000, -32767, 32767)); }
            static Vector3 Pos(NetDataReader r) { return new Vector3(r.GetShort(), r.GetShort(), r.GetShort()) / 1000f; }
            static void Col(NetDataWriter w, Color32 c) { w.Put(c.r); w.Put(c.g); w.Put(c.b); }
            static Color32 Col(NetDataReader r) { return new Color32(r.GetByte(), r.GetByte(), r.GetByte(), 255); }
            static void Rot(NetDataWriter w, Quaternion q) { for (int i = 0; i < 4; i++) w.Put((short)(Mathf.Clamp(q[i], -1, 1) * 32767)); }
            static Quaternion Rot(NetDataReader r) { var q = new Quaternion(r.GetShort(), r.GetShort(), r.GetShort(), r.GetShort()); float m = Mathf.Sqrt(Quaternion.Dot(q, q)); return m < 1 ? Quaternion.identity : new Quaternion(q.x / m, q.y / m, q.z / m, q.w / m); }
            /// <summary>Positions in Monke Land are sent from a point nearby, as 16 bits of millimetres only reach 32 m.</summary>
            static Vector3 From(int cell) { return cell == 0 ? Vector3.zero : new Vector3(0, Playground.Y + 10, Playground.Z + (cell - 1) * 40); }
            /// <summary>0 for the casino, or how far along the row of Monke Land rooms, in steps of 40 m.</summary>
            static byte Cell(Vector3 h) { return Casino.PlaceOf(h) != 2 ? (byte)0 : (byte)Mathf.Clamp(Mathf.RoundToInt((h.z - Playground.Z) / 40) + 1, 1, 250); }
            public void Serialize(NetDataWriter w)
            {
                w.Put(Protocol); var me = Plugin.Meets; w.Put((byte)me.Major); w.Put((byte)me.Minor); w.Put((byte)me.Build); w.Put(Kind);
                if (Kind == 1) { w.Put((byte)Station); w.Put((byte)D.Length); foreach (int d in D) w.Put(d); return; } if (Kind >= 2) { w.Put((byte)Station); w.Put((ushort)T.Length); w.Put(T); return; }
                w.Put((byte)(S.Inside ? 1 : 0)); w.Put(Logic.Big.Code(S.Balance)); if (!S.Inside) return; w.Put((short)S.Station); w.Put((byte)S.Seat); w.Put((ushort)S.Key); w.Put((byte)S.Drinks); w.Put((ushort)S.Toss); Col(w, S.A); Col(w, S.B); byte cell = Cell(S.H); w.Put(cell); Vector3 o = From(cell); Pos(w, S.H - o); Rot(w, S.Hr); Pos(w, S.L - o); Rot(w, S.Lr); Pos(w, S.R - o); Rot(w, S.Rr);
            }
            public void Deserialize(NetDataReader r)
            {
                var me = Plugin.Meets; if (r.GetByte() != Protocol || r.GetByte() != (byte)me.Major || r.GetByte() != (byte)me.Minor || r.GetByte() != (byte)me.Build) { Other = true; return; } Kind = r.GetByte();
                if (Kind == 1) { Station = r.GetByte(); int n = r.GetByte(); if (n > 8) return; D = new int[n]; for (int i = 0; i < n; i++) D[i] = r.GetInt(); Valid = true; return; }
                if (Kind >= 2 && Kind <= 8) { Station = r.GetByte(); int n = r.GetUShort(); if (n > 1400 || n > r.AvailableBytes) return; T = new byte[n]; r.GetBytes(T, n); Valid = true; return; }
                if (Kind != 0) return; S.Inside = r.GetByte() == 1; S.Balance = Logic.Big.Open(r.GetLong()); S.Hr = S.Lr = S.Rr = Quaternion.identity; if (S.Inside) { S.Station = r.GetShort(); S.Seat = r.GetByte(); S.Key = r.GetUShort(); S.Drinks = r.GetByte(); S.Toss = r.GetUShort(); S.A = Col(r); S.B = Col(r); S.Look = true; Vector3 o = From(r.GetByte()); S.H = Pos(r) + o; S.Hr = Rot(r); S.L = Pos(r) + o; S.Lr = Rot(r); S.R = Pos(r) + o; S.Rr = Rot(r); } Valid = true;
            }
        }

#if NEWGAME
        public INetworkPacketProcessedHandler<NetPlayer> PacketProcessedHandler { get; set; }
#endif
        /// <summary>In a game lobby with someone else.</summary>
        public static bool Online { get { try { return game != null && game.isConnected && game.connectedPlayerCount > 0; } catch (Exception) { return false; } } } static NetSession game;
        public void Initialize() { game = session; MultiplayerPlus.Forget(); MultiplayerPlus.Hook(); Presence.Hook(); if (session == null) { Plugin.Log.Warn("No multiplayer session manager; game lobbies will not show casino players"); return; } session.RegisterSerializer(Channel, this); session.playerDisconnectedEvent += Left; session.disconnectedEvent += Closed; }
        public void Dispose() { world.Save(); if (voice != null) try { voice.Close(); } catch (Exception e) { Plugin.Log.Debug("closing voice chat: " + e.Message); } voice = null; if (open != null) try { open.Close(); } catch (Exception e) { Plugin.Log.Debug("closing the open lobby: " + e.Message); } open = null; if (session == null) return; session.UnregisterSerializer(Channel, this); session.playerDisconnectedEvent -= Left; session.disconnectedEvent -= Closed; }
        void Left(NetPlayer p) { if (Casino != null) Casino.RemoteLeft(p.userId); }
        void Closed(DisconnectedReason r) { if (Casino != null) Casino.RemoteClear(); }

        bool awake;
        /// <summary>Only for people in the casino, or on their way to maps with others from there. Everybody else pays nothing for it.</summary>
        public void Tick()
        {
            bool here = Casino != null && (Casino.Inside || Casino.Moving || MapRoom.Busy); if (!here) { if (awake) Rest(); return; } awake = MultiplayerPlus.Awake = true;
            MultiplayerPlus.Tick(Casino); Open(); Look(); HostTools(); Talk(); World(); MapRoom.Tick(Casino, b => Post(new Packet { Kind = 8, T = b }, true)); Presence.Tick(Casino);
            if (session == null || Casino == null || !session.isConnected) return; bool inside = Casino.Inside && Plugin.Settings.Multiplayer; if (Time.unscaledTime < next && inside == was) return; next = Time.unscaledTime + (inside ? Rate : 3);
            var p = Pose(); if (inside != was) session.Send(p); else session.SendUnreliable(p); was = inside;
        }
        /// <summary>Everything off: lobby, microphone, speakers, status. The others are told once that you left.</summary>
        void Rest()
        {
            awake = MultiplayerPlus.Awake = false; try { if (session != null && session.isConnected && was) session.Send(Pose()); } catch (Exception e) { Plugin.Log.Debug("leaving: " + e.Message); } was = false;
            if (open != null && !openBroken) try { open.Tick(false); } catch (Exception e) { Plugin.Log.Debug("leaving the lobby: " + e.Message); } if (voice != null) try { voice.Close(); } catch (Exception e) { Plugin.Log.Debug("closing voice chat: " + e.Message); } voice = null; Presence.Tick(Casino, true); world.Save(); if (Casino != null) Casino.RemoteClear(true);
        }
        Packet Pose() { var s = Casino.Snapshot(); s.Inside = Casino.Inside && Plugin.Settings.Multiplayer; if (!Plugin.Settings.Multiplayer) s.Balance = -1; return new Packet { S = s }; }
        void Open()
        {
            bool want = Casino != null && (Casino.Inside || MapRoom.Holding) && Plugin.Settings.Multiplayer && Plugin.Settings.OpenLobby; if (openBroken || !want && open == null) return;
            try { if (open == null) open = new SteamLobby(Arrived, id => { if (Casino != null) Casino.RemoteLeft(id); }); open.Tick(want, Casino != null && Casino.InArena); Lobbies(); if (want && open.Connected && Time.unscaledTime > nextOpen) { nextOpen = Time.unscaledTime + Rate; Post(Pose(), false); } }
            catch (Exception e) { openBroken = true; Plugin.Log.Warn("Open lobby turned off: " + e); try { if (open != null) open.Close(); } catch (Exception) { } }
        }
        float nextBrowse;
        /// <summary>Keeps the server browser on the wall up to date while somebody looks at it.</summary>
        void Lobbies()
        {
            var l = Casino.Lobbies; if (l.Join == null) { l.Join = id => { if (open != null) open.Pick(id); }; l.Create = () => { if (open != null) open.Own(); }; } float now = Time.unscaledTime; if (Casino.Inside && now - l.Looked < 2 && (l.Now || now > nextBrowse)) { l.Now = false; nextBrowse = now + 12; open.Browse(); }
            l.Rows.Clear(); l.Rows.AddRange(open.Found); foreach (var r in l.Rows) { r.Here = open.Is(r.Id); if (r.Here) r.Players = open.Others + 1; } l.Loaded = open.Loaded; l.Status = open.Note;
        }
        /// <summary>A map is starting. Nobody should see an empty spot in the lobby meanwhile.</summary>
        public void Pause() { MapRoom.Holding = false; if (awake) Rest(); if (open != null && !openBroken) try { open.Tick(false); } catch (Exception e) { Plugin.Log.Debug("leaving the lobby: " + e.Message); } }
        void Post(Packet p, bool sure) { if (openBroken || open == null || !open.Connected) return; writer.Reset(); p.Serialize(writer); open.Send(writer.Data, writer.Length, sure); }
        void Arrived(string id, string name, byte[] b) { var p = new Packet(); try { p.Deserialize(new NetDataReader(b)); } catch (Exception e) { Plugin.Log.Debug("bad open lobby message: " + e.Message); return; } if (p.Valid) Handle(p, id, name); } // id carries the Steam ID that Steam itself vouched for
        void Handle(Packet p, string id, string name) { if (Casino == null) return; if (p.Kind == 0) Casino.RemoteState(id, name, p.S); else if (p.Kind == 1) Casino.RemoteEvent(id, p.Station, p.D); else if (p.Kind == 2) Casino.RemoteTable(id, p.Station, p.T); else if (p.Kind == 3) Casino.RemoteLoose(id, p.T); else if (p.Kind == 4) Casino.RemoteLook(id, p.T); else if (p.Kind == 6) Perked(id, name, p.T); else if (p.Kind == 7) world.Got(p.T); else if (p.Kind == 8) MapRoom.Got(Casino, id, name, p.T); else if (voice != null) voice.Got(id, p.T); }
        Casino hosted; float nextPerk;
        /// <summary>Builds the pause menu, with the admin page for admins only.</summary>
        void HostTools() { if (Casino == null || Casino == hosted || !Casino.Ready) return; hosted = Casino; Casino.Mics = Voice.Mics; Casino.Outputs = Voice.Outputs; bool me = Hosts.Me(); PauseMenu.Make(Casino, me); if (!me) return; Casino.HostSend = (to, k, v) => { if (openBroken || open == null || !open.Connected || to != null && !open.Has(to)) return 0; var b = new byte[9]; b[0] = (byte)k; BitConverter.GetBytes(v).CopyTo(b, 1); writer.Reset(); new Packet { Kind = 6, T = b }.Serialize(writer); open.Send(writer.Data, writer.Length, true, to); return to != null ? 1 : open.Others; }; Plugin.Log.Info("Admin page ready in the casino pause menu"); }
        void Perked(string id, string name, byte[] b) { if (b.Length != 9 || !Hosts.Is(id) || Time.unscaledTime < nextPerk) return; nextPerk = Time.unscaledTime + .3f; Casino.DoPerk((Perk)b[0], BitConverter.ToInt64(b, 1), (name ?? "an admin").Replace("<", "").Replace(">", "")); }
        readonly GlobalClient world = new GlobalClient(); bool worldBroken; void World() { if (worldBroken) return; try { if (world.Send == null) world.Send = b => Post(new Packet { Kind = 7, T = b }, true); if (open != null && open.Heard == null) open.Heard = world.Got; world.Tick(Casino, openBroken ? null : open); } catch (Exception e) { worldBroken = true; Plugin.Log.Warn("Global leaderboard turned off: " + e); } }
        Voice voice; bool voiceBroken;
        void Talk() { if (voiceBroken) return; try { if (voice == null) { if (!Plugin.Settings.Voice) return; voice = new Voice(b => Loosely(new Packet { Kind = 5, T = b })); } voice.Tick(Casino); } catch (Exception e) { voiceBroken = true; Plugin.Log.Warn("Voice chat turned off: " + e); try { voice.Close(); } catch (Exception) { } voice = null; } }
        void Loosely(Packet p) { if (session != null && session.isConnected) session.SendUnreliable(p); Post(p, false); }
        public void SendLoose(byte[] data, bool sure) { var p = new Packet { Kind = 3, T = data }; if (sure) Tell(p); else Loosely(p); }
        public BeatAvatars Avatars; float nextLook, nextRead; int seenCount; int toldSuit; byte[] toldLook;
        /// <summary>Tells newcomers what your avatar looks like, and repeats it now and then.</summary>
        void Look()
        {
            if (Avatars == null || Casino == null || !Casino.Inside || !Plugin.Settings.Multiplayer) return; float now = Time.unscaledTime; if (Plugin.Settings.BeatAvatars && now > nextRead) { nextRead = now + 20; Avatars.Refresh(); }
            int n = Casino.RemoteCount; if (n > seenCount) nextLook = Mathf.Min(nextLook, now + .5f); seenCount = n; if (n == 0) return; int suit = Casino.Extras; var mine = Plugin.Settings.BeatAvatars ? Avatars.Mine : null; if (suit != toldSuit || mine != toldLook) nextLook = 0; if (now < nextLook) return; nextLook = now + 15; toldSuit = suit; toldLook = mine; Tell(new Packet { Kind = 4, T = Casino.Dress(mine) });
        }
        void Tell(Packet p) { if (session != null && session.isConnected) session.Send(p); Post(p, true); }
        public void SendEvent(int station, int[] data) { Tell(new Packet { Kind = 1, Station = station, D = data }); }
        public void SendTable(int station, byte[] data) { Tell(new Packet { Kind = 2, Station = station, T = data }); }

        public bool HandlesType(Type t) { return t == typeof(Packet); }
        public void Serialize(NetDataWriter w, INetSerializable p) { p.Serialize(w); }
        public void Deserialize(NetDataReader r, int length, NetPlayer from)
        {
            if (Casino == null || !Casino.Inside) { r.SkipBytes(length); return; } int end = r.Position + length; var p = new Packet();
            try { p.Deserialize(r); } catch (Exception e) { p.Valid = false; Plugin.Log.Debug("bad casino packet: " + e.Message); }
            if (r.Position < end) r.SkipBytes(end - r.Position); // never disturb the packets that follow
            if (p.Other && from != null && !from.isMe) { if (mixed < 0) Plugin.Log.Info("A player in this lobby has another version of the casino mod. Only versions that match " + Plugin.MeetsName + " can meet"); mixed = Time.unscaledTime; }
            if (!p.Valid || Casino == null || from == null || from.isMe || r.Position > end) return;
            if (p.Kind < 6) Handle(p, from.userId, from.userName); // host perks and the leaderboard only count over Steam
        }
    }
}
