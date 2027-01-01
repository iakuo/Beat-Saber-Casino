using System;
using System.Collections;
using System.Collections.Generic;
using BeatGamesCasino.Logic;
using TMPro;
using UnityEngine;

namespace BeatGamesCasino
{
    /// <summary>Things a casino admin can do for one player or everyone in the open lobby.</summary>
    public enum Perk : byte { Gift, HappyHour, Drinks, CoinRain, LowGravity, PartyLights, Take, Reset, Spin }

    /// <summary>Colour choices for the Counters+ counter.</summary>
    public static class NotesColors { public static readonly string[] All = { "Casino gold", "Left hand", "Right hand", "White", "Custom" }; }

    /// <summary>
    /// The menu the pause button opens inside the casino: every setting of the mod for everyone, plus an admin page for admins. Clicking a player while the
    /// admin page is up picks them. Every other game also checks who sent an admin request.
    /// </summary>
    public class PauseMenu : MonoBehaviour
    {
        public const long Most = Logic.Wallet.Biggest; public const string Self = "me"; Casino c; bool admin; string target, targetName; long typed = 10000; bool fresh = true; bool desk; TextMeshPro who, amount, foot; readonly List<Btn> acts = new List<Btn>(); Btn take, all, self, reset; float ready, sureAt = -9, nextShow; Transform body; int page;
        class Page { public Btn Tab; public GameObject Root; public float Y = .235f; } readonly List<Page> pages = new List<Page>(); readonly List<Action> refresh = new List<Action>(); static readonly Color Grey = Mat.Hex(0x3a3f66), Green = Mat.Hex(0x19c37d);
        public bool Open { get { return body.gameObject.activeSelf; } }
        /// <summary>The admin page is up, so players can be clicked.</summary>
        public bool Picking { get { return Open && admin && page == pages.Count - 1; } }

        public static PauseMenu Make(Casino c, bool admin)
        {
            var g = Kit.Node(c.Hall, "pause menu"); var q = g.AddComponent<PauseMenu>(); q.c = c; q.admin = admin; q.desk = c.Host.Mouse; c.Menu = q; var t = q.body = Kit.Node(g.transform, "body").transform; var b = new MB { K = Mat.Black }; b.Box(0, 0, .035f, 1.0f, .88f, .03f, .015f); b.K = Mat.Neon(Mat.GoldC, .9f); foreach (int s in new[] { -1, 1 }) b.Box(s * .492f, 0, .018f, .008f, .82f, .008f, .002f); b.Go(t, "board"); Hit.On(Kit.Node(t, "backing", new Vector3(0, 0, .04f)), Vector3.zero, new Vector3(1, .88f, .02f), _ => { }).Dead = true;
            q.Settings(); if (admin) q.Admin(q.Add("ADMIN")); float w = .94f / q.pages.Count; for (int i = 0; i < q.pages.Count; i++) { int k = i; var pg = q.pages[i]; string n = pg.Root.name; pg.Tab = Btn.Make(t, n, new Vector3(-.47f + w * (i + .5f), .375f), w - .012f, .07f, n == "ADMIN" ? Mat.Hex(0xb8860b) : Mat.Hex(0x5a3fb0), () => q.Turn(k), Mathf.Min(.026f, w * .148f)); }
            q.foot = Kit.Text(t, "", new Vector3(0, -.385f, .012f), .024f, Mat.Hex(0xa8b4e0), .94f); q.Turn(admin ? q.pages.Count - 1 : 0); t.gameObject.SetActive(false); return q;
        }
        Page Add(string name) { var p = new Page { Root = Kit.Node(body, name) }; pages.Add(p); return p; }
        void Turn(int i) { page = i; for (int k = 0; k < pages.Count; k++) { pages[k].Root.SetActive(k == i); pages[k].Tab.Lit = k == i; } Pick(null, null); Refresh(); }
        void Refresh() { nextShow = Time.unscaledTime + .5f; foreach (var r in refresh) r(); }

