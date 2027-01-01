using System;
using System.Collections.Generic;

namespace BeatGamesCasino.Logic
{
    /// <summary>Three-reel, three-row, five-line slots. Pays are per line, where a line bet is a fifth of the total bet.</summary>
    public class SlotMachine
    {
        public const int Red = 0, Blue = 1, Bomb = 2, Sabers = 3, Bar = 4, Seven = 5, Wild = 6, Diamond = 7, Stops = 20, AnyNote = 8;
        public string Name; public int[][] Strips = new int[3][]; public int[] Pays = new int[9];
        public static readonly int[][] Lines = { new[] { 1, 1, 1 }, new[] { 0, 0, 0 }, new[] { 2, 2, 2 }, new[] { 0, 1, 2 }, new[] { 2, 1, 0 } };

        static int[] Parse(string s) { var r = new int[Stops]; for (int i = 0; i < Stops; i++) r[i] = "RBXSA7WD".IndexOf(s[i]); return r; }
        SlotMachine(string name, string a, string b, string c, int[] pays) { Name = name; Strips[0] = Parse(a); Strips[1] = Parse(b); Strips[2] = Parse(c); Pays = pays; }
        //                                                                                                        Red Blu Bmb Sab Bar Sev Wild Dia AnyNote
        public static readonly SlotMachine[] All = {
            new SlotMachine("SABER SEVENS",  "RBSRXBARSB7RXBSRDABW", "RBXSRBARXSB7RDSBRAXW", "RXBSRABXRS7BRDXSBARW", new[] { 7, 7, 0, 14, 30, 75, 300, 50, 3 }),
            new SlotMachine("NEON NOTES",    "RBRSBRXBRABRBS7RBDRW", "BRXBRSRBXARBRBSD7BRW", "RBXRBSRXBRABXRB7SDRW", new[] { 3, 3, 0, 22, 40, 100, 500, 60, 2 }),
            new SlotMachine("DIAMOND DROP",  "DXSRXABDXS7XRBDASXBW", "XDSXBRAXDSX7RXADBXSW", "DXASXRBXDX7SXADRXBSW", new[] { 10, 10, 0, 20, 30, 150, 800, 45, 3 }),
        };
        public int At(int reel, int stop, int row) { return Strips[reel][((stop + row - 1) % Stops + Stops) % Stops]; }
        /// <summary>stops[i] is the strip index on the middle row.</summary>
        public int Evaluate(int[] stops, List<int> winLines = null)
        {
            int total = 0;
            for (int l = 0; l < Lines.Length; l++)
            {
                int p = LinePay(At(0, stops[0], Lines[l][0]), At(1, stops[1], Lines[l][1]), At(2, stops[2], Lines[l][2]));
                if (p > 0) { total += p; if (winLines != null) winLines.Add(l); }
            }
            return total;
        }
        public int LinePay(int a, int b, int c)
        {
            if (a == Bomb || b == Bomb || c == Bomb) return 0;
            int s = a != Wild ? a : b != Wild ? b : c;
            if ((a == s || a == Wild) && (b == s || b == Wild) && (c == s || c == Wild)) return Pays[s];
            Func<int, bool> note = x => x == Red || x == Blue || x == Wild;
            return note(a) && note(b) && note(c) ? Pays[AnyNote] : 0;
        }
        public static int[] Spin() { return new[] { Rng.Next(Stops), Rng.Next(Stops), Rng.Next(Stops) }; }
        public static long Payout(long bet, int units) { return (long)Math.Min(Wallet.Biggest, (decimal)bet * units / 5); }
        public double Rtp() { long s = 0; for (int a = 0; a < Stops; a++) for (int b = 0; b < Stops; b++) for (int c = 0; c < Stops; c++) s += Evaluate(new[] { a, b, c }); return s / 5.0 / (Stops * Stops * Stops); }
    }

    public static class Roulette
    {
        public static readonly int[] Wheel = { 0, 32, 15, 19, 4, 21, 2, 25, 17, 34, 6, 27, 13, 36, 11, 30, 8, 23, 10, 5, 24, 16, 33, 1, 20, 14, 31, 9, 22, 18, 29, 7, 28, 12, 35, 3, 26 };
        static readonly HashSet<int> Reds = new HashSet<int> { 1, 3, 5, 7, 9, 12, 14, 16, 18, 19, 21, 23, 25, 27, 30, 32, 34, 36 };
        public static bool IsRed(int n) { return Reds.Contains(n); }
        public static string Describe(int n) { return n + (n == 0 ? " GREEN" : IsRed(n) ? " RED" : " BLACK"); }
        static int[] Where(Func<int, bool> f) { var l = new List<int>(); for (int i = 1; i <= 36; i++) if (f(i)) l.Add(i); return l.ToArray(); }

