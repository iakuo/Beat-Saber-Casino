using System;
using System.Collections.Generic;
using System.IO;
using BeatGamesCasino.Logic;
using UnityEngine;

namespace BeatGamesCasino
{
    /// <summary>
    /// The part of a game that other players see. Whoever is playing sends what is on their table (cards, chips, dice, screen) a few times a second and
    /// everyone else draws it. Each player still plays their own hand on their own computer: nothing received here can touch a bet or a balance.
    /// </summary>
    public abstract partial class Station
    {
        public readonly List<CardView> OwnCards = new List<CardView>(); public readonly List<ChipStack> OwnChips = new List<ChipStack>(); public Grid Board; protected readonly List<Transform> Movers = new List<Transform>();
        protected Transform Play, Spots, Desk, DeskBody; protected Vector3 DeskAt; readonly Dictionary<string, Ghost> ghosts = new Dictionary<string, Ghost>(); Ghost lead; bool watching, replaying, company, laid; int lane = -1; float touched = -99, sentAt = -99; byte[] sent; string watchText; protected string Who = "Another player"; protected Color WhoA, WhoB;
        static readonly byte[] Nothing = new byte[0]; static readonly List<string> stale = new List<string>();
        /// <summary>Seat you hold here, 0 to 3, or -1.</summary>
        public int Seat = -1;
        public virtual int Seats { get { return 1; } }
        /// <summary>False for machines whose whole turn is replayed from its result.</summary>
        protected virtual bool Mirrors { get { return true; } }
        /// <summary>No bet of yours is on it.</summary>
        protected virtual bool Free { get { return !Busy && Staked == 0; } }
        public bool Holding { get { return !Free; } }
        protected virtual int[] Pack() { return null; }
        protected virtual void Unpack(int[] v) { }
        protected virtual void WatchFrame() { }
        /// <summary>A result is still being played out here, mine or someone else's.</summary>
        protected virtual bool Showing { get { return false; } }
        protected static int[] Split(long[] v) { var r = new int[v.Length * 2]; for (int i = 0; i < v.Length; i++) { r[i * 2] = (int)v[i]; r[i * 2 + 1] = (int)(v[i] >> 32); } return r; }
        protected static long Join(int[] v, int i) { return Math.Max(0, (long)v[i * 2 + 1] << 32 | (uint)v[i * 2]); }
        protected long Net; protected float NetAt = -99; // how your last game here ended, for people watching

        // ---- seats
        void MakeRoots() { Play = Kit.Node(transform, "play").transform; Spots = Kit.Node(Ui, "spots").transform; Desk = Kit.Node(Ui, "desk").transform; DeskBody = Kit.Node(transform, "deskbody").transform; }
        protected virtual void LanePlay(int seat, Transform t) { t.localPosition = seat < 0 ? Vector3.zero : new Vector3((seat - 1.5f) * .016f, 0, 0); } // on a shared felt, just enough to tell stacks apart
        protected virtual void LaneDesk(int seat, Transform t) { float s = seat < 0 ? 1 : .57f; t.localScale = Vector3.one * s; t.localPosition = seat < 0 ? Vector3.zero : DeskAt + Vector3.right * ((seat - 1.5f) * .66f) - DeskAt * s; }
        public virtual Vector3 SeatPoint(int seat) { return new Vector3((seat - 1.5f) * .66f, 0, -1.3f); }
        /// <summary>Alone you get the whole table. With company everyone moves to their own seat.</summary>
        public void Arrange(bool others)
        {
            int l = others ? Seat : -1; if (laid && (l == lane && others == company || Holding)) return; bool snap = !laid || !IsNear; laid = true; lane = l; company = others; Aim(0, Play, LanePlay, l); Aim(1, Spots, LanePlay, l); Aim(2, Desk, LaneDesk, l); Aim(3, DeskBody, LaneDesk, l); easing = true; if (snap) Ease(1); bool show = !others || l >= 0; Desk.gameObject.SetActive(show); DeskBody.gameObject.SetActive(show);
        }
        struct Place { public Vector3 P, S; public Quaternion R; } readonly Place[] goal = new Place[4]; bool easing; float companyAt = -99;
        /// <summary>Works out where something belongs without moving it there yet.</summary>
        void Aim(int i, Transform t, Action<int, Transform> put, int l) { Vector3 p = t.localPosition, s = t.localScale; Quaternion r = t.localRotation; put(l, t); goal[i] = new Place { P = t.localPosition, S = t.localScale, R = t.localRotation }; t.localPosition = p; t.localScale = s; t.localRotation = r; }
        /// <summary>Glides the controls to your seat rather than jumping.</summary>
        void Ease(float k) { bool done = true; for (int i = 0; i < 4; i++) { var t = i == 0 ? Play : i == 1 ? Spots : i == 2 ? Desk : DeskBody; var g = goal[i]; if (k < 1 && (t.localPosition - g.P).sqrMagnitude > 1e-6f) done = false; float q = done && k < 1 ? 1 : k; t.localPosition = Vector3.Lerp(t.localPosition, g.P, q); t.localScale = Vector3.Lerp(t.localScale, g.S, q); t.localRotation = Quaternion.Slerp(t.localRotation, g.R, q); } if (done) easing = false; }
        /// <summary>Someone stepping back for a moment does not rearrange the table.</summary>
        public bool Shared_(bool now) { if (now) companyAt = Time.time; return now || Time.time - companyAt < 8; }
        public int SeatOf(string id) { Ghost g; return ghosts.TryGetValue(id, out g) ? g.Seat : -1; }
        public int TakenSeats() { int m = 0; foreach (var g in ghosts.Values) if (g.Seat >= 0) m |= 1 << g.Seat; return m; }
        bool Seated() { if (Seats == 1 || Seat >= 0) return true; Seat = C.FreeSeat(this); Arrange(company); return Seat >= 0 || !company; }

