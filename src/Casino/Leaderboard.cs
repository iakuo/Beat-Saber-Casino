using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace BeatGamesCasino
{
    /// <summary>Who in the lobby has the most Notes. Not a Station, so table numbering between players stays the same.</summary>
    public class Leaderboard : MonoBehaviour
    {
        const int Rows = 8; readonly TextMeshPro[] names = new TextMeshPro[Rows], notes = new TextMeshPro[Rows]; TextMeshPro foot; readonly Btn[] mute = new Btn[Rows]; readonly string[] ids = new string[Rows]; Btn join; GameObject body; bool company; float next; Transform crown; readonly List<Casino.Score> list = new List<Casino.Score>();
        static readonly Color[] Medals = { Mat.Hex(0xffc94d), Mat.Hex(0xd5dcea), Mat.Hex(0xe39a62) };

        /// <param name="company">Only show while someone else is on it.</param>
        public static Leaderboard Make(Transform parent, Vector3 pos, float yaw, bool company)
        {
            var g = Kit.Node(parent, "leaderboard", pos, Quaternion.Euler(0, yaw, 0)); var q = g.AddComponent<Leaderboard>(); q.company = company; q.body = Kit.Node(g.transform, "body"); var t = q.body.transform;
            var b = new MB(); b.Sign(new Vector3(0, 1.5f, .08f), 1.3f, 1.42f, Color.Lerp(Mat.Red, Mat.Blue, .5f)); foreach (int s in new[] { -1, 1 }) { b.K = Mat.Gold; b.Rod(new Vector3(s * .45f, .02f, .12f), new Vector3(s * .45f, .85f, .12f), .024f, 12); b.Round(new Vector3(s * .45f, 0, .12f), 18, 1, 1, 0, 360, 0, new Vector2(.15f, 0), new Vector2(.14f, .02f), new Vector2(.05f, .045f), new Vector2(.024f, .1f)); }
            b.K = Mat.Gold; b.Box(0, 2.0f, .073f, 1.14f, .008f, .008f, .002f); b.Go(t, "board"); Kit.Text(t, "MOST BLOQS", new Vector3(0, 2.1f, .07f), .075f, Mat.GoldC, 1.15f);
            for (int i = 0; i < Rows; i++) { float y = 1.9f - i * .125f; q.names[i] = Kit.Text(t, "", new Vector3(-.2f, y, .07f), .045f, Color.white, .76f, TextAlignmentOptions.Left); q.notes[i] = Kit.Text(t, "", new Vector3(.39f, y, .07f), .045f, Color.white, .38f, TextAlignmentOptions.Right); if (!company) { int k = i; q.mute[i] = Btn.Make(t, "MUTE", new Vector3(.76f, y, .07f), .19f, .085f, Mat.Hex(0x3a3f66), () => { var id = q.ids[k]; if (id == null) return; if (!Casino.I.Muted.Remove(id)) Casino.I.Muted.Add(id); q.next = 0; }, .03f); q.mute[i].gameObject.SetActive(false); } }
            q.foot = Kit.Text(t, "", new Vector3(0, .88f, .07f), .026f, Mat.Hex(0xa8b4e0), 1.15f); if (!company) { q.join = Btn.Make(t, "JOIN OPEN LOBBY", new Vector3(0, .7f, .06f), .72f, .1f, Mat.Hex(0x19c37d), () => { var o = Casino.I.Set; o.OpenLobby = !o.OpenLobby; q.next = 0; }, .036f); Kit.Solidify(g.transform, new Vector3(0, 1.1f, .1f), new Vector3(1.3f, 2.2f, .12f)); Kit.Pool(t, new Vector3(0, .012f, .1f), 1.4f, .8f, Kit.Shadow, new Color(0, 0, 0, .7f)); } q.body.SetActive(!company); return q;
        }
        void OnEnable() { next = 0; }
        void Update()
        {
            if (Time.unscaledTime < next || Casino.I == null) return; next = Time.unscaledTime + .5f; list.Clear(); Casino.I.Scores(list); bool others = list.Count > 1; if (company && body.activeSelf != others) body.SetActive(others); if (company && !others) return;
            list.Sort((a, b) => a.Notes != b.Notes ? b.Notes.CompareTo(a.Notes) : a.Me != b.Me ? (a.Me ? -1 : 1) : string.CompareOrdinal(a.Name, b.Name)); int me = list.FindIndex(s => s.Me);
            string top0 = Casino.I.Leader; for (int i = 0; i < Rows; i++)
            {
                int k = i == Rows - 1 && me >= Rows ? me : i; if (mute[i] != null) { string id = k < list.Count && !list[k].Me && Casino.I.Set.Voice ? list[k].Id : null; ids[i] = id; if (mute[i].gameObject.activeSelf != (id != null)) mute[i].gameObject.SetActive(id != null); if (id != null) { string m = Casino.I.Muted.Contains(id) ? "UNMUTE" : "MUTE"; if (mute[i].Label.text != m) mute[i].Text = m; } }
                if (k >= list.Count) { Put(names[i], ""); Put(notes[i], ""); continue; } // you always get a line, even far down
                var s = list[k]; Color c = k < 3 ? Medals[k] : s.Me ? Color.white : Mat.Hex(0xa8b4e0); names[i].color = notes[i].color = c; Put(names[i], (k + 1) + ".  " + (s.Me ? k == 0 && top0 == "me" ? "YOU, with the crown" : "YOU" : s.Name)); Put(notes[i], Kit.N(s.Notes));
            }
            string top = Casino.I.Leader; if (crown == null && top != null) { crown = Crown.Make(body.transform, CrownKind.Red); crown.localPosition = new Vector3(-.72f, 1.85f, .02f); crown.localRotation = Quaternion.Euler(-12, 0, 8); } if (crown != null) crown.gameObject.SetActive(top != null);
            if (company) { Put(foot, "Everyone in your lobby with the same version of the mod"); return; } var o = Casino.I.Set; string s1 = Casino.I.Net != null ? Casino.I.Net.Lobby : ""; join.Text = o.OpenLobby ? "LEAVE OPEN LOBBY" : "JOIN OPEN LOBBY";
            Put(foot, o.OpenLobby ? !o.Multiplayer ? "Turn on \"See other players\" to join" : string.IsNullOrEmpty(s1) ? "Joining..." : s1 : "Open lobby: anyone with the mod can join.\nThey see your Steam name, avatar and Bloqs");
        }
        static void Put(TextMeshPro t, string s) { if (t.text != s) t.text = s; }
    }
}