        /// <summary>x 0..14, y 0..5 in layout cells, y down. Returns the covered numbers and the spot for the chip, or null.
        /// Aiming near the line between numbers gives splits and corners, as on a real table.</summary>
        public static int[] Pick(float x, float y, out float cx, out float cy)
        {
            cx = cy = 0; if (x < 0 || y < 0 || x >= 14 || y >= 5) return null;
            if (y < 3)
            {
                if (x < 1) { cx = .5f; cy = 1.5f; return new[] { 0 }; }
                int row = (int)y;
                if (x >= 13) { cx = 13.5f; cy = row + .5f; return Where(n => (n - 1) % 3 == 2 - row); }
                int col = (int)x; float fx = x - col, fy = y - row; const float e = .2f;
                int c2 = fx < e && col > 1 ? col - 1 : fx > 1 - e && col < 12 ? col + 1 : col, r2 = fy < e && row > 0 ? row - 1 : fy > 1 - e && row < 2 ? row + 1 : row;
                cx = (col + c2) / 2f + .5f; cy = (row + r2) / 2f + .5f;
                Func<int, int, int> num = (c, r) => (c - 1) * 3 + 3 - r;
                var s = new SortedSet<int> { num(col, row), num(c2, row), num(col, r2), num(c2, r2) }; var a = new int[s.Count]; s.CopyTo(a); return a;
            }
            if (x < 1 || x >= 13) return null;
            if (y < 4) { int d = (int)((x - 1) / 4); cx = 3 + d * 4; cy = 3.5f; return Where(n => (n - 1) / 12 == d); }
            int k = (int)((x - 1) / 2); cx = 2 + k * 2; cy = 4.5f;
            switch (k) { case 0: return Where(n => n <= 18); case 1: return Where(n => n % 2 == 0); case 2: return Where(IsRed); case 3: return Where(n => !IsRed(n)); case 4: return Where(n => n % 2 == 1); default: return Where(n => n > 18); }
        }
        public static long Payout(int[] covered, long bet, int result) { return Array.IndexOf(covered, result) >= 0 ? bet * 36 / covered.Length : 0; }
    }

    /// <summary>Craps with the bets printed on the felt.</summary>
    public class Craps
    {
        public const int AnySeven = 6, Field = 7, AnyCraps = 8, DontPass = 9, Yo = 10, Pass = 11, Zones = 12;
        static readonly int[] PlaceNum = { 4, 5, 6, 8, 9, 10 };
        public readonly long[] Bets = new long[Zones]; public int Point;
        /// <summary>u 0..8, v 0..4 down the felt.</summary>
        public static int Zone(float u, float v)
        {
            if (u < 0 || v < 0 || u >= 8 || v >= 4) return -1;
            if (v < 1) return u < 6 ? (int)u : AnySeven; if (v < 2) return u < 6 ? Field : AnyCraps; if (v < 3) return u < 6 ? DontPass : Yo; return Pass;
        }
        public static void Centre(int z, out float u, out float v)
        {
            u = z < 6 ? z + .5f : z == Field || z == DontPass ? 1f : z == Pass ? 1.2f : 7f; v = z <= AnySeven ? .5f : z <= AnyCraps ? 1.5f : z <= Yo ? 2.5f : 3.5f;
        }
        public bool CanBet(int z) { return !((z == Pass || z == DontPass) && Point != 0) && !(z == Pass && Bets[DontPass] > 0) && !(z == DontPass && Bets[Pass] > 0); }
        public bool CanRemove(int z) { return !(z == Pass && Point != 0); }
        public long Total { get { long t = 0; foreach (long b in Bets) t += b; return t; } }
        /// <summary>Returns Notes paid back to the player; winning place bets stay up.</summary>
        public long Roll(int a, int b)
        {
            int s = a + b; long win = 0; Func<int, long> take = z => { long v = Bets[z]; Bets[z] = 0; return v; };
            long bet = take(AnySeven); if (s == 7) win += bet * 5;
            bet = take(AnyCraps); if (s == 2 || s == 3 || s == 12) win += bet * 8;
            bet = take(Yo); if (s == 11) win += bet * 16;
            bet = take(Field); if (s == 2) win += bet * 3; else if (s == 12) win += bet * 4; else if (s <= 4 || s >= 9) win += bet * 2;
            if (Point != 0)
                for (int i = 0; i < 6; i++)
                {
                    if (s == 7) { Bets[i] = 0; continue; }
                    if (s != PlaceNum[i]) continue;
                    win += i == 0 || i == 5 ? Bets[i] * 9 / 5 : i == 1 || i == 4 ? Bets[i] * 7 / 5 : Bets[i] * 7 / 6;
                }
            if (Point == 0)
            {
                if (s == 7 || s == 11) { win += take(Pass) * 2; take(DontPass); }
                else if (s == 2 || s == 3) { take(Pass); win += take(DontPass) * 2; }
                else if (s == 12) { take(Pass); win += take(DontPass); }
                else Point = s;
            }
            else if (s == Point) { win += take(Pass) * 2; take(DontPass); Point = 0; }
            else if (s == 7) { take(Pass); win += take(DontPass) * 2; Point = 0; }
            return win;
        }
    }

