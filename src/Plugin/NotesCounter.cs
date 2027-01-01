using System;
using CountersPlus.Counters.Custom;
using TMPro;
using UnityEngine;
using Zenject;

namespace BeatGamesCasino
{
    /// <summary>
    /// Counters+ counter: Notes this map will pay if it is cleared, with the combo multiplier and what your modifiers add or take. A fail swaps it for the penalty.
    /// Only Counters+ ever creates this, through the feature in manifest.json, so the casino still runs without it.
    /// </summary>
    public class NotesCounter : BasicCustomCounter
    {
        [InjectOptional] readonly ILevelEndActions ending = null; [InjectOptional] readonly GameEnergyCounter energy = null; [InjectOptional] readonly GameplayCoreSceneSetupData setup = null;
        TMP_Text text; bool failed, counts, drained; string last; Penalty penalty; Color main;

        public override void CounterInit()
        {
            counts = (setup == null || setup.practiceSettings == null) && !Bank.Replaying(); main = Pick(); text = CanvasUtility.CreateTextFromSettings(Settings, null); text.fontSize = 3; text.alignment = TextAlignmentOptions.Center; text.richText = true; Earnings.Look(); penalty = Penalty.For(setup != null ? setup.gameplayModifiers : null, false); Show(); if (!counts) return; Earnings.Changed += Show;
            if (ending != null) ending.levelFailedEvent += Fail; if (energy != null) energy.gameEnergyDidReach0Event += Drained;
        }
        public override void CounterDestroy() { Earnings.Changed -= Show; if (ending != null) ending.levelFailedEvent -= Fail; if (energy != null) energy.gameEnergyDidReach0Event -= Drained; }
        Color Pick()
        {
            var s = setup != null ? setup.colorScheme : null; string c = Plugin.Settings.CounterColor; Color q; if (c == "White") return Color.white; if (c == "Left hand" && s != null) q = s.saberAColor; else if (c == "Right hand" && s != null) q = s.saberBColor; else if (c != "Custom" || !ColorUtility.TryParseHtmlString(Plugin.Settings.CounterCustom, out q)) q = new Color(1, .78f, .35f); q.a = 1; return q;
        }
        void Drained()
        {
            if (!energy.noFail) { if (ending == null) Fail(); return; } if (drained) return; drained = true; penalty = Penalty.For(setup != null ? setup.gameplayModifiers : null, true); Show();
        }
        void Fail() { if (failed || !counts) return; failed = true; Show(); }
        void Show()
        {
            if (text == null) return; const string Unit = " <size=60%>BLOQS</size>"; var bad = new Color(1, .3f, .3f);
            if (!counts) { text.color = new Color(1, 1, 1, .4f); text.text = Bank.Replaying() ? "<size=60%>NO BLOQS IN REPLAYS</size>" : "<size=60%>NO BLOQS IN PRACTICE</size>"; return; }
            if (failed) { text.color = bad; text.text = "-" + System.Numerics.BigInteger.Min(100, Bank.Wallet.Balance) + Unit; return; }
            long n = penalty.Share <= 0 ? 0 : Math.Max(Earnings.Net(penalty), -Logic.Wallet.Fit(Bank.Wallet.Balance)); text.color = n < 0 || penalty.Share <= 0 ? bad : main; string t = (n < 0 ? "" : penalty.Share <= 0 ? "" : "+") + n.ToString("N0") + Unit;
            if (Plugin.Settings.CounterCombo && penalty.Share > 0) t += "\n<size=55%>" + Earnings.Multiplier + "x COMBO" + (Earnings.Misses > 0 ? "   <color=#ff8a70>" + Earnings.Misses + (Earnings.Misses == 1 ? " MISS -" : " MISSES -") + (Earnings.Misses * Earnings.MissCost).ToString("N0") + "</color>" : "") + "</size>";
            if (Plugin.Settings.CounterModifiers && penalty.Lines != "") t += "\n<size=45%>" + penalty.Lines + "</size>"; if (t != last) text.text = last = t;
        }
    }
}
