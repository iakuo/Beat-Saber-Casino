using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using TMPro;
using UnityEngine;

namespace BeatGamesCasino
{
    /// <summary>
    /// Other players' control panels. Whoever uses a game sends the words on their panel and which buttons are lit. At a one-player machine everyone else sees
    /// that panel in place of their own and can't press anything until the player is done. At shared tables each player's panel stands at their own seat, for looking only.
    /// </summary>
    public abstract partial class Station
    {
        const byte PanelMark = 100; const int PanelMax = 1300; // the mark is no valid seat, so versions without panels skip the message
        class Face { public TextMeshPro[] T; public Btn[] B; public string[] Text; public Color32[] Ink; public byte[] State; }
        class View { public string Name; public int Seat = -1, Key; public bool Holding, Fresh; public float Seen; public string[] Text; public Color32[] Ink; public byte[] State; public Transform Root; public TextMeshPro[] T; public Renderer[] Cap; public TextMeshPro[] CapText; public TextMeshPro Tag; }
        Face face; readonly Dictionary<string, View> views = new Dictionary<string, View>(); static readonly List<string> goneViews = new List<string>(); string userId; View user; Face kept; float pressedAt = -99, panelAt = -99; byte[] panelSent; static readonly Regex Tags = new Regex(@"<(?!/?color(=#[0-9a-fA-F]{6,8})?>|/?size(=1?\d?\d%)?>)[^>]*>?");
        /// <summary>For things that are nobody's turn, like the bar.</summary>
        protected virtual bool Personal { get { return false; } }
        /// <summary>Someone else is using this one-player machine.</summary>
        public bool Locked { get { return user != null; } }
        public string UserName { get { return user == null ? null : user.Name; } }
        /// <summary>You pressed something here.</summary>
        public void Pressed() { pressedAt = Time.time; }
        bool Using { get { if (Personal) return false; if (Seats > 1) return Seat >= 0 && C.At(this); return Time.time - pressedAt < (C.At(this) ? 8 : 2) || !Free && (C.At(this) || Time.time - pressedAt < 60); } }

        Face Look() { if (face != null) return face; var root = Seats > 1 ? Desk : Ui; var f = new Face { B = root.GetComponentsInChildren<Btn>(true) }; f.T = Array.FindAll(root.GetComponentsInChildren<TextMeshPro>(true), t => t.name != "in use"); f.Text = new string[f.T.Length]; f.Ink = new Color32[f.T.Length]; f.State = new byte[f.B.Length]; return face = f; }
        static byte Bits(Btn b) { return (byte)((b.On ? 1 : 0) | (b.IsLit ? 2 : 0)); }

        // ---- sending
        byte[] PanelBytes()
        {
            var f = Look(); var ms = new MemoryStream(); var w = new BinaryWriter(ms); w.Write(PanelMark); w.Write((sbyte)Seat); w.Write((byte)(Free ? 0 : 1)); w.Write((ushort)C.SeatKey); w.Write((byte)f.B.Length); foreach (var b in f.B) w.Write(Bits(b)); w.Write((byte)f.T.Length);
            for (int pass = 0; pass < 2; pass++) for (int i = 0; i < f.T.Length && i < 255; i++) { var t = f.T[i]; bool first = t == Status || t == BetText || t == Money; if (first != (pass == 0)) continue; string s = t.text ?? ""; if (s.Length > 220) s = s.Substring(0, 220); if (ms.Length + s.Length * 3 + 8 > PanelMax) continue; Color32 c = t.color; w.Write((byte)i); w.Write(c.r); w.Write(c.g); w.Write(c.b); w.Write(c.a); w.Write(s); } // the message, bet and balance go first, in case a wordy panel does not fit
            w.Flush(); return ms.ToArray();
        }
        void SendPanel()
        {
            if (!Using || Locked) { if (panelSent != null) { panelSent = null; C.ShareTable(Id, new[] { PanelMark }); } return; }
            var b = PanelBytes(); bool same = panelSent != null && panelSent.Length == b.Length; for (int i = 0; same && i < b.Length; i++) same = panelSent[i] == b[i]; if (same && Time.time - panelAt < 2) return; panelSent = b; panelAt = Time.time; C.ShareTable(Id, b);
        }

