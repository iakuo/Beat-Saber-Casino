using System;
using System.Globalization;
using System.Numerics;

namespace BeatGamesCasino.Logic
{
    /// <summary>Writes big numbers short: 999,999 then 1M, 2.5B, 10T. Cut off, never rounded up.</summary>
    public static class Short
    {
        static readonly string[] Names = { "M", "B", "T", "Qa", "Qi", "Sx", "Sp", "Oc", "No", "Dc" };
        public static string N(BigInteger v)
        {
            if (v > -1000000 && v < 1000000) return ((long)v).ToString("N0", CultureInfo.InvariantCulture); var a = BigInteger.Abs(v); BigInteger unit = 1000000; int i = 0; while (i < Names.Length && a >= unit * 1000) { unit *= 1000; i++; }
            string end; if (i < Names.Length) end = Names[i]; else { int e = a.ToString(CultureInfo.InvariantCulture).Length - 1; unit = BigInteger.Pow(10, e); end = "e" + e; }
            int part = (int)(a * 100 / unit % 100); string s = (a / unit).ToString(CultureInfo.InvariantCulture); if (part > 0) s += "." + part.ToString("00", CultureInfo.InvariantCulture).TrimEnd('0'); return (v.Sign < 0 ? "-" : "") + s + end;
        }
    }

    /// <summary>
    /// Fits a balance of any size into the numbers that players send each other. Up to 999,999,999,999,999 it is the amount itself, as in every older version. Above that the
    /// thousands of trillions hold how many zeros to add and the rest the first 15 digits. A bigger balance always makes a bigger code, so codes can be compared as they are.
    /// </summary>
    public static class Big
    {
        const long Plain = 1000000000000000, Lead = Plain / 10; const int Zeros = 300, Few = 1000000000;
        public static long Code(BigInteger v)
        {
            if (v < 0) return -1; if (v < Plain) return (long)v; int e = Math.Max(1, v.ToString(CultureInfo.InvariantCulture).Length - 15); return e > Zeros ? Zeros * Plain + Plain - 1 : e * Plain + (long)(v / BigInteger.Pow(10, e));
        }
        public static BigInteger Open(long c) { if (c < 0) return -1; if (c < Plain) return c; return Math.Max(Lead, c % Plain) * BigInteger.Pow(10, (int)Math.Min(Zeros, c / Plain)); }
        /// <summary>The same for the 31 bits there are in a Multiplayer+ room: exact up to a billion, the first six digits above.</summary>
        public static int Tiny(BigInteger v) { if (v < 0) return -1; if (v < Few) return (int)v; return Few + (int)Math.Min(1140000000, Math.Round((BigInteger.Log10(v) - 9) * 1e7)); }
        public static BigInteger Untiny(int c) { if (c < 0) return -1; if (c < Few) return c; double l = (c - Few) / 1e7 + 9; int e = (int)Math.Floor(l); return new BigInteger(Math.Round(Math.Pow(10, l - e) * 1e5)) * BigInteger.Pow(10, e - 5); }
    }
}
