using System;
using System.Collections.Generic;
using System.IO;
using BeatGamesCasino.Logic;
using Steamworks;
using UnityEngine;

namespace BeatGamesCasino
{
    /// <summary>
    /// Runs the global leaderboard. There is no server: the book of scores is saved on this PC and swapped with other players in the open casino lobby,
    /// and each lobby shows its best scores in its public Steam lobby info, so other lobbies can read them too. Asleep during maps.
    /// </summary>
    internal class GlobalClient
    {
        readonly ScoreBook book = new ScoreBook(); readonly List<byte[]> outbox = new List<byte[]>(); readonly string file = Path.Combine(IPA.Utilities.UnityGame.UserDataPath, "BeatGamesCasino.board"); ulong me; bool loaded, dirty, show = true; float next, saveAt, sendAt, pieceAt, boardAt, windowAt; int others, got; long told = long.MinValue; float toldAt; Casino casino;
        public Action<byte[]> Send;

        void Load()
        {
            loaded = true; try { me = SteamUser.GetSteamID().m_SteamID; } catch (Exception) { me = 0; }
            try { if (File.Exists(file)) foreach (var l in Vault.Open(File.ReadAllBytes(file)).Split('\n')) if (l.Length > 0) book.Read(Convert.FromBase64String(l), 0, ScoreBook.Now()); } catch (Exception e) { Plugin.Log.Warn("Starting a new global leaderboard book: " + e.Message); }
        }
        public void Save()
        {
            if (!dirty) return; dirty = false; try { var l = new List<string>(); foreach (var p in book.Pack()) l.Add(Convert.ToBase64String(p)); File.WriteAllBytes(file + ".new", Vault.Seal(string.Join("\n", l.ToArray()))); if (File.Exists(file)) File.Replace(file + ".new", file, null); else File.Move(file + ".new", file); } catch (Exception e) { Plugin.Log.Warn("Could not save the global leaderboard: " + e.Message); }
        }
        /// <summary>A piece of someone's book, from the lobby or from another lobby's info.</summary>
        public void Got(byte[] b) { float now = Time.unscaledTime; if (now > windowAt) { windowAt = now + 10; got = 0; } if (++got > 80 || !loaded) return; if (book.Read(b, me, ScoreBook.Now())) show = dirty = true; }

        public void Tick(Casino c, SteamLobby lobby)
        {
            float now = Time.unscaledTime; if (c != casino) { casino = c; show = true; } if (c == null || now < next) return; next = now + .5f; if (!loaded) Load(); var w = c.World; bool on = Plugin.Settings.GlobalBoard, swap = Plugin.Settings.Multiplayer && Plugin.Settings.OpenLobby; w.Open = me != 0; w.MyId = me.ToString();
            if (me == 0) { w.Status = "Steam is not available"; return; } Mine(on, now); int n = lobby != null ? lobby.Others : 0;
            if (n > others) sendAt = Mathf.Min(sendAt, now + 2); others = n; if (n > 0 && now > sendAt) { sendAt = now + 120; outbox.Clear(); outbox.AddRange(book.Pack()); } if (n == 0) outbox.Clear(); if (outbox.Count > 0 && now > pieceAt) { pieceAt = now + .4f; Send(outbox[0]); outbox.RemoveAt(0); }
            if (lobby != null && now > boardAt) { boardAt = now + 60; var p = book.Pack(3); lobby.Board(p); }
            if (show) { show = false; book.Tidy(ScoreBook.Now(), me); w.Top.Clear(); foreach (var e in book.Top(10)) w.Top.Add(new GlobalScores.Row { Id = e.Id.ToString(), Name = e.Name, Bloqs = e.Bloqs }); w.Players = book.Players; w.MyRank = book.Rank(me); c.WorldChanged(); }
            w.Status = on && !swap ? "Join the open lobby to swap scores with others" : ""; if (dirty && now > saveAt) { saveAt = now + 30; Save(); }
        }
        void Mine(bool on, float now)
        {
            long v = Bank.Wallet.Balance; if (on) { if (v == told && now - toldAt < 600 || now - toldAt < 5 && told != long.MinValue) return; book.Put(me, SteamFriends.GetPersonaName(), v, ScoreBook.Now(), ScoreBook.Now()); told = v; toldAt = now; Plugin.Settings.GlobalListed = true; show = dirty = true; }
            else if (Plugin.Settings.GlobalListed) { var e = book.Find(me); uint t = ScoreBook.Now(); if (e != null && e.Time >= t) return; book.Put(me, "", -1, t, t); told = long.MinValue; Plugin.Settings.GlobalListed = false; show = dirty = true; sendAt = boardAt = 0; } // goes round like a score does, and takes you off every board it reaches
        }
    }
}
