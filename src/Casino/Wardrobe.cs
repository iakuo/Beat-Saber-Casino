using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace BeatGamesCasino
{
    /// <summary>The player's Beat Saber avatar while it is being edited. Filled in by the plugin. Nothing is written until Save.</summary>
    public interface IWardrobe
    {
        /// <summary>Loads the avatar. False until it is there.</summary>
        bool Ready { get; }
        bool Changed { get; }
        /// <summary>What the avatar in the making looks like, as bytes for IBody.</summary>
        byte[] Look { get; }
        int Count(int part); int Index(int part); void Step(int part, int d);
        int Slots(int part); Color Get(int part, int slot); void Paint(int part, int slot, Color c);
        void Random(); void Undo(); void Save(Action<bool> done);
    }

    /// <summary>The casino's own outfit: a dark suit with a tie of polished gold. Only drawn in here, the avatar in the game stays as it is.</summary>
    public static class Suit
    {
        static readonly Vector2[] Cut = { new Vector2(0, -.386f), new Vector2(.1f, -.382f), new Vector2(.136f, -.355f), new Vector2(.139f, -.29f), new Vector2(.131f, -.2f), new Vector2(.137f, -.1f), new Vector2(.143f, -.035f), new Vector2(.132f, .004f), new Vector2(.094f, .03f), new Vector2(.055f, .044f), new Vector2(0, .05f) }; static Mesh whole, tie;
        static readonly Mat Gold = new Mat(Mat.Hex(0xffc53a), .97f, 1, .16f);
        static void Tie(MB b, float sx, float sz, float grow, float top, float len, float wide, Vector2[] body)
        {
            b.K = Gold; float end = top - len; Func<float, float> w = y => { float t = (top - y) / len, half = t > .86f ? wide * Mathf.Clamp01((1 - t) / .14f) : Mathf.Lerp(wide * .42f, wide, t / .86f); return half / .15f * Mathf.Rad2Deg; }; b.Band(sx, sz, grow, y => 180 - w(y), y => 180 + w(y), end + .0005f, top, body);
            b.K = new Mat(Mat.Hex(0xfff0b8), .99f, 1, .22f); for (int i = 0; i < 3; i++) { float y = top - len * (.3f + i * .2f); b.Band(sx, sz, grow + .0012f, v => 180 - w(v) * .98f, v => 180 + w(v) * .98f, y - .003f, y + .003f, body); } // thin stripes that catch the light
        }
        /// <summary>For a Beat Saber avatar, on the part that carries its clothes. Looks along +Z there.</summary>
        public static GameObject On(Transform clothes)
        {
            if (whole == null)
            {
                var b = new MB(); const float X = 1, Z = .73f; var cloth = new Mat(Mat.Hex(0x14141d), .42f); var satin = new Mat(Mat.Hex(0x05050a), .9f); var shirt = new Mat(Mat.Hex(0xf4f1ea), .3f);
                b.K = cloth; b.Curve(Vector3.zero, 36, 3, X, Z, 0, 360, 0, Cut); foreach (int s in new[] { -1, 1 }) { b.At(s * .137f, -.024f, 0, 0, 0, s * -20); b.Sphere(Vector3.zero, .047f, 20); b.Origin(); }
                Func<float, float> v = y => 4 + 26 * Mathf.InverseLerp(-.215f, .03f, y); b.K = shirt; b.Band(X, Z, .003f, y => 180 - v(y) - 2, y => 180 + v(y) + 2, -.21f, .036f, Cut);
                b.K = satin; foreach (int s in new[] { -1, 1 }) { int d = s; Func<float, float> near = y => 180 + d * v(y), far = y => 180 + d * (v(y) + 15 * Mathf.Clamp01((y + .222f) / .1f)); b.Band(X, Z, .0075f, d < 0 ? far : near, d < 0 ? near : far, -.22f, .037f, Cut); }
                b.K = shirt; b.Curve(new Vector3(0, .028f, 0), 32, 3, X, .86f, 0, 360, 0, new Vector2(.066f, 0), new Vector2(.063f, .022f), new Vector2(.06f, .038f), new Vector2(.055f, .039f), new Vector2(.054f, .02f), new Vector2(.054f, 0)); foreach (int s in new[] { -1, 1 }) { Vector3 o = new Vector3(0, .066f, -.0535f); b.Poly(new Vector3(s * .25f, .1f, -1).normalized, o, o + new Vector3(s * .047f, -.002f, .012f), o + new Vector3(s * .034f, -.036f, -.004f)); }
                Tie(b, X, Z, .0105f, .024f, .245f, .025f, Cut); b.K = Gold; b.Round(new Vector3(0, .034f, -.0655f), 18, 1, .62f, 0, 360, 0, new Vector2(0, -.02f), new Vector2(.0105f, -.0185f), new Vector2(.0165f, .008f), new Vector2(.0155f, .0135f), new Vector2(0, .015f));
                b.K = Mat.Gold; foreach (float y in new[] { -.24f, -.285f }) b.Sphere(new Vector3(0, y, -.1035f), .0072f, 14); b.K = satin; b.Band(X, Z, .002f, y => 179.4f, y => 180.6f, -.375f, -.225f, Cut); foreach (int s in new[] { -1, 1 }) { b.At(s * .083f, -.275f, -.081f, 0, s * -32); b.Box(0, 0, 0, .052f, .011f, .008f, .003f); b.Origin(); }
                b.At(.084f, -.103f, -.0815f, 0, -33); b.K = satin; b.Box(0, -.004f, 0, .046f, .007f, .006f, .002f); b.K = shirt; b.Poly(Vector3.back, new Vector3(-.018f, -.002f, -.003f), new Vector3(-.013f, .018f, -.003f), new Vector3(-.004f, .007f, -.003f), new Vector3(.005f, .021f, -.003f), new Vector3(.013f, .008f, -.003f), new Vector3(.018f, -.002f, -.003f)); b.Origin(); whole = b.Build("gold tie suit"); whole.hideFlags = HideFlags.DontUnloadUnusedAsset;
            }
            var g = Kit.Go(clothes, "gold tie suit", whole, Kit.Solid); g.transform.localPosition = new Vector3(0, 0, -.012f); g.transform.localRotation = Quaternion.Euler(0, 180, 0); return g;
        }
        /// <summary>For the simple casino figure, which wears a dark jacket already.</summary>
        public static GameObject Tie(Figure f)
        {
            if (tie == null) { var b = new MB(); Tie(b, 1.16f, .74f, .0085f, .03f, .3f, .03f, Figure.Chested); b.K = Gold; b.Round(new Vector3(0, .042f, -.106f), 18, 1, .6f, 0, 360, 0, new Vector2(0, -.024f), new Vector2(.012f, -.022f), new Vector2(.019f, .01f), new Vector2(.017f, .016f), new Vector2(0, .018f)); tie = b.Build("gold tie"); tie.hideFlags = HideFlags.DontUnloadUnusedAsset; } return Kit.Go(f.Body, "gold tie", tie, Kit.Solid);
        }
    }

    /// <summary>A dressing corner by the entrance: your Beat Saber avatar on a turntable, a panel to change it, and the suit.</summary>
    public class Dresser : MonoBehaviour
    {
        static readonly string[] Parts = { "HAT / HAIR", "GLASSES", "BEARD", "EYES", "MOUTH", "GLOVES", "CLOTHES", "SKIN" }, SlotName = { "MAIN", "SECOND", "DETAIL" };
        static readonly int[] Paints = { 0xffffff, 0x9aa0ac, 0x3c3f4a, 0x0c0c10, 0x6b3f22, 0xc98a4b, 0xf3d9a0, 0xff2f3d, 0xff7a1f, 0xffd21f, 0x9be02a, 0x1fb04a, 0x18c8a8, 0x22b8ff, 0x2456ff, 0x6a35ff, 0xb23cff, 0xff4fc8 };
        Casino c; Transform stand; IBody body; Figure plain; GameObject plainTie; byte[] shown; int part, slot; float next, sayUntil; bool near; readonly Btn[] pick = new Btn[8], slots = new Btn[3]; readonly List<Btn> less = new List<Btn>(), more = new List<Btn>(), paint = new List<Btn>(); readonly TextMeshPro[] count = new TextMeshPro[8]; TextMeshPro foot; Btn suit, save, undo, dice; GameObject edit;
        public static Dresser Make(Casino c, Vector3 at, float yaw)
        {
            var g = Kit.Node(c.Hall, "dressing corner", at, Quaternion.Euler(0, yaw, 0)); var q = g.AddComponent<Dresser>(); q.c = c; q.Build(); return q;
        }
        void Build()
        {
            var t = transform; var b = new MB(); b.Sign(new Vector3(0, 1.45f, .08f), 1.62f, 1.6f, Mat.Hex(0xffc04a)); foreach (int s in new[] { -1, 1 }) { b.K = Mat.Gold; b.Rod(new Vector3(s * .55f, .02f, .12f), new Vector3(s * .55f, .8f, .12f), .024f, 12); b.Round(new Vector3(s * .55f, 0, .12f), 18, 1, 1, 0, 360, 0, new Vector2(.15f, 0), new Vector2(.14f, .02f), new Vector2(.05f, .045f), new Vector2(.024f, .1f)); } b.K = Mat.Gold; b.Box(0, 2.02f, .073f, 1.4f, .008f, .008f, .002f); b.Box(.27f, 1.5f, .073f, .006f, .95f, .006f, .002f);
            const float Px = 1.5f, Pz = -.12f; b.K = Mat.Black; b.Cyl(Px, 0, Pz, .52f, .12f, 48, .02f); b.K = Mat.Gold; b.Round(new Vector3(Px, .06f, Pz), 48, 1, 1, 0, 360, .001f, new Vector2(.52f, -.012f), new Vector2(.52f, .012f)); b.K = Mat.Neon(Mat.GoldC); var ring = new List<Vector3>(); for (int i = 0; i < 48; i++) { float a = i * Mathf.PI / 24; ring.Add(new Vector3(Px + Mathf.Sin(a) * .43f, .124f, Pz + Mathf.Cos(a) * .43f)); } b.Tube(ring, .009f, true, 8);
            // a tall arch of lamps behind the avatar, like a dressing room mirror
            b.K = Mat.Black; b.Plate(new Vector3(Px, 1.2f, .2f), 1.02f, 2.15f, .3f, .04f, .02f); b.Bulbs(new Vector3(Px, 1.2f, .185f), .92f, 2.05f, .27f, .19f, .02f); b.Go(t, "dressing board"); Kit.Text(t, "YOUR AVATAR", new Vector3(0, 2.115f, .07f), .08f, Mat.GoldC, 1.4f); edit = Kit.Node(t, "edit"); var e = edit.transform; Color grey = Mat.Hex(0x3a3f66);
            for (int i = 0; i < 8; i++) { int k = i; float y = 1.945f - i * .107f; pick[i] = Btn.Make(e, Parts[i], new Vector3(-.565f, y, .065f), .4f, .088f, Mat.Hex(0x5a3fb0), () => { part = k; slot = 0; next = 0; }, .034f); less.Add(Btn.Make(e, "<", new Vector3(-.29f, y, .065f), .09f, .088f, grey, () => Step(k, -1), .04f)); count[i] = Kit.Text(e, "", new Vector3(-.08f, y, .07f), .036f, Color.white, .3f); more.Add(Btn.Make(e, ">", new Vector3(.13f, y, .065f), .09f, .088f, grey, () => Step(k, 1), .04f)); }
            Kit.Text(e, "COLOR", new Vector3(.53f, 1.95f, .07f), .036f, Mat.Hex(0xa8b4e0), .5f); for (int i = 0; i < 3; i++) { int k = i; slots[i] = Btn.Make(e, SlotName[i], new Vector3(.37f + i * .165f, 1.875f, .065f), .155f, .07f, Mat.Hex(0x2a80e0), () => { slot = k; next = 0; }, .024f); }
            for (int i = 0; i < Paints.Length + 2; i++) { int k = i; paint.Add(Btn.Make(e, "", new Vector3(.36f + i % 4 * .117f, 1.765f - i / 4 * .117f, .065f), .104f, .104f, k < Paints.Length ? Mat.Hex(Paints[k]) : k == Paints.Length ? Mat.Red : Mat.Blue, () => { if (c.Clothes == null || !c.Clothes.Ready || slot >= c.Clothes.Slots(part)) return; c.Clothes.Paint(part, slot, k < Paints.Length ? Mat.Hex(Paints[k]) : k == Paints.Length ? Mat.Red : Mat.Blue); next = 0; })); }
            save = Btn.Make(e, "SAVE", new Vector3(-.5f, 1.05f, .065f), .5f, .1f, Mat.Hex(0x19c37d), () => { var w = c.Clothes; if (w == null || !w.Changed) return; Say("Saving..."); w.Save(ok => { Say(ok ? "Saved. This is your avatar in all of Beat Saber now" : "Could not save. Your old avatar is untouched"); if (ok) c.Sfx.Play("win_small", transform.position + Vector3.up, .6f); next = 0; }); }, .045f); undo = Btn.Make(e, "UNDO", new Vector3(-.06f, 1.05f, .065f), .3f, .1f, grey, () => { if (c.Clothes != null) c.Clothes.Undo(); next = 0; }, .036f); dice = Btn.Make(e, "SURPRISE ME", new Vector3(.4f, 1.05f, .065f), .52f, .1f, Mat.Hex(0xb050ff), () => { if (c.Clothes != null && c.Clothes.Ready) c.Clothes.Random(); next = 0; }, .036f);
            suit = Btn.Make(t, "GOLD TIE SUIT", new Vector3(0, .925f, .065f), 1.4f, .11f, Mat.Hex(0xc8901a), () => { c.Set.Suit = !c.Set.Suit; Say(c.Set.Suit ? "Looking sharp. Only the casino and its guests see the suit" : "Back in your own clothes"); c.Sfx.Play("cash", transform.position + Vector3.up, .5f); next = 0; }, .046f); foot = Kit.Text(t, "", new Vector3(0, .79f, .07f), .029f, Mat.Hex(0xc4cdee), 1.5f);
            stand = Kit.Node(t, "turntable", new Vector3(Px, .12f, Pz)).transform; plain = new Figure(stand, Mat.Red, false, false); plain.Pose(new Vector3(0, 1.52f, 0), Quaternion.identity, new Vector3(-.27f, .98f, -.16f), Quaternion.Euler(0, 0, -70), new Vector3(.27f, .98f, -.16f), Quaternion.Euler(0, 0, 70)); plainTie = Suit.Tie(plain); Kit.Solidify(t, new Vector3(0, 1.1f, .1f), new Vector3(1.65f, 2.2f, .12f)); var post = Kit.Node(t, "post", new Vector3(Px, 1, Pz)).AddComponent<CapsuleCollider>(); post.radius = .5f; post.height = 2.6f; Kit.Pool(t, new Vector3(.5f, .012f, .05f), 3, 1.2f, Kit.Shadow, new Color(0, 0, 0, .7f));
        }
        void Say(string s) { foot.text = s; sayUntil = Time.unscaledTime + 5; }
        void Step(int k, int d) { var w = c.Clothes; if (w == null || !w.Ready) return; part = k; slot = 0; w.Step(k, d); next = 0; }
        void OnDisable() { near = false; Drop(); }
        void Drop() { if (body != null) body.Destroy(); body = null; shown = null; }
        void Update()
        {
            // the model is only there while somebody is close enough to look at it
            bool close = c.HeadLocal(transform).sqrMagnitude < 30; if (close != near) { near = close; next = 0; stand.gameObject.SetActive(close); if (!close) Drop(); } if (!close) return; stand.localRotation = Quaternion.Euler(0, Mathf.Sin(Time.time * .45f) * 38, 0);
            bool full = body != null && body.Ready; if (plain.Head.gameObject.activeSelf == full) foreach (var x in new[] { plain.Head, plain.Body, plain.L, plain.R }) x.gameObject.SetActive(!full); if (full) { body.Show(true); body.Pose(new Vector3(0, 1.52f, 0), Quaternion.Euler(0, 180, 0), new Vector3(.27f, .98f, -.16f), Quaternion.Euler(20, 180, 0), new Vector3(-.27f, .98f, -.16f), Quaternion.Euler(20, 180, 0)); }
            if (Time.unscaledTime < next) return; next = Time.unscaledTime + .3f; var w = c.Clothes; bool can = w != null && w.Ready; if (edit.activeSelf != (w != null)) edit.SetActive(w != null); suit.Lit = c.Set.Suit; suit.Text = c.Set.Suit ? "TAKE OFF THE GOLD TIE SUIT" : "WEAR THE GOLD TIE SUIT"; if (plainTie.activeSelf != c.Set.Suit) plainTie.SetActive(c.Set.Suit);
            for (int i = 0; i < 8; i++) { int n = can ? w.Count(i) : 0; pick[i].Lit = i == part; less[i].On = more[i].On = n > 1; string s = n > 0 ? w.Index(i) + 1 + " / " + n : "-"; if (count[i].text != s) count[i].text = s; } int have = can ? w.Slots(part) : 0; if (slot >= have) slot = 0; for (int i = 0; i < 3; i++) { slots[i].On = i < have; slots[i].Lit = i < have && i == slot; } Color now = have > 0 ? w.Get(part, slot) : Color.clear; for (int i = 0; i < paint.Count; i++) { paint[i].On = have > 0; Color p = i < Paints.Length ? Mat.Hex(Paints[i]) : i == Paints.Length ? Mat.Red : Mat.Blue; paint[i].Lit = have > 0 && Mathf.Abs(p.r - now.r) + Mathf.Abs(p.g - now.g) + Mathf.Abs(p.b - now.b) < .02f; }
            save.On = undo.On = can && w.Changed; dice.On = can; if (Time.unscaledTime > sayUntil) { string s = !can ? "Loading your Beat Saber avatar..." : w.Changed ? "Press SAVE to keep this look" : "Pick a part, then a shape and a color"; if (foot.text != s) foot.text = s; }
            byte[] want = can && c.Bodies != null ? c.Dress(w.Look) : null; if (want == null) { if (body != null) Drop(); return; } if (shown != null && Same(shown, want)) return; shown = want; if (body == null) try { body = c.Bodies(stand, want); } catch (Exception x) { c.Host.Log("dressing corner: " + x.Message); } else body.Look(want);
        }
        public static bool Same(byte[] a, byte[] b) { if (a == null || b == null) return a == b; if (a.Length != b.Length) return false; for (int i = 0; i < a.Length; i++) if (a[i] != b[i]) return false; return true; }
    }

    public partial class Casino
    {
        /// <summary>The avatar editor, if the game has one to offer.</summary>
        public IWardrobe Clothes;
        /// <summary>A look as it is sent around: first whether the suit is on, then the avatar.</summary>
        public byte[] Dress(byte[] avatar) { var o = new byte[1 + (avatar != null ? avatar.Length : 0)]; o[0] = (byte)Extras; if (avatar != null) avatar.CopyTo(o, 1); return o; }
    }
}