        // ---- settings
        void Name(Page p, string n) { Kit.Text(p.Root.transform, n, new Vector3(-.24f, p.Y, .012f), .032f, Color.white, .44f, TextAlignmentOptions.Left); }
        void Toggle(Page p, string n, Func<bool> get, Action<bool> set) { Name(p, n); Btn k = null; k = Btn.Make(p.Root.transform, "ON", new Vector3(.25f, p.Y), .42f, .064f, Green, () => { set(!get()); Refresh(); }, .03f); refresh.Add(() => { string s = get() ? "ON" : "OFF"; if (k.Label.text != s) k.Text = s; k.Lit = get(); }); p.Y -= .083f; }
        void Step(Page p, string n, Func<string> get, Action<int> move) { Name(p, n); var t = p.Root.transform; Btn.Make(t, "<", new Vector3(.072f, p.Y), .064f, .064f, Grey, () => { move(-1); Refresh(); }, .034f); Btn.Make(t, ">", new Vector3(.428f, p.Y), .064f, .064f, Grey, () => { move(1); Refresh(); }, .034f); var v = Kit.Text(t, "", new Vector3(.25f, p.Y, .012f), .03f, Mat.GoldC, .27f); refresh.Add(() => { string s = get(); if (v.text != s) v.text = s; }); p.Y -= .083f; }
        /// <summary>One line of text that is cut off with dots when it is too long for the board.</summary>
        static TextMeshPro Line(Transform t, float y, float h, Color col) { var x = Kit.Text(t, "", new Vector3(0, y, .012f), h, col, .9f); x.enableWordWrapping = false; x.overflowMode = TextOverflowModes.Ellipsis; x.rectTransform.sizeDelta = new Vector2(x.rectTransform.sizeDelta.x, h * 1.6f / x.transform.localScale.y); return x; }
        static float Clamp(float v, float by, float lo, float hi) { return Mathf.Clamp(Mathf.Round((v + by) / Mathf.Abs(by)) * Mathf.Abs(by), lo, hi); }
        static string Percent(float v) { return Mathf.RoundToInt(v * 100) + "%"; }
        static string Next(IList<string> l, string now, int d) { if (l == null || l.Count == 0) return now; int i = l.IndexOf(now); return l[i < 0 ? 0 : (i + d + l.Count) % l.Count]; }
        /// <summary>The monke row, only there once the player has found it.</summary>
        void Secret(Page p)
        {
            float y = p.Y; var row = Kit.Node(p.Root.transform, "monke"); var t = row.transform; Kit.Text(t, "Monke mode", new Vector3(-.29f, y, .012f), .03f, Color.white, .34f, TextAlignmentOptions.Left); Btn k = null; k = Btn.Make(t, "ON", new Vector3(-.045f, y), .12f, .064f, Green, () => { bool v = !c.Set.Monke; c.Set.Monke = v; foot.text = v ? c.Host.Mouse ? "Needs VR controllers" : "Push off the floor and walls with your hands. Hold the left stick up to stand" : "Back to walking"; Refresh(); }, .03f); Btn.Make(t, "<", new Vector3(.055f, y), .05f, .064f, Grey, () => { c.Set.MonkeHeight = Clamp(c.Set.MonkeHeight, -.05f, .35f, .9f); Refresh(); }, .034f); Btn.Make(t, ">", new Vector3(.225f, y), .05f, .064f, Grey, () => { c.Set.MonkeHeight = Clamp(c.Set.MonkeHeight, .05f, .35f, .9f); Refresh(); }, .034f); var tallText = Kit.Text(t, "", new Vector3(.14f, y, .012f), .028f, Mat.GoldC, .12f); float sure = -9; Btn.Make(t, "FORGET IT", new Vector3(.36f, y), .19f, .064f, Mat.Hex(0x8a2a3a), () => { if (Time.unscaledTime - sure > 4) { sure = Time.unscaledTime; foot.text = "This hides monke mode until you find all the bananas again. Press once more"; return; } sure = -9; c.ForgetMonke(); foot.text = "What monke?"; Refresh(); }, .026f); refresh.Add(() => { string s = c.Set.Monke ? "ON" : "OFF", cm = Mathf.RoundToInt(c.Set.MonkeHeight * 100) + " cm"; if (k.Label.text != s) k.Text = s; k.Lit = c.Set.Monke; if (tallText.text != cm) tallText.text = cm; }); p.Y -= .083f; refresh.Add(() => { bool f = c.Set.MonkeFound; if (row.activeSelf != f) row.SetActive(f); });
        }
        void Settings()
        {
            var o = c.Set; var p = Add("GENERAL"); Toggle(p, "Walk-in animation", () => o.WalkAnimation, v => o.WalkAnimation = v); Step(p, "Walking speed", () => o.MoveSpeed.ToString("0.0") + " m/s", d => o.MoveSpeed = Clamp(o.MoveSpeed, d * .2f, 1, 4)); Toggle(p, "Auto run", () => o.AutoRun, v => o.AutoRun = v); Toggle(p, "Snap turning", () => o.SnapTurn, v => o.SnapTurn = v); Step(p, "Smooth turning speed", () => o.TurnSpeed.ToString("0") + "\u00b0/s", d => o.TurnSpeed = Clamp(o.TurnSpeed, d * 10, 30, 360)); Toggle(p, "Comfort vignette", () => o.Vignette, v => o.Vignette = v); Secret(p);
            if (desk) { p = Add("DESKTOP"); Toggle(p, "View bobbing", () => o.ViewBobbing, v => o.ViewBobbing = v); Toggle(p, "Crosshair", () => o.Crosshair, v => o.Crosshair = v); Toggle(p, "Show my avatar", () => o.DesktopBody, v => o.DesktopBody = v); { float y = p.Y - .022f; foreach (var s in new[] { "For playing without a headset", "WASD or arrow keys: walk     Shift: run     Mouse: look", "Left click: press, pick up, let go to throw", "Right click or E: dap     Space: saber color", "1 wave   2 clap   3 point   4 cheer   5 dance", "6 floss   7 shrug   8 facepalm   9 bow", "Esc or P: this menu     F8: in and out of the casino" }) { Line(p.Root.transform, y, .028f, s[0] == 'F' ? Mat.GoldC : Color.white).text = s; y -= .045f; } } }
            p = Add("GRAPHICS"); if (!desk) { p.Y += .03f; Toggle(p, "Show my avatar", () => o.HeadsetBody, v => o.HeadsetBody = v); } Toggle(p, "Richer lighting", () => o.RichLight, v => o.RichLight = v); Toggle(p, "Shadows", () => o.Shadows, v => o.Shadows = v); Toggle(p, "Deeper lighting", () => o.DeepLight, v => o.DeepLight = v); Toggle(p, "Volumetric light beams", () => o.LightBeams, v => o.LightBeams = v); Toggle(p, "Fog", () => o.Fog, v => o.Fog = v); Toggle(p, "Beat Saber extras", () => o.BeatSaberExtras, v => o.BeatSaberExtras = v); Toggle(p, "Party item view effects", () => o.PartyView, v => o.PartyView = v);
            p = Add("SOUND"); Step(p, "Casino ambience", () => Percent(o.AmbienceVolume), d => o.AmbienceVolume = Clamp(o.AmbienceVolume, d * .05f, 0, 1)); Step(p, "Casino effects", () => Percent(o.EffectsVolume), d => o.EffectsVolume = Clamp(o.EffectsVolume, d * .05f, 0, 1)); Toggle(p, "Voice chat", () => o.Voice, v => o.Voice = v); Toggle(p, "Mute my microphone", () => o.MicMuted, v => o.MicMuted = v);
            Step(p, "Microphone", () => o.Microphone, d => o.Microphone = Next(c.Mics != null ? c.Mics() : null, o.Microphone, d)); Step(p, "Voice output", () => o.VoiceOutput, d => o.VoiceOutput = Next(c.Outputs != null ? c.Outputs() : null, o.VoiceOutput, d)); Step(p, "Voice volume", () => Percent(o.VoiceVolume), d => o.VoiceVolume = Clamp(o.VoiceVolume, d * .1f, 0, 2));
            p = Add("MUSIC"); Toggle(p, "Play songs from my maps", () => o.Music, v => o.Music = v); Step(p, "Music volume", () => Percent(o.MusicVolume), d => o.MusicVolume = Clamp(o.MusicVolume, d * .05f, 0, 1)); Toggle(p, "Shuffle", () => o.MusicShuffle, v => o.MusicShuffle = v);
            { var t = p.Root.transform; Kit.Text(t, "NOW PLAYING", new Vector3(0, -.045f, .012f), .022f, Mat.Hex(0xa8b4e0), .9f); var song = Line(t, -.095f, .042f, Mat.GoldC); var by = Line(t, -.147f, .028f, Color.white); Btn hold = null; Btn.Make(t, "PREVIOUS", new Vector3(-.3f, -.235f), .27f, .08f, Mat.Hex(0x5a3fb0), () => { c.Music.Previous(); Refresh(); }, .032f); hold = Btn.Make(t, "PAUSE", new Vector3(0, -.235f), .27f, .08f, Grey, () => { c.Music.Pause(); Refresh(); }, .032f); Btn.Make(t, "NEXT", new Vector3(.3f, -.235f), .27f, .08f, Mat.Hex(0x5a3fb0), () => { c.Music.Next(); Refresh(); }, .032f);
                refresh.Add(() => { string s = o.Music ? c.Music.Title : "Music is off", a = o.Music ? c.Music.Artist : ""; if (song.text != s) song.text = s; if (by.text != a) by.text = a; s = c.Music.Paused ? "RESUME" : "PAUSE"; if (hold.Label.text != s) hold.Text = s; }); }
            p = Add("PLAYERS"); Toggle(p, "See other players", () => o.Multiplayer, v => o.Multiplayer = v); Toggle(p, "Open casino lobby", () => o.OpenLobby, v => o.OpenLobby = v); Toggle(p, "Global leaderboard", () => o.GlobalBoard, v => o.GlobalBoard = v); Toggle(p, "Beat Saber avatars", () => o.BeatAvatars, v => o.BeatAvatars = v); Toggle(p, "Discord status", () => o.Discord, v => o.Discord = v); Step(p, "Daily gambling limit", () => Limits.Text(c.Wallet), d => Limits.Choose(c.Wallet, d)); Toggle(p, "Drain spin", () => o.DrainSpin, v => o.DrainSpin = v);
            p = Add("COUNTER"); Step(p, "Color", () => o.CounterColor, d => o.CounterColor = Next(NotesColors.All, o.CounterColor, d)); Step(p, "Custom color", () => "<color=" + o.CounterCustom + ">" + o.CounterCustom + "</color>", d => { Color q; float h = 0, s = 0, v = 0; if (ColorUtility.TryParseHtmlString(o.CounterCustom, out q)) Color.RGBToHSV(q, out h, out s, out v); o.CounterCustom = "#" + ColorUtility.ToHtmlStringRGB(Color.HSVToRGB(Mathf.Repeat((Mathf.Round(h * 24) + d) / 24f, 1), .75f, 1)); o.CounterColor = "Custom"; }); Toggle(p, "Combo and misses", () => o.CounterCombo, v => o.CounterCombo = v); Toggle(p, "Modifiers", () => o.CounterModifiers, v => o.CounterModifiers = v);
        }

