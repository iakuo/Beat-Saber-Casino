using System;
using System.Collections.Generic;
using System.Numerics;
using System.Security.Cryptography;

namespace BeatGamesCasino.Logic
{
    /// <summary>Unbiased random numbers for every game.</summary>
    public static class Rng
    {
        static readonly RandomNumberGenerator G = RandomNumberGenerator.Create();
        static readonly byte[] B = new byte[4];
        static uint Raw() { lock (B) { G.GetBytes(B); return BitConverter.ToUInt32(B, 0); } }
        public static int Next(int max)
        {
            if (max <= 1) return 0;
            uint limit = uint.MaxValue - uint.MaxValue % (uint)max, r;
            do r = Raw(); while (r >= limit);
            return (int)(r % (uint)max);
        }
        public static double Unit() { return (Raw() + 0.5) / 4294967296.0; }
        public static void Shuffle<T>(IList<T> l) { for (int i = l.Count - 1; i > 0; i--) { int j = Next(i + 1); T t = l[i]; l[i] = l[j]; l[j] = t; } }
        public static int Weighted(double[] w) { double s = 0; foreach (var x in w) s += x; double u = Unit() * s; for (int i = 0; i < w.Length; i++) { u -= w[i]; if (u < 0) return i; } return w.Length - 1; }
    }

    /// <summary>The Notes currency. All rules about earning and losing Notes live here.</summary>
    public partial class Wallet
    {
        public const long Daily = 10000, FailPenalty = 100;
        /// <summary>The biggest single bet, and the biggest single payout. A wallet has no limit, but the games count in ordinary numbers, and those turn negative when they run over.</summary>
        public const long Most = 999999999999999, Biggest = 4000000000000000000;
        public static long Fit(double v) { return double.IsNaN(v) || v <= 0 ? 0 : v >= Biggest ? Biggest : (long)Math.Floor(v); }
        public static long Fit(BigInteger v) { return v <= 0 ? 0 : v >= Biggest ? Biggest : (long)v; }
        public BigInteger Balance { get; private set; }
        public string LastDaily { get; private set; }
        public event Action<long> Changed;

        public Wallet() : this(0) { }
        public Wallet(BigInteger balance, string lastDaily = "") { Balance = BigInteger.Max(0, balance); LastDaily = lastDaily ?? ""; }
        void Set(BigInteger v) { v = BigInteger.Max(0, v); var d = v - Balance; Balance = v; if (Changed != null) Changed(d.Sign * Fit(BigInteger.Abs(d))); }
        /// <summary>Takes everything.</summary>
        public void Empty() { Set(0); }

