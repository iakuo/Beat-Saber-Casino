using System;
using System.IO;
using System.Linq;
using System.Reflection;
using BeatGamesCasino.Logic;
using HarmonyLib;
using IPA;
using IPA.Config.Stores;
using IPA.Utilities;
using Newtonsoft.Json;
using SiraUtil.Zenject;
using UnityEngine;
using Zenject;
using IPALogger = IPA.Logging.Logger;

#if NEWGAME
using SoloScene = StandardLevelScenesTransitionSetupData; using CampaignScene = MissionLevelScenesTransitionSetupData; using MultiplayerScene = MultiplayerLevelScenesTransitionSetupData;
#else
using SoloScene = StandardLevelScenesTransitionSetupDataSO; using CampaignScene = MissionLevelScenesTransitionSetupDataSO; using MultiplayerScene = MultiplayerLevelScenesTransitionSetupDataSO;
#endif
[assembly: System.Runtime.CompilerServices.InternalsVisibleTo(GeneratedStore.AssemblyVisibilityTarget)]

namespace BeatGamesCasino
{
    [Plugin(RuntimeOptions.SingleStartInit)]
    public class Plugin
    {
        internal static IPALogger Log; internal static CasinoSettings Settings; /// <summary>The mod version. Only players on the same one meet.</summary>
        internal static readonly Version Release = Assembly.GetExecutingAssembly().GetName().Version; internal static readonly string ReleaseName = Release.ToString(3);
        /// <summary>What players must share to meet. Raise it to the release whenever anything that players send each other changes.</summary>
        internal static readonly Version Meets = new Version(1, 11, 0); internal static readonly string MeetsName = Meets.ToString(3); static AssetBundle bundle; static UnityEngine.Object[] assets;

