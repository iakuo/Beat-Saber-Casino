using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TMPro;
using UnityEngine;

namespace BeatGamesCasino
{
    /// <summary>
    /// Keeps the chips, dice and notes in the lounge in the same place for everyone. Whoever touched a thing last moves it, and the others follow.
    /// </summary>
    public class Loose : MonoBehaviour
    {
        class Item { public Grab G; public bool Mine, Theirs, Still = true; public float Sent, Seen, Thrown = -99; public Vector3 P, Last; public Quaternion Q; }
        readonly List<Item> items = new List<Item>(), send = new List<Item>(); float next; public float Floaty;
        void FixedUpdate() { if (Time.time > Floaty) return; foreach (var i in items) if (!i.G.Held && !i.G.Body.isKinematic) i.G.Body.AddForce(Vector3.up * 8.6f, ForceMode.Acceleration); }
        public readonly List<Grab> Notes = new List<Grab>();
        public void Add(Grab g) { if (TossMan.IsNote(g)) Notes.Add(g); items.Add(new Item { G = g, Last = g.transform.localPosition }); }
        static bool Moving(Item i) { return i.G.Held || !i.G.Body.isKinematic && i.G.Body.velocity.sqrMagnitude > .0004f; }
        void Update()
        {
            float now = Time.time, k = 1 - Mathf.Exp(-Time.deltaTime * 16);
            foreach (var i in items)
            {
                if (i.G.Held) { i.Mine = true; i.Theirs = false; i.Thrown = now; continue; } if (!i.Theirs) continue; if (now - i.Seen > 3) { Free(i); continue; } var t = i.G.transform; i.G.Body.isKinematic = true; t.localPosition = Vector3.Lerp(t.localPosition, i.P, k); t.localRotation = Quaternion.Slerp(t.localRotation, i.Q, k); if (i.Still && (t.localPosition - i.P).sqrMagnitude < 1e-5f) { t.localPosition = i.P; t.localRotation = i.Q; Free(i); }
            }
            if (now < next || !Casino.I.Linked) return; next = now + .08f; send.Clear();
            foreach (var i in items)
            {
                bool move = Moving(i); if (!i.Mine && move && !i.Theirs && items.Any(o => o.Mine && now - o.Thrown < 3 && (o.G.transform.localPosition - i.G.transform.localPosition).sqrMagnitude < 1)) i.Mine = true; // knocked over by something I threw
                if (!i.Mine) continue; bool was = i.Still; i.Still = !move; if (move || !was || now - i.Sent > 6) { send.Add(i); i.Sent = now; }
            }
            if (send.Count == 0) return; var ms = new MemoryStream(); var w = new BinaryWriter(ms); w.Write((byte)send.Count); bool sure = false; foreach (var i in send) { sure |= i.Still; w.Write((byte)items.IndexOf(i)); w.Write(i.Still); Vector3 p = i.G.transform.localPosition; for (int a = 0; a < 3; a++) w.Write((short)Mathf.Clamp(p[a] * 1000, -32767, 32767)); var q = i.G.transform.localRotation; for (int a = 0; a < 4; a++) w.Write((sbyte)Mathf.RoundToInt(q[a] * 127)); } w.Flush(); Casino.I.Net.SendLoose(ms.ToArray(), sure);
        }
        static void Free(Item i) { i.Theirs = false; i.G.Body.isKinematic = false; i.G.Body.velocity = i.G.Body.angularVelocity = Vector3.zero; if (i.Still) i.G.Body.Sleep(); }
        public void Got(byte[] b)
        {
            var r = new BinaryReader(new MemoryStream(b)); int n = r.ReadByte(); for (int k = 0; k < n; k++)
            {
                int id = r.ReadByte(); bool still = r.ReadBoolean(); var p = new Vector3(r.ReadInt16(), r.ReadInt16(), r.ReadInt16()) / 1000f; var q = new Quaternion(r.ReadSByte(), r.ReadSByte(), r.ReadSByte(), r.ReadSByte()); float m = Mathf.Sqrt(Quaternion.Dot(q, q)); if (id >= items.Count || m < 1) continue; var i = items[id]; if (i.G.Held) continue;
                i.Mine = false; i.Theirs = true; i.Still = still; i.Seen = Time.time; i.P = p; i.Q = new Quaternion(q.x / m, q.y / m, q.z / m, q.w / m);
            }
        }
        void OnDisable() { foreach (var i in items) { if (i.Theirs) Free(i); i.Mine = false; } }
    }

    /// <summary>The hoop: counts your own throws and shows the best scores in the lobby.</summary>
    public class TossGoal : MonoBehaviour
    {
        public TextMeshPro Board; float next; readonly List<Casino.Score> list = new List<Casino.Score>();
        void OnTriggerEnter(Collider o) { var r = o.attachedRigidbody; if (r == null || r.isKinematic || r.velocity.y > -.2f || r.GetComponent<Grab>() == null || r.GetComponent<Grab>().Held) return; Casino.I.TossScored(); next = 0; }
        void Update() { if (Time.time < next || Casino.I == null) return; next = Time.time + 1; list.Clear(); Casino.I.TossScores(list); list.Sort((a, b) => b.Notes.CompareTo(a.Notes)); string s = string.Join("\n", list.Take(4).Select(x => (x.Me ? "YOU" : x.Name) + "  " + x.Notes)); if (Board.text != s) Board.text = s; }
    }
}
