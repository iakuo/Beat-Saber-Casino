using System;
using System.Collections.Generic;

namespace BeatGamesCasino
{
    /// <summary>What share of the notes hit is paid out. Modifiers that make a map easier cost Notes, faster songs pay extra, and they all stack.</summary>
    internal struct Penalty
    {
        public double Share; public string Why, Lines;

        /// <param name="drained">Energy ran out, and only No Fail kept the map going.</param>
        public static Penalty For(GameplayModifiers m, bool drained)
        {
            var p = new Penalty { Share = 1, Why = "", Lines = "" }; if (m == null) return p; var why = new List<string>(); var lines = new List<string>(); double s = 1; Action<bool, double, string> cut = (on, share, name) => { if (on) { s *= share; why.Add(name); double pc = (share - 1) * 100; lines.Add("<color=" + (pc < 0 ? "#ff8a70>-" : "#8affa0>+") + Math.Abs(pc).ToString("0") + "% " + name + "</color>"); } };
            cut(m.zenMode, 0, "ZEN MODE"); cut(m.noArrows, 0, "NO ARROWS"); cut(m.noFailOn0Energy && drained, 0, "FAILED"); if (s > 0)
            {
                cut(m.songSpeed == GameplayModifiers.SongSpeed.Slower, .5, "SLOWER SONG"); cut(m.enabledObstacleType == GameplayModifiers.EnabledObstacleType.NoObstacles, .75, "NO WALLS"); cut(m.noBombs, .75, "NO BOMBS");
                cut(m.songSpeed == GameplayModifiers.SongSpeed.Faster, 1.25, "FASTER SONG"); cut(m.songSpeed == GameplayModifiers.SongSpeed.SuperFast, 1.5, "SUPER FAST SONG"); cut(Earnings.Together, 1.05, "MULTIPLAYER");
            }
            p.Share = s; p.Why = string.Join(", ", why); p.Lines = string.Join("  ", lines); return p;
        }
        public int Pay(int cuts) { return (int)Math.Floor(Math.Max(0, cuts) * Share + 1e-6); }
    }
}
