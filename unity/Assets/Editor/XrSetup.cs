using UnityEditor; using UnityEditor.XR.Management; using UnityEditor.XR.OpenXR.Features; using UnityEngine; using UnityEngine.XR.Management; using UnityEngine.XR.OpenXR;
public static class XrSetup
{
    public static void On(bool init)
    {
        XRGeneralSettingsPerBuildTarget all; if (!EditorBuildSettings.TryGetConfigObject(XRGeneralSettings.k_SettingsKey, out all) || all == null) { all = ScriptableObject.CreateInstance<XRGeneralSettingsPerBuildTarget>(); System.IO.Directory.CreateDirectory("Assets/XR"); AssetDatabase.CreateAsset(all, "Assets/XR/general.asset"); EditorBuildSettings.AddConfigObject(XRGeneralSettings.k_SettingsKey, all, true); }
        var g = BuildTargetGroup.Standalone; if (!all.HasSettingsForBuildTarget(g)) all.CreateDefaultSettingsForBuildTarget(g); if (!all.HasManagerSettingsForBuildTarget(g)) all.CreateDefaultManagerSettingsForBuildTarget(g); var s = all.SettingsForBuildTarget(g); s.InitManagerOnStart = init; UnityEditor.XR.Management.Metadata.XRPackageMetadataStore.AssignLoader(s.Manager, "UnityEngine.XR.OpenXR.OpenXRLoader", g);
        FeatureHelpers.RefreshFeatures(g); var o = OpenXRSettings.GetSettingsForBuildTargetGroup(g); o.renderMode = OpenXRSettings.RenderMode.SinglePassInstanced; foreach (var f in o.GetFeatures()) if (f.GetType().Name.Contains("MockRuntime")) { f.enabled = init; EditorUtility.SetDirty(f); } EditorUtility.SetDirty(o); EditorUtility.SetDirty(s); EditorUtility.SetDirty(all); AssetDatabase.SaveAssets(); Debug.Log("SETUP XR loaders=" + s.Manager.activeLoaders.Count + " mode=" + o.renderMode);
    }
    public static void Enable() { On(true); } public static void Disable() { On(false); }
}
