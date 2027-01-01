using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace BeatGamesCasino.Logic
{
    /// <summary>
    /// The global leaderboard without a server. Every game keeps the newest score it has heard of for each player who chose to be listed, and passes its book
    /// on to whoever it meets. The newest entry about a player always wins, so all books slowly become the same. Leaving the board is an entry too.
    /// </summary>
    public class ScoreBook
    {
        public class Entry { public ulong Id; public uint Time; public long Bloqs; /* as Big.Code */ public int Order; public string Name = ""; public bool Gone { get { return Bloqs < 0; } } }
        public const int Keep = 300, Days = 60, Piece = 1300; const long Old = 1000000000000000; /* where versions before 1.11.3 cut everything off */ readonly Dictionary<ulong, Entry> all = new Dictionary<ulong, Entry>(); int order;
        public int Players { get { int n = 0; foreach (var e in all.Values) if (!e.Gone) n++; return n; } }
        public Entry Find(ulong id) { Entry e; return all.TryGetValue(id, out e) ? e : null; }
        public static uint Now() { return (uint)(DateTime.UtcNow - new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc)).TotalSeconds; }
        static string Clean(string s) { var b = new StringBuilder(); foreach (char c in s ?? "") if (c != '<' && c != '>' && !char.IsControl(c) && b.Length < 32) b.Append(c); return b.Length == 0 ? "Player" : b.ToString(); }

        /// <summary>Takes an entry if it is newer than what the book says. Returns whether anything changed.</summary>
        public bool Put(ulong id, string name, long bloqs, uint time, uint now)
        {
            if (id == 0 || time > now + 600 || now > time && now - time > Days * 86400u) return false; Entry e; if (all.TryGetValue(id, out e) && (e.Time > time || e.Time == time && !(e.Bloqs == Old && bloqs > Old))) return false;
            all[id] = new Entry { Id = id, Order = ++order, Time = Math.Min(time, now), Bloqs = Math.Max(-1, bloqs), Name = bloqs < 0 ? "" : Clean(name) }; return true;
        }
        /// <summary>Drops who has not been seen for a long time, and the smallest scores when the book is full.</summary>
        public void Tidy(uint now, ulong me)
        {
            var old = new List<ulong>(); foreach (var e in all.Values) if (now > e.Time && now - e.Time > Days * 86400u) old.Add(e.Id); foreach (var id in old) all.Remove(id); if (all.Count <= Keep) return;
            var l = Top(int.MaxValue); for (int i = l.Count - 1; i >= 0 && all.Count > Keep; i--) if (l[i].Id != me) all.Remove(l[i].Id);
        }
        public List<Entry> Top(int n) { var l = new List<Entry>(); foreach (var e in all.Values) if (!e.Gone) l.Add(e); l.Sort((a, b) => a.Bloqs != b.Bloqs ? b.Bloqs.CompareTo(a.Bloqs) : a.Id.CompareTo(b.Id)); if (l.Count > n) l.RemoveRange(n, l.Count - n); return l; }
        public int Rank(ulong id) { return Top(int.MaxValue).FindIndex(e => e.Id == id) + 1; }

        /// <summary>The book in pieces small enough to send, richest first and with everyone who left.</summary>
        public List<byte[]> Pack(int most = int.MaxValue)
        {
            var l = new List<Entry>(); foreach (var e in all.Values) if (e.Gone) l.Add(e); l.Sort((a, b) => b.Time.CompareTo(a.Time)); if (l.Count > 60) l.RemoveRange(60, l.Count - 60); l.InsertRange(0, Top(Keep)); var o = new List<byte[]>(); var ms = new MemoryStream(); var w = new BinaryWriter(ms);
            foreach (var e in l) { if (ms.Length + Size(e) > Piece) { o.Add(ms.ToArray()); ms.SetLength(0); if (o.Count >= most) return o; } Write(w, e); } if (ms.Length > 0) o.Add(ms.ToArray()); return o;
        }
        static int Size(Entry e) { return 21 + Encoding.UTF8.GetByteCount(e.Name); }
        static void Write(BinaryWriter w, Entry e) { var n = Encoding.UTF8.GetBytes(e.Name); w.Write(e.Id); w.Write(e.Time); w.Write(e.Bloqs); w.Write((byte)n.Length); w.Write(n); }
        /// <summary>One piece with the latest news, so a small score or someone leaving is not stuck behind the richest.</summary>
        public byte[] Fresh()
        {
            var l = new List<Entry>(all.Values); l.Sort((a, b) => b.Order.CompareTo(a.Order)); var ms = new MemoryStream(); var w = new BinaryWriter(ms); foreach (var e in l) { if (ms.Length + Size(e) > Piece) break; Write(w, e); } return ms.ToArray();
        }
        /// <summary>One player's entry by itself, or nothing.</summary>
        public byte[] One(ulong id) { var ms = new MemoryStream(); var e = Find(id); if (e != null) Write(new BinaryWriter(ms), e); return ms.ToArray(); }
        /// <summary>Reads a piece someone sent. Nobody else gets to say what my own score is.</summary>
        public bool Read(byte[] b, ulong me, uint now)
        {
            bool changed = false; int i = 0; while (i + 21 <= b.Length) { ulong id = BitConverter.ToUInt64(b, i); uint t = BitConverter.ToUInt32(b, i + 8); long v = BitConverter.ToInt64(b, i + 12); int n = b[i + 20]; i += 21; if (n > 130 || i + n > b.Length) break; string s = Encoding.UTF8.GetString(b, i, n); i += n; if (id != me) changed |= Put(id, s, v, t, now); } return changed;
        }
    }
}
