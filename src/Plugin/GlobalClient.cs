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
        readonly ScoreBook book = new ScoreBook(); readonly List<byte[]> outbox = new List<byte[]>(); readonly string file = Path.Combine(IPA.Utilities.UnityGame.UserDataPath, "BeatGamesCasino.board"); ulong me; bool loaded, dirty, show = true; float next, saveAt, sendAt, pieceAt, boardAt, windowAt; int others, got; long told = long.MinValue; float boardWas = -99; bool asked, news; float toldAt; Casino casino;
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
        public void Got(byte[] b) { float now = Time.unscaledTime; if (now > windowAt) { windowAt = now + 10; got = 0; } if (++got > 80 || !loaded) return; if (book.Read(b, me, ScoreBook.Now())) { show = dirty = true; boardAt = Mathf.Min(boardAt, now + 1); } }

        public void Tick(Casino c, SteamLobby lobby)
        {
            float now = Time.unscaledTime; if (c != casino) { casino = c; show = true; } if (c == null || now < next) return; next = now + .5f; if (!loaded) Load(); var w = c.World; if (!asked && me != 0) Join(); bool on = Plugin.Settings.GlobalBoard, swap = Plugin.Settings.Multiplayer && Plugin.Settings.OpenLobby; w.Open = me != 0; w.MyId = me.ToString();
            if (me == 0) { w.Status = "Steam is not available"; return; } if (news && c.Inside && !c.Moving) { news = false; c.Notice("You are on the global leaderboard: others see your\nSteam name and Bloqs. Leave at its board or in the pause menu", 30); }
            int n = lobby != null ? lobby.Others : 0; if (Mine(on, now)) { boardAt = Mathf.Min(boardAt, now); if (n > 0) Send(book.One(me)); } // tell everyone here at once
            if (n > others) sendAt = Mathf.Min(sendAt, now + 2); others = n; if (n > 0 && now > sendAt) { sendAt = now + 120; outbox.Clear(); outbox.AddRange(book.Pack()); } if (n == 0) outbox.Clear(); if (outbox.Count > 0 && now > pieceAt) { pieceAt = now + .4f; Send(outbox[0]); outbox.RemoveAt(0); }
            if (lobby != null && now >= boardAt && now > boardWas + 2) { boardAt = now + 60; boardWas = now; var p = book.Pack(3); if (p.Count == 3) p.Add(book.Fresh()); if (!lobby.Board(p)) boardAt = now + 1; }
            if (show) { show = false; book.Tidy(ScoreBook.Now(), me); w.Top.Clear(); foreach (var e in book.Top(10)) w.Top.Add(new GlobalScores.Row { Id = e.Id.ToString(), Name = e.Name, Bloqs = Big.Open(e.Bloqs) }); w.Players = book.Players; w.MyRank = book.Rank(me); c.WorldChanged(); }
            w.Status = on && !swap ? "Join the open lobby to swap scores with others" : ""; if (dirty && now > saveAt) { saveAt = now + 30; Save(); }
        }
        /// <summary>Puts a player on the board the first time, unless they took themselves off it before. From then on the setting is theirs.</summary>
        void Join()
        {
            asked = true; if (Plugin.Settings.GlobalAsked) return; Plugin.Settings.GlobalAsked = true; var e = book.Find(me); if (Plugin.Settings.GlobalBoard || e != null && e.Gone) return; Plugin.Settings.GlobalBoard = news = true;
        }
        /// <summary>Keeps my own entry up to date. Returns whether there is something new to tell.</summary>
        bool Mine(bool on, float now)
        {
            long v = Big.Code(Bank.Wallet.Balance); if (on) { if (v == told && now - toldAt < 600 || now - toldAt < 2 && told != long.MinValue) return false; if (!book.Put(me, SteamFriends.GetPersonaName(), v, ScoreBook.Now(), ScoreBook.Now())) return false; told = v; toldAt = now; Plugin.Settings.GlobalListed = true; return show = dirty = true; }
            else if (Plugin.Settings.GlobalListed) { var e = book.Find(me); uint t = ScoreBook.Now(); if (e != null && e.Time >= t) return false; book.Put(me, "", -1, t, t); told = long.MinValue; Plugin.Settings.GlobalListed = false; sendAt = 0; return show = dirty = true; } return false; // goes round like a score does, and takes you off every board it reaches
        }
    }
}
