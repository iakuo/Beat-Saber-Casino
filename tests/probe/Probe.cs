using System; using System.Collections; using System.Collections.Generic; using System.IO; using System.Linq; using System.Reflection; using BeatGamesCasino; using HarmonyLib; using IPA; using UnityEngine; using L = IPA.Logging.Logger;
namespace CasinoProbe {
/// Test-only mod: plays the casino inside the real game in FPFC, then quits. Only key, mouse button and mouse aim are made up.
[Plugin(RuntimeOptions.SingleStartInit)] public class ProbePlugin { public static L Log; [Init] public void Init(L l) { Log = l; } [OnStart] public void Go() { var g = new GameObject("probe"); UnityEngine.Object.DontDestroyOnLoad(g); g.AddComponent<Probe>(); } }
public partial class Probe : MonoBehaviour
{
    const BindingFlags BF = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static; int bad; float born; static bool trig; static Vector2 stick; static Casino C => Casino.I; static Transform Head => C.Host.Head;
    static void Say(string m) { ProbePlugin.Log.Notice("PROBE " + m); } void Ok(bool b, string m) { if (!b) bad++; Say((b ? "ok " : "FAIL ") + m); }
    void Awake() { Application.runInBackground = true; Application.logMessageReceived += (m, s, t) => { if (t == LogType.Exception && s.Contains("CasinoProbe.Probe+")) { bad++; Say("FAIL the test itself broke: " + m + " " + s.Split('\n')[0]); born = -1000; } if (t == LogType.Exception && (s.Contains("BeatGamesCasino") || m.Contains("BeatGamesCasino"))) { bad++; Say("EXC " + m + " " + s.Split('\n')[0]); } }; }
    void Update() { if (born == 0) born = Time.realtimeSinceStartup; if (Time.realtimeSinceStartup - born > 88) { Say("FAIL watchdog"); Application.Quit(); } }
    static void PostTrig(int i, ref bool __result) { if (i == 1) __result = trig; } static void PostStick(int i, ref Vector2 __result) { if (i == 0 && stick != Vector2.zero) __result = stick; }
    static object Sira() { return Head.GetComponents<MonoBehaviour>().FirstOrDefault(x => x.GetType().Name == "SimpleCameraController"); }
    /// Aims the FPFC camera the way the mouse does, through SiraUtil's own state.
    static void Aim(Vector3 at) { var s = Sira(); Vector3 d = (at - Head.position).normalized; if (Head.parent != null) d = Head.parent.InverseTransformDirection(d); var st = s.GetType().GetField("targetCameraState", BF).GetValue(s); var t = st.GetType(); t.GetProperty("Yaw").SetValue(st, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg); t.GetProperty("Pitch").SetValue(st, -Mathf.Asin(d.y) * Mathf.Rad2Deg); }
    static IEnumerator Click() { trig = true; yield return new WaitForSeconds(.12f); trig = false; yield return new WaitForSeconds(.15f); }
    static IEnumerator Pic(string n) { yield return new WaitForEndOfFrame(); var t = ScreenCapture.CaptureScreenshotAsTexture(); File.WriteAllBytes("probe_" + n + ".jpg", t.EncodeToJPG(88)); Destroy(t); }
    IEnumerator Start()
    {
        while (C == null) yield return null; yield return new WaitForSeconds(2); C.Build(); while (!C.Ready) yield return null; yield return new WaitForSeconds(2); var hm = new Harmony("probe"); var ht = C.Host.GetType(); hm.Patch(ht.GetMethod("Trigger"), postfix: new HarmonyMethod(typeof(Probe).GetMethod("PostTrig", BF))); hm.Patch(ht.GetMethod("Stick"), postfix: new HarmonyMethod(typeof(Probe).GetMethod("PostStick", BF)));
        Say("info stations " + C.Stations.Count + " screen " + Screen.width + "x" + Screen.height + " cameras " + string.Join(", ", Camera.allCameras.Select(x => x.name + (x.targetTexture != null ? ">tex" : ">screen") + " d" + x.depth))); var mode = Environment.GetEnvironmentVariable("BGC_PROBE") ?? "fpfc"; yield return (IEnumerator)typeof(Probe).GetMethod(mode, BF | BindingFlags.IgnoreCase).Invoke(this, null); Say("DONE bad=" + bad); yield return new WaitForSeconds(.3f); Application.Quit();
    }
    IEnumerator Fpfc()
    {
        yield return Pic("1_menu"); Vector3 home = Head.position; Aim(C.MenuDoor.transform.position + Vector3.up * 1.3f); yield return new WaitForSeconds(.4f); yield return Pic("2_door"); yield return Click(); float t0 = Time.time; while (C.Moving && Time.time - t0 < 12) yield return null; yield return new WaitForSeconds(.5f);
        Ok(C.Inside, "clicking the door goes in"); Vector3 p = C.HeadLocal(C.Hall); Ok(Mathf.Abs(p.x) < 3 && p.z > 0 && p.z < 5 && p.y > 1.2f && p.y < 2.2f, "camera stands in the hall at " + p); yield return Pic("3_inside");
        Aim(C.Hall.TransformPoint(0, 1.6f, 14)); yield return new WaitForSeconds(.3f); stick = Vector2.up; yield return new WaitForSeconds(1); stick = Vector2.zero; Vector3 q = C.HeadLocal(C.Hall); Ok(q.z - p.z > 1, "walks forward " + (q.z - p.z).ToString("0.0") + " m"); yield return Pic("4_walked");
        C.Exit(); t0 = Time.time; while (C.Moving && Time.time - t0 < 12) yield return null; Ok(!C.Inside && (Head.position - home).magnitude < .1f, "back at the menu spot, off by " + (Head.position - home).magnitude.ToString("0.00")); yield return new WaitForSeconds(.4f); yield return Pic("5_back");
    }
}
}
