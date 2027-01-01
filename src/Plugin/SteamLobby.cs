using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using Steamworks;
using UnityEngine;

namespace BeatGamesCasino
{
    /// <summary>
    /// The open casino lobby: a public Steam lobby anyone with the mod can drop in and out of. Steam finds the lobby and carries the messages, so there is
    /// no server to run. Messages go through Steam's relays, so players never see each other's IP address. Only joined while you are in the casino.
    /// </summary>
    internal class SteamLobby
    {
        const string Key = "BeatGamesCasino", Any = "BeatGamesCasinoAny"; static string Version { get { return "v" + Plugin.MeetsName + (forest ? "-forest" : ""); } } static bool forest; /* the playground has lobbies of its own, so the casino's stay free */ ulong home; bool homeChosen; /* versions before 1.6.0 all look for "3", so they only find each other */ public const int Max = 10; const int Channel = 7341, Biggest = 2048;
        readonly Action<string, string, byte[]> got; readonly Action<string> left; readonly List<CSteamID> members = new List<CSteamID>(), seen = new List<CSteamID>(); readonly IntPtr[] inbox = new IntPtr[32];
        CSteamID lobby, me; bool ready, want, pending; float retry, asked, nextLook, nextRoll; CallResult<LobbyMatchList_t> onList; CallResult<LobbyCreated_t> onMade; CallResult<LobbyEnter_t> onEnter; Callback<SteamNetworkingMessagesSessionRequest_t> onKnock;
        bool In { get { return lobby.m_SteamID != 0; } }
        public string Status { get; private set; } = "";
        public int Others { get { return In ? members.Count : 0; } }
        public bool Connected { get { return In && members.Count > 0; } }

        public SteamLobby(Action<string, string, byte[]> got, Action<string> left) { this.got = got; this.left = left; }

        void Init()
        {
            if (ready) return; me = SteamUser.GetSteamID(); if (!me.IsValid()) throw new InvalidOperationException("not signed in to Steam");
            onList = CallResult<LobbyMatchList_t>.Create(List); onMade = CallResult<LobbyCreated_t>.Create(Made); onEnter = CallResult<LobbyEnter_t>.Create(Entered); onKnock = Callback<SteamNetworkingMessagesSessionRequest_t>.Create(Knock);
            var off = Marshal.AllocHGlobal(4); try { Marshal.WriteInt32(off, 0); SteamNetworkingUtils.SetConfigValue(ESteamNetworkingConfigValue.k_ESteamNetworkingConfig_P2P_Transport_ICE_Enable, ESteamNetworkingConfigScope.k_ESteamNetworkingConfig_Global, IntPtr.Zero, ESteamNetworkingConfigDataType.k_ESteamNetworkingConfig_Int32, off); } finally { Marshal.FreeHGlobal(off); } // relay only, never direct
            SteamNetworkingUtils.InitRelayNetworkAccess(); ready = true;
        }