        // ---- sending
        void Put(BinaryWriter w, Vector3 p) { for (int i = 0; i < 3; i++) w.Write((short)Mathf.Clamp(p[i] * 5000, -32767, 32767)); }
        void Put(BinaryWriter w, Quaternion q) { for (int i = 0; i < 4; i++) w.Write((sbyte)Mathf.Clamp(Mathf.RoundToInt(q[i] * 127), -127, 127)); }
        byte[] Capture()
        {
            var ms = new MemoryStream(); var w = new BinaryWriter(ms); Quaternion inv = Quaternion.Inverse(Play.rotation); float size = Play.lossyScale.x; w.Write((sbyte)Seat); w.Write(Staked); bool over = Time.time - NetAt < 4 && Staked == 0; w.Write(over); w.Write(over ? Net : 0);
            var cs = OwnCards.FindAll(c => c.T.gameObject.activeSelf && c.Card >= 0); int n = Mathf.Min(cs.Count, 24); w.Write((byte)n);
            for (int i = 0; i < n; i++) { var t = cs[i].T; Quaternion q = inv * t.rotation; bool face = Vector3.Dot(q * Vector3.back, new Vector3(0, 1, -1)) > .02f; w.Write((byte)(face ? cs[i].Card : 255)); Put(w, Play.InverseTransformPoint(t.position)); Put(w, q); w.Write((byte)Mathf.Clamp(Mathf.RoundToInt(t.lossyScale.x / size * 50), 0, 255)); } // face-down cards are never given away
            var hs = OwnChips.FindAll(c => c.Amount > 0); n = Mathf.Min(hs.Count, 28); w.Write((byte)n); for (int i = 0; i < n; i++) { Put(w, Play.InverseTransformPoint(hs[i].T.position)); w.Write(hs[i].Amount); }
            w.Write((byte)Movers.Count); foreach (var t in Movers) { Put(w, t.localPosition); Put(w, t.localRotation); }
            var v = Pack(); w.Write((byte)(v == null ? 0 : v.Length)); if (v != null) foreach (int x in v) w.Write(x);
            if (Board == null) w.Write((byte)0); else Board.Write(w); w.Flush(); return ms.ToArray();
        }
        /// <summary>Called a few times a second while others are around.</summary>
        public void Mirror()
        {
            SendPanel(); if (!Mirrors) return; bool on = Time.time - touched < 5; if (!on) { if (sent != null) { sent = null; C.ShareTable(Id, Nothing); } return; }
            var b = Capture(); bool same = sent != null && sent.Length == b.Length; for (int i = 0; same && i < b.Length; i++) same = sent[i] == b[i]; if (same && Time.time - sentAt < 2) return; sent = b; sentAt = Time.time; C.ShareTable(Id, b);
        }

