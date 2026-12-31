using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading;
using UnityEngine;
using UnityEngine.Networking;

namespace BeatGamesCasino
{
    /// <summary>
    /// Plays the songs of the maps this player has installed, over the hall speakers. Only for them, only while they are inside, and nothing is copied or sent anywhere.
    /// Someone can own ten thousand maps, so only the folder names are listed up front. A map's own file is read when its turn comes.
    /// </summary>
    public class Jukebox : MonoBehaviour
    {
        class Song { public string Name, By, File; }
        Casino c; AudioSource a; UnityWebRequest open; volatile string[] maps; bool listing, loading, paused, started; readonly List<int> past = new List<int>(); int at = -1, turn; float vol; bool aside; /* made way for the club */ System.Random rnd = new System.Random();
        /// <summary>Song and artist now playing, or why there is none.</summary>
        public string Title { get; private set; } = ""; public string Artist { get; private set; } = ""; public bool Paused { get { return paused; } } public bool Playing { get { return a != null && a.isPlaying; } } public int Count { get { return maps == null ? 0 : maps.Length; } }
        public AudioSource Source { get { return a; } }
        /// <summary>True while the casino's own music should be the only music.</summary>
        public bool Active { get { return c.Inside && c.Set.Music && started; } }
        public static Jukebox Make(Casino c) { var q = c.gameObject.AddComponent<Jukebox>(); q.c = c; q.a = Kit.Node(c.transform, "music").AddComponent<AudioSource>(); q.a.playOnAwake = false; q.a.spatialBlend = 0; q.a.priority = 0; q.a.volume = 0; return q; }

        void Update()
        {
            bool on = c.Inside && c.Set.Music; if (!on) { if (started && (vol = Mathf.MoveTowards(vol, 0, Time.unscaledDeltaTime * 1.5f)) <= 0) Stop(); a.volume = Loud(vol); return; }
            if (maps == null) { if (!listing) List(); Title = "Looking for your maps..."; Artist = ""; return; } if (maps.Length == 0) { Title = "No custom maps found"; Artist = ""; return; }
            started = true; bool away = c.InArena && c.ArenaZone == Playground.Club; vol = Mathf.MoveTowards(vol, away ? 0 : 1, Time.unscaledDeltaTime * .7f); a.volume = Loud(vol); if (away) { if (vol <= 0 && !aside && a.isPlaying) { aside = true; a.Pause(); } return; } if (aside) { aside = false; if (!paused) a.UnPause(); } if (loading || paused) return; if (a.clip == null || !a.isPlaying) Next();
        }
        float Loud(float k) { float v = Mathf.Clamp01(c.Set.MusicVolume); return v * v * k; }
        void OnDisable() { Stop(); }
        /// <summary>Silence right away and give the memory back.</summary>
        public void Stop() { turn++; loading = paused = started = aside = false; vol = 0; if (a == null) return; a.Stop(); Free(); Title = Artist = ""; }
        void Free() { var k = a.clip; a.clip = null; if (k != null) Destroy(k); if (open != null) open.Dispose(); open = null; }

        /// <summary>For the club, which looks for one map.</summary>
        public void Look() { if (maps == null && !listing) List(); } public bool Listed { get { return maps != null; } } public void Relist() { if (!listing) List(); }
        public string Folder(string key, string name) { return maps.FirstOrDefault(d => { string n = Path.GetFileName(d); return n.Equals(key, StringComparison.OrdinalIgnoreCase) || n.StartsWith(key + " ", StringComparison.OrdinalIgnoreCase) || n.IndexOf(name, StringComparison.OrdinalIgnoreCase) >= 0; }); }
        public static string SongFile(string dir) { var s = Read(dir); return s != null ? s.File : null; }
        void List()
        {
            listing = true; string[] roots; try { roots = c.MapFolders != null ? c.MapFolders().ToArray() : new string[0]; } catch (Exception e) { c.Host.Log("music folders: " + e.Message); roots = new string[0]; }
            ThreadPool.QueueUserWorkItem(_ => { var l = new List<string>(); foreach (var r in roots) try { if (Directory.Exists(r)) l.AddRange(Directory.EnumerateDirectories(r)); } catch (Exception) { } l.Sort(StringComparer.OrdinalIgnoreCase); maps = l.ToArray(); listing = false; });
        }
        public void Next() { if (maps == null || maps.Length == 0) return; if (at < past.Count - 1) { at++; Begin(past[at], 1); return; } Begin(Pick(1), 1); }
        public void Previous() { if (maps == null || maps.Length == 0) return; if (a.clip != null && a.time > 4) { a.time = 0; return; } if (at > 0) { at--; Begin(past[at], -1); } else if (a.clip != null) a.time = 0; }
        public void Pause() { if (a.clip == null) return; paused = !paused; if (paused) a.Pause(); else a.UnPause(); }
        int Pick(int d) { int last = at >= 0 && at < past.Count ? past[at] : -1; if (!c.Set.MusicShuffle) return last < 0 ? 0 : (last + d + maps.Length) % maps.Length; int k = rnd.Next(maps.Length); for (int i = 0; i < 12 && past.Skip(Math.Max(0, past.Count - 40)).Contains(k); i++) k = rnd.Next(maps.Length); return k; }
        void Begin(int map, int d) { int me = ++turn; loading = true; paused = false; StartCoroutine(Load(map, me)); }

