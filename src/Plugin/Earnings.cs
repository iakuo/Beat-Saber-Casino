using System;
using Zenject;

namespace BeatGamesCasino
{
    /// <summary>Adds up a map while it is played: every good cut pays 1 Note times the combo multiplier, and every miss costs a little and resets the combo.</summary>
    internal static class Earnings
    {
        public const int MissCost = 10; static readonly int[] At = { 0, 25, 75, 200 }, Times = { 1, 2, 4, 8 };
        public static long Raw { get; private set; } public static int Good { get; private set; } public static int Misses { get; private set; } public static int Combo { get; private set; } public static event Action Changed;
        static int Level { get { int l = 0; while (l + 1 < At.Length && Combo >= At[l + 1]) l++; return l; } }
        public static int Multiplier { get { return Times[Level]; } }
        /// <summary>Good cuts still needed for the next multiplier, or 0 at the top.</summary>
        public static int ToNext { get { return Level + 1 < At.Length ? At[Level + 1] - Combo : 0; } }
        /// <summary>Whether this map is played with others, in a game lobby or a Multiplayer+ room. Decided when it starts, so nobody loses the bonus because the rest left.</summary>
        public static bool Together { get; private set; }
        public static void Look() { Together = CasinoNet.Online || MultiplayerPlus.Company(); }
        static void Tell() { if (Changed != null) Changed(); }
        public static void Reset() { Raw = 0; Good = Misses = Combo = 0; Tell(); }
        public static void Hit() { Combo++; Good++; Raw += Multiplier; Tell(); }
        public static void Miss() { Combo = 0; Misses++; Tell(); }
        /// <summary>What the map pays if it ends now. Can be below zero; the wallet stops at zero.</summary>
        public static long Net(Penalty p) { return p.Share <= 0 ? 0 : (long)Math.Floor(Raw * p.Share + 1e-6) - (long)Misses * MissCost; }
    }

    internal class EarningsTracker : IInitializable, IDisposable
    {
        [InjectOptional] readonly BeatmapObjectManager notes = null;
        public void Initialize() { Earnings.Reset(); Earnings.Look(); if (notes == null) { Plugin.Log.Warn("No notes to follow in this map type; it pays one Bloq per hit"); return; } notes.noteWasCutEvent += Cut; notes.noteWasMissedEvent += Missed; }
        public void Dispose() { if (notes == null) return; notes.noteWasCutEvent -= Cut; notes.noteWasMissedEvent -= Missed; }
        void Cut(NoteController c, in NoteCutInfo info) { if (c.noteData.colorType == ColorType.None || !info.allIsOK) Earnings.Miss(); else Earnings.Hit(); }
        void Missed(NoteController c) { if (c.noteData.colorType != ColorType.None) Earnings.Miss(); }
    }
}