        /// <summary>Moves between the casino's lobbies and the playground's. Your casino lobby is remembered, and people who come from the same one end up together.</summary>
        void Move(bool to)
        {
            if (to == forest) return; if (to) { home = lobby.m_SteamID; homeChosen = chosen; } if (In) Leave(); forest = to; fresh = false; retry = nextLook = 0; Found.Clear(); Loaded = false; browsed = -99; Note = ""; goal = to ? 0 : home; chosen = !to && homeChosen && home != 0; if (!to) home = 0;
        }
        public void Tick(bool wanted, bool playground = false)
        {
            if (ready) Move(wanted && playground);
            want = wanted; float now = Time.unscaledTime; if (!want) { if (In) Leave(); chosen = false; goal = 0; Status = ""; return; }
            try { Init(); } catch (Exception e) { if (Status != "Steam is not available") Plugin.Log.Warn("Open lobby: " + e.Message); Status = "Steam is not available"; return; }
            if (pending && now - asked > 20) { pending = false; retry = now + 5; } if (!In) { if (!pending && now > retry) { if (goal != 0) { pending = true; asked = now; onEnter.Set(SteamMatchmaking.JoinLobby(new CSteamID(goal)), null); goal = 0; } else if (fresh) { fresh = false; pending = true; asked = now; onMade.Set(SteamMatchmaking.CreateLobby(ELobbyType.k_ELobbyTypePublic, Max), null); } else Look(); } return; }
            if (now > nextRoll) { nextRoll = now + 1; Roll(); if (!In) return; } if (members.Count == 0 && !chosen && !pending && now > nextLook) Look(); Receive();
        }
        /// <summary>Called with a piece of the global leaderboard found in another lobby's public info.</summary>
        public Action<byte[]> Heard; CallResult<LobbyMatchList_t> onBoards; float nextBoards; string shown;
        /// <summary>Shows our best scores in this lobby's public info, if we run it, and now and then reads those of the other lobbies. Returns false while not in a lobby yet.</summary>
        public bool Board(List<byte[]> pieces)
        {
            if (!In || !ready) return false; if (SteamMatchmaking.GetLobbyOwner(lobby) == me) { var l = new List<string>(); foreach (var p in pieces) l.Add(Convert.ToBase64String(p)); string s = string.Join(",", l.ToArray()); if (s != shown && s.Length < 8000) { shown = s; SteamMatchmaking.SetLobbyData(lobby, "board", s); } }
            if (pending || Time.unscaledTime < nextBoards) return true; nextBoards = Time.unscaledTime + 60; Browse(); return true; }
        ulong goal; bool chosen, fresh; public string Note = "";
        /// <summary>Goes to the lobby the player picked, and stays there instead of looking for a busier one.</summary>
        public void Pick(ulong id) { if (!ready || lobby.m_SteamID == id) return; if (pending) { Note = "One moment, still connecting. Try again"; return; } Note = ""; chosen = true; fresh = false; goal = id; if (In) Leave(); retry = 0; }
        public void Own() { if (!ready) return; if (pending) { Note = "One moment, still connecting. Try again"; return; } Note = ""; chosen = fresh = true; goal = 0; if (In) Leave(); retry = 0; }
        public readonly List<LobbyList.Row> Found = new List<LobbyList.Row>(); public bool Loaded; bool browsing; float browsed = -99;
        /// <summary>Asks Steam for every open casino lobby.</summary>
        public void Browse()
        {
            float now = Time.unscaledTime; if (!ready || pending || browsing && now - browsed < 15 || now - browsed < 3) return; browsing = true; browsed = now; if (onBoards == null) onBoards = CallResult<LobbyMatchList_t>.Create(Boards);
            SteamMatchmaking.AddRequestLobbyListStringFilter(Any, "1", ELobbyComparison.k_ELobbyComparisonEqual); SteamMatchmaking.AddRequestLobbyListDistanceFilter(ELobbyDistanceFilter.k_ELobbyDistanceFilterWorldwide); SteamMatchmaking.AddRequestLobbyListResultCountFilter(50); onBoards.Set(SteamMatchmaking.RequestLobbyList(), null);
        }
        void Boards(LobbyMatchList_t r, bool failed)
        {
            browsing = false; if (failed || pending) return; Found.Clear(); Loaded = true; for (int i = 0; i < r.m_nLobbiesMatching; i++) { var l = SteamMatchmaking.GetLobbyByIndex(i); int n = SteamMatchmaking.GetNumLobbyMembers(l); if (n > 0 && Same(l)) { string name = SteamMatchmaking.GetLobbyData(l, "name").Replace("<", "").Replace(">", ""); Found.Add(new LobbyList.Row { Id = l.m_SteamID, Name = name == "" ? forest ? "Monke Land" : "Casino lobby" : name.Length > 34 ? name.Substring(0, 34) : name, Players = n, Max = Max, Here = l == lobby }); } if (l == lobby || Heard == null || i >= 20) continue; foreach (var p in SteamMatchmaking.GetLobbyData(l, "board").Split(',')) { if (p.Length == 0 || p.Length > 2000) continue; try { Heard(Convert.FromBase64String(p)); } catch (FormatException) { } } }
            Found.Sort((a, b) => a.Here != b.Here ? (a.Here ? -1 : 1) : a.Players != b.Players ? b.Players.CompareTo(a.Players) : a.Id.CompareTo(b.Id));
        }
        /// <summary>Whether a lobby runs our version. The leaderboard is read from every version, but only these can be joined.</summary>
        static bool Same(CSteamID l) { return SteamMatchmaking.GetLobbyData(l, Key) == Version; }
        void Look()
        {
            pending = true; asked = Time.unscaledTime; nextLook = asked + UnityEngine.Random.Range(20f, 35f); if (!In) Status = "Looking for the casino lobby...";
            SteamMatchmaking.AddRequestLobbyListStringFilter(Key, Version, ELobbyComparison.k_ELobbyComparisonEqual); SteamMatchmaking.AddRequestLobbyListDistanceFilter(ELobbyDistanceFilter.k_ELobbyDistanceFilterWorldwide); SteamMatchmaking.AddRequestLobbyListFilterSlotsAvailable(1); SteamMatchmaking.AddRequestLobbyListResultCountFilter(50); onList.Set(SteamMatchmaking.RequestLobbyList(), null);
        }
        void List(LobbyMatchList_t r, bool failed)
        {
            pending = false; if (!want) return; if (failed) { retry = Time.unscaledTime + 10; return; } CSteamID best = default(CSteamID); int most = 0; bool mates = false;
            for (int i = 0; i < r.m_nLobbiesMatching; i++) { var l = SteamMatchmaking.GetLobbyByIndex(i); if (l == lobby) continue; int n = SteamMatchmaking.GetNumLobbyMembers(l); if (n >= Max) continue; bool mine = forest && home != 0 && SteamMatchmaking.GetLobbyData(l, "from") == home.ToString(); if (mates && !mine) continue; if (mine && !mates || n > most || n == most && l.m_SteamID < best.m_SteamID) { best = l; most = n; mates |= mine; } }
            if (In) { if (members.Count > 0 || most == 0 || most == 1 && best.m_SteamID > lobby.m_SteamID) return; Leave(); } // two people who each opened a lobby end up in one
            pending = true; asked = Time.unscaledTime; if (most > 0) onEnter.Set(SteamMatchmaking.JoinLobby(best), null); else onMade.Set(SteamMatchmaking.CreateLobby(ELobbyType.k_ELobbyTypePublic, Max), null);
        }
        void Made(LobbyCreated_t r, bool failed)
        {
            pending = false; if (failed || r.m_eResult != EResult.k_EResultOK) { retry = Time.unscaledTime + 15; Status = "Could not open a lobby, trying again"; return; } var l = new CSteamID(r.m_ulSteamIDLobby); if (!want) { SteamMatchmaking.LeaveLobby(l); return; } SteamMatchmaking.SetLobbyData(l, Key, Version); SteamMatchmaking.SetLobbyData(l, Any, "1"); SteamMatchmaking.SetLobbyData(l, "name", SteamFriends.GetPersonaName() + (forest ? "'s monke land" : "'s casino")); if (forest) SteamMatchmaking.SetLobbyData(l, "from", home.ToString()); Begin(l);
        }
        void Entered(LobbyEnter_t r, bool failed)
        {
            pending = false; var l = new CSteamID(r.m_ulSteamIDLobby); if (failed || r.m_EChatRoomEnterResponse != 1) { if (chosen) { chosen = false; Note = r.m_EChatRoomEnterResponse == 4 ? "That lobby is full" : "Could not join that lobby"; } retry = Time.unscaledTime + 3; return; } if (!want) { SteamMatchmaking.LeaveLobby(l); return; } if (!Same(l)) { SteamMatchmaking.LeaveLobby(l); chosen = false; Note = "That lobby runs another version of the mod"; retry = Time.unscaledTime + 3; return; } Begin(l);
        }
        void Begin(CSteamID l) { lobby = l; shown = null; Roll(); Plugin.Log.Info("In the open " + (forest ? "Monke Land" : "casino") + " lobby with " + members.Count + " other player(s)"); }
        void Leave() { foreach (var m in members) Bye(m); members.Clear(); if (In) SteamMatchmaking.LeaveLobby(lobby); lobby = default(CSteamID); }
        void Bye(CSteamID m) { var id = Id(m); SteamNetworkingMessages.CloseSessionWithUser(ref id); left(Name(m)); }
        static string Name(CSteamID m) { return Casino.SteamPrefix + m.m_SteamID; }
        static SteamNetworkingIdentity Id(CSteamID m) { var i = new SteamNetworkingIdentity(); i.SetSteamID(m); return i; }
        /// <summary>Who is here now. People you have blocked on Steam are left out.</summary>
        void Roll()
        {
            seen.Clear(); bool here = false; int n = SteamMatchmaking.GetNumLobbyMembers(lobby); for (int i = 0; i < n; i++) { var m = SteamMatchmaking.GetLobbyMemberByIndex(lobby, i); if (m == me) { here = true; continue; } var f = SteamFriends.GetFriendRelationship(m); if (f != EFriendRelationship.k_EFriendRelationshipBlocked && f != EFriendRelationship.k_EFriendRelationshipIgnored && f != EFriendRelationship.k_EFriendRelationshipIgnoredFriend) seen.Add(m); }
            foreach (var m in members) if (!seen.Contains(m)) Bye(m); members.Clear(); members.AddRange(seen); if (!here) { Leave(); retry = Time.unscaledTime + 5; Status = "Lost the lobby, trying again"; return; }
            Status = members.Count == 0 ? "Lobby open for mod version " + Plugin.ReleaseName + ". Waiting for others" : members.Count + 1 + " players in the open lobby";
        }
        void Knock(SteamNetworkingMessagesSessionRequest_t r) { if (!In) return; var id = r.m_identityRemote; if (!members.Contains(id.GetSteamID())) Roll(); if (members.Contains(id.GetSteamID())) SteamNetworkingMessages.AcceptSessionWithUser(ref id); }

