using System.Collections.Generic; using System.IO; using System.Linq; using UnityEditor; using UnityEditor.Build; using UnityEditor.Rendering; using UnityEditor.SceneManagement; using UnityEngine; using UnityEngine.Rendering;
public class VariantLog : IPreprocessShaders { public int callbackOrder { get { return 999; } } public void OnProcessShader(Shader s, ShaderSnippetData d, IList<ShaderCompilerData> l) { if (s.name.StartsWith("BGC")) Debug.Log("VARIANT " + s.name + " " + d.shaderType + ": " + string.Join(" | ", l.Select(x => string.Join("+", x.shaderKeywordSet.GetShaderKeywords().Select(k => k.name).DefaultIfEmpty("none"))).Distinct())); } }
public static class Build
{
    static string Out(string f) { return System.Environment.GetEnvironmentVariable("BGC_OUT") + "/" + f; }
    public static void Setup()
    {
        string cs = System.Environment.GetEnvironmentVariable("BGC_SPACE"); PlayerSettings.colorSpace = cs == "gamma" ? ColorSpace.Gamma : ColorSpace.Linear; PlayerSettings.stereoRenderingPath = StereoRenderingPath.Instancing; PlayerSettings.SetGraphicsAPIs(BuildTarget.StandaloneWindows64, new[] { GraphicsDeviceType.Direct3D11 }); PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.StandaloneWindows64, false);
        foreach (var p in Directory.GetFiles("Assets/Tex", "*.png")) { var t = (TextureImporter)AssetImporter.GetAtPath(p.Replace('\\', '/')); t.maxTextureSize = 2048; bool bump = p.EndsWith("_n.png"); t.textureType = bump ? TextureImporterType.NormalMap : TextureImporterType.Default; t.mipmapEnabled = true; t.streamingMipmaps = false; t.anisoLevel = 8; t.filterMode = FilterMode.Trilinear; t.npotScale = TextureImporterNPOTScale.None; t.wrapMode = p.Contains("carpet") ? TextureWrapMode.Repeat : TextureWrapMode.Clamp; t.mipMapBias = bump ? 0 : -.4f; var ps = t.GetPlatformTextureSettings("Standalone"); ps.overridden = true; ps.format = bump ? TextureImporterFormat.BC5 : TextureImporterFormat.BC7; ps.maxTextureSize = 2048; t.SetPlatformTextureSettings(ps); if (EditorUtility.IsDirty(t)) t.SaveAndReimport(); }
        foreach (var p in Directory.GetFiles("Assets/Snd").Where(f => !f.EndsWith(".meta"))) { var a = (AudioImporter)AssetImporter.GetAtPath(p.Replace('\\', '/')); var s = a.defaultSampleSettings; bool amb = p.Contains("ambience"); s.compressionFormat = AudioCompressionFormat.Vorbis; s.quality = amb ? .45f : .6f; s.loadType = amb ? AudioClipLoadType.CompressedInMemory : AudioClipLoadType.DecompressOnLoad; a.defaultSampleSettings = s; a.SaveAndReimport(); }
        if (!Directory.Exists("Assets/TextMesh Pro")) { string pk = Path.GetFullPath("Packages/com.unity.textmeshpro/Package Resources/TMP Essential Resources.unitypackage"); AssetDatabase.ImportPackage(pk, false); }
        AssetDatabase.SaveAssets(); Debug.Log("SETUP DONE");
    }
    public static void Bundle()
    {
        XrSetup.On(false);
        if (File.Exists(Out("env.bin"))) { const int N = 128; var c = new Cubemap(N, TextureFormat.RGBA32, true); var raw = File.ReadAllBytes(Out("env.bin")); for (int f = 0; f < 6; f++) { var px = new Color32[N * N]; for (int i = 0; i < px.Length; i++) { int o = (f * N * N + i) * 4; px[i] = new Color32(raw[o], raw[o + 1], raw[o + 2], 255); } c.SetPixels(px.Select(q => (Color)q).ToArray(), (CubemapFace)f); } c.Apply(true); c.filterMode = FilterMode.Trilinear; c.name = "env"; AssetDatabase.CreateAsset(c, "Assets/Tex/env.cubemap"); }
        var files = Directory.GetFiles("Assets/Tex").Concat(Directory.GetFiles("Assets/Snd")).Concat(Directory.GetFiles("Assets/Shaders", "*.shader")).Where(f => !f.EndsWith(".meta")).Select(f => f.Replace('\\', '/')).ToArray();
        Directory.CreateDirectory(Out("bundle")); var m = BuildPipeline.BuildAssetBundles(Out("bundle"), new[] { new AssetBundleBuild { assetBundleName = "casino", assetNames = files } }, BuildAssetBundleOptions.ForceRebuildAssetBundle | BuildAssetBundleOptions.StrictMode, BuildTarget.StandaloneWindows64); Debug.Log("BUNDLE " + (m != null) + " " + new FileInfo(Out("bundle/casino")).Length); if (m == null) EditorApplication.Exit(3);
    }
    public static void PlayXr() { XrSetup.On(true); Play(); }
    public static void Play() { var s = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene); new GameObject("preview").AddComponent<PreviewHost>(); EditorSceneManager.SaveScene(s, "Assets/Preview/p.unity"); EditorSettings.enterPlayModeOptionsEnabled = true; EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload; EditorApplication.EnterPlaymode(); }
}