        // ---- receiving
        void PanelGot(string id, string name, byte[] d)
        {
            if (Personal) return; if (d.Length == 1) { DropView(id); return; } var f = Look(); var r = new BinaryReader(new MemoryStream(d)); r.ReadByte(); int seat = r.ReadSByte(); if (seat < -1 || seat >= Seats || Seats > 1 && seat < 0) return; bool hold = r.ReadByte() == 1; int key = r.ReadUInt16(); if (r.ReadByte() != f.B.Length) return; var st = r.ReadBytes(f.B.Length); if (r.ReadByte() != (byte)f.T.Length) return;
            var text = new string[f.T.Length]; var ink = new Color32[f.T.Length]; while (r.BaseStream.Position < d.Length) { int i = r.ReadByte(); var c = new Color32(r.ReadByte(), r.ReadByte(), r.ReadByte(), r.ReadByte()); string s = r.ReadString(); if (i >= text.Length) return; if (s.Length > 220) s = s.Substring(0, 220); text[i] = Tags.Replace(s, ""); ink[i] = c; }
            View v; if (!views.TryGetValue(id, out v)) { if (views.Count >= 8) return; views[id] = v = new View(); } v.Name = name; v.Holding = hold; v.Key = key; v.Seen = Time.time; v.State = st; v.Text = text; v.Ink = ink; v.Fresh = true; if (Seats > 1 && (v.Root == null || v.Seat != seat)) { v.Seat = seat; Stand(v); } v.Seat = seat;
        }
        /// <summary>Builds a copy of the panel at someone's seat. It only looks like one: nothing on it can be touched.</summary>
        void Stand(View v)
        {
            if (v.Root == null)
            {
                v.Root = Kit.Node(transform, "other panel").transform; var body = Instantiate(DeskBody.gameObject, v.Root); body.transform.localPosition = Vector3.zero; body.transform.localRotation = Quaternion.identity; body.transform.localScale = Vector3.one; body.SetActive(true);
                var copy = Instantiate(Desk.gameObject, v.Root); copy.transform.localPosition = Vector3.zero; copy.transform.localRotation = Quaternion.identity; copy.transform.localScale = Vector3.one; v.T = Array.FindAll(copy.GetComponentsInChildren<TextMeshPro>(true), t => t.name != "in use"); var b = copy.GetComponentsInChildren<Btn>(true); v.Cap = Array.ConvertAll(b, x => x.transform.Find("cap").GetComponent<Renderer>()); v.CapText = Array.ConvertAll(b, x => x.Label);
                foreach (var x in b) { x.enabled = false; Destroy(x); } foreach (var x in copy.GetComponentsInChildren<Hit>(true)) { x.Live = false; Destroy(x); } foreach (var x in copy.GetComponentsInChildren<Collider>(true)) { x.enabled = false; Destroy(x); } copy.SetActive(true);
            }
            LaneDesk(v.Seat, v.Root);
        }
        void Paint(View v)
        {
            var f = Look(); if (v.T.Length != f.T.Length || v.Cap.Length != f.B.Length) return; for (int i = 0; i < v.T.Length; i++) if (v.Text[i] != null) { if (v.T[i].text != v.Text[i]) v.T[i].text = v.Text[i]; if (v.T[i].color != (Color)v.Ink[i]) v.T[i].color = v.Ink[i]; } for (int i = 0; i < v.Cap.Length; i++) f.B[i].PaintLike(v.Cap[i], v.CapText[i], (v.State[i] & 1) != 0, (v.State[i] & 2) != 0);
        }
        void DropView(string id) { View v; if (!views.TryGetValue(id, out v)) return; views.Remove(id); if (v.Root != null) Destroy(v.Root.gameObject); if (v == user) Unlock(); }
        void DropViews() { goneViews.Clear(); goneViews.AddRange(views.Keys); foreach (var id in goneViews) DropView(id); }

        /// <summary>Runs after everything else each frame, so what the player's panel says always wins over what this copy of the game would write.</summary>
        public void PanelFrame()
        {
            if (views.Count == 0) { if (user != null) Unlock(); return; } goneViews.Clear(); foreach (var e in views) if (Time.time - e.Value.Seen > 6) goneViews.Add(e.Key); if (goneViews.Count > 0) { var l = goneViews.ToArray(); foreach (var id in l) DropView(id); }
            if (Seats > 1) { foreach (var v in views.Values) { if (v.Root == null) continue; bool show = IsNear && v.Seat != Seat; if (v.Root.gameObject.activeSelf != show) { v.Root.gameObject.SetActive(show); v.Fresh |= show; } if (show && v.Fresh) { v.Fresh = false; Paint(v); } } return; }
            string best = null; View w = null; foreach (var e in views) if (w == null || e.Value.Holding && !w.Holding || e.Value.Holding == w.Holding && e.Value.Key > w.Key) { best = e.Key; w = e.Value; }
            bool mine = !Free || w != null && !w.Holding && Time.time - pressedAt < 8 && user == null && C.SeatKey > w.Key; // your own bet always stays yours; if two people reach for it at once, one of them gets it
            if (w == null || mine) { if (user != null) Unlock(); return; } if (w != user) Lock(best, w); if (IsNear) Wear();
        }
        void Lock(string id, View v)
        {
            var f = Look(); if (kept == null) { kept = f; for (int i = 0; i < f.T.Length; i++) { f.Text[i] = f.T[i].text; f.Ink[i] = f.T[i].color; } for (int i = 0; i < f.B.Length; i++) f.State[i] = Bits(f.B[i]); } user = v; userId = id; pressedAt = -99; Ghost g; if (ghosts.TryGetValue(id, out g) && lead != g) { lead = g; watchText = null; if (watching) Follow(g); }
        }
        void Wear()
        {
            var f = face; for (int i = 0; i < f.B.Length; i++) { f.B[i].On = (user.State[i] & 1) != 0; f.B[i].Lit = (user.State[i] & 2) != 0; }
            for (int i = 0; i < f.T.Length; i++) { string s = user.Text[i]; if (s == null) continue; var t = f.T[i]; if (t == Status) s = "<size=75%><color=#ffc04a>" + user.Name + " is playing</color></size>\n" + s; if (t.text != s) t.text = s; if (t.color != (Color)user.Ink[i]) t.color = user.Ink[i]; }
        }
        void Unlock()
        {
            user = null; userId = null; var f = kept; kept = null; if (f == null) return; for (int i = 0; i < f.T.Length; i++) { f.T[i].text = f.Text[i]; f.T[i].color = f.Ink[i]; } for (int i = 0; i < f.B.Length; i++) { f.B[i].On = (f.State[i] & 1) != 0; f.B[i].Lit = (f.State[i] & 2) != 0; } if (BetText != null) ShowBet(); ShowMoney(); watchText = null; if (Free && !Showing) Idle();
        }
    }
}
