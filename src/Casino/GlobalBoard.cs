using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace BeatGamesCasino
{
    /// <summary>What the global leaderboard says right now. Filled by the plugin.</summary>
    public class GlobalScores { public class Row { public string Id, Name; public System.Numerics.BigInteger Bloqs; } public readonly List<Row> Top = new List<Row>(); public int Players, MyRank; public string MyId, Status = ""; public bool Open; }

    /// <summary>The richest players anywhere who chose to be listed.</summary>
    public class GlobalBoard : MonoBehaviour
    {
        const int Rows = 10; readonly TextMeshPro[] names = new TextMeshPro[Rows], bloqs = new TextMeshPro[Rows]; TextMeshPro foot; Btn join; float next;
        static readonly int[] Tones = { 0xffc94d, 0xd5dcea, 0xe39a62 };
        public static void Make(Transform hall, Vector3 pos, float yaw)
        {
            var g = Kit.Node(hall, "global leaderboard", pos, Quaternion.Euler(0, yaw, 0)); var q = g.AddComponent<GlobalBoard>(); var t = g.transform; var b = new MB(); b.Sign(new Vector3(0, 1.5f, .08f), 1.3f, 1.42f, Mat.GoldC); foreach (int s in new[] { -1, 1 }) { b.K = Mat.Gold; b.Rod(new Vector3(s * .45f, .02f, .12f), new Vector3(s * .45f, .85f, .12f), .024f, 12); b.Round(new Vector3(s * .45f, 0, .12f), 18, 1, 1, 0, 360, 0, new Vector2(.15f, 0), new Vector2(.14f, .02f), new Vector2(.05f, .045f), new Vector2(.024f, .1f)); }
            b.K = Mat.Gold; b.Box(0, 2.0f, .073f, 1.14f, .008f, .008f, .002f); b.Go(t, "board"); Kit.Text(t, "RICHEST IN THE WORLD", new Vector3(0, 2.1f, .07f), .07f, Mat.GoldC, 1.15f);
            for (int i = 0; i < Rows; i++) { float y = 1.915f - i * .098f; q.names[i] = Kit.Text(t, "", new Vector3(-.17f, y, .07f), .04f, Color.white, .7f, TextAlignmentOptions.Left); q.bloqs[i] = Kit.Text(t, "", new Vector3(.38f, y, .07f), .04f, Color.white, .4f, TextAlignmentOptions.Right); if (i < 3) { var c = Crown.Make(t, CrownKind.Gold + i); c.localPosition = new Vector3(-.575f, y - .02f, .055f); c.localScale = Vector3.one * .34f; c.localRotation = Quaternion.Euler(-14, 0, 0); } }
            q.foot = Kit.Text(t, "", new Vector3(0, .87f, .07f), .026f, Mat.Hex(0xa8b4e0), 1.15f); q.join = Btn.Make(t, "JOIN GLOBAL BOARD", new Vector3(0, .7f, .06f), .72f, .1f, Mat.Hex(0x19c37d), () => { var o = Casino.I.Set; o.GlobalBoard = !o.GlobalBoard; q.next = 0; }, .036f); Kit.Solidify(t, new Vector3(0, 1.1f, .1f), new Vector3(1.3f, 2.2f, .12f)); Kit.Pool(t, new Vector3(0, .012f, .1f), 1.4f, .8f, Kit.Shadow, new Color(0, 0, 0, .7f));
        }
        void OnEnable() { next = 0; }
        void Update()
        {
            if (Time.unscaledTime < next || Casino.I == null) return; next = Time.unscaledTime + .5f; var w = Casino.I.World; bool on = Casino.I.Set.GlobalBoard;
            for (int i = 0; i < Rows; i++) { if (i >= w.Top.Count) { Put(names[i], ""); Put(bloqs[i], ""); continue; } var r = w.Top[i]; bool me = on && r.Id == w.MyId; names[i].color = bloqs[i].color = i < 3 ? Mat.Hex(Tones[i]) : me ? Color.white : Mat.Hex(0xa8b4e0); Put(names[i], (i + 1) + ".  " + r.Name + (me ? "  (YOU)" : "")); Put(bloqs[i], Kit.N(r.Bloqs)); }
            join.On = w.Open; Put(join.Label, on ? "LEAVE GLOBAL BOARD" : "JOIN GLOBAL BOARD"); Put(foot, w.Status != "" ? w.Status : on ? w.MyRank > 0 ? "You are #" + Kit.N(w.MyRank) + " of " + Kit.N(w.Players) + "\nOthers can see your Steam name and Bloqs" : "Adding your score..." : "Join to be listed. Others will see your\nSteam name and Bloqs. No server needed.");
        }
        static void Put(TextMeshPro t, string s) { if (t.text != s) t.text = s; }
    }

    public partial class Casino
    {
        public readonly GlobalScores World = new GlobalScores();
        /// <summary>Call after World changes: hands the gold, silver and bronze crowns to the top three.</summary>
        public void WorldChanged() { GlobalTop.Clear(); for (int i = 0; i < World.Top.Count && i < 3; i++) GlobalTop[SteamPrefix + World.Top[i].Id] = i + 1; }
    }
}