    public static class SicBo
    {
        public const int Small = 0, Odd = 1, Even = 2, Big = 3, Totals = 4, Triple = 18, Single = 19, Zones = 25; // 4..17 = totals 4..17
        static readonly int[] TotalPays = { 60, 30, 18, 12, 8, 7, 6, 6, 7, 8, 12, 18, 30, 60 };
        public static int Zone(float u, float v)
        {
            if (u < 0 || v < 0 || u >= 8 || v >= 4) return -1; int x = (int)u, y = (int)v;
            if (y == 0) return x / 2; if (y == 1) return Totals + x; if (y == 2) return x < 6 ? Totals + 8 + x : Triple; return x < 6 ? Single + x : -1;
        }
        public static void Centre(int z, out float u, out float v)
        {
            if (z < 4) { u = z * 2 + 1; v = .5f; } else if (z < 12) { u = z - 4 + .5f; v = 1.5f; } else if (z < 18) { u = z - 12 + .5f; v = 2.5f; } else if (z == Triple) { u = 7; v = 2.5f; } else { u = z - Single + .5f; v = 3.5f; }
        }
        /// <summary>Total return per unit staked, stake included.</summary>
        public static int Return(int z, int a, int b, int c)
        {
            int s = a + b + c; bool tr = a == b && b == c;
            if (z == Small) return !tr && s <= 10 ? 2 : 0; if (z == Big) return !tr && s >= 11 ? 2 : 0;
            if (z == Odd) return !tr && s % 2 == 1 ? 2 : 0; if (z == Even) return !tr && s % 2 == 0 ? 2 : 0;
            if (z == Triple) return tr ? 31 : 0;
            if (z < Triple) return s == z ? 1 + TotalPays[z - 4] : 0;
            int n = z - Single + 1, k = (a == n ? 1 : 0) + (b == n ? 1 : 0) + (c == n ? 1 : 0); return k == 0 ? 0 : k + 1;
        }
    }

    public static class BigSix
    {
        public static readonly int[] Wheel = { 1, 2, 1, 5, 1, 2, 1, 10, 1, 2, 1, 5, 1, 2, 1, 20, 1, 2, 1, 5, 1, 2, 1, 10, 1, 2, 1, 40, 1, 2, 1, 5, 1, 2, 1, 10, 1, 2, 5, 1, 2, 1, 20, 1, 2, 5, 1, 2, 1, 5, 1, 2, 10, 45 };
        public static readonly int[] Values = { 1, 2, 5, 10, 20, 40, 45 };
        public static string Label(int v) { return v == 45 ? "BEAT SABER" : v == 40 ? "40" : v.ToString(); }
        public static long Payout(int value, long bet, int seg) { return Wheel[seg] == value ? bet * (value + 1) : 0; }
    }

    public static class Keno
    {
        public const int Numbers = 80, Drawn = 20, MaxPicks = 8;
        static readonly double[][] Pays = { null, new[] { 0, 3.8 }, new[] { 0, 0, 15.5 }, new double[] { 0, 0, 2, 47 }, new double[] { 0, 0, 1, 8, 120 }, new double[] { 0, 0, 0, 3, 24, 600 },
            new double[] { 0, 0, 0, 2, 10, 60, 1500 }, new double[] { 0, 0, 0, 1, 4, 32, 200, 5000 }, new double[] { 0, 0, 0, 0, 3, 16, 80, 800, 15000 } };
        public static double Pay(int picks, int hits) { return Pays[picks][hits]; }
        public static int[] Draw() { var l = new List<int>(); for (int i = 1; i <= Numbers; i++) l.Add(i); Rng.Shuffle(l); return l.GetRange(0, Drawn).ToArray(); }
    }

    public static class Mines
    {
        public const int Cells = 25;
        /// <summary>The long shot: one note among 24 bombs. Pays x50, twice the even x25, because that is how it was asked for.</summary>
        public const int All = 24; public const double Jackpot = 50;
        public static double Multiplier(int bombs, int opened) { if (bombs == All && opened > 0) return Jackpot; double m = .97; for (int i = 0; i < opened; i++) m *= (Cells - i) / (double)(Cells - bombs - i); return opened == 0 ? 1 : m; }
        public static bool[] Place(int bombs) { var l = new List<int>(); for (int i = 0; i < Cells; i++) l.Add(i); Rng.Shuffle(l); var r = new bool[Cells]; for (int i = 0; i < bombs; i++) r[l[i]] = true; return r; }
    }