        // ---- receiving
        class Ghost
        {
            public string Name; public int Seat = -2; public long Bet, Net; public bool Over; public float Seen; public Transform Root, Desk; public int[] Ints; public byte[] Grid; bool fresh = true;
            public readonly List<CardView> Cards = new List<CardView>(); public readonly List<ChipStack> Chips = new List<ChipStack>(); public Vector3[] Cp = new Vector3[0], Mp = new Vector3[0]; public Quaternion[] Cq = new Quaternion[0], Mq = new Quaternion[0];
            public void Move(float k) { if (fresh) { k = 1; fresh = false; } for (int i = 0; i < Cp.Length; i++) { var t = Cards[i].T; t.localPosition = Vector3.Lerp(t.localPosition, Cp[i], k); t.localRotation = Quaternion.Slerp(t.localRotation, Cq[i], k); } }
        }
        static Vector3 Pos(BinaryReader r) { return Vector3.ClampMagnitude(new Vector3(r.ReadInt16(), r.ReadInt16(), r.ReadInt16()) / 5000f, 5); }
        static Quaternion Rot(BinaryReader r) { var q = new Quaternion(r.ReadSByte(), r.ReadSByte(), r.ReadSByte(), r.ReadSByte()); float m = Mathf.Sqrt(Quaternion.Dot(q, q)); return m < 1 ? Quaternion.identity : new Quaternion(q.x / m, q.y / m, q.z / m, q.w / m); }
        static int Count(BinaryReader r, int max) { int n = r.ReadByte(); if (n > max) throw new InvalidDataException("too many items"); return n; }
        public void Table(string id, string name, byte[] data)
        {
            if (data.Length > 0 && data[0] == PanelMark) { PanelGot(id, name, data); return; } if (data.Length > 0 && data[0] == PartyGame.Mark) { Party(id, name, data); return; } if (!Mirrors) return; if (data.Length == 0) { Drop(id); return; } var r = new BinaryReader(new MemoryStream(data)); int seat = r.ReadSByte(); if (seat < -1 || seat >= Seats) return; long bet = Math.Max(0, r.ReadInt64()); bool over = r.ReadBoolean(); long net = r.ReadInt64();
            int n = Count(r, 24); var card = new int[n]; var cp = new Vector3[n]; var cq = new Quaternion[n]; var cs = new float[n]; for (int i = 0; i < n; i++) { card[i] = r.ReadByte(); if (card[i] > 51 && card[i] != 255) return; cp[i] = Pos(r); cq[i] = Rot(r); cs[i] = Mathf.Clamp(r.ReadByte() / 50f, .3f, 2); }
            int m = Count(r, 28); var hp = new Vector3[m]; var ha = new long[m]; for (int i = 0; i < m; i++) { hp[i] = Pos(r); ha[i] = Math.Max(0, r.ReadInt64()); }
            int k = Count(r, 4); var mp = new Vector3[k]; var mq = new Quaternion[k]; for (int i = 0; i < k; i++) { mp[i] = Pos(r); mq[i] = Rot(r); } int c = Count(r, 16); var ints = new int[c]; for (int i = 0; i < c; i++) ints[i] = r.ReadInt32(); var cells = r.ReadBytes((int)(data.Length - r.BaseStream.Position));
            Ghost g; if (!ghosts.TryGetValue(id, out g)) { if (ghosts.Count >= 8) return; ghosts[id] = g = new Ghost { Root = Kit.Node(transform, "other player").transform }; } g.Name = name; g.Bet = bet; g.Over = over; g.Net = net; g.Seen = Time.time; g.Ints = ints; g.Grid = cells; g.Mp = mp; g.Mq = mq;
            if (g.Seat != seat) { g.Seat = seat; LanePlay(seat, g.Root); if (Seats > 1 && seat >= 0) { if (g.Desk == null) { g.Desk = Instantiate(DeskBody.gameObject, transform).transform; g.Desk.gameObject.SetActive(true); } LaneDesk(seat, g.Desk); } }
            while (g.Cards.Count < n) g.Cards.Add(new CardView(g.Root, true)); while (g.Chips.Count < m) g.Chips.Add(new ChipStack(g.Root, Vector3.zero, true));
            for (int i = 0; i < g.Cards.Count; i++) { var v = g.Cards[i]; if (i >= n) { v.Hide(); continue; } bool was = v.T.gameObject.activeSelf && i < g.Cp.Length; v.Show(card[i] == 255 ? 0 : card[i], was ? v.T.localPosition : cp[i], was ? v.T.localRotation : cq[i], cs[i]); }
            for (int i = 0; i < g.Chips.Count; i++) { if (i < m) g.Chips[i].Pos = hp[i]; g.Chips[i].Set(i < m ? ha[i] : 0); } g.Cp = cp; g.Cq = cq; if (watching && lead == g) Follow(g);
        }
        /// <summary>A message about a round played together.</summary>
        protected virtual void Party(string id, string name, byte[] d) { }
        public void Drop(string id) { Ghost g; if (id != null && (!C.IsHere(id) || !C.Inside)) DropView(id); if (!ghosts.TryGetValue(id, out g)) return; ghosts.Remove(id); foreach (var c in g.Chips) c.Set(0); if (g.Root != null) Destroy(g.Root.gameObject); if (g.Desk != null) Destroy(g.Desk.gameObject); if (lead == g) lead = null; }
        bool HasView(Ghost g) { foreach (var v in views.Values) if (v.Seat == g.Seat && v.Root != null) return true; return false; } // the full panel replaces the bare one
        void Follow(Ghost g)
        {
            Who = g.Name; if (g.Ints.Length > 0) Unpack(g.Ints); if (Board != null) Board.Read(g.Grid); if (Seats > 1) return; string s = g.Over ? g.Name + (g.Net > 0 ? " won " + Kit.N(g.Net) : g.Net < 0 ? " lost " + Kit.N(-g.Net) : " got the bet back") : g.Name + " is playing" + (g.Bet > 0 ? "\nBet " + Kit.N(g.Bet) : ""); if (s != watchText && !Showing) { watchText = s; Say(s); }
        }
        /// <summary>Shows a finished result from someone else: a spin, a race, a drop.</summary>
        public void Event(string id, string name, int[] d, Color a, Color b)
        {
            if (!Blocks) { WhoA = a; WhoB = b; Remote(d); return; } if (waiting.Count >= 3) waiting.RemoveAt(0); waiting.Add(new Result { Id = id, Name = name, D = d, A = a, B = b, At = Time.time }); Next();
        }
        class Result { public string Id, Name; public int[] D; public Color A, B; public float At; }
        readonly List<Result> waiting = new List<Result>();
        /// <summary>Plays the next waiting result. Results wait their turn, so a quick player or a full table does not get skipped.</summary>
        void Next()
        {
            while (waiting.Count > 0 && Time.time - waiting[0].At > 15) waiting.RemoveAt(0); if (waiting.Count == 0 || Busy || Showing) return; if (Seats == 1 && (!Free || Time.time - touched < 3)) { waiting.Clear(); return; } // your own turn on a one-player machine
            var e = waiting[0]; waiting.RemoveAt(0); Ghost g; if (Seats == 1 && watching && lead != null && (!ghosts.TryGetValue(e.Id, out g) || g != lead)) return; Who = e.Name; WhoA = e.A; WhoB = e.B; replaying = true; Remote(e.D);
        }
        /// <summary>Your own turn starts now, so cut short whatever was being shown.</summary>
        protected void Mine() { if (!Showing || Busy) return; StopAllCoroutines(); Quiet(); replaying = false; }
        protected virtual bool Blocks { get { return true; } }