        // ---- admin
        void Admin(Page p)
        {
            var t = p.Root.transform; who = Kit.Text(t, "", new Vector3(-.2f, .285f, .012f), .036f, Color.white, .54f, TextAlignmentOptions.Left); self = Btn.Make(t, "ME", new Vector3(.17f, .285f), .13f, .06f, Grey, () => Pick(Self, "yourself"), .026f); all = Btn.Make(t, "EVERYONE", new Vector3(.36f, .285f), .2f, .06f, Grey, () => Pick(null, null), .026f); amount = Kit.Text(t, "", new Vector3(-.255f, .205f, .012f), .05f, Mat.GoldC, .42f);
            string[] keys = { "7", "8", "9", "4", "5", "6", "1", "2", "3", "DEL", "0", "000" }; for (int i = 0; i < 12; i++) { string k = keys[i]; Btn.Make(t, k, new Vector3(-.395f + i % 3 * .14f, .125f - i / 3 * .085f), .125f, .072f, Grey, () => Key(k), .034f); }
            Action<string, float, float, float, Color, Perk> act = (s, x, y, w, col, k) => { var n = Btn.Make(t, s, new Vector3(x, y), w, .075f, col, () => Do(k), w < .3f && s.Length > 8 ? .025f : .032f); acts.Add(n); if (k == Perk.Take) take = n; }; act("GIVE", -.36f, -.235f, .195f, Green, Perk.Gift); act("TAKE", -.15f, -.235f, .195f, Mat.Hex(0xd83a50), Perk.Take);
            act("HAPPY HOUR", .24f, .19f, .44f, Mat.Hex(0xe0a020), Perk.HappyHour); act("FREE DRINKS", .24f, .1f, .44f, Mat.Hex(0x2a9ad8), Perk.Drinks); act("COIN RAIN", .24f, .01f, .44f, Mat.Hex(0xe68214), Perk.CoinRain); act("LOW GRAVITY", .24f, -.08f, .44f, Mat.Hex(0xa050ff), Perk.LowGravity); act("PARTY LIGHTS", .125f, -.17f, .21f, Mat.Hex(0xd83a90), Perk.PartyLights); act("SPIN", .355f, -.17f, .21f, Mat.Hex(0x19a5a5), Perk.Spin);
            reset = Btn.Make(t, "RESET BLOQS", new Vector3(.24f, -.26f), .44f, .075f, Mat.Hex(0x8a1a2a), Reset, .032f); acts.Add(reset);
        }
        public void Toggle()
        {
            if (Open) { Close(); return; } if (desk != c.Host.Mouse) { var m = Make(c, admin); Destroy(gameObject); m.Toggle(); return; } /* the desktop page is only there without a headset */ var h = c.Host.Head; Vector3 f = Vector3.ProjectOnPlane(h.forward, Vector3.up); if (f.sqrMagnitude < .01f) f = Vector3.ProjectOnPlane(h.up, Vector3.up); f = c.Room(f.normalized, .95f, new Vector3(.55f, .34f, .04f)); Vector3 at = h.position + f * .95f + Vector3.down * (.12f * f.magnitude); transform.localScale = Vector3.one * f.magnitude; transform.position = at; transform.rotation = Quaternion.LookRotation(at - h.position); body.gameObject.SetActive(true); Turn(page); c.Sfx.Play("click", at, .6f);
        }
        public void Close() { body.gameObject.SetActive(false); target = null; }
        bool Reachable { get { return target == null || target == Self || target.StartsWith(Casino.SteamPrefix); } }
        /// <summary>Chooses who the buttons act on. No id means everyone, you included.</summary>
        public void Pick(string id, string name)
        {
            target = id; targetName = name; fresh = true; Calm(); Show(); foot.text = !Picking ? (c.Host.Mouse ? "Press Esc to close" : "Press the pause button to close") : id == null ? "Point at a player and click to pick just them. Press the pause button to close." : Reachable ? "The buttons now only affect " + name + "." : name + " is not in the open Steam lobby, so this menu can't reach them.";
        }
        void Show() { if (!admin) return; who.text = "To: <color=#ffc04a>" + (target == null ? "EVERYONE" : target == Self ? "YOURSELF" : targetName) + "</color>"; amount.text = Kit.Full(typed); all.On = target != null; self.On = target != Self; bool can = ready == 0 && Reachable; foreach (var b in acts) b.On = can; take.On = can && target != null; }
        void Key(string k) { if (k == "DEL") typed /= 10; else { if (fresh) typed = 0; foreach (char d in k) typed = typed > Most / 10 ? Most : Math.Min(Most, typed * 10 + (d - '0')); } fresh = false; Show(); }
        /// <summary>Asks for a second press, because this cannot be undone.</summary>
        void Reset() { if (ready != 0) return; if (Time.unscaledTime - sureAt > 4) { sureAt = Time.unscaledTime; reset.Text = "PRESS AGAIN"; foot.text = "This sets " + (target == null ? "EVERYONE, you too," : target == Self ? "you" : targetName) + " back to " + Kit.N(Logic.Wallet.Daily) + " Bloqs. It can't be undone."; return; } Calm(); Do(Perk.Reset); }
        void Calm() { sureAt = -9; if (reset != null) reset.Text = "RESET BLOQS"; }
        void Do(Perk p)
        {
            if (ready != 0 || p == Perk.Take && target == null) return; bool money = p == Perk.Gift || p == Perk.Take; if (money && typed == 0) { foot.text = "Type an amount first"; return; } bool me = target == Self; long sent = p == Perk.Reset ? target == null ? 1 : 0 : typed; int n = !me && c.HostSend != null ? c.HostSend(target, p, sent) : 0; if (target == null || me) c.DoPerk(p, sent, null); ready = Time.time + 1; Show(); string to = target == null ? n == 0 ? "only you, nobody else is in the open lobby" : n + (n == 1 ? " other player" : " other players") + " and you" : targetName;
            foot.text = target != null && !me && n == 0 ? targetName + " has left the open lobby" : p == Perk.Gift ? "Gave " + Kit.N(typed) + " to " + to : p == Perk.Take ? "Took up to " + Kit.N(typed) + " from " + to : p == Perk.Reset ? "Reset to " + Kit.N(Logic.Wallet.Daily) + ": " + to : "Sent to " + to;
        }
        void Update() { if (!Open) return; if (Time.unscaledTime > nextShow) Refresh(); if (sureAt > 0 && Time.unscaledTime - sureAt > 4) { Calm(); foot.text = "Nothing was reset"; } if (ready > 0 && Time.time > ready) { ready = 0; Show(); } if (target != null && target != Self && !c.IsHere(target)) { string n = targetName; Pick(null, null); foot.text = n + " left"; } }
    }

