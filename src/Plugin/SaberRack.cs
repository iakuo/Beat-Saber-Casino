using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace BeatGamesCasino
{
    /// <summary>
    /// The player's own sabers for saber mode: the .saber files in CustomSabers, which Saber Factory and the Custom Sabers mods share. Starts with the one picked in
    /// Saber Factory. A file is only opened when it is really shown, and closed right after, so the other mods can still load it.
    /// </summary>
    internal class SaberRack : ISaberRack
    {
        readonly MonoBehaviour host; readonly CasinoSettings set; List<string> files; string loaded = ""; GameObject prefab; bool loading, clear; float wait;
        public SaberRack(MonoBehaviour host, CasinoSettings set) { this.host = host; this.set = set; }
        static string Game { get { return Path.GetFullPath(Path.Combine(Application.dataPath, "..")); } }
        public int Stamp { get; private set; }
        public string Name { get { string n = Pick(); return n == "" ? "Neon" : Path.GetFileNameWithoutExtension(n) + (loaded == n && clear ? " (nothing to see, using neon)" : ""); } }
        List<string> Files()
        {
            if (files != null) return files; files = new List<string> { "" }; try { string d = Path.Combine(Game, "CustomSabers"); if (Directory.Exists(d)) files.AddRange(Directory.GetFiles(d, "*.saber", SearchOption.AllDirectories).Select(f => f.Substring(d.Length + 1)).OrderBy(f => Path.GetFileName(f), StringComparer.OrdinalIgnoreCase)); } catch (Exception e) { Plugin.Log.Debug("saber list: " + e.Message); } return files;
        }
        string equipped;
        /// <summary>The chosen file, or nothing for the neon saber. Until something is chosen here it is the one from Saber Factory.</summary>
        string Pick()
        {
            string s = set.MonkeSaber ?? ""; if (s == "neon") return ""; if (s != "") return Files().Contains(s) ? s : ""; if (equipped != null) return equipped; equipped = "";
            try { string f = Path.Combine(Game, "UserData", "Saber Factory", "Presets", "default"); if (File.Exists(f)) { string p = (string)JObject.Parse(File.ReadAllText(f)).SelectToken("LeftSaber.PieceCollection[0].Path") ?? ""; p = p.Replace('/', '\\'); if (p.StartsWith("CustomSabers\\", StringComparison.OrdinalIgnoreCase)) p = p.Substring(13); equipped = Files().FirstOrDefault(x => x.Equals(p, StringComparison.OrdinalIgnoreCase)) ?? ""; if (equipped.IndexOf("hidden", StringComparison.OrdinalIgnoreCase) >= 0 || equipped.IndexOf("invisible", StringComparison.OrdinalIgnoreCase) >= 0) equipped = ""; /* made not to be seen */ } } catch (Exception e) { Plugin.Log.Debug("Saber Factory preset: " + e.Message); } return equipped;
        }
        public void Next(int d) { var l = Files(); int i = l.IndexOf(Pick()); string n = l[(Math.Max(0, i) + d + l.Count) % l.Count]; set.MonkeSaber = n == "" ? "neon" : n; wait = Time.unscaledTime + .5f; Stamp++; }
        public GameObject Make(int hand, Transform parent)
        {
            string want = Pick(); if (want == "") return null; if (loaded != want) { if (!loading) host.StartCoroutine(Load()); return null; } if (prefab == null) return null; var part = prefab.transform.Find(hand == 0 ? "LeftSaber" : "RightSaber"); if (part == null) return null;
            var g = UnityEngine.Object.Instantiate(part.gameObject, parent, false); g.name = "own saber"; g.SetActive(true); g.transform.localPosition = Vector3.zero; g.transform.localRotation = Quaternion.identity; g.transform.localScale = part.localScale * .78f; foreach (var c in g.GetComponentsInChildren<Collider>(true)) UnityEngine.Object.Destroy(c); foreach (var a in g.GetComponentsInChildren<AudioSource>(true)) UnityEngine.Object.Destroy(a); foreach (var t in g.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = Kit.Layer;
            Color col = hand == 0 ? Mat.Red : Mat.Blue; foreach (var r in g.GetComponentsInChildren<Renderer>(true)) foreach (var m in r.materials) if (m != null && m.HasProperty("_Color") && (On(m, "_CustomColors") || !m.HasProperty("_CustomColors") && (On(m, "_Glow") || On(m, "_Bloom")))) m.SetColor("_Color", col); return g;
        }
        static bool On(Material m, string p) { return m.HasProperty(p) && m.GetFloat(p) > 0; }
        System.Collections.IEnumerator Load()
        {
            loading = true; while (Time.unscaledTime < wait) yield return null; string want = Pick(); if (want == "") { loading = false; yield break; } var q = AssetBundle.LoadFromFileAsync(Path.Combine(Game, "CustomSabers", want)); yield return q; var b = q.assetBundle; bool mine = b != null;
            if (!mine) { var open = AssetBundle.GetAllLoadedAssetBundles().Where(x => x != null && x.Contains("_CustomSaber")).ToList(); if (open.Count == 1) b = open[0]; else Plugin.Log.Info("Saber " + want + " is in use by another mod, showing the neon one"); } // Saber Factory has it open
            GameObject p = null; if (b != null) { var a = b.LoadAssetAsync<GameObject>("_CustomSaber"); yield return a; p = a.asset as GameObject; if (mine) b.Unload(false); }
            prefab = p; loaded = want; clear = p == null || !p.GetComponentsInChildren<Renderer>(true).Any(r => r.enabled && r.sharedMaterials.Any(m => m != null) && (!(r is MeshRenderer) || r.GetComponent<MeshFilter>() != null && r.GetComponent<MeshFilter>().sharedMesh != null && r.GetComponent<MeshFilter>().sharedMesh.vertexCount > 3)); if (clear) prefab = null; loading = false; Stamp++;
        }
    }
}
