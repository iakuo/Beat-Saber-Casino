using System;
using System.Collections;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Threading;
using UnityEngine;
using UnityEngine.Networking;

namespace BeatGamesCasino
{
    /// <summary>Gets the club's map from BeatSaver into the player's own maps. Only runs when they press the button in the club.</summary>
    internal static class SongFetch
    {
        const string Url = "https://r2cdn.beatsaver.com/ad6c9f88d63259a95e39397c31be2981c4beb744.zip", Name = "25f (Reality Check Through The Skull - Rickput)"; const long Most = 80L << 20;
        static readonly string[] Kinds = { ".dat", ".egg", ".ogg", ".wav", ".jpg", ".jpeg", ".png", ".json" };
        public static IEnumerator Get(string maps, Action<string> say, Action<string, string> done)
        {
            string to = Path.Combine(maps, Name), temp = Path.Combine(Path.GetTempPath(), "casino-club-" + Guid.NewGuid().ToString("N")); byte[] data;
            using (var q = UnityWebRequest.Get(Url)) { q.timeout = 120; q.SetRequestHeader("User-Agent", "BeatSaberCasino/" + Plugin.ReleaseName); var op = q.SendWebRequest(); while (!op.isDone) { say("Getting the map from BeatSaver... " + Mathf.RoundToInt(q.downloadProgress * 100) + "%"); if ((long)q.downloadedBytes > Most) q.Abort(); yield return null; } if (q.result != UnityWebRequest.Result.Success) { Plugin.Log.Warn("Club map: " + q.error); done(null, "BeatSaver did not answer. Try again later, or search for 25f yourself"); yield break; } data = q.downloadHandler.data; }
            say("Unpacking..."); string error = null; bool ready = false; ThreadPool.QueueUserWorkItem(_ => { try { Unpack(data, temp, to); } catch (Exception e) { error = e.Message; } finally { try { if (Directory.Exists(temp)) Directory.Delete(temp, true); } catch (Exception) { } Volatile.Write(ref ready, true); } }); while (!Volatile.Read(ref ready)) yield return null;
            if (error != null) { Plugin.Log.Warn("Club map: " + error); done(null, "The map could not be saved"); } else { Plugin.Log.Info("Club map saved to " + to); done(to, null); }
        }
        static void Unpack(byte[] zip, string temp, string to)
        {
            if (Directory.Exists(to)) throw new IOException("the folder is there already, but has no song in it: " + to); Directory.CreateDirectory(temp); long all = 0;
            using (var z = new ZipArchive(new MemoryStream(zip), ZipArchiveMode.Read)) foreach (var e in z.Entries) { string n = Path.GetFileName(e.FullName); if (n == "" || !Kinds.Contains(Path.GetExtension(n).ToLowerInvariant())) continue; /* file names only, so nothing can land outside */ all += e.Length; if (all > Most) throw new InvalidDataException("too big"); using (var i = e.Open()) using (var o = File.Create(Path.Combine(temp, n))) i.CopyTo(o); }
            if (!File.Exists(Path.Combine(temp, "Info.dat"))) throw new InvalidDataException("no Info.dat in it"); Directory.CreateDirectory(to); foreach (var f in Directory.GetFiles(temp)) File.Copy(f, Path.Combine(to, Path.GetFileName(f)));
        }
    }
}
