using System;
using System.Collections.Generic;
using System.Linq;
using BeatGamesCasino.Logic;
using UnityEngine;

namespace BeatGamesCasino
{
    /// <summary>
    /// Voice chat inside the casino. The microphone is only open while voice chat is on, you are inside and not muted. Voices fade with distance and come from
    /// where people stand. Nothing is recorded or stored.
    /// </summary>
    internal class Voice
    {
        public const string Default = "Default"; const float Near = 2, Far = 16;
        static CasinoSettings S { get { return Plugin.Settings; } }
        class Person { public VoiceLine Line = new VoiceLine(); public float Heard; }
        readonly Dictionary<string, Person> people = new Dictionary<string, Person>(); volatile VoiceLine[] lines = new VoiceLine[0]; readonly Action<byte[]> send; Casino casino;
        AudioClip mic; string micName; int micAt; float micRetry; double micPos; float[] grab = new float[0]; readonly List<float> pending = new List<float>(4096); readonly float[] frame = new float[VoiceCodec.Frame]; readonly VoiceGate gate = new VoiceGate(); byte seq; int ep, ei; float mineUntil;
        WaveOut device; string outName; Speaker speaker; float outRetry;
        public Voice(Action<byte[]> send) { this.send = send; }

        public static List<string> Mics() { var l = new List<string> { Default }; try { l.AddRange(Microphone.devices.Where(d => !string.IsNullOrEmpty(d)).Distinct()); } catch (Exception e) { Plugin.Log.Warn("Microphones could not be listed: " + e.Message); } return l; }
        public static List<string> Outputs() { var l = new List<string> { Default }; try { l.AddRange(WaveOut.Names().Where(d => d != "").Distinct()); } catch (Exception e) { Plugin.Log.Warn("Output devices could not be listed: " + e.Message); } return l; }

        public void Tick(Casino c)
        {
            casino = c; if (c != null && c.Talking == null) c.Talking = Talking; bool on = c != null && c.Inside && S.Voice && S.Multiplayer; if (!on) { if (mic != null || device != null || speaker != null) Close(); return; } Output(); Listen();
            if (S.MicMuted) StopMic(); else Talk();
        }
        bool Talking(string id) { if (id == null) return Time.unscaledTime < mineUntil; Person p; return people.TryGetValue(id, out p) && Time.unscaledTime - p.Heard < .35f; }

        // ---- hearing
        public void Got(string id, byte[] b)
        {
            Vector3 at; if (casino == null || !S.Voice || !casino.Inside || casino.Muted.Contains(id) || !casino.RemoteHead(id, out at) || b.Length != VoiceCodec.Size) return; var x = VoiceCodec.Decode(b); if (x == null) return; Person p;
            if (!people.TryGetValue(id, out p)) { if (people.Count >= 32) return; people[id] = p = new Person(); Place(id, p); lines = people.Values.Select(q => q.Line).ToArray(); } p.Heard = Time.unscaledTime; p.Line.Push(b[0], x);
        }
        readonly List<string> gone = new List<string>();
        void Listen() { if (people.Count == 0) return; gone.Clear(); foreach (var e in people) { if (Time.unscaledTime - e.Value.Heard > 5) gone.Add(e.Key); else Place(e.Key, e.Value); } if (gone.Count == 0) return; foreach (var id in gone) people.Remove(id); lines = people.Values.Select(q => q.Line).ToArray(); }
        void Place(string id, Person p)
        {
            Vector3 at; if (casino.Muted.Contains(id) || !casino.RemoteHead(id, out at)) { p.Line.Left = p.Line.Right = 0; return; } Vector3 d = casino.Host.Head.InverseTransformPoint(at); float m = d.magnitude, v = Mathf.Clamp01((Far - m) / (Far - Near)); v = v * v * S.VoiceVolume * 1.6f; float side = m > .1f ? d.x / m * .7f : 0; p.Line.Left = v * Mathf.Sqrt((1 - side) * .5f) * 1.414f; p.Line.Right = v * Mathf.Sqrt((1 + side) * .5f) * 1.414f;
        }
        void Output()
        {
            string want = string.IsNullOrEmpty(S.VoiceOutput) ? Default : S.VoiceOutput; if (device != null && device.Lost) { Plugin.Log.Warn("The voice output device went away"); device.Dispose(); device = null; outName = null; outRetry = Time.unscaledTime + 5; } if (want == outName || Time.unscaledTime < outRetry) return; if (device != null) device.Dispose(); device = null; outName = want;
            if (want != Default) try { device = new WaveOut(want, mix => { foreach (var l in lines) l.Mix(mix, 2, VoiceCodec.Rate / (double)WaveOut.Rate); }); Plugin.Log.Info("Voices play on " + want); } catch (Exception e) { Plugin.Log.Warn("Voices play with the game instead: " + e.Message); }
            if (device != null) { if (speaker != null) UnityEngine.Object.Destroy(speaker.gameObject); speaker = null; } else if (speaker == null) { speaker = new GameObject("casino voices").AddComponent<Speaker>(); UnityEngine.Object.DontDestroyOnLoad(speaker.gameObject); speaker.Begin(this); }
        }
        class Speaker : MonoBehaviour
        {
            Voice v; double step; float[] buf = new float[0];
            public void Begin(Voice voice) { step = VoiceCodec.Rate / (double)AudioSettings.outputSampleRate; var s = gameObject.AddComponent<AudioSource>(); s.spatialBlend = 0; s.bypassEffects = s.bypassReverbZones = true; s.ignoreListenerPause = true; s.loop = true; s.clip = AudioClip.Create("silence", 4800, 1, 48000, false); s.Play(); v = voice; }
            void OnAudioFilterRead(float[] data, int channels) { if (v == null) return; foreach (var l in v.lines) l.Mix(data, channels, step); }
        }

