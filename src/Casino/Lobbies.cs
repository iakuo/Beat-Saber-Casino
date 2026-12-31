using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace BeatGamesCasino
{
    /// <summary>The open casino lobbies right now, and what you can do with them. Filled and carried out by the plugin.</summary>
    public class LobbyList
    {
        public class Row { public ulong Id; public string Name; public int Players, Max; public bool Here; }
        public readonly List<Row> Rows = new List<Row>(); public string Status = ""; public bool Loaded; public Action<ulong> Join; public Action Create;
        /// <summary>Last time someone stood in front of the board. The list is only refreshed then.</summary>
        public float Looked = -99; public bool Now;
        /// <summary>Asks the lobby to play maps, and answers such a call. Null without Multiplayer+.</summary>
        public Action CallMaps; public Action<string> JoinMaps; public string MapStatus = "";
    }

    /// <summary>Server browser: pick a casino lobby, open your own, or call everyone to play maps.</summary>
    public class LobbyBoard : MonoBehaviour
    {
        const int N = 6; readonly TextMeshPro[] names = new TextMeshPro[N], count = new TextMeshPro[N]; readonly Btn[] join = new Btn[N]; readonly ulong[] ids = new ulong[N]; Btn older, newer, make, fresh, maps; TextMeshPro foot; int page; float next; bool land;
        /// <summary>land: the one in Monke Land, which only lists Monke Land.</summary>
        public static void Make(Transform hall, Vector3 pos, float yaw, bool land = false)
        {
            var g = Kit.Node(hall, "lobby browser", pos, Quaternion.Euler(0, yaw, 0)); var q = g.AddComponent<LobbyBoard>(); q.land = land; var t = g.transform; var b = new MB(); b.Sign(new Vector3(0, 1.45f, .08f), 1.5f, 1.52f, Mat.Hex(0x3fe0ff)); foreach (int s in new[] { -1, 1 }) { b.K = Mat.Gold; b.Rod(new Vector3(s * .5f, .02f, .12f), new Vector3(s * .5f, .8f, .12f), .024f, 12); b.Round(new Vector3(s * .5f, 0, .12f), 18, 1, 1, 0, 360, 0, new Vector2(.15f, 0), new Vector2(.14f, .02f), new Vector2(.05f, .045f), new Vector2(.024f, .1f)); }
            b.K = Mat.Gold; b.Box(0, 1.99f, .073f, 1.3f, .008f, .008f, .002f); b.Go(t, "board"); Kit.Text(t, land ? "MONKE LAND SERVERS" : "CASINO LOBBIES", new Vector3(0, 2.08f, .07f), .075f, Mat.GoldC, 1.3f);
            for (int i = 0; i < N; i++) { int k = i; float y = 1.88f - i * .118f; q.names[i] = Kit.Text(t, "", new Vector3(-.28f, y, .07f), .042f, Color.white, .78f, TextAlignmentOptions.Left); q.count[i] = Kit.Text(t, "", new Vector3(.27f, y, .07f), .042f, Mat.GoldC, .24f); q.join[i] = Btn.Make(t, "JOIN", new Vector3(.54f, y, .065f), .26f, .092f, Mat.Hex(0x19c37d), () => { var l = Casino.I.Lobbies; if (l.Join != null && q.ids[k] != 0) l.Join(q.ids[k]); q.next = 0; }, .036f); }
            Color grey = Mat.Hex(0x3a3f66); q.older = Btn.Make(t, "<", new Vector3(-.62f, 1.13f, .065f), .1f, .09f, grey, () => { q.page--; q.next = 0; }, .04f); q.newer = Btn.Make(t, ">", new Vector3(-.5f, 1.13f, .065f), .1f, .09f, grey, () => { q.page++; q.next = 0; }, .04f); q.fresh = Btn.Make(t, "REFRESH", new Vector3(-.2f, 1.13f, .065f), .4f, .09f, grey, () => { Casino.I.Lobbies.Now = true; q.next = 0; }, .036f); q.make = Btn.Make(t, "OPEN MY OWN", new Vector3(.35f, 1.13f, .065f), .62f, .09f, Mat.Hex(0x2a80e0), () => { var l = Casino.I.Lobbies; if (l.Create != null) l.Create(); q.next = 0; }, .036f);
            q.maps = Btn.Make(t, land ? "BACK TO THE CASINO" : "PLAY MAPS TOGETHER", new Vector3(0, .99f, .065f), 1.3f, .11f, Mat.Hex(0xb050ff), () => { if (land) { Casino.I.Go(-1); return; } var l = Casino.I.Lobbies; if (l.CallMaps != null) l.CallMaps(); q.next = 0; }, .045f); q.foot = Kit.Text(t, "", new Vector3(0, .84f, .07f), .027f, Mat.Hex(0xc4cdee), 1.36f); Kit.Solidify(t, new Vector3(0, 1.1f, .1f), new Vector3(1.5f, 2.2f, .12f)); Kit.Pool(t, new Vector3(0, .012f, .1f), 1.6f, .8f, Kit.Shadow, new Color(0, 0, 0, .7f));
        }
        void OnEnable() { next = 0; }
        void Update()
        {
            var c = Casino.I; if (c == null || Time.unscaledTime < next) return; next = Time.unscaledTime + .5f; var l = c.Lobbies; var o = c.Set; bool on = o.Multiplayer && o.OpenLobby; if (c.Inside && c.HeadLocal(transform).sqrMagnitude < 16) l.Looked = Time.unscaledTime;
            int pages = Mathf.Max(1, (l.Rows.Count + N - 1) / N); page = Mathf.Clamp(page, 0, pages - 1); older.On = page > 0; newer.On = page < pages - 1; fresh.On = make.On = on && l.Create != null; maps.On = land || l.CallMaps != null && on;
            for (int i = 0; i < N; i++) { int k = page * N + i; bool any = on && k < l.Rows.Count; if (join[i].gameObject.activeSelf != any) join[i].gameObject.SetActive(any); if (!any) { ids[i] = 0; Put(names[i], i == 0 ? !on ? "Turn on the open lobby to see others" : l.Loaded ? land ? "No servers yet. Open your own!" : "No open lobbies yet. Open your own!" : land ? "Looking for servers..." : "Looking for lobbies..." : ""); Put(count[i], ""); continue; } var r = l.Rows[k]; ids[i] = r.Id; Put(names[i], r.Name); Put(count[i], r.Players + " / " + r.Max); names[i].color = r.Here ? Mat.GoldC : Color.white; bool full = r.Players >= r.Max; join[i].Text = r.Here ? "HERE" : full ? "FULL" : "JOIN"; join[i].On = !r.Here && !full && l.Join != null; }
            if (land) Put(foot, l.Status != "" ? l.Status : "Only Monke Land is listed here. Up to 10 monkes a server"); else Put(foot, l.MapStatus != "" ? l.MapStatus : l.CallMaps == null ? "Playing maps together needs the Multiplayer+ mod" : l.Status != "" ? l.Status : "Up to 10 players a lobby. Maps played together pay 5% more");
        }
        static void Put(TextMeshPro t, string s) { if (t.text != s) t.text = s; }
    }

    /// <summary>Somebody in the lobby wants to play maps. Floats beside you with a yes and a no, and goes away by itself.</summary>
    public class MapCall : MonoBehaviour
    {
        TextMeshPro text; Btn yes; string code = "", from = ""; float until; public string Refused = "";
        public static MapCall Make(Transform hall)
        {
            var g = Kit.Node(hall, "map call"); var q = g.AddComponent<MapCall>(); var b = new MB(); b.Sign(Vector3.zero, .72f, .36f, Mat.Hex(0xb050ff)); b.Go(g.transform, "card"); q.text = Kit.Text(g.transform, "", new Vector3(0, .055f, -.008f), .034f, Color.white, .64f);
            q.yes = Btn.Make(g.transform, "JOIN", new Vector3(-.15f, -.1f, -.012f), .3f, .09f, Mat.Hex(0x19c37d), () => { var l = Casino.I.Lobbies; string k = q.code; q.Close(); if (l.JoinMaps != null && k != "") l.JoinMaps(k); }, .038f); Btn.Make(g.transform, "NOT NOW", new Vector3(.17f, -.1f, -.012f), .26f, .09f, Mat.Hex(0x3a3f66), () => { q.Refused = q.from; q.Close(); }, .032f); g.SetActive(false); return q;
        }
        /// <summary>code is empty while the room is still being made.</summary>
        public void Show(string id, string who, string room)
        {
            if (Refused == id) return; bool was = gameObject.activeSelf; if (was && from != id) return; from = id; code = room; until = Time.time + 25; bool can = Casino.I.Lobbies.JoinMaps != null; yes.On = can && room != ""; text.text = "<color=#ffc04a>" + who + "</color> wants to play maps!\n<size=75%>" + (!can ? "You need the Multiplayer+ mod to join" : room == "" ? "Setting up a room..." : "Multiplayer+ room, 5% more Bloqs") + "</size>"; if (was) return;
            var h = Casino.I.Host.Head; Vector3 f = Vector3.ProjectOnPlane(h.forward, Vector3.up).normalized; if (f.sqrMagnitude < .5f) f = Vector3.forward; f = Casino.I.Room(Quaternion.Euler(0, -32, 0) * f, 1.05f, new Vector3(.4f, .22f, .04f)); transform.position = h.position + f * 1.05f + Vector3.down * (.12f * f.magnitude); transform.localScale = Vector3.one * f.magnitude; transform.rotation = Quaternion.LookRotation(f); gameObject.SetActive(true); Casino.I.Sfx.Play("plinko_mid", transform.position, .7f);
        }
        public void Close() { gameObject.SetActive(false); }
        void Update() { if (Time.time > until || !Casino.I.Inside) Close(); }
    }

    public partial class Casino
    {
        public readonly LobbyList Lobbies = new LobbyList(); MapCall call;
        /// <summary>A call to play maps from someone here. A null room takes it back.</summary>
        public void MapsCalled(string id, string name, string room) { if (!Inside || Moving || !Ready) return; if (call == null) call = MapCall.Make(Hall); if (room == null) { call.Close(); call.Refused = ""; return; } string n = (name ?? "Someone").Replace("<", "").Replace(">", ""); call.Show(id, n.Length > 24 ? n.Substring(0, 24) : n, room); }

        // ---- the sounds of other people playing, further away
        static readonly string[] Away = { "floor1", "floor2", "floor3", "slot_stop1", "slot_stop3", "slot_win", "slot_lever", "chip2", "stack", "shuffle", "coin1", "coin3", "card2", "slot_coins", "ball_drop" }; float nextAway;
        void RoomTone()
        {
            if (Moving || Below || Time.time < nextAway || Stations.Count < 20) return; nextAway = Time.time + UnityEngine.Random.Range(2.2f, 6.5f); string n = Away[UnityEngine.Random.Range(0, Away.Length)]; bool machine = n.StartsWith("floor") || n.StartsWith("slot") || n.StartsWith("coin");
            for (int k = 0; k < 6; k++) { var s = Stations[UnityEngine.Random.Range(0, Stations.Count)]; if (machine != (s is SlotCabinet || s is ScreenGame)) continue; Vector3 at = s.transform.position + Vector3.up * 1.2f; float d = Vector3.Distance(at, Host.Head.position); if (d < 5 || d > 18) continue; Sfx.Far(n, at, Mathf.Lerp(.55f, .3f, (d - 5) / 13)); return; }
        }

        // ---- the bomb that goes with resetting everyone
        /// <summary>A bomb drops into the hall and goes up in a mushroom cloud. The light swells and fades softly, nothing flashes and the view never shakes.</summary>
        IEnumerator Nuke()
        {
            Vector3 me = HeadLocal(Hall), at = new Vector3(0, 0, 13.6f); foreach (var p in new[] { new Vector3(0, 0, 13.6f), new Vector3(0, 0, 23.6f), new Vector3(0, 0, 8.6f) }) { at = p; if (new Vector2(p.x - me.x, p.z - me.z).magnitude > 4.5f) break; }
            Vector3 ear = Host.Head.position + (Hall.TransformPoint(at + Vector3.up * 2) - Host.Head.position).normalized * 2.5f; var b = new MB { K = new Mat(Mat.Hex(0x14141c), .9f, .4f) }; b.Round(Vector3.zero, 24, 1, 1, 0, 360, 0, new Vector2(0, -.62f), new Vector2(.2f, -.5f), new Vector2(.3f, -.15f), new Vector2(.27f, .2f), new Vector2(.12f, .52f), new Vector2(.08f, .7f)); b.K = Mat.Neon(Mat.Red); b.Round(Vector3.zero, 24, 1, 1, 0, 360, .008f, new Vector2(.294f, -.05f), new Vector2(.294f, .02f)); b.K = Mat.Gold; for (int i = 0; i < 4; i++) { b.At(0, .62f, 0, 0, i * 90); b.Box(.17f, 0, 0, .26f, .3f, .025f, .008f); } b.Origin();
            var shell = b.Go(Hall, "reset bomb"); var made = nuke = new List<GameObject> { shell }; Sfx.Play("bomb_fall", ear, .7f); for (float t = 0; t < 1.5f; t += Time.deltaTime) { float k = t / 1.5f; shell.transform.localPosition = at + Vector3.up * Mathf.Lerp(5.6f, .5f, k * k); shell.transform.localRotation = Quaternion.Euler(0, t * 90, 0); yield return null; } shell.SetActive(false);
            Sfx.Play("nuke", ear, 1); Host.Buzz(0, 1, .6f); Host.Buzz(1, 1, .6f); for (int i = 0; i < 3; i++) Burst(Hall.TransformPoint(at + new Vector3((i - 1) * .7f, 1 + i % 2, 0)), 1, Mat.Hex(0xff8a30), Mat.GoldC);
            var puff = new MB { K = new Mat(Color.white, .05f) }.Sphere(Vector3.zero, 1, 14).Build("puff"); var bits = new List<Renderer>(); var home = new List<Vector4>(); var r = new System.Random(5); Action<float, float, float, float> add = (x, y, z, s) => { var g = Kit.Go(Hall, "cloud", puff, Kit.Solid); made.Add(g); bits.Add(g.GetComponent<Renderer>()); home.Add(new Vector4(x, y, z, s)); };
            Func<float> n = () => (float)r.NextDouble() - .5f;
            for (int i = 0; i < 9; i++) add(n() * .4f, .3f + i * .34f, n() * .4f, .78f - .035f * i + n() * .1f); foreach (var c in new[] { new Vector4(2.35f, 3.3f, 16, .72f), new Vector4(1.55f, 3.75f, 11, .95f), new Vector4(.75f, 3.95f, 6, 1f), new Vector4(1.5f, 2.95f, 10, .5f) }) for (int i = 0; i < c.z; i++) { float a = (i + n() * .5f) * Mathf.PI * 2 / c.z; add(Mathf.Sin(a) * c.x, c.y + n() * .25f, Mathf.Cos(a) * c.x, c.w * (1 + n() * .3f)); } for (int i = 0; i < 14; i++) { float a = (i + n() * .4f) * Mathf.PI / 7; add(Mathf.Sin(a) * 1.5f, .2f, Mathf.Cos(a) * 1.5f, .55f + n() * .2f); }
            var pts = new List<Vector3>(); for (int i = 0; i < 64; i++) { float a = i * Mathf.PI / 32; pts.Add(new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a))); } var wave = new MB { K = Mat.Neon(Mat.Hex(0xffb060)) }.Tube(pts, .012f, true, 6).Go(Hall, "shock wave"); made.Add(wave); const float T = 8; for (float t = 0; t < T; t += Time.deltaTime)
            {
                Lights.Boost(Mat.Hex(0xffa050), 2.4f * Mathf.Clamp01(t / .3f) * Mathf.Exp(-Mathf.Max(0, t - .3f) * 1.1f)); float w = t * 9; wave.SetActive(w < 13); wave.transform.localPosition = at + Vector3.up * .12f; wave.transform.localScale = new Vector3(w, 1 + w * .4f, w);
                for (int i = 0; i < bits.Count; i++) { var h = home[i]; bool cap = h.y > 2.8f, skirt = h.y < .25f; float grow = Kit.Ease(Mathf.Clamp01((t - (skirt ? .05f : h.y * .16f)) / 1.1f)), gone = Kit.Ease(Mathf.Clamp01((t - 5 - i % 5 * .3f) / 1.7f)), roll = cap ? 1 + .05f * t : skirt ? 1 + .55f * t : 1; var x = bits[i].transform; x.localPosition = at + new Vector3(h.x * roll, Mathf.Lerp(.3f, h.y, grow) + (cap ? .05f * t : 0), h.z * roll); x.localScale = Vector3.one * Mathf.Max(.001f, h.w * grow * (1 - gone) * (1 + .05f * Mathf.Sin(t * 1.7f + i))); float heat = Mathf.Exp(-t * (skirt ? .55f : .24f)) * (.72f + .28f * Mathf.Sin(i * 2.4f + t * 1.3f)); Kit.Tint(bits[i], Color.Lerp(Mat.Hex(0x3c343c), Color.Lerp(Mat.Hex(0xff4a18), Mat.Hex(0xffc060), heat), heat), heat * .85f); } yield return null;
            }
            bomb = null; ClearNuke(); Destroy(puff);
        }
        List<GameObject> nuke; Coroutine bomb; void ClearNuke() { if (bomb != null) { StopCoroutine(bomb); bomb = null; } Lights.Boost(Color.white, 0); if (nuke == null) return; foreach (var g in nuke) if (g != null) Destroy(g); nuke = null; }
    }
}