        public bool Is(ulong id) { return lobby.m_SteamID == id; }
        public bool Has(string id) { foreach (var m in members) if (Name(m) == id) return true; return false; }
        public void Send(byte[] b, int n, bool sure, string only = null)
        {
            if (!Connected) return; var h = GCHandle.Alloc(b, GCHandleType.Pinned);
            try { foreach (var m in members) { if (only != null && Name(m) != only) continue; var id = Id(m); SteamNetworkingMessages.SendMessageToUser(ref id, h.AddrOfPinnedObject(), (uint)n, (sure ? 8 : 0) | 32, Channel); } } finally { h.Free(); } // 8 reliable, 32 reconnect if the link dropped
        }
        void Receive()
        {
            for (int round = 0; round < 8; round++)
            {
                int n = SteamNetworkingMessages.ReceiveMessagesOnChannel(Channel, inbox, inbox.Length);
                for (int i = 0; i < n; i++)
                {
                    byte[] b = null; CSteamID from = default(CSteamID); try { var m = SteamNetworkingMessage_t.FromIntPtr(inbox[i]); from = m.m_identityPeer.GetSteamID(); if (m.m_cbSize > 0 && m.m_cbSize <= Biggest && members.Contains(from)) { b = new byte[m.m_cbSize]; Marshal.Copy(m.m_pData, b, 0, b.Length); } } finally { SteamNetworkingMessage_t.Release(inbox[i]); }
                    if (b != null) got(Name(from), SteamFriends.GetFriendPersonaName(from), b);
                }
                if (n < inbox.Length) return;
            }
        }
        public void Close() { want = false; try { if (In) Leave(); } catch (Exception) { } if (!ready) return; onList.Dispose(); if (onBoards != null) onBoards.Dispose(); onBoards = null; onMade.Dispose(); onEnter.Dispose(); onKnock.Dispose(); ready = false; }
    }

    /// <summary>The casino's admins, by permanent Steam ID. Steam vouches for who sent each lobby message, so changing a name gets nobody in.</summary>
    internal static class Hosts
    {
        static readonly HashSet<ulong> Ids = new HashSet<ulong>(Private.Admins);
        public static bool Is(string id) { ulong n; return id != null && id.StartsWith(Casino.SteamPrefix, StringComparison.Ordinal) && ulong.TryParse(id.Substring(Casino.SteamPrefix.Length), out n) && Ids.Contains(n); }
        public static bool Me() { try { return Ids.Contains(SteamUser.GetSteamID().m_SteamID); } catch (Exception) { return false; } }
    }
}