        [Init]
        public Plugin(IPALogger log, IPA.Config.Config conf, Zenjector zen)
        {
            Log = log; Settings = conf.Generated<CasinoSettings>(); if (!Settings.MusicQuiet) { if (UnityEngine.Mathf.Abs(Settings.MusicVolume - .35f) < .001f) Settings.MusicVolume = .1f; Settings.MusicQuiet = true; } Bank.Load();
            new Harmony("BeatGamesCasino").PatchAll(Assembly.GetExecutingAssembly());
            zen.Install(Location.Menu, c => { c.BindInterfacesAndSelfTo<CasinoManager>().AsSingle().NonLazy(); c.BindInterfacesAndSelfTo<CasinoNet>().AsSingle().NonLazy(); });
            zen.Install(Location.Player, c => c.BindInterfacesTo<EarningsTracker>().AsSingle().NonLazy()); Station.Settled = (g, staked, paid, result) => log.Info(g.Title + ": bet " + staked.ToString("N0") + ", paid " + paid.ToString("N0") + ", " + result);
        }
        [OnStart] public void Go() { if (IPA.Loader.PluginManager.GetPluginFromId("Counters+") == null) return; try { Layers(); } catch (Exception e) { Log.Warn("Counters+ layers: " + e.Message); } }
        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)] static void Layers() { CounterLayers.Fix(); }
        [OnExit] public void Exit() { Bank.Save(); }

        internal static void LoadAssets()
        {
            if (bundle == null)
            {
                using (var s = Assembly.GetExecutingAssembly().GetManifestResourceStream("BeatGamesCasino.casino")) { if (s == null) throw new FileNotFoundException("casino assets are not embedded in this build"); var b = new byte[s.Length]; int o = 0, n; while ((n = s.Read(b, o, b.Length - o)) > 0) o += n; bundle = AssetBundle.LoadFromMemory(b); }
                if (bundle == null) throw new InvalidDataException("casino assets could not be loaded"); assets = bundle.LoadAllAssets(); foreach (var a in assets) a.hideFlags |= HideFlags.DontUnloadUnusedAsset;
            }
            Kit.Load(assets); Fridge.Data = () => { using (var s = Assembly.GetExecutingAssembly().GetManifestResourceStream("BeatGamesCasino.fridge")) using (var m = new MemoryStream()) { if (s == null) return null; s.CopyTo(m); return m.ToArray(); } };
        }
    }

    /// <summary>Saves the wallet in UserData, sealed against editing, replacing the file atomically so a crash cannot wipe it.</summary>
    static class Bank
    {
        class Data { public System.Numerics.BigInteger Notes; public long Limit, NextLimit = -1, Gambled; public string LastDaily, Day; public System.Collections.Generic.Dictionary<string, int> Drinks; }
        static readonly string File_ = Path.Combine(UnityGame.UserDataPath, "BeatGamesCasino.wallet"); internal static Wallet Wallet; static bool dirty; internal static string News;
        internal static void Load()
        {
            Data d = Read(File_) ?? Read(File_ + ".bak"); if (d == null && File.Exists(File_)) { Plugin.Log.Warn("Wallet file was edited or damaged and there is no good backup, starting a new wallet; keeping a copy as .bad"); File.Copy(File_, File_ + ".bad", true); }
            if (d != null && d.Notes < 0) { Plugin.Log.Warn("The saved balance was " + d.Notes + ": it had grown too big for a number (before 1.5.3). Set to the most a wallet holds"); d.Notes = Wallet.Most; }
            Wallet = d == null ? new Wallet() : new Wallet(d.Notes, d.LastDaily); if (d != null) Wallet.Restore(d.Limit, d.NextLimit, d.Gambled, d.Day, d.Drinks); Wallet.Changed += _ => dirty = true;
        }
        static Data Read(string f) { try { return File.Exists(f) ? JsonConvert.DeserializeObject<Data>(Vault.Open(File.ReadAllBytes(f))) : null; } catch (Exception e) { Plugin.Log.Warn("Could not read " + Path.GetFileName(f) + ": " + e.Message); return null; } }
        internal static void Save()
        {
            if (!dirty) return; dirty = false;
            try { string t = File_ + ".tmp"; File.WriteAllBytes(t, Vault.Seal(JsonConvert.SerializeObject(new Data { Notes = Wallet.Balance, LastDaily = Wallet.LastDaily, Limit = Wallet.Limit, NextLimit = Wallet.NextLimit, Gambled = Wallet.Gambled, Day = Wallet.Day, Drinks = Wallet.Drinks }))); if (File.Exists(File_)) File.Replace(t, File_, File_ + ".bak"); else File.Move(t, File_); } catch (Exception e) { dirty = true; Plugin.Log.Error("Could not save wallet: " + e.Message); }
        }
        internal static void Daily() { if (Wallet.ClaimDaily(DateTime.Now)) { News = "+" + Wallet.Daily.ToString("N0") + " DAILY BLOQS"; Save(); } }

        internal static void LevelEnded(LevelCompletionResults r, bool practice)
        {
            try
            {
                if (r == null || practice || IsReplay()) return;
                if (r.levelEndStateType == LevelCompletionResults.LevelEndStateType.Cleared) { var p = Penalty.For(r.gameplayModifiers, r.energy <= 1e-5f); long n = Earnings.Good > 0 || r.goodCutsCount == 0 ? Earnings.Net(p) : p.Pay(r.goodCutsCount); if (n >= 0) Wallet.Add(n); else n = -Wallet.Take(-n); News = n == 0 && p.Share <= 0 ? p.Why + ": NO BLOQS" : n >= 0 ? "+" + n.ToString("N0") + " BLOQS EARNED" : n.ToString("N0") + " BLOQS, TOO MANY MISSES"; Plugin.Log.Info("Map: " + Earnings.Good + " hits worth " + Earnings.Raw + " with combos, " + Earnings.Misses + " misses"); if (p.Why != "") Plugin.Log.Info(r.goodCutsCount + " notes hit, paid at " + (p.Share * 100).ToString("0.#") + "% for " + p.Why); }
                else if (r.levelEndStateType == LevelCompletionResults.LevelEndStateType.Failed) { long n = Wallet.MapFailed(); News = "MAP FAILED: -" + n + " BLOQS"; }
                else return; Plugin.Log.Info(News + ", balance " + Wallet.Balance); Save();
            }
            catch (Exception e) { Plugin.Log.Error(e); }
        }
        internal static bool Replaying() { try { return IsReplay(); } catch (Exception) { return false; } }
        static bool looked; static PropertyInfo beat, playing; static MemberInfo state;
        /// <summary>Finds what tells replays apart, once and in the menu. Searching every loaded mod by name is far too slow to do during a map.</summary>
        internal static void FindReplays()
        {
            if (looked) return; looked = true;
            try
            {
                Func<string, string, Type> find = (mod, name) => { foreach (var a in AppDomain.CurrentDomain.GetAssemblies()) if (a.GetName().Name == mod) { var t = a.GetType(name, false); if (t != null) return t; } return null; };
                var bl = find("BeatLeader", "BeatLeader.Replayer.ReplayerLauncher"); beat = bl == null ? null : AccessTools.Property(bl, "IsStartedAsReplay"); var ss = find("ScoreSaber", "ScoreSaber.Features.Replays.ReplayState") ?? find("ScoreSaber", "ScoreSaber.Core.ReplaySystem.ReplayState"); var pt = find("ScoreSaber", "ScoreSaber.Plugin"); if (ss == null || pt == null) return; playing = AccessTools.Property(ss, "IsPlaybackEnabled");
                state = (MemberInfo)pt.GetFields(AccessTools.all).FirstOrDefault(f => f.IsStatic && f.FieldType == ss) ?? pt.GetProperties(AccessTools.all).FirstOrDefault(p => p.PropertyType == ss && p.GetGetMethod(true) != null && p.GetGetMethod(true).IsStatic);
            }
            catch (Exception e) { Plugin.Log.Warn("Replays can't be told apart: " + e.Message); }
            Plugin.Log.Info("Replay check: BeatLeader " + (beat != null ? "yes" : "no") + ", ScoreSaber " + (playing != null && state != null ? "yes" : "no"));
        }
        /// <summary>Watching a ScoreSaber or BeatLeader replay is not playing.</summary>
        static bool IsReplay()
        {
            FindReplays(); if (beat != null && beat.GetValue(null) is bool && (bool)beat.GetValue(null)) return true; if (playing == null || state == null) return false; var f = state as FieldInfo; object v = f != null ? f.GetValue(null) : ((PropertyInfo)state).GetValue(null); return v != null && (bool)playing.GetValue(v);
        }
    }

    [HarmonyPatch(typeof(SoloScene), nameof(SoloScene.Finish))]
    static class SoloEnd { static void Prefix(SoloScene __instance, LevelCompletionResults levelCompletionResults) { Bank.LevelEnded(levelCompletionResults, __instance.practiceSettings != null); } }
    [HarmonyPatch(typeof(CampaignScene), nameof(CampaignScene.Finish))]
    static class CampaignEnd { static void Prefix(MissionCompletionResults levelCompletionResults) { Bank.LevelEnded(levelCompletionResults?.levelCompletionResults, false); } }
    [HarmonyPatch(typeof(MultiplayerScene), nameof(MultiplayerScene.Finish))]
    static class MultiplayerEnd { static void Prefix(MultiplayerResultsData resultsData) { Bank.LevelEnded(resultsData?.localPlayerResultData?.multiplayerLevelCompletionResults?.levelCompletionResults, false); } }
}
