using System;
using System.Collections.Generic;
using System.Numerics;

namespace BeatGamesCasino.Logic
{
    /// <summary>A drink from the Bloq Bar. Effects last a number of finished games.</summary>
    public class Drink
    {
        public string Id, Name, Does, But; public long Price; public int Games, Luck; public double Win, Back, Extra, Run; public bool Clears;
        public static readonly Drink[] Menu = {
            new Drink { Id = "luck", Name = "2X LUCK", Price = 5000000, Games = 10, Luck = 1, Does = "Plays every game twice, keeps the better", But = "" },
            new Drink { Id = "roller", Name = "HIGH ROLLER", Price = 2500000, Games = 8, Win = .5, Extra = .2, Does = "Winnings +50%", But = "Losing costs 20% extra" },
            new Drink { Id = "fizz", Name = "SAFETY FIZZ", Price = 1000000, Games = 10, Back = .25, Win = -.1, Does = "Get 25% of lost bets back", But = "Winnings -10%" },
            new Drink { Id = "bomb", Name = "BOMB SHOT", Price = 1000, Games = 3, Luck = -1, Win = 2, Does = "Winnings x3", But = "Bad luck: you get the worse of two results" },
            new Drink { Id = "rush", Name = "NOTE RUSH", Price = 5000, Games = 10, Run = .5, Win = -.05, Does = "Move 50% faster", But = "Winnings -5%" },
            new Drink { Id = "coffee", Name = "BLACK COFFEE", Price = 1000, Clears = true, Does = "Ends every drink, good and bad", But = "" } };
        public static Drink Find(string id) { foreach (var d in Menu) if (d.Id == id) return d; return null; }
    }

    public partial class Wallet
    {
        /// <summary>Active drinks and how many games each has left.</summary>
        public readonly Dictionary<string, int> Drinks = new Dictionary<string, int>();
        double Sum(Func<Drink, double> f) { double s = 0; foreach (var e in Drinks) { var d = Drink.Find(e.Key); if (d != null) s += f(d); } return s; }
        /// <summary>1 keeps the better of two results, -1 the worse, 0 plays normally. Good and bad luck cancel out.</summary>
        public int Luck { get { return Math.Sign(Sum(d => d.Luck)); } }
        public double RunBonus { get { return Sum(d => d.Run); } }
        public int DrinkMask { get { int m = 0; for (int i = 0; i < Drink.Menu.Length; i++) if (Drinks.ContainsKey(Drink.Menu[i].Id)) m |= 1 << i; return m; } }
        /// <summary>The most games one drink can be stacked up to.</summary>
        public const int MostGames = 9999;
        public int GamesLeft(Drink d) { int n; return Drinks.TryGetValue(d.Id, out n) ? n : 0; }
        /// <summary>Whether this many still fit under the longest a drink can last.</summary>
        public bool Fits(Drink d, int count) { return d.Clears || GamesLeft(d) + (long)d.Games * count <= MostGames; }
        /// <summary>Buys one or more. Each adds its games to what is left of the same drink. The effect stays as strong as one.</summary>
        public bool Buy(Drink d, int count = 1) { if (count < 1 || !Fits(d, count) || !TrySpend(d.Price * (d.Clears ? 1 : count))) return false; if (d.Clears) Drinks.Clear(); else Drinks[d.Id] = GamesLeft(d) + d.Games * count; Touch(); return true; }
        /// <summary>What the drinks add to (or take from) a finished game.</summary>
        public long Adjust(long stake, long paid)
        {
            bool happy = HappyUntil > 0 && Seconds != null && Seconds() < HappyUntil; if (Drinks.Count == 0 && !happy || stake <= 0 || paid == stake) return 0; if (paid > stake) return Cut((paid - stake) * Math.Max(-1, Sum(d => d.Win) + (happy ? 1 : 0)) + 1e-6); return Cut((stake - paid) * (Sum(d => d.Back) - Sum(d => d.Extra)) + 1e-6);
        }
        static long Cut(double v) { return (long)Math.Max(-Biggest, Math.Min(Biggest, Math.Floor(v))); }
        /// <summary>While a host's happy hour lasts, winnings are doubled.</summary>
        public double HappyUntil; public Func<double> Seconds;
        /// <summary>A free drink. It never shortens one you already have.</summary>
        public void Treat(string id, int games) { int have; if (Drink.Find(id) == null) return; if (!Drinks.TryGetValue(id, out have) || have < games) Drinks[id] = games; Touch(); }
        public void GamePlayed() { if (Drinks.Count == 0) return; foreach (var k in new List<string>(Drinks.Keys)) if (--Drinks[k] <= 0) Drinks.Remove(k); Touch(); }

        // ---- the daily limit a player sets for themselves
        public long Limit { get; private set; } public long NextLimit { get; private set; } = -1; public long Gambled { get; private set; } public string Day { get; private set; } = "";
        public static Func<DateTime> Clock = () => DateTime.Now;
        static string Stamp { get { return Clock().ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture); } }
        public void Restore(long limit, long next, long gambled, string day, Dictionary<string, int> drinks) { Limit = Math.Max(0, limit); NextLimit = next; Gambled = Math.Max(0, gambled); Day = day ?? ""; if (drinks != null) foreach (var e in drinks) if (Drink.Find(e.Key) != null && e.Value > 0) Drinks[e.Key] = Math.Min(e.Value, MostGames); }
        /// <summary>A new day clears the count. Winding the clock back does not.</summary>
        DateTime looked; void Roll() { var now = Clock().Date; if (now == looked) return; looked = now; string d = Stamp; if (string.CompareOrdinal(d, Day) <= 0) return; Day = d; Gambled = 0; if (NextLimit >= 0) { Limit = NextLimit; NextLimit = -1; } Touch(); }
        /// <summary>A lower limit counts right away. Raising it or turning it off waits for tomorrow once you have gambled today, or it would not be much of a lock.</summary>
        public void SetLimit(long v) { Roll(); v = Math.Max(0, v); bool tighter = v > 0 && (Limit == 0 || v <= Limit); if (tighter || Limit == 0 || Gambled == 0) { Limit = v; NextLimit = -1; } else NextLimit = v; Touch(); }
        /// <summary>The most that can be bet right now.</summary>
        public long Room { get { Roll(); return (long)BigInteger.Min(Balance, Limit == 0 ? Most : Math.Min(Most, Math.Max(0, Limit - Gambled))); } }
        public bool Locked { get { Roll(); return Limit > 0 && Gambled >= Limit; } }
        public bool TryBet(long v) { if (v > Room || !TrySpend(v)) return false; Gambled = Math.Min(Biggest, Gambled + v); return true; }
        public void Unbet(long v) { if (v <= 0) return; Gambled = Math.Max(0, Gambled - v); Add(v); }
        /// <summary>Takes up to v and says how much was really there. Never below zero.</summary>
        public long Take(long v) { v = (long)BigInteger.Min(Math.Max(0, v), Balance); if (v > 0) Set(Balance - v); return v; }
        void Touch() { Set(Balance); }
    }
}