    public partial class Casino
    {
        /// <summary>Sends a perk to one player, or everyone when the id is null, and says how many it reached. Set by the plugin for admins only.</summary>
        public Func<string, Perk, long, int> HostSend; public PauseMenu Menu; public Func<List<string>> Mics, Outputs; public bool IsHere(string id) { Remote r; return remotes.TryGetValue(id, out r) && r.State.Inside && r.Fresh; } Coroutine party;
        public void DoPerk(Perk p, long amount, string from)
        {
            if (!Inside) return; string by = from == null ? "" : " from " + from; Vector3 front = Host.Head.position + Vector3.ProjectOnPlane(Host.Head.forward, Vector3.up).normalized * 1.5f; front.y = Below ? Host.Head.position.y - .05f : Hall.position.y + 1.35f; Quaternion face = Quaternion.LookRotation(front - new Vector3(Host.Head.position.x, front.y, Host.Head.position.z)); string say = null;
            switch (p)
            {
                case Perk.Gift: amount = Math.Max(0, Math.Min(PauseMenu.Most, amount)); if (amount == 0) return; Wallet.Add(amount); say = "+" + Kit.N(amount) + by; Host.Log("Gift of " + amount + by); Sfx.Play("win_big", front, .8f); Rain(14, 1.2f); break;
                case Perk.Take: amount = Wallet.Take(amount); if (amount == 0) return; say = "-" + Kit.N(amount) + by; Host.Log("Taken: " + amount + by); Sfx.Play("lose", front, .8f); break;
                case Perk.HappyHour: Wallet.HappyUntil = Time.realtimeSinceStartup + 120; Wallet.Seconds = () => Time.realtimeSinceStartup; say = "HAPPY HOUR! Winnings doubled for 2 minutes"; Sfx.Play("jackpot", front, .6f); break;
                case Perk.Drinks: Wallet.Treat("luck", 5); say = "2X LUCK for 5 games" + by; Sfx.Play("cash", front, .8f); break;
                case Perk.CoinRain: say = "COIN RAIN!\n<size=60%>" + Kit.N(CoinWorth) + " Bloqs a coin</size>"; Sfx.Play("slot_coins", front, .9f); Host.Log("Coin rain" + by); StartCoroutine(Shower()); break;
                case Perk.LowGravity: if (Lounge != null) Lounge.Floaty = Time.time + 30; floaty = Time.time + 30; say = InArena ? "LOW GRAVITY in Monke Land" : "LOW GRAVITY"; Sfx.Play("chip1", front, .8f, .6f); break;
                case Perk.PartyLights: if (party != null) StopCoroutine(party); party = StartCoroutine(Party()); say = "PARTY LIGHTS!"; Sfx.Play("win_small", front, .8f); break;
                case Perk.Reset: resets++; LeaveAll(); Wallet.Empty(); Wallet.Add(Logic.Wallet.Daily); say = "BLOQS RESET to " + Kit.N(Wallet.Balance) + by; Host.Log("Reset" + by); if (amount == 1) { ClearNuke(); bomb = StartCoroutine(Nuke()); } else Sfx.Play("lose", front, .8f); break; // open bets are settled first, so nothing comes back afterwards
                case Perk.Spin: { float k = Turned(); spinFrom = Time.time; spinUntil = Time.time + Whirling; spinBase = k; say = "YOU'RE SPINNING!\n<size=55%>Only the others see it</size>"; Sfx.Play("race", front, .45f, 1.3f); Host.Log("Spin" + by); break; }
                default: return;
            }
            StartCoroutine(Popup(front, face, say));
        }
        // Spinning someone turns the pose they send to the others. Their own view and hands are left alone, so nobody gets sick.
        const float Whirling = 6, Rounds = 6; float spinFrom, spinUntil, spinBase; public bool Spun { get { return Time.time < spinUntil; } }
        float Turned() { return Spun ? spinBase + Kit.Ease((Time.time - spinFrom) / Whirling) * 360 * Rounds : 0; }
        void Whirl(ref AvatarState a) { if (!Spun) return; var q = Quaternion.Euler(0, Turned(), 0); a.L = a.H + q * (a.L - a.H); a.R = a.H + q * (a.R - a.H); a.Hr = q * a.Hr; a.Lr = q * a.Lr; a.Rr = q * a.Rr; }
        void Rain(int n, float wide) { coinsOff = Time.time + 6; Vector3 o = Host.Head.position; for (int i = 0; i < n; i++) { var c = coins[coinNext = (coinNext + 1) % coins.Count]; Vector2 r = UnityEngine.Random.insideUnitCircle * wide; c.gameObject.SetActive(true); c.position = c.transform.position = o + new Vector3(r.x, 1.1f + UnityEngine.Random.value * .5f, r.y) + Vector3.ProjectOnPlane(Host.Head.forward, Vector3.up).normalized; c.rotation = UnityEngine.Random.rotation; c.velocity = Vector3.zero; c.angularVelocity = UnityEngine.Random.insideUnitSphere * 20; } }
        IEnumerator Shower() { long got = 0; int was = resets; for (int k = 0; k < 16; k++) { if (was != resets) yield break; Rain(5, 1.8f); Wallet.Add(5 * CoinWorth); got += 5 * CoinWorth; if (k == 8) Sfx.Play("slot_coins", Host.Head.position, .7f); yield return new WaitForSeconds(.25f); } Vector3 at = Host.Head.position + Vector3.ProjectOnPlane(Host.Head.forward, Vector3.up).normalized * 1.5f; Sfx.Play("win_small", at, .7f); yield return Popup(at, Quaternion.identity, "+" + Kit.N(got)); }
        /// <summary>Bloqs per falling coin. A whole coin rain is 80 coins.</summary>
        public const long CoinWorth = 250;
        /// <summary>The whole room goes rainbow for 20 seconds, with spots gliding over the floor. Smooth, no flashing.</summary>
        IEnumerator Party() { for (float t = 0; t < 20; t += Time.deltaTime) { partyK = Mathf.Clamp01(Mathf.Min(t, 20 - t)); Lights.Tint(t * .2f, partyK * .9f); Finish(); yield return null; } party = null; Lights.Tint(0, 0); Finish(); }
        float partyK; int resets;
    }
}
