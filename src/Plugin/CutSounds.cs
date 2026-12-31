using System;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;

namespace BeatGamesCasino
{
    /// <summary>Beat Saber's own note cut sounds, loaded from the installed game. If they are missing, Bloq-A-Mole keeps its built-in ones.</summary>
    internal static class CutSounds
    {
        static bool asked; static readonly System.Collections.Generic.Dictionary<string, AudioClip> got = new System.Collections.Generic.Dictionary<string, AudioClip>(); const string Root = "Assets/Audio/SFX/NoteCuts/";
        public static void Load()
        {
            foreach (var e in got) if (e.Value != null) Kit.AddSound(e.Key, e.Value); // a repainted casino starts with an empty sound list
            if (asked) return; asked = true; for (int i = 1; i <= 5; i++) { One("Short/HitShortLeft" + i, "cut_l" + i); One("Short/HitShortRight" + i, "cut_r" + i); } for (int i = 0; i < 4; i++) One("Bad/BadCut" + i, "cut_bad" + (i + 1));
        }
        static void One(string file, string name)
        {
            try { Addressables.LoadAssetAsync<AudioClip>(Root + file + ".wav").Completed += h => { if (h.Status != AsyncOperationStatus.Succeeded || h.Result == null) { Plugin.Log.Warn("Cut sound not found: " + file); return; } h.Result.LoadAudioData(); got[name] = h.Result; Kit.AddSound(name, h.Result); }; } catch (Exception e) { Plugin.Log.Warn("Cut sound " + file + ": " + e.Message); }
        }
    }
}