    public static class Crash
    {
        public const double Cap = 1000;
        /// <summary>It starts at half and never blows before this, so no round ends the moment it begins. Cashing out is open from the start: the safe part only pays back less than the bet, so it is no free money.</summary>
        public const double Min = 1, Start = .5, Safe = 2.5;
        public static double Point() { return PointFrom(Rng.Unit()); }
        public static double PointFrom(double u) { return Math.Min(Cap, Math.Max(Min, Math.Floor(97 / u) / 100)); }
        public static double At(double seconds) { return seconds < Safe ? Math.Floor((Start + (Min - Start) * Math.Max(0, seconds) / Safe) * 100 + 1e-6) / 100 : Math.Floor(Math.Exp((seconds - Safe) * .13) * 100 + 1e-6) / 100; }
    }

    /// <summary>
    /// One round of Bloq-A-Mole. Every note hides a prize, on top of the half bet you start with. A perfect round returns 2.69 times the bet on
    /// average and never less than twice, so this one rewards skill: about 5 good cuts break even. A bomb takes everything, the half included. The whole round follows from one number, so people watching see the same notes.
    /// </summary>
    public class MoleRound
    {
        public const int Notes = 20, Bombs = 4, Holes = 9, Start = 500; public class Item { public float At, Up; public int Hole, Dir, Hand, Prize; public bool Bomb; } public readonly List<Item> Items = new List<Item>();
        /// <summary>Prizes in thousandths of the bet, and how many in 10,000 notes carry them.</summary>
        public static readonly int[] Prize = { 75, 100, 200, 500, 1500, 5000 }, Odds = { 6500, 2400, 900, 150, 40, 10 };
        public MoleRound(int seed)
        {
            var r = new Random(seed); int n = Notes + Bombs; var bomb = new bool[n]; for (int i = 0; i < Bombs;) { int k = 3 + r.Next(n - 3); if (bomb[k] || bomb[k - 1] || k + 1 < n && bomb[k + 1]) continue; bomb[k] = true; i++; } float t = .4f; var recent = new int[] { -1, -1, -1 };
            for (int i = 0; i < n; i++)
            {
                float q = i / (n - 1f); int h; do h = r.Next(Holes); while (Array.IndexOf(recent, h) >= 0); recent[i % 3] = h; int roll = r.Next(10000), p = 0; while (roll >= Odds[p]) roll -= Odds[p++];
                Items.Add(new Item { At = t, Up = 1.35f - .4f * q, Hole = h, Dir = r.Next(4), Hand = r.Next(2), Bomb = bomb[i], Prize = bomb[i] ? 0 : Prize[p] }); t += .8f - .25f * q;
            }
        }
        public int Total { get { int s = 0; foreach (var i in Items) s += i.Prize; return s; } }
        public static long Pay(long bet, int thousandths) { return (long)Math.Min(long.MaxValue / 4, Math.Floor((decimal)bet * thousandths / 1000)); }
    }

    /// <summary>What every player's game works out for itself in a shared round, so all of them agree.</summary>
    public static class PartyRules
    {
        /// <summary>Whose slice the wheel stops on. x is where, from 0 to 1 around the wheel. The chance is exactly the share of the pot.</summary>
        public static int Pick(List<long> stakes, int seed, out double x) { double t = 0; foreach (long s in stakes) t += s; x = new Random(seed).NextDouble(); double at = x * t; for (int i = 0; i < stakes.Count; i++) { at -= stakes[i]; if (at < 0) return i; } return stakes.Count - 1; }
        public static double Rocket(int seed) { return Crash.PointFrom(Math.Max(1e-9, new Random(seed).NextDouble())); }
        public static long Pay(long bet, int hundredths) { return (long)Math.Min(Wallet.Biggest, Math.Floor((decimal)bet * hundredths / 100)); }
    }

    public static class Plinko
    {
        public const int Rows = 12;
        public static readonly double[] Pays = { 25, 8, 3.5, 2, 1.1, .6, .3, .6, 1.1, 2, 3.5, 8, 25 };
        /// <summary>One bit per row; the number of set bits is the landing slot.</summary>
        public static int Path() { return Rng.Next(1 << Rows); }
        public static int Slot(int path) { int n = 0; for (int i = 0; i < Rows; i++) n += path >> i & 1; return n; }
    }

    public static class Derby
    {
        public static readonly string[] Names = { "Red Note", "Blue Bolt", "Bomb Voyage", "Wall Runner", "Full Combo", "Miss Streak" };
        public static readonly double[] Chance = { .30, .22, .17, .13, .10, .08 }, Pays = { 3.1, 4.2, 5.5, 7.2, 9.3, 11.6 };
        public static int Winner() { return Rng.Weighted(Chance); }
    }
}