        /// <summary>You are about to play, so stop showing someone else's turn on this machine.</summary>
        protected void Touch() { touched = pressedAt = Time.time; if (replaying && Free) { replaying = false; StopAllCoroutines(); Quiet(); Idle(); } replaying = false; if (watching) { watching = false; watchText = null; Idle(); } }
        public void Frame()
        {
            if (waiting.Count > 0) Next(); if (!Free) touched = Time.time; if (IsNear) FitBet(); if (easing) Ease(1 - Mathf.Exp(-Time.deltaTime * 9)); if (ghosts.Count == 0 && !watching) return; stale.Clear(); foreach (var e in ghosts) if (Time.time - e.Value.Seen > 8) stale.Add(e.Key); foreach (var id in stale) Drop(id);
            if (lead == null) foreach (var g in ghosts.Values) { lead = g; watchText = null; break; } bool w = lead != null && Free && (Time.time - touched > 5 || Locked);
            if (w != watching) { watching = w; watchText = null; Idle(); if (w) { foreach (var c in OwnCards) c.Hide(); Follow(lead); } }
            float k = 1 - Mathf.Exp(-Time.deltaTime * 14); foreach (var g in ghosts.Values) { bool show = Seats > 1 ? g.Seat != Seat || Seat < 0 : watching && g == lead; if (g.Root.gameObject.activeSelf != show) g.Root.gameObject.SetActive(show); if (g.Desk != null) { bool bare = show && !HasView(g); if (g.Desk.gameObject.activeSelf != bare) g.Desk.gameObject.SetActive(bare); } if (show) g.Move(k); }
            if (!watching) return; for (int i = 0; i < Movers.Count && i < lead.Mp.Length; i++) { var t = Movers[i]; var h = t.GetComponent<Grab>(); if (h != null) { if (h.Held) continue; h.Body.isKinematic = true; } t.localPosition = Vector3.Lerp(t.localPosition, lead.Mp[i], k); t.localRotation = Quaternion.Slerp(t.localRotation, lead.Mq[i], k); } WatchFrame();
        }
        void Gone() { if (panelSent != null) C.ShareTable(Id, new[] { PanelMark }); if (sent != null) C.ShareTable(Id, Nothing); DropViews(); pressedAt = -99; panelSent = null; waiting.Clear(); touched = -99; sent = null; replaying = watching = false; Seat = -1; stale.Clear(); stale.AddRange(ghosts.Keys); foreach (var id in stale) Drop(id); if (Seats > 1) Arrange(false); }
    }
}