        /// <summary>Once per calendar day. Winding the clock back never pays again.</summary>
        public bool ClaimDaily(DateTime today)
        {
            string d = today.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);
            if (string.CompareOrdinal(d, LastDaily) <= 0) return false;
            LastDaily = d; Set(Balance + Daily); return true;
        }
        public bool TrySpend(long v) { if (v <= 0 || v > Balance) return false; Set(Balance - v); return true; }
        public void Add(long v) { if (v > 0) Set(Balance + v); }
        public long MapCleared(int goodCuts) { Add(goodCuts); return Math.Max(0, goodCuts); }
        public long MapFailed() { long l = (long)BigInteger.Min(Balance, FailPenalty); if (l > 0) Set(Balance - l); return l; }
    }

    /// <summary>Cards are 0..51: rank = c % 13 (0 = ace), suit = c / 13 (spade, heart, club, diamond).</summary>
    public class Shoe
    {
        readonly List<int> cards = new List<int>(); readonly int decks; int pos;
        public Shoe(int decks) { this.decks = decks; Reset(); }
        public void Reset() { cards.Clear(); for (int d = 0; d < decks; d++) for (int c = 0; c < 52; c++) cards.Add(c); Rng.Shuffle(cards); pos = 0; }
        public bool NeedsShuffle { get { return pos > cards.Count * 3 / 4; } }
        public int Draw() { if (pos >= cards.Count) Reset(); return cards[pos++]; }
    }

    public static class Cards
    {
        public static int Rank(int c) { return c % 13; }
        public static int Suit(int c) { return c / 13; }
        public static int High(int c) { int r = c % 13; return r == 0 ? 14 : r + 1; }
        static readonly string[] N = { "A", "2", "3", "4", "5", "6", "7", "8", "9", "10", "J", "Q", "K" };
        public static string RankName(int c) { return N[c % 13]; }
    }

    public static class Blackjack
    {
        public static int Total(IList<int> h, out bool soft)
        {
            int t = 0; bool ace = false;
            foreach (int c in h) { int r = Cards.Rank(c); t += r == 0 ? 1 : Math.Min(r + 1, 10); ace |= r == 0; }
            soft = ace && t + 10 <= 21; return soft ? t + 10 : t;
        }
        public static int Total(IList<int> h) { bool s; return Total(h, out s); }
        public static bool Natural(IList<int> h) { return h.Count == 2 && Total(h) == 21; }
        public static int Value(int c) { return Math.Min(Cards.Rank(c) + 1, 10); }
        /// <summary>Total returned to the player for one hand, stake included.</summary>
        public static long Settle(IList<int> p, IList<int> d, long bet, bool fromSplit)
        {
            int a = Total(p), b = Total(d); bool pn = Natural(p) && !fromSplit, dn = Natural(d);
            if (a > 21) return 0;
            if (pn) return dn ? bet : bet + bet * 3 / 2;
            if (dn) return 0;
            if (b > 21 || a > b) return bet * 2;
            return a == b ? bet : 0;
        }
    }

    public static class Baccarat
    {
        public static int Value(int c) { int r = Cards.Rank(c) + 1; return r >= 10 ? 0 : r; }
        public static int Total(IList<int> h) { int t = 0; foreach (int c in h) t += Value(c); return t % 10; }
        public static void Play(Func<int> draw, List<int> p, List<int> b)
        {
            p.Add(draw()); b.Add(draw()); p.Add(draw()); b.Add(draw());
            int pt = Total(p), bt = Total(b);
            if (pt >= 8 || bt >= 8) return;
            int third = -1;
            if (pt <= 5) { p.Add(draw()); third = Value(p[2]); }
            bool take = third < 0 ? bt <= 5 : bt <= 2 || bt == 3 && third != 8 || bt == 4 && third >= 2 && third <= 7 || bt == 5 && third >= 4 && third <= 7 || bt == 6 && third >= 6 && third <= 7;
            if (take) b.Add(draw());
        }
        /// <summary>0 player, 1 tie, 2 banker.</summary>
        public static int Winner(IList<int> p, IList<int> b) { int a = Total(p), c = Total(b); return a > c ? 0 : a == c ? 1 : 2; }
        public static long Settle(long[] bets, int w)
        {
            if (w == 1) return bets[1] * 9 + bets[0] + bets[2];
            return w == 0 ? bets[0] * 2 : bets[2] + bets[2] * 95 / 100;
        }
    }

    public static class Poker
    {
        public static readonly string[] Names = { "High card", "Pair", "Two pair", "Three of a kind", "Straight", "Flush", "Full house", "Four of a kind", "Straight flush", "Royal flush" };
        public static int Category(int score) { return score >> 20; }

        /// <summary>Scores 5 cards. Higher is better; category in the top bits, kickers below.</summary>
        public static int Score5(int a, int b, int c, int d, int e)
        {
            int[] v = { Cards.High(a), Cards.High(b), Cards.High(c), Cards.High(d), Cards.High(e) };
            bool flush = Cards.Suit(a) == Cards.Suit(b) && Cards.Suit(a) == Cards.Suit(c) && Cards.Suit(a) == Cards.Suit(d) && Cards.Suit(a) == Cards.Suit(e);
            return Rate(v, flush, 5);
        }
        static int Rate(int[] v, bool flush, int n)
        {
            var cnt = new int[15]; foreach (int x in v) cnt[x]++;
            // sort by count, then rank
            Array.Sort(v, (x, y) => cnt[y] != cnt[x] ? cnt[y] - cnt[x] : y - x);
            int k = 0; foreach (int x in v) k = k << 4 | x;
            bool distinct = cnt[v[0]] == 1; int top = v[0]; bool straight = distinct && v[0] - v[n - 1] == n - 1;
            if (distinct && !straight && v[0] == 14 && v[1] == n && v[n - 1] == 2) { straight = true; top = n; k = n; }
            int cat;
            if (n == 5)
            {
                int c0 = cnt[v[0]], c1 = cnt[v[c0 < 5 ? c0 : 0]];
                cat = straight && flush ? (top == 14 ? 9 : 8) : c0 == 4 ? 7 : c0 == 3 && c1 == 2 ? 6 : flush ? 5 : straight ? 4 : c0 == 3 ? 3 : c0 == 2 && c1 == 2 ? 2 : c0 == 2 ? 1 : 0;
            }
            else cat = straight && flush ? 5 : cnt[v[0]] == 3 ? 4 : straight ? 3 : flush ? 2 : cnt[v[0]] == 2 ? 1 : 0;
            return cat << 20 | k;
        }
        public static int Best(IList<int> h)
        {
            int best = 0, n = h.Count;
            for (int a = 0; a < n; a++) for (int b = a + 1; b < n; b++) for (int c = b + 1; c < n; c++) for (int d = c + 1; d < n; d++) for (int e = d + 1; e < n; e++) best = Math.Max(best, Score5(h[a], h[b], h[c], h[d], h[e]));
            return best;
        }

        // ---- three card poker: 0 high, 1 pair, 2 flush, 3 straight, 4 trips, 5 straight flush
        public static readonly string[] Names3 = { "High card", "Pair", "Flush", "Straight", "Three of a kind", "Straight flush" };
        public static int Score3(IList<int> h) { return Rate(new[] { Cards.High(h[0]), Cards.High(h[1]), Cards.High(h[2]) }, Cards.Suit(h[0]) == Cards.Suit(h[1]) && Cards.Suit(h[1]) == Cards.Suit(h[2]), 3); }
        static readonly int[] PairPlus = { -1, 1, 4, 6, 30, 40 }, AnteBonus = { 0, 0, 0, 1, 4, 5 };
        public static long SettleThree(IList<int> p, IList<int> d, long pairPlus, long ante, bool played)
        {
            int ps = Score3(p), ds = Score3(d), pc = Category(ps); long win = 0;
            if (pc > 0) win += pairPlus * (1 + PairPlus[pc]);
            if (!played) return win;
            win += ante * AnteBonus[pc];
            bool qualifies = Category(ds) > 0 || (ds >> 8 & 15) >= 12;
            if (!qualifies) return win + ante * 3;           // ante pays, play pushes
            return ps > ds ? win + ante * 4 : ps == ds ? win + ante * 2 : win;
        }

        // ---- casino hold'em: ante plus a 2x call
        static readonly int[] AntePays = { 1, 1, 1, 1, 1, 2, 3, 10, 20, 100 };
        public static bool HoldemQualifies(int ds) { return Category(ds) > 1 || Category(ds) == 1 && (ds >> 16 & 15) >= 4; }
        public static long SettleHoldem(int ps, int ds, long ante)
        {
            long anteWin = ante * (1 + AntePays[Category(ps)]), call = ante * 2;
            if (!HoldemQualifies(ds)) return anteWin + call;
            return ps > ds ? anteWin + call * 2 : ps == ds ? ante + call : 0;
        }

        // ---- 9/6 jacks or better
        public static readonly int[] VideoPays = { 0, 1, 2, 3, 4, 6, 9, 25, 50, 800 };
        public static int VideoPay(IList<int> h)
        {
            int s = Score5(h[0], h[1], h[2], h[3], h[4]), c = Category(s);
            return c == 1 && (s >> 16 & 15) < 11 ? 0 : VideoPays[c];
        }
    }

    public static class HiLo
    {
        const double Edge = 0.97;
        public static double Chance(int card, bool higher) { int r = Cards.High(card) - 1; return (higher ? 13 - r : r - 1) / 13.0; } // ace is high, ties lose
        public static double Multiplier(int card, bool higher) { double p = Chance(card, higher); return p <= 0 ? 0 : Edge / p; }
    }
}
