using System.Collections; using HarmonyLib; using BeatGamesCasino; using UnityEngine;
namespace CasinoProbe { public partial class Probe {
    public static void Yes(ref bool __result) { __result = true; }
    /// Pictures of the rooms of Monke Land inside the game, with its font and glow.
    IEnumerator Rooms()
    {
        new Harmony("probe2").Patch(typeof(Casino).GetProperty("Monke").GetGetMethod(), postfix: new HarmonyMethod(typeof(Probe).GetMethod("Yes"))); C.Set.WalkAnimation = false; C.Enter(); yield return Settle(); yield return new WaitForSeconds(1.5f); C.Set.MonkeFound = C.Set.Monke = true; yield return null; yield return null; C.UseArena(true); while (C.Moving) yield return null; yield return new WaitForSeconds(.5f); var o = Playground.Zones[0].Mid; yield return View("r1", o + new Vector3(1.2f, 2.2f, 27.5f), o + new Vector3(1, 2.4f, 38));
        foreach (int z in new[] { 1, 2, 3, 4 }) { C.Go(z); yield return null; while (C.Moving) yield return null; Ok(C.ArenaZone == z, "room " + z); yield return new WaitForSeconds(.7f); o = Playground.Zones[z].Mid; if (z == 1) yield return View("r2", o + new Vector3(8, 10, 24), o + new Vector3(0, 9, -10)); if (z == 2) yield return View("r3", o + new Vector3(0, 2, 17), o + new Vector3(0, 4, -4)); if (z == 3) { yield return View("r4", o + new Vector3(0, 2.4f, 4), o + new Vector3(0, 4.2f, -14)); yield return View("r5", o + new Vector3(-1.2f, 1.6f, 11.5f), o + new Vector3(-1.4f, 1.5f, 15)); } if (z == 4) yield return View("r6", o + new Vector3(0, 19.5f, 12), o + new Vector3(0, 16.4f, 0)); }
        C.SetBlades(true); yield return new WaitForSeconds(.5f); Ok(C.Blades, "saber mode"); Say("info saber " + C.SaberName);
    }
} }