        // ---- talking
        void Talk()
        {
            string want = string.IsNullOrEmpty(S.Microphone) ? Default : S.Microphone; if (mic != null && want != micName) StopMic();
            if (mic == null)
            {
                if (Time.unscaledTime < micRetry) return; micRetry = Time.unscaledTime + 10; micName = want; string d = want == Default ? null : want; if (Microphone.devices.Length == 0 || d != null && !Microphone.devices.Contains(d)) { Plugin.Log.Warn("Microphone not found: " + want); return; }
                int lo, hi; Microphone.GetDeviceCaps(d, out lo, out hi); mic = Microphone.Start(d, true, 1, hi == 0 ? VoiceCodec.Rate : Mathf.Clamp(VoiceCodec.Rate, lo, hi)); if (mic == null) { Plugin.Log.Warn("Microphone would not start: " + want); return; } micAt = 0; micPos = 0; pending.Clear(); Plugin.Log.Info("Microphone on: " + want + ", " + mic.frequency + " Hz"); return;
            }
            string dev = micName == Default ? null : micName; if (!Microphone.IsRecording(dev)) { StopMic(); return; } int at = Microphone.GetPosition(dev), n = at - micAt; if (n < 0) n += mic.samples; if (n < mic.frequency / 50) return; int ch = mic.channels; if (grab.Length != n * ch) grab = new float[n * ch]; mic.GetData(grab, micAt); micAt = at;
            double step = mic.frequency / (double)VoiceCodec.Rate; int wide = Math.Max(1, (int)step); for (; micPos < n; micPos += step) { int a = (int)micPos; float v = 0; int k = 0; for (; k < wide && a + k < n; k++) v += grab[(a + k) * ch]; pending.Add(v / k); } micPos -= n;
            if (pending.Count > VoiceCodec.Rate / 2) pending.RemoveRange(0, pending.Count - VoiceCodec.Frame); // after a hitch, carry on from now
            while (pending.Count >= VoiceCodec.Frame) { pending.CopyTo(0, frame, 0, VoiceCodec.Frame); pending.RemoveRange(0, VoiceCodec.Frame); if (!gate.Open(frame) || !casino.AnyoneWithin(Far)) continue; mineUntil = Time.unscaledTime + .3f; send(VoiceCodec.Encode(frame, seq++, ref ep, ref ei)); }
        }
        void StopMic() { if (mic == null) return; try { Microphone.End(micName == Default ? null : micName); } catch (Exception) { } UnityEngine.Object.Destroy(mic); mic = null; micRetry = 0; pending.Clear(); Plugin.Log.Info("Microphone off"); }
        public void Close() { StopMic(); if (device != null) device.Dispose(); device = null; if (speaker != null) UnityEngine.Object.Destroy(speaker.gameObject); speaker = null; outName = null; people.Clear(); lines = new VoiceLine[0]; }
    }
}
