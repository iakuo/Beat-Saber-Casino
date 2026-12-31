using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Threading;
using UnityEngine;
using UnityEngine.Networking;

namespace BeatGamesCasino
{
    /// <summary>
    /// The one song of the club, map 25f, out of the player's own maps. Everybody hears the same bar of it at the same time, because the place in the song comes from
    /// the clock. The song does not come with the mod: who does not have the map can fetch it from BeatSaver with a button in the club.
    /// </summary>
    public class ClubSong : MonoBehaviour
    {
        public const string Key = "25f", Called = "Reality Check Through The Skull"; public const float Bpm = 260;
        public enum State { Idle, Looking, Missing, Fetching, Loading, Playing, Failed }
        public State Now { get; private set; } public string Note = ""; Casino c; AudioSource a; AudioLowPassFilter dull; UnityWebRequest open; float want, wantAt = -9, vol; bool muffled; int turn; readonly float[] spectrum = new float[256]; float nextBars;
        /// <summary>How loud 24 bands from bass to treble are right now, 0 to 1, and the bass alone.</summary>
        public readonly float[] Bars = new float[24]; public float Bass { get; private set; }
        /// <summary>Beats since the song began. Runs on without the song, so the lights keep moving.</summary>
        public float Beat { get { return (float)(Clock % 100000) * Bpm / 60; } } static double Clock { get { return (DateTime.UtcNow - new DateTime(2026, 1, 1)).TotalSeconds; } }
        public static ClubSong Make(Casino c) { var g = Kit.Node(c.transform, "club song"); var q = g.AddComponent<ClubSong>(); q.c = c; q.a = g.AddComponent<AudioSource>(); q.a.playOnAwake = false; q.a.loop = true; q.a.spatialBlend = 0; q.a.priority = 0; q.a.volume = 0; q.dull = g.AddComponent<AudioLowPassFilter>(); q.dull.enabled = false; return q; }
        /// <summary>Asked for again every frame. It fades out by itself when nobody asks any more.</summary>
        public void Want(float level, bool through = false) { want = level; wantAt = Time.unscaledTime; muffled = through; }
        void Update()
        {
            bool on = Time.unscaledTime - wantAt < .25f && c.Inside && c.Set.Music; vol = Mathf.MoveTowards(vol, on ? want : 0, Time.unscaledDeltaTime * 1.2f); a.volume = vol * Mathf.Clamp01(c.Set.MusicVolume * 2.5f); if (dull.enabled != muffled) dull.enabled = muffled; dull.cutoffFrequency = 260;
            if (!on) { if (vol <= 0 && Now != State.Idle && Now != State.Fetching) Stop(); if (vol <= 0) return; } else if (Now == State.Idle) { Now = State.Looking; c.Music.Look(); }
            if (Now == State.Looking && c.Music.Listed) { string dir = c.Music.Folder(Key, Called); if (dir == null) Now = State.Missing; else Begin(dir); }
            if (Now != State.Playing || Time.unscaledTime < nextBars) return; nextBars = Time.unscaledTime + 1 / 45f; a.GetSpectrumData(spectrum, 0, FFTWindow.Hanning); float loud = Mathf.Max(.02f, a.volume); int from = 0; for (int i = 0; i < Bars.Length; i++) { int to = Mathf.Max(from + 1, Mathf.RoundToInt(Mathf.Pow(160, (i + 1f) / Bars.Length))); float m = 0; for (int k = from; k < to && k < 256; k++) m = Mathf.Max(m, spectrum[k]); from = to; float v = Mathf.Clamp01(Mathf.Sqrt(m / loud) * (.9f + i * .09f)); Bars[i] = v > Bars[i] ? Mathf.Lerp(Bars[i], v, .45f) : Mathf.Lerp(Bars[i], v, .12f); } Bass = Mathf.Lerp(Bass, (Bars[0] + Bars[1] + Bars[2]) / 3, .3f);
        }
        void Begin(string dir) { Now = State.Loading; StartCoroutine(Load(dir, ++turn)); }
        IEnumerator Load(string dir, int me)
        {
            string file = null; bool read = false; ThreadPool.QueueUserWorkItem(_ => { try { file = Jukebox.SongFile(dir); } catch (Exception) { } Volatile.Write(ref read, true); }); while (!Volatile.Read(ref read)) yield return null; if (me != turn) yield break; if (file == null) { Now = State.Failed; Note = "The map's song could not be read"; yield break; }
            var q = UnityWebRequestMultimedia.GetAudioClip(new Uri(file), file.EndsWith(".wav", StringComparison.OrdinalIgnoreCase) ? AudioType.WAV : AudioType.OGGVORBIS); var h = (DownloadHandlerAudioClip)q.downloadHandler; h.streamAudio = true; yield return q.SendWebRequest(); AudioClip clip = null; if (q.result == UnityWebRequest.Result.Success) try { clip = h.audioClip; } catch (Exception e) { c.Host.Log("club song: " + e.Message); }
            if (me != turn || clip == null || clip.length < 5) { if (clip != null) Destroy(clip); q.Dispose(); if (me == turn) { Now = State.Failed; Note = "The song could not be played"; } yield break; } open = q; a.clip = clip; a.Play(); a.time = (float)(Clock % clip.length); Now = State.Playing;
        }
        public void Stop() { turn++; Now = State.Idle; vol = 0; Bass = 0; Array.Clear(Bars, 0, Bars.Length); a.Stop(); var k = a.clip; a.clip = null; if (k != null) Destroy(k); if (open != null) open.Dispose(); open = null; }
        void OnDisable() { if (a != null && Now != State.Fetching) Stop(); }
        /// <summary>The player pressed the button that gets the map from BeatSaver.</summary>
        public void Fetch()
        {
            if (Now != State.Missing && Now != State.Failed || c.FetchSong == null) return; Now = State.Fetching; Note = "Getting the map from BeatSaver..."; c.FetchSong(s => Note = s, (dir, why) => { if (this == null) return; if (dir != null) { c.Music.Relist(); Note = ""; Now = State.Idle; if (Time.unscaledTime - wantAt < 1) Begin(dir); } else { Now = State.Failed; Note = why; } });
        }
    }

    public partial class Casino
    {
        public ClubSong Club { get { return club != null ? club : club = ClubSong.Make(this); } } ClubSong club;
        /// <summary>Downloads the club's map: tells how it goes, then the folder, or null and why not.</summary>
        public Action<Action<string>, Action<string, string>> FetchSong;
    }
}