        IEnumerator Load(int map, int me)
        {
            for (int tries = 0; tries < 15; tries++)
            {
                Song s = null; bool read = false; string dir = maps[map]; ThreadPool.QueueUserWorkItem(_ => { try { s = Read(dir); } catch (Exception) { } read = true; }); while (!Volatile.Read(ref read)) yield return null; if (me != turn) yield break;
                if (s != null)
                {
                    AudioClip clip = null; var q = UnityWebRequestMultimedia.GetAudioClip(new Uri(s.File), s.File.EndsWith(".wav", StringComparison.OrdinalIgnoreCase) ? AudioType.WAV : AudioType.OGGVORBIS); var h = (DownloadHandlerAudioClip)q.downloadHandler; h.streamAudio = true; // unpacked bit by bit while it plays. All at once would hold up the picture for almost half a second
                    yield return q.SendWebRequest(); if (q.result == UnityWebRequest.Result.Success) try { clip = h.audioClip; } catch (Exception e) { c.Host.Log("music: " + e.Message); }
                    if (me != turn) { if (clip != null) Destroy(clip); q.Dispose(); yield break; }
                    if (clip != null && clip.length > 5) { a.Stop(); Free(); open = q; a.clip = clip; a.time = 0; a.Play(); Title = s.Name; Artist = s.By; if (at < 0 || past[at] != map) { past.Add(map); if (past.Count > 200) past.RemoveAt(0); at = past.Count - 1; } loading = false; yield break; } if (clip != null) Destroy(clip); q.Dispose();
                }
                map = c.Set.MusicShuffle ? rnd.Next(maps.Length) : (map + 1) % maps.Length; yield return null; // a broken map, or one without a song: take another
            }
            Title = "None of your maps could be played"; Artist = ""; yield return new WaitForSecondsRealtime(20); if (me == turn) loading = false;
        }

        static readonly Regex Old = new Regex("\"_(songName|songAuthorName|songFilename)\"\\s*:\\s*\"((?:[^\"\\\\]|\\\\.)*)\""), New = new Regex("\"(title|author|songFilename)\"\\s*:\\s*\"((?:[^\"\\\\]|\\\\.)*)\"");
        static Song Read(string dir)
        {
            string f = Path.Combine(dir, "Info.dat"); if (!File.Exists(f)) return null; string t = File.ReadAllText(f), name = null, by = null, file = null; var l = Old.Matches(t); if (l.Count == 0) l = New.Matches(t);
            foreach (Match m in l) { string k = m.Groups[1].Value, v = Clean(m.Groups[2].Value); if (k == "songName" || k == "title") name = name ?? v; else if (k == "songFilename") file = file ?? v; else by = by ?? v; }
            if (string.IsNullOrEmpty(file)) return null; file = Path.Combine(dir, Path.GetFileName(file)); if (!File.Exists(file)) return null; return new Song { Name = string.IsNullOrEmpty(name) ? Path.GetFileName(dir) : name, By = by ?? "", File = file };
        }
        /// <summary>Reads the escapes of the map's file, and keeps text from being taken for formatting.</summary>
        static string Clean(string s) { try { s = Regex.Unescape(s); } catch (ArgumentException) { } return s.Replace('<', '\u2039').Replace('>', '\u203a').Trim(); }
    }
}
