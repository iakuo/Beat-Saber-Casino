using System;
using System.Collections.Generic;
using UnityEngine;

namespace BeatGamesCasino
{
    /// <summary>
    /// A stylised Beat Saber avatar, used for dealers, guests and other players. People with arms and legs are one skinned mesh, so elbows, knees and the waist
    /// bend without gaps, and their feet stay where they stand.
    /// </summary>
    public class Figure
    {
        public const int Chest = 0, HeadB = 1, UpperL = 2, UpperR = 3, LowerL = 4, LowerR = 5, HandL = 6, HandR = 7, Hips = 8, ThighL = 9, ThighR = 10, ShinL = 11, ShinR = 12, FootL = 13, FootR = 14, Bones = 15;
        /// <summary>1 normally. A party item from the restroom swells every head.</summary>
        public static float Big = 1;
        public const float Up = .29f, Low = .27f, Thigh = .41f, Shin = .41f, Ankle = .085f, HipY = -.52f; const float Wrist = .042f;
        public readonly Transform Root, Head, Body, L, R; public readonly Transform[] Bone = new Transform[Bones]; public readonly bool Limbs; readonly Transform[] piece = new Transform[4]; readonly bool sit;
        /// <summary>Which bone each bone hangs from, and where on it.</summary>
        public static readonly int[] Parent = { Hips, Chest, Chest, Chest, UpperL, UpperR, LowerL, LowerR, -1, Hips, Hips, ThighL, ThighR, ShinL, ShinR };
        public static readonly Vector3[] Joint = { new Vector3(0, -HipY, 0), new Vector3(0, .24f, 0), new Vector3(-.176f, -.04f, 0), new Vector3(.176f, -.04f, 0), new Vector3(0, 0, Up), new Vector3(0, 0, Up), new Vector3(0, 0, Low), new Vector3(0, 0, Low), Vector3.zero, new Vector3(-.082f, 0, 0), new Vector3(.082f, 0, 0), new Vector3(0, 0, Thigh), new Vector3(0, 0, Thigh), new Vector3(0, 0, Shin), new Vector3(0, 0, Shin) };
        static readonly Vector2[] Skull = { new Vector2(0, -.125f), new Vector2(.05f, -.12f), new Vector2(.078f, -.08f), new Vector2(.096f, -.02f), new Vector2(.102f, .04f), new Vector2(.092f, .09f), new Vector2(.06f, .125f), new Vector2(0, .138f) };
        public static Vector2[] Chested { get { return Torso; } }
        static readonly Vector2[] Torso = { new Vector2(0, -.6f), new Vector2(.1f, -.592f), new Vector2(.146f, -.55f), new Vector2(.15f, -.48f), new Vector2(.137f, -.33f), new Vector2(.152f, -.18f), new Vector2(.168f, -.07f), new Vector2(.158f, -.005f), new Vector2(.11f, .045f), new Vector2(.058f, .07f), new Vector2(0, .075f) };

        public Figure(Transform parent, Color c, bool vest, bool limbs = true, bool sit = false)
        {
            Limbs = limbs; this.sit = sit; Color suit = vest ? Mat.Hex(0x17141c) : Color.Lerp(c * .32f, Mat.Hex(0x1c1820), .35f), shell = vest ? Mat.Hex(0x101014) : Mat.Hex(0x26242c), glove = vest ? Mat.Hex(0xf2efe8) : c; Root = Kit.Node(parent, "figure").transform;
            for (int i = 0; i < Bones; i++) if (limbs || i == Chest || i == HeadB || i == HandL || i == HandR) Bone[i] = Kit.Node(Root, "bone " + i).transform; Head = Bone[HeadB]; Body = Bone[Chest]; L = Bone[HandL]; R = Bone[HandR];
            var b = new MB(); Action<int> only = k => b.Weigh = p => One(k); Action<int> next = k => { if (limbs) return; b.Go(Bone[k], "part"); b = new MB(); };
            // head: a smooth helmet with a dark wrap-round visor
            only(HeadB); b.K = new Mat(shell, .93f); b.Round(Vector3.zero, 28, .94f, 1.12f, 0, 360, 0, Skull); b.K = new Mat(Mat.Hex(0x050508), .98f); b.Round(Vector3.zero, 28, .94f, 1.12f, 100, 260, .0045f, Skull[2], Skull[3], Skull[4], Skull[5]);
            b.K = Mat.Neon(c, .95f); b.Round(new Vector3(0, .02f, 0), 28, .94f, 1.12f, 122, 238, .0075f, new Vector2(.0985f, -.006f), new Vector2(.1005f, .006f)); b.K = vest ? Mat.Gold : Mat.Chrome; b.Round(Vector3.zero, 28, .94f, 1.12f, 0, 360, .003f, new Vector2(.1f, .062f), new Vector2(.0985f, .069f)); foreach (int s in new[] { -1, 1 }) { b.At(s * .09f, 0, .012f, 0, 0, -90 * s); b.Round(Vector3.zero, 20, 1, 1, 0, 360, 0, new Vector2(.034f, 0), new Vector2(.033f, .01f), new Vector2(.024f, .017f), new Vector2(0, .018f)); } b.Origin(); next(HeadB);
            // body: bends at the waist
            b.Weigh = p => Two(Chest, Hips, limbs ? Mathf.InverseLerp(-.2f, -.44f, p.y) : 0); b.K = new Mat(shell, .6f); b.Round(Vector3.zero, 18, 1, 1, 0, 360, 0, new Vector2(.056f, .03f), new Vector2(.046f, .09f), new Vector2(.05f, .16f)); b.K = new Mat(suit, .4f); b.Curve(Vector3.zero, 28, 3, 1.16f, .74f, 0, 360, 0, Torso); if (!limbs) foreach (int s in new[] { -1, 1 }) b.Sphere(new Vector3(s * .172f, -.032f, 0), .056f, 16);
            b.K = new Mat(vest ? Mat.Hex(0xf2efe8) : Mat.Hex(0x0e0d12), .3f); Func<float, float> wide = y => 6 + 17 * Mathf.InverseLerp(-.2f, .05f, y); b.Band(1.16f, .74f, .0025f, y => 180 - wide(y) - 2, y => 180 + wide(y) + 2, -.2f, .048f, Torso); b.K = new Mat(suit * 1.5f, .75f); foreach (int s in new[] { -1, 1 }) { int d = s; Func<float, float> near = y => 180 + d * wide(y), far = y => 180 + d * (wide(y) + 11 * Mathf.Clamp01((y + .215f) / .09f)); b.Band(1.16f, .74f, .006f, d < 0 ? far : near, d < 0 ? near : far, -.212f, .05f, Torso); } // shirt and satin lapels
            if (vest) { b.K = new Mat(c * .8f, .7f, 0, .12f); foreach (int s in new[] { -1, 1 }) { b.At(s * .024f, .035f, -.113f, 0, 0, s * 90); b.Round(Vector3.zero, 12, 1, .4f, 0, 360, 0, new Vector2(0, -.024f), new Vector2(.021f, -.016f), new Vector2(.017f, 0), new Vector2(.007f, .02f), new Vector2(0, .022f)); } b.Origin(); b.K = Mat.Gold; b.Sphere(new Vector3(0, .035f, -.117f), .009f, 12); } b.K = Mat.Gold; for (int i = 0; i < 3; i++) b.Sphere(new Vector3(0, -.24f - i * .07f, -.108f + i * .002f), .0075f, 10); b.K = new Mat(c * .8f, .5f, 0, .15f); b.Box(-.09f, -.115f, -.113f, .045f, .016f, .01f, .003f); next(Chest);
            for (int i = 0; i < 2; i++) { only(HandL + i); handAt[i] = b.Count; Hand(b, glove, (i == 0 ? 1 : -1) * (limbs ? 1 : -1) /* the staff face -Z with L on that side; players are turned round, so their L is really the left */, Rest); next(HandL + i); } if (!limbs) { Pose(new Vector3(0, 1.66f, 0), Quaternion.identity, new Vector3(-.2f, 1.02f, -.3f), Quaternion.identity, new Vector3(.2f, 1.02f, -.3f), Quaternion.identity); return; }
            for (int i = 0; i < 2; i++)
            {   // sleeves and trousers, drawn straight along z with the joint in the middle
                int up = UpperL + i, lo = LowerL + i; Func<Vector3, BoneWeight> w = p => Two(up, lo, Mathf.InverseLerp(Up - .05f, Up + .05f, p.z)); b.K = new Mat(suit, .4f); Limb(b, w, 20, new Vector2(0, -.056f), new Vector2(.036f, -.045f), new Vector2(.055f, -.012f), new Vector2(.054f, .04f), new Vector2(.049f, .15f), new Vector2(.0455f, Up - .06f), new Vector2(.045f, Up - .03f), new Vector2(.045f, Up), new Vector2(.0445f, Up + .03f), new Vector2(.043f, Up + .06f), new Vector2(.0385f, Up + .17f), new Vector2(.037f, Up + .235f), new Vector2(.031f, Up + .238f));
                b.K = new Mat(vest ? Mat.Hex(0xf2efe8) : c * .6f, .4f); Limb(b, w, 20, new Vector2(.031f, Up + .222f), new Vector2(.0345f, Up + .226f), new Vector2(.0355f, Up + .25f), new Vector2(.0345f, Up + Low - .008f), new Vector2(.03f, Up + Low - .004f), new Vector2(0, Up + Low - .012f));
                int th = ThighL + i, sh = ShinL + i, ft = FootL + i; w = p => Two(th, sh, Mathf.InverseLerp(Thigh - .075f, Thigh + .075f, p.z)); b.K = new Mat(suit * .8f, .35f); Limb(b, w, 22, new Vector2(0, -.08f), new Vector2(.055f, -.062f), new Vector2(.082f, -.01f), new Vector2(.083f, .06f), new Vector2(.074f, .22f), new Vector2(.066f, Thigh - .08f), new Vector2(.064f, Thigh - .04f), new Vector2(.0635f, Thigh), new Vector2(.0625f, Thigh + .04f), new Vector2(.061f, Thigh + .08f), new Vector2(.058f, Thigh + .22f), new Vector2(.058f, Thigh + Shin - .035f), new Vector2(.05f, Thigh + Shin - .03f), new Vector2(0, Thigh + Shin - .04f));
                only(ft); b.K = new Mat(Mat.Hex(0x0a0a0d), .95f); b.At(0, -Ankle, 0); b.Round(new Vector3(0, .012f, -.045f), 28, .72f, 1.9f, 0, 360, 0, new Vector2(0, .066f), new Vector2(.03f, .062f), new Vector2(.052f, .04f), new Vector2(.06f, .012f), new Vector2(.06f, 0), new Vector2(0, 0)); b.Round(new Vector3(0, .03f, .012f), 20, 1, 1.05f, 0, 360, 0, new Vector2(.05f, 0), new Vector2(.047f, .04f), new Vector2(.043f, .075f), new Vector2(0, .08f)); b.K = new Mat(Mat.Hex(0x050506), .4f); b.Round(new Vector3(0, 0, -.045f), 28, .74f, 1.92f, 0, 360, 0, new Vector2(0, 0), new Vector2(.058f, 0), new Vector2(.061f, .004f), new Vector2(.061f, .013f), new Vector2(0, .013f)); b.Origin();
            }
            var mesh = b.Build("figure"); var bind = new Matrix4x4[Bones]; for (int i = 0; i < Bones; i++) bind[i] = Matrix4x4.identity; bind[Hips] = Matrix4x4.Translate(new Vector3(0, -HipY, 0)); for (int i = 0; i < 2; i++) { bind[LowerL + i] = Matrix4x4.Translate(new Vector3(0, 0, -Up)); bind[ShinL + i] = Matrix4x4.Translate(new Vector3(0, 0, -Thigh)); } mesh.bindposes = bind; AddShapes(mesh);
            skin = Kit.Node(Root, "skin").AddComponent<SkinnedMeshRenderer>(); skin.sharedMesh = mesh; skin.bones = Bone; skin.rootBone = Bone[Hips]; skin.sharedMaterial = Kit.Solid; skin.quality = SkinQuality.Bone2; skin.updateWhenOffscreen = false; skin.localBounds = new Bounds(Vector3.zero, Vector3.one * 2.4f); skin.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; skin.receiveShadows = false; skin.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off; skin.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off; skin.skinnedMotionVectors = false; Stand(0, 1);
        }
        static BoneWeight One(int k) { return new BoneWeight { boneIndex0 = k, weight0 = 1 }; }
        static BoneWeight Two(int a, int b, float t) { t = t * t * (3 - 2 * t); return t <= 0 ? One(a) : t >= 1 ? One(b) : t < .5f ? new BoneWeight { boneIndex0 = a, weight0 = 1 - t, boneIndex1 = b, weight1 = t } : new BoneWeight { boneIndex0 = b, weight0 = t, boneIndex1 = a, weight1 = 1 - t }; }
        static void Limb(MB b, Func<Vector3, BoneWeight> w, int seg, params Vector2[] pr) { b.Weigh = w; b.At(0, 0, 0, 90); b.Round(Vector3.zero, seg, 1, 1, 0, 360, 0, pr); b.Origin(); }
        // ---- hands. A hand points along -Z with the palm down. Its fingers can close round things, and each closed shape is a blend shape on the body's mesh.
        /// <summary>Rest: loosely curled. Glass: round an upright glass. Cup: over something round. Slide: fingertips on a card. Flat: resting on a table.</summary>
        public const int Rest = 0, Glass = 1, Cup = 2, Slide = 3, Flat = 4, Shapes = 5; const float GlassR = .0285f, CupR = .0385f, CardY = -.04f, FlatY = -.036f;
        /// <summary>Where the held thing sits, seen from the hand: a glass's middle, a ball's middle, the spot under the fingertips.</summary>
        public static readonly Vector3[] Spot = { new Vector3(0, -.03f, -.07f), new Vector3(0, -.0216f - GlassR, -.04f), new Vector3(0, -.0216f - CupR, -.03f), new Vector3(0, CardY, -.098f), new Vector3(0, FlatY, -.075f) };
        /// <summary>One hand on its own, as the avatars have it. 0 is left.</summary>
        public static void Glove(MB b, int i) { Hand(b, i == 0 ? Mat.Red : Mat.Blue, i == 0 ? -1 : 1, Rest); }
        static void Hand(MB b, Color c, int side, int kind)
        {
            b.K = new Mat(c, .4f); b.At(0, 0, 0, 90); b.Round(Vector3.zero, 22, 1, .52f, 0, 360, 0, new Vector2(0, -.066f), new Vector2(.022f, -.064f), new Vector2(.036f, -.054f), new Vector2(.0415f, -.034f), new Vector2(.0385f, -.004f), new Vector2(.03f, .024f), new Vector2(.028f, .046f), new Vector2(0, .05f)); b.Origin();
            for (int i = 0; i < 4; i++)
            {
                float x = (i - 1.5f) * .0194f, l = (i == 0 ? .84f : i == 3 ? .9f : 1) * .07f, r = i == 0 && side > 0 || i == 3 && side < 0 ? .0084f : .0094f, z0 = -.05f + Mathf.Abs(i - 1.5f) * .004f; Func<Vector2, float> free = null; Vector2 mid = new Vector2(Spot[kind].z, Spot[kind].y);
                if (kind == Glass) free = q => (q - mid).magnitude - GlassR - r; else if (kind == Cup) { float at = Mathf.Sqrt((CupR + r) * (CupR + r) - x * x); free = q => (q - mid).magnitude - at; } else if (kind >= Slide) { float y = (kind == Slide ? CardY : FlatY) + r; free = q => q.y - y; }
                var line = March(new Vector2(z0, .001f), 180, l, free, kind >= Slide ? 13 : 34, kind >= Slide); var p = new Vector3[line.Length + 1]; p[0] = new Vector3(x * .92f, .001f, z0 + .014f); for (int k = 0; k < line.Length; k++) p[k + 1] = new Vector3(x * (1 + .07f * k / (line.Length - 1f)), line[k].y, line[k].x); b.Finger(p, r, r * .93f, Vector3.right);
            }
            Vector3[] t; const float R = .0108f; if (kind == Glass || kind == Cup)
            {   // the thumb closes from the other side
                Vector2 mid = new Vector2(Spot[kind].z, Spot[kind].y); float tx = kind == Glass ? .031f : .019f, at = (kind == Glass ? GlassR : Mathf.Sqrt((CupR + R) * (CupR + R) - tx * tx) - R) + R; at += .0008f; t = new Vector3[9]; t[0] = new Vector3(side * .018f, -.003f, .006f); for (int k = 0; k < 8; k++) { float a = (kind == Glass ? 38 : 44) * Mathf.Deg2Rad - k / 7f * .056f / at; t[k + 1] = new Vector3(side * tx, mid.y + Mathf.Sin(a) * at, mid.x + Mathf.Cos(a) * at); }
            }
            else { var q = kind == Rest ? new[] { new Vector3(.02f, -.002f, .006f), new Vector3(.042f, -.008f, -.018f), new Vector3(.05f, -.016f, -.042f), new Vector3(.046f, -.022f, -.062f) } : kind == Slide ? new[] { new Vector3(.02f, -.002f, .006f), new Vector3(.041f, -.01f, -.014f), new Vector3(.044f, -.02f, -.038f), new Vector3(.033f, CardY + R, -.064f) } : new[] { new Vector3(.02f, -.002f, .006f), new Vector3(.043f, -.012f, -.01f), new Vector3(.058f, -.021f, -.03f), new Vector3(.064f, FlatY + R, -.052f) }; t = new Vector3[9]; for (int k = 0; k < 9; k++) { float u = k / 8f; Vector3 e = q[0] * ((1 - u) * (1 - u) * (1 - u)) + q[1] * (3 * u * (1 - u) * (1 - u)) + q[2] * (3 * u * u * (1 - u)) + q[3] * (u * u * u); t[k] = new Vector3(e.x * side, e.y, e.z); } }
            b.Finger(t, .0125f, R * .95f, Vector3.right);
        }
        /// <summary>Lays a finger along the surface it touches: every step bends as far as it can without going in. In (z, y); angles in degrees, 180 is straight ahead.</summary>
        static Vector2[] March(Vector2 p, float angle, float length, Func<Vector2, float> free, float most, bool land = false)
        {
            Func<Vector2, float, float, bool> lands = (q, a, s0) => { for (int j = 0; j < 9 && a > 180; j++) { a = Mathf.Max(180, a - most); q += new Vector2(Mathf.Cos(a * Mathf.Deg2Rad), Mathf.Sin(a * Mathf.Deg2Rad)) * s0; if (free(q) < 0) return false; } return true; }; // can it still level out in time
            const int N = 7; var o = new Vector2[N + 1]; o[0] = p; float st = length / N; for (int k = 1; k <= N; k++) { float pick = angle; if (free == null) pick = angle + 7.5f; else { bool found = false; for (float d = most; d >= -most; d -= 1) { float a = angle + d; var to = p + new Vector2(Mathf.Cos(a * Mathf.Deg2Rad), Mathf.Sin(a * Mathf.Deg2Rad)) * st; if (free(to) < 0 || land && !lands(to, a, st)) continue; pick = a; found = true; break; } if (!found) pick = angle - most; } angle = pick; p += new Vector2(Mathf.Cos(angle * Mathf.Deg2Rad), Mathf.Sin(angle * Mathf.Deg2Rad)) * st; o[k] = p; } return o;
        }
        static readonly Vector3[,][] bendV = new Vector3[2, Shapes][], bendN = new Vector3[2, Shapes][]; readonly int[] handAt = new int[2]; SkinnedMeshRenderer skin; readonly float[,] hold = new float[2, Shapes];
        /// <summary>Adds the closed shapes of both hands to the finished mesh.</summary>
        void AddShapes(Mesh m)
        {
            for (int i = 0; i < 2; i++) for (int k = 1; k < Shapes; k++)
            {
                if (bendV[i, k] == null) { var open = new MB(); Hand(open, Color.white, i == 0 ? 1 : -1, Rest); var shut = new MB(); Hand(shut, Color.white, i == 0 ? 1 : -1, k); shut.Diff(open, out bendV[i, k], out bendN[i, k]); }
                var dv = new Vector3[m.vertexCount]; var dn = new Vector3[m.vertexCount]; bendV[i, k].CopyTo(dv, handAt[i]); bendN[i, k].CopyTo(dn, handAt[i]); m.AddBlendShapeFrame("hand " + i + " " + k, 100, dv, dn, null);
            }
        }
        /// <summary>Moves a hand's fingers towards a shape. A dt of 0 jumps there.</summary>
        public void Grip(int hand, int kind, float dt, float speed = 13)
        {
            if (skin == null) return; float f = dt <= 0 ? 1 : 1 - Mathf.Exp(-dt * speed); for (int k = 1; k < Shapes; k++) { float w = Mathf.Lerp(hold[hand, k], k == kind ? 1 : 0, f); if (Mathf.Abs(w - (k == kind ? 1 : 0)) < .004f) w = k == kind ? 1 : 0; if (w == hold[hand, k] && dt > 0) continue; hold[hand, k] = w; skin.SetBlendShapeWeight(hand * (Shapes - 1) + k - 1, w * 100); }
        }
        /// <summary>How a held glass is turned, seen from the hand. The palm is on its -z side.</summary>
        static Quaternion GlassTurn(int hand) { return Quaternion.LookRotation(Vector3.down, Vector3.right * (hand == 0 ? 1 : -1)); }
        /// <summary>Where a hand must be to hold something that stands at p, turned r. For a glass r's z axis points away from the palm, for anything else r's y axis points to the back of the hand.</summary>
        public static void Around(int hand, int kind, Vector3 p, Quaternion r, out Vector3 at, out Quaternion turn) { turn = kind == Glass ? r * Quaternion.Inverse(GlassTurn(hand)) : r; at = p - turn * Spot[kind]; }
        /// <summary>Keeps a held thing in the hand, wherever the arm really got to.</summary>
        public void Carry(int hand, int kind, Transform thing, Vector3 middle) { var h = Bone[HandL + hand]; Quaternion q = kind == Glass ? h.localRotation * GlassTurn(hand) : h.localRotation; thing.localRotation = q; thing.localPosition = h.localPosition + h.localRotation * Spot[kind] - q * middle; }
        public Vector3 Touch(int hand, int kind) { var h = Bone[HandL + hand]; return h.localPosition + h.localRotation * Spot[kind]; }
        /// <summary>Where the head of a stance ends up.</summary>
        public static Vector3 HeadAt(Stance s) { return s.Hip + Quaternion.Slerp(s.HipR, s.ChestR, .5f) * Joint[Chest] + Quaternion.Slerp(s.ChestR, s.HeadR, .35f) * Joint[HeadB]; }
        /// <summary>The shoulder of a stance.</summary>
        public static Vector3 ShoulderAt(Stance s, int hand) { return s.Hip + Quaternion.Slerp(s.HipR, s.ChestR, .5f) * Joint[Chest] + s.ChestR * Joint[UpperL + hand]; }
        /// <summary>Leans a stance forward just far enough for its hands to get where they should be. Returns the lean in degrees.</summary>
        public static float LeanFor(Stance s, float most = 30)
        {
            Func<float, float> over = l => { var q = Leaned(s, l); return Mathf.Max((q.L + q.Lr * new Vector3(0, 0, Wrist) - ShoulderAt(q, 0)).magnitude, (q.R + q.Rr * new Vector3(0, 0, Wrist) - ShoulderAt(q, 1)).magnitude) - (Up + Low - .008f); }; if (over(0) <= 0) return 0; float a = 0, b = most; for (int i = 0; i < 6; i++) { float m = (a + b) / 2; if (over(m) > 0) a = m; else b = m; } return b;
        }
        public static Stance Leaned(Stance s, float l) { s.ChestR = Quaternion.Euler(-l, 0, 0) * s.ChestR; s.HipR = Quaternion.Euler(-l * .35f, 0, 0) * s.HipR; s.Hip.z += l * .0011f; return s; }

        // ---- posing. Head and hands look along -Z in the mesh, so callers pass rotations that look along -Z.
        /// <summary>For other players: head and hands float where the player holds them, the body hangs below the head.</summary>
        public void Pose(Vector3 h, Quaternion hr, Vector3 l, Quaternion lr, Vector3 r, Quaternion rr)
        {
            Head.localPosition = h; Head.localScale = Vector3.one * Big; Head.localRotation = hr; Vector3 f = hr * Vector3.forward; f.y = 0; Body.localPosition = h + Vector3.down * .24f; if (f.sqrMagnitude > .02f) Body.localRotation = Quaternion.Slerp(Body.localRotation, Quaternion.LookRotation(f), 1 - Mathf.Exp(-Time.deltaTime * 14)); L.localPosition = l; L.localRotation = lr; R.localPosition = r; R.localRotation = rr;
        }
        /// <summary>Where the parts of a person with arms and legs should go. Everything is relative to the figure's root.</summary>
        public struct Stance { public Vector3 Hip, L, R, FootL, FootR; public Quaternion HipR, ChestR, HeadR, Lr, Rr, FootLr, FootRr; }
        readonly Vector3[] at = new Vector3[Bones]; readonly Quaternion[] turn = new Quaternion[Bones];
        public void Pose(Stance s) { Solve(s, at, turn); for (int i = 0; i < Bones; i++) { Bone[i].localPosition = at[i]; Bone[i].localRotation = turn[i]; } if (Big != Head.localScale.x) Head.localScale = Vector3.one * Big; }
        /// <summary>Works out every bone. Arms and legs never stretch: a hand or foot that is out of reach stops short.</summary>
        public void Solve(Stance s, Vector3[] p, Quaternion[] q)
        {
            p[Hips] = s.Hip; q[Hips] = s.HipR; q[Chest] = s.ChestR; p[Chest] = s.Hip + Quaternion.Slerp(s.HipR, s.ChestR, .5f) * Joint[Chest]; q[HeadB] = s.HeadR; p[HeadB] = p[Chest] + Quaternion.Slerp(s.ChestR, s.HeadR, .35f) * Joint[HeadB];
            for (int i = 0; i < 2; i++)
            {
                float o = i == 0 ? -1 : 1; Quaternion hr = i == 0 ? s.Lr : s.Rr; Vector3 a = p[Chest] + q[Chest] * Joint[UpperL + i]; p[UpperL + i] = a; Two(a, (i == 0 ? s.L : s.R) + hr * new Vector3(0, 0, Wrist), Up, Low, q[Chest] * Elbow(o, Quaternion.Inverse(q[Chest]) * ((i == 0 ? s.L : s.R) - a)), out q[UpperL + i], out p[LowerL + i], out q[LowerL + i], out p[HandL + i]); q[HandL + i] = hr; p[HandL + i] -= hr * new Vector3(0, 0, Wrist);
                Quaternion fr = i == 0 ? s.FootLr : s.FootRr; a = p[Hips] + q[Hips] * Joint[ThighL + i]; p[ThighL + i] = a; Two(a, (i == 0 ? s.FootL : s.FootR) + Vector3.up * Ankle, Thigh, Shin, fr * new Vector3(o * .12f, 0, -1) + Vector3.up * .15f, out q[ThighL + i], out p[ShinL + i], out q[ShinL + i], out p[FootL + i]); q[FootL + i] = fr;
            }
        }
        /// <summary>Which way an elbow points for a hand in this direction. With the hand low it points back, with the hand up it hangs down and a little out. It never flips over.</summary>
        static Vector3 Elbow(float o, Vector3 d) { float back = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.15f, -.6f, d.normalized.y)); return new Vector3(o * Mathf.Lerp(.27f, .3f, back), Mathf.Lerp(-1, -.55f, back), Mathf.Lerp(.12f, 1, back)); }
        /// <summary>Bends a two-part limb from a to c with the joint towards pole.</summary>
        static void Two(Vector3 a, Vector3 c, float u, float w, Vector3 pole, out Quaternion qa, out Vector3 mid, out Quaternion qb, out Vector3 end)
        {
            Vector3 d = c - a; float len = Mathf.Clamp(d.magnitude, Mathf.Abs(u - w) + .03f, u + w - .0015f); d = d.sqrMagnitude < 1e-8f ? Vector3.down : d.normalized; end = a + d * len; float x = (u * u - w * w + len * len) / (2 * len), y = Mathf.Sqrt(Mathf.Max(0, u * u - x * x)); pole = Vector3.ProjectOnPlane(pole, d); pole = pole.sqrMagnitude < 1e-6f ? Vector3.ProjectOnPlane(Vector3.forward, d).normalized : pole.normalized; mid = a + d * x + pole * y; Vector3 e = mid - a, f = end - mid; qa = Quaternion.LookRotation(e, pole); qb = Quaternion.LookRotation(f, pole);
        }
        /// <summary>A relaxed standing pose with a little life in it. t is the time, k how lively.</summary>
        public static Stance Idle(float t, float k)
        {
            float sway = Mathf.Sin(t * .43f) * k, breath = Mathf.Sin(t * 1.5f); var s = new Stance { FootL = new Vector3(-.105f, 0, .01f), FootR = new Vector3(.105f, 0, -.025f), FootLr = Quaternion.Euler(0, 9, 0), FootRr = Quaternion.Euler(0, -12, 0), Hip = new Vector3(sway * .028f, .897f - Mathf.Abs(sway) * .006f + breath * .0015f, .012f), HipR = Quaternion.Euler(0, sway * 4, -sway * 2.2f), ChestR = Quaternion.Euler(-1.5f + breath * .7f, -sway * 5 + Mathf.Sin(t * .23f) * 7 * k, sway * 2.4f), HeadR = Quaternion.Euler(Mathf.Sin(t * .37f) * 4 * k, Mathf.Sin(t * .23f) * 24 * k, Mathf.Sin(t * .6f) * 2 * k) };
            s.L = s.Hip + new Vector3(-.222f, -.035f + breath * .004f, -.04f); s.R = s.Hip + new Vector3(.222f, -.035f + breath * .004f, -.04f); s.Lr = Quaternion.Euler(-68, 14, 0); s.Rr = Quaternion.Euler(-68, -14, 0); return s;
        }
        public void Stand(float t, float k) { Pose(Idle(t, k)); }
        /// <summary>The same stance moved and turned on the floor.</summary>
        public static Stance Moved(Stance s, Vector3 by, Quaternion q) { s.Hip = by + q * s.Hip; s.L = by + q * s.L; s.R = by + q * s.R; s.FootL = by + q * s.FootL; s.FootR = by + q * s.FootR; s.HipR = q * s.HipR; s.ChestR = q * s.ChestR; s.HeadR = q * s.HeadR; s.Lr = q * s.Lr; s.Rr = q * s.Rr; s.FootLr = q * s.FootLr; s.FootRr = q * s.FootRr; return s; }
        public static Stance Mix(Stance a, Stance b, float k)
        {
            Func<Vector3, Vector3, Vector3> v = (x, y) => Vector3.Lerp(x, y, k); Func<Quaternion, Quaternion, Quaternion> q = (x, y) => Quaternion.Slerp(x, y, k); return new Stance { Hip = v(a.Hip, b.Hip), L = v(a.L, b.L), R = v(a.R, b.R), FootL = v(a.FootL, b.FootL), FootR = v(a.FootR, b.FootR), HipR = q(a.HipR, b.HipR), ChestR = q(a.ChestR, b.ChestR), HeadR = q(a.HeadR, b.HeadR), Lr = q(a.Lr, b.Lr), Rr = q(a.Rr, b.Rr), FootLr = q(a.FootLr, b.FootLr), FootRr = q(a.FootRr, b.FootRr) };
        }
        /// <summary>Turns a head towards something without wringing the neck. aim is in root space.</summary>
        public static Quaternion Look(Vector3 from, Vector3 aim, Quaternion body, float most = 62) { Vector3 d = Quaternion.Inverse(body) * (aim - from); if (d.sqrMagnitude < .01f) return body; float yaw = Mathf.Atan2(-d.x, -d.z) * Mathf.Rad2Deg, pitch = Mathf.Atan2(d.y, new Vector2(d.x, d.z).magnitude) * Mathf.Rad2Deg; return body * Quaternion.Euler(Mathf.Clamp(pitch, -28, 24), Mathf.Clamp(yaw, -most, most), 0); }
    }

    /// <summary>The person behind a table. Both hands rest on the table, reach for cards, the wheel or the dice dome, and tidy the chips now and then.</summary>
    public class Dealer : MonoBehaviour
    {
        class Arm { public Vector3 Rest, At, Vel, Goal, Slip, Off; public float Yaw, Until, Turned; public int Kind = Figure.Flat; public object Who; public bool Stuck; }
        Figure f; float phase, lean, twist, nextTidy; Station st; Quaternion look = Quaternion.identity; readonly Arm[] arm = { new Arm(), new Arm() }; Vector3[] tidy; readonly object self = new object(); float tidyAt = -1; int tidyFrom, tidyTo;
        /// <summary>left and right are where the hands rest, on the station.</summary>
        public static Dealer Make(Station s, Vector3 pos, Color c, Vector3 left, Vector3 right) { var g = Kit.Node(s.transform, "dealer", pos); var d = g.AddComponent<Dealer>(); d.f = new Figure(g.transform, c, true); d.phase = pos.x + s.Id * 1.7f; d.st = s; for (int i = 0; i < 2; i++) { var a = d.arm[i]; a.Rest = a.At = (i == 0 ? left : right) - pos; a.Off = Figure.Spot[Figure.Flat]; a.Turned = i == 0 ? -16 : 16; } d.nextTidy = 6 + s.Id * 1.3f % 7; d.Tick(0); return d; }
        /// <summary>Chips in the tray, for something to do.</summary>
        public void Tidy(params Vector3[] at) { tidy = at; }
        Vector3 Here(Vector3 station) { return transform.InverseTransformPoint(st.transform.TransformPoint(station)); }
        static bool Close(Vector3 a, Vector3 b, float d) { return (a - b).sqrMagnitude < d * d; }
        int HandOf(object who) { return who == null ? -1 : arm[0].Who == who ? 0 : arm[1].Who == who ? 1 : -1; }
        /// <summary>Sends a hand to a spot. False if the dealer is too far from you to matter, busy, or could never reach it.</summary>
        public bool Take(object who, Vector3 station, int kind = Figure.Slide)
        {
            if (Casino.I == null || !isActiveAndEnabled || Casino.I.HeadLocal(transform).sqrMagnitude > 90) return false; Vector3 p = Here(station); int i = p.x < -.12f ? 0 : 1; if (HandOf(who) < 0) foreach (var o in arm) if (o.Who != null && o.Who != self && Time.time < o.Until) return false; var a = arm[i]; if (new Vector2(p.x - (i == 0 ? -.176f : .176f), p.z).magnitude > .95f) return false; int was = HandOf(who); if (was >= 0 && was != i) arm[was].Who = null; a.Who = who; a.Goal = p; a.Kind = kind; a.Until = Time.time + .5f; a.Stuck = false; return true;
        }
        /// <summary>The hand has arrived.</summary>
        public bool There(object who) { int i = HandOf(who); return i < 0 || Close(arm[i].At, arm[i].Goal, .022f); }
        /// <summary>Moves something the hand holds. False once it is out of the arm's reach, and then the hand lets go.</summary>
        public bool Drag(object who, Vector3 station)
        {
            int i = HandOf(who); if (i < 0) return false; var a = arm[i]; Vector3 p = Here(station); if (!a.Stuck) { a.Stuck = true; a.Slip = a.At - p; } a.Goal = p; a.Until = Time.time + .3f; if (Close(f.Touch(i, a.Kind), a.At, .05f)) return true; Let(who); return false;
        }
        public void Let(object who, float linger = .14f) { int i = HandOf(who); if (i < 0) return; var a = arm[i]; a.Stuck = false; a.Until = Time.time + linger; a.Kind = Figure.Rest; a.Goal = a.At + new Vector3(0, .035f, .01f); }
        public Vector3 Fingertips(object who) { int i = HandOf(who); return i < 0 ? Vector3.zero : st.transform.InverseTransformPoint(transform.TransformPoint(f.Touch(i, arm[i].Kind))); }
        public Figure Body { get { return f; } }
        void OnDisable() { foreach (var a in arm) { a.Who = null; a.Stuck = false; } }
        void Update() { if (Casino.I == null || Casino.I.HeadLocal(transform).sqrMagnitude > 90) return; Tick(Time.deltaTime); }
        void Tick(float dt)
        {
            float s = Time.time + phase, now = Time.time; Tidying(now); var p = Figure.Idle(s, .4f); Vector3 aim = Vector3.zero; bool busy = false; float want = 0;
            for (int i = 0; i < 2; i++)
            {
                var a = arm[i]; if (a.Who != null && now > a.Until) { a.Who = null; a.Stuck = false; } bool on = a.Who != null; if (!on) a.Kind = Figure.Flat; Vector3 goal = on ? a.Goal : a.Rest; float far = new Vector2(goal.x - a.At.x, goal.z - a.At.z).magnitude;
                if (a.Stuck) { a.Slip *= Mathf.Exp(-dt * 30); a.At = goal + a.Slip; a.Vel = Vector3.zero; } else if (dt > 0) a.At = Vector3.SmoothDamp(a.At, goal, ref a.Vel, on ? .055f : .16f, 9, dt); if (on && a.Who != self) { busy = true; aim = a.At; want = Mathf.Clamp(a.At.x * 26, -26, 26) + (i == 0 ? 6 : -6); }
                float side = i == 0 ? -.176f : .176f, yaw = on ? Mathf.Clamp(Mathf.Atan2(-(a.At.x - side), Mathf.Max(.12f, -a.At.z)) * Mathf.Rad2Deg, -55, 55) : i == 0 ? -16 : 16; float ease = dt <= 0 ? 1 : 1 - Mathf.Exp(-dt * 13); a.Turned = Mathf.Lerp(a.Turned, yaw, ease); a.Off = Vector3.Lerp(a.Off, Figure.Spot[a.Kind], ease); var q = Quaternion.Euler(0, a.Turned, 0); Vector3 at = a.At + Vector3.up * (a.Stuck ? 0 : Mathf.Min(.05f, far * .3f)) - q * a.Off; if (i == 0) { p.L = at; p.Lr = q; } else { p.R = at; p.Rr = q; } f.Grip(i, a.Kind, dt, 16);
            }
            float soft = dt <= 0 ? 1 : 1 - Mathf.Exp(-dt * 11); twist = Mathf.Lerp(twist, want, soft); p.ChestR = Quaternion.Euler(0, -twist, 0) * p.ChestR; p.HipR = Quaternion.Euler(0, -twist * .3f, 0) * p.HipR; lean = Mathf.Lerp(lean, Figure.LeanFor(p), dt <= 0 ? 1 : 1 - Mathf.Exp(-dt * 16)); p = Figure.Leaned(p, lean);
            Vector3 eye = Figure.HeadAt(p); var to = Figure.Look(eye, busy ? aim : tidyAt >= 0 ? arm[0].At : Casino.I != null && Casino.I.Host != null ? Casino.I.HeadLocal(transform) : eye + Vector3.back, p.ChestR); look = dt <= 0 ? to : Quaternion.Slerp(look, to, 1 - Mathf.Exp(-dt * 6)); p.HeadR = look; f.Pose(p);
        }
        /// <summary>Between hands the dealer runs a finger along a row of chips.</summary>
        void Tidying(float now)
        {
            if (tidy == null || tidy.Length < 2) return; var a = arm[0]; if (tidyAt < 0) { if (now < nextTidy || arm[0].Who != null || arm[1].Who != null) return; tidyFrom = UnityEngine.Random.Range(0, tidy.Length); tidyTo = (tidyFrom + 1 + UnityEngine.Random.Range(0, tidy.Length - 1)) % tidy.Length; tidyAt = now; a.Who = self; a.Kind = Figure.Slide; }
            float t = now - tidyAt; if (a.Who != self || t > 2.6f) { if (a.Who == self) a.Who = null; tidyAt = -1; nextTidy = now + UnityEngine.Random.Range(7f, 16f); return; } a.Until = now + .3f; a.Goal = Here(Vector3.Lerp(tidy[tidyFrom], tidy[tidyTo], Kit.Ease(Mathf.Clamp01((t - .7f) / 1.3f))));
        }
    }

    /// <summary>Quiet guests and the barkeeper, with a little idle motion.</summary>
    public class Guest : MonoBehaviour
    {
        protected Figure f; protected float ph; int kind; Transform glass, cloth; Quaternion look = Quaternion.identity; bool lookSet;
        static Guest New(Transform hall, Type type, Vector3 at, float yaw, Color c, int kind, bool vest = false) { var g = Kit.Node(hall, "guest", at, Quaternion.Euler(0, yaw, 0)); var q = (Guest)g.AddComponent(type); q.kind = kind; q.f = new Figure(g.transform, c, vest, true, kind == 1); q.ph = at.x * 3 + at.z; return q; }
        public static Guest Make(Transform hall, float x, float z, float yaw, Color c) { var q = New(hall, typeof(Guest), new Vector3(x, 0, z), yaw, c, 0); q.Tick(0); return q; }
        /// <summary>Someone on a bar stool with a neighbour to chat with. The seat is .8 m high. side is -1 or 1: where the neighbour sits, seen from this guest.</summary>
        public static void Seat(Transform hall, float x, float z, Color c, int style, int side, float phase) { var q = New(hall, typeof(Guest), new Vector3(x, 0, z), 180, c, 1); q.style = style; q.side = side; q.ph = phase; q.glass = Glass(q, Color.Lerp(c, Color.white, .35f)); q.Tick(0); }
        /// <summary>The barkeeper, polishing a glass.</summary>
        public static void Keeper(Transform hall, float x, float z, Color c) { var q = New(hall, typeof(Guest), new Vector3(x, 0, z), 0, c, 2, true); q.glass = Glass(q, Mat.Hex(0xcfe4ff)); var b = new MB { K = new Mat(Mat.Hex(0xf4f1ea), .15f) }; /* a cloth bunched over the rim, its corner hanging from the hand */ b.Sheet((u, w) => { float a = u * Mathf.PI * 2, k = Mathf.Clamp01(w / .62f), d = Mathf.Max(0, w - .62f) / .38f, e = k * Mathf.PI / 2, r = .0368f * Mathf.Sin(e) + d * .004f * (1 + Mathf.Sin(a * 7)), long1 = .016f + .05f * Mathf.Pow(Mathf.Clamp01(Mathf.Cos(a - .5f)), 6); return new Vector3(Mathf.Sin(a) * r, .0368f * Mathf.Cos(e) - d * long1, Mathf.Cos(a) * r); }, 42, 12, .0012f); q.cloth = b.Go(q.transform, "cloth").transform; q.Tick(0); }
        static Transform Glass(Guest q, Color c) { var b = new MB(); HallBuilder.Tumbler(b, Vector3.down * .05f, c); return b.Go(q.transform, "glass").transform; }
        protected Quaternion Gaze(Vector3 eye, Quaternion body, Quaternion idle, float dt) { Vector3 h = Casino.I.HeadLocal(transform); var want = h.sqrMagnitude < 12 && h.z < -.2f ? Figure.Look(eye, h, body) : idle; look = !lookSet || dt <= 0 ? want : Quaternion.Slerp(look, want, 1 - Mathf.Exp(-dt * 3)); lookSet = true; return look; }
        void Update() { if (Casino.I == null || Casino.I.HeadLocal(transform).sqrMagnitude > 200) return; Tick(Time.deltaTime); }
        protected virtual void Tick(float dt) { float t = Time.time + ph; if (kind == 1) Sit(t, dt); else if (kind == 2) Polish(t, dt); else f.Pose(Chat(t, dt)); }
        /// <summary>Standing about: shifting weight, looking round, and now and then talking with one hand.</summary>
        protected Figure.Stance Chat(float t, float dt)
        {
            var p = Figure.Idle(t, 1); float u = Mathf.Repeat(t * .07f, 1), talk = Kit.Ease(Mathf.Clamp01(Mathf.Min(u / .08f, (.42f - u) / .1f))); Vector3 hand = new Vector3(.16f + Mathf.Sin(t * 2.3f) * .03f, 1.17f + Mathf.Sin(t * 3.1f) * .035f, -.27f + Mathf.Sin(t * 1.7f) * .02f); p.R = Vector3.Lerp(p.R, hand, talk); p.Rr = Quaternion.Slerp(p.Rr, Quaternion.Euler(18 + Mathf.Sin(t * 2.7f) * 10, 24, -55), talk); if (Casino.I != null && Casino.I.Host != null) p.HeadR = Gaze(p.Hip + Vector3.up * .76f, p.ChestR, p.HeadR, dt); return p;
        }
        /// <summary>Puts a hand round a glass. turn swings the fingers inwards, so the hand carries on from the forearm as the elbow moves out.</summary>
        static void Hold(int hand, ref Figure.Stance p, Vector3 g, Quaternion lean, float turn) { Vector3 at; Quaternion q; float o = hand == 1 ? 1 : -1; Figure.Around(hand, Figure.Glass, g, lean * Quaternion.Euler(0, turn * o, 0) * Quaternion.LookRotation(Vector3.left * o), out at, out q); if (hand == 0) { p.L = at; p.Lr = q; } else { p.R = at; p.Rr = q; } }
        const float Counter = 1.115f, Middle = .05f; // the bar top, and the middle of a tumbler
        // Guests sit in pairs and share one half minute: a sip each, a chat where they take turns, a laugh, a toast, another sip, a quiet moment.
        int style, side; const float Round = 30, Apart = 1.3f; float clinked;
        static float Span(float t, float a, float b, float ramp) { return Kit.Ease(Mathf.Clamp01(Mathf.Min((t - a) / ramp, (b - t) / ramp))); }
        static readonly float[] Bow = { -16, -5, 2, -20 }, Swivel = { 24, 15, 34, 12 }, Tempo = { 2.1f, 3.0f, 1.6f, 2.5f };
        /// <summary>style 0 leans on the bar with a forearm, 1 sits up straight and taps the counter, 2 slouches with a hand on the leg and a foot on the stool, 3 rests the chin in a hand. side is where the other one sits.</summary>
        void Sit(float t, float dt)
        {
            float T = Mathf.Repeat(t, Round); bool first = side < 0; int d = first ? 0 : 1, o = 1 - d; float os = -side, a = first ? 1 : 4, b = first ? 23.2f : 23.7f; // d is the hand with the glass, on the neighbour's side
            float up = Mathf.Max(Span(T, a, a + 4.6f, 1.25f), Span(T, b, b + 4.4f, 1.25f)), tip = Mathf.Max(Span(T, a + 1.15f, a + 3.4f, .7f), Span(T, b + 1.15f, b + 3.2f, .7f)), chat = Span(T, 9, 22.6f, 1), toast = Span(T, 19.3f, 22.3f, .95f), laugh = Span(T, 16.8f, 19, .4f); float talk = first ? Mathf.Max(Span(T, 9.6f, 12.4f, .5f), Span(T, 15, 16.9f, .45f)) : Span(T, 12.3f, 15.2f, .5f), hear = chat * (1 - talk) * (1 - toast);
            float beat = Tempo[style], breath = Mathf.Sin(t * (1.2f + style * .13f)), shake = laugh * Mathf.Sin(t * 27) * (style == 2 ? 2.2f : 1.4f), nod = hear * Mathf.Max(0, Mathf.Sin(t * 1.3f + style)) * Mathf.Sin(t * 6.5f) * 5, quiet = (1 - up) * (1 - chat);
            Quaternion spin = Quaternion.Euler(0, -side * Swivel[style] * chat * (1 - .75f * toast) + Mathf.Sin(t * (.21f + style * .05f) + style) * (style == 2 ? 9 : 4) * quiet, 0); var p = new Figure.Stance { Hip = new Vector3(0, .905f, style == 0 || style == 3 ? .0f : .03f), HipR = spin * Quaternion.Euler(style == 2 ? 4 : -4, 0, 0), FootLr = Quaternion.Euler(0, 6, 0), FootRr = Quaternion.Euler(0, -6, 0) };
            p.ChestR = spin * Quaternion.Euler(Mathf.Lerp(Bow[style], Bow[style] * .45f - 2, Mathf.Max(up, chat * .7f)) + breath * .7f + shake + laugh * 3, -side * 14 * chat + Mathf.Sin(t * (.27f + style * .06f)) * 4 * quiet, side * (3 * chat - 13 * toast) + Mathf.Sin(t * .5f + style) * 1.4f + talk * Mathf.Sin(t * beat) * 1.6f);
            p.FootL = new Vector3(style == 1 ? -.16f : style == 3 ? .035f : -.12f, .285f, style == 3 ? -.42f : -.4f); p.FootR = new Vector3(style == 1 ? .16f : style == 3 ? -.045f : .12f, .285f, style == 3 ? -.36f : -.4f); if (style == 2) { var foot = new Vector3(os * .11f, .315f, -.13f); if (o == 0) p.FootL = foot; else p.FootR = foot; }
            Vector3 eye = Figure.HeadAt(p) , mate = new Vector3(side * Apart, 1.62f, -.06f); var idle = p.ChestR * Quaternion.Euler(-Bow[style] * .7f + Mathf.Sin(t * .37f + style) * 4 + 5 * tip, Mathf.Sin(t * (.19f + style * .04f) + style * 2) * 30 * quiet, 0); var want = Quaternion.Slerp(idle, Figure.Look(eye, mate, p.ChestR, 70) * Quaternion.Euler(nod + talk * Mathf.Sin(t * beat * 1.3f) * 4 + laugh * 9, 0, talk * Mathf.Sin(t * beat * .7f) * 5 - side * hear * 4), chat); if (quiet > .99f && Casino.I != null && Casino.I.Host != null) { Vector3 h = Casino.I.HeadLocal(transform); if (h.sqrMagnitude < 5) want = Quaternion.Slerp(want, Figure.Look(eye, h, p.ChestR), .85f); } look = !lookSet || dt <= 0 ? want : Quaternion.Slerp(look, want, 1 - Mathf.Exp(-dt * 7)); lookSet = true; p.HeadR = look;
            // the glass: on the bar, at the mouth, or against the neighbour's
            Vector3 mouth = Figure.HeadAt(p) + p.HeadR * new Vector3(0, -.074f, -.096f), stand = new Vector3(side * (.17f + style * .012f), Counter + Middle, -.555f - (style == 1 ? .03f : 0)); Quaternion face = Quaternion.Slerp(Quaternion.identity, Quaternion.Euler(0, p.HeadR.eulerAngles.y, 0), up), tilt = face * Quaternion.Euler(Mathf.Lerp(20 * up, 54, tip), 0, 0); Vector3 drink = mouth - tilt * new Vector3(0, .102f - Middle, .029f) + face * Vector3.back * (.02f * (1 - tip));
            Vector3 g = Vector3.Lerp(stand, drink, up) + Vector3.back * (Mathf.Sin(up * Mathf.PI) * .05f) + Vector3.up * (Mathf.Sin(up * Mathf.PI) * .02f); float hit = Span(T, 20.1f, 21.3f, .35f); Vector3 cheers = new Vector3(side * (Apart / 2 - .0405f - .07f * (1 - hit)), 1.4f + .015f * hit, -.3f); g = Vector3.Lerp(g, cheers, toast) + Vector3.up * (Mathf.Sin(toast * Mathf.PI) * .03f); tilt = Quaternion.Slerp(tilt, Quaternion.Euler(0, 0, -side * 11), toast); Hold(d, ref p, g, tilt, Mathf.Lerp(Mathf.Lerp(6, 58, up), -38, toast)); f.Grip(d, Figure.Glass, dt);
            if (hit > .97f && t - clinked > 5 && dt > 0) { clinked = t; if (first && Casino.I != null && Casino.I.HeadLocal(transform).sqrMagnitude < 40) Casino.I.Sfx.Play("plink2", transform.TransformPoint(cheers), .22f, 1.7f); }
            // the other hand: a place of its own to rest, and gestures while talking
            Vector3 at; Quaternion q; int kind = Figure.Flat; if (style == 2) { Figure.Around(o, Figure.Flat, spin * new Vector3(os * .125f, 0, -.2f) + Vector3.up * .992f, spin * Quaternion.Euler(-14, os * 12, 0), out at, out q); }
            else if (style == 3) { Quaternion palm = p.HeadR * Quaternion.LookRotation(new Vector3(0, -1, .25f), new Vector3(os, 0, -.35f)); at = Figure.HeadAt(p) + p.HeadR * new Vector3(os * .088f, -.055f, -.06f) + palm * new Vector3(0, .036f, .075f); q = palm; }
            else Figure.Around(o, Figure.Flat, new Vector3(os * (style == 0 ? .07f : .19f), Counter + .001f + (style == 1 ? Mathf.Max(0, Mathf.Sin(t * 9)) * .012f * quiet : 0), style == 0 ? -.56f : -.585f), Quaternion.Euler(0, os * (style == 0 ? 58 : 12), 0), out at, out q);
            float free = Mathf.Max(talk, laugh * (style == 1 ? .0f : style == 3 ? .9f : 0), style == 3 ? Mathf.Max(chat, up) : 0); if (free > 0)
            {   // everyone talks with a hand in their own way
                Vector3 wave = style == 0 ? new Vector3(Mathf.Sin(t * beat) * .05f, Mathf.Sin(t * beat * 1.4f) * .05f, 0) : style == 1 ? new Vector3(Mathf.Sin(t * beat * .8f) * .09f, Mathf.Sin(t * beat * 1.7f) * .035f, Mathf.Cos(t * beat * .8f) * .04f) : style == 2 ? new Vector3(0, Mathf.Sin(t * beat) * .07f, Mathf.Sin(t * beat * .5f) * .04f) : new Vector3(Mathf.Sin(t * beat * .6f) * .06f, Mathf.Sin(t * beat * 2) * .03f, -.02f); wave *= talk; Vector3 air = p.Hip + spin * new Vector3(os * (.23f + style * .012f), style == 2 ? .27f : .34f, -.32f) + wave; if (style == 3 && talk < 1) air = Vector3.Lerp(new Vector3(os * .2f, Counter + .06f, -.52f), air, talk); Quaternion open = spin * Quaternion.Euler(16 + Mathf.Sin(t * beat * 1.4f) * 14, os * 20, -os * (style == 1 ? 25 : style == 2 ? 105 : 65)); float k = Kit.Ease(free); at = Vector3.Lerp(at, air, k) + Vector3.up * (Mathf.Sin(k * Mathf.PI) * .04f); q = Quaternion.Slerp(q, open, k); if (k > .4f) kind = Figure.Rest;
            }
            if (o == 0) { p.L = at; p.Lr = q; } else { p.R = at; p.Rr = q; } f.Grip(o, kind, dt, 9); f.Pose(p); f.Carry(d, Figure.Glass, glass, Vector3.zero);
        }
        /// <summary>Holds a glass low in one hand and turns a cloth over its rim with the other. Now and then the glass goes up to the light.</summary>
        void Polish(float t, float dt)
        {
            var p = Figure.Idle(t, .6f); float u = Mathf.Repeat(t * .085f, 1), show = Kit.Ease(Mathf.Clamp01(Mathf.Min((u - .7f) / .07f, (.97f - u) / .07f))), wipe = 1 - show, turn = Mathf.Sin(t * 4.4f) * 30 * wipe; Vector3 g = Vector3.Lerp(new Vector3(-.045f, 1.2f, -.3f), new Vector3(-.12f, 1.52f, -.36f), show) + Vector3.up * (Mathf.Sin(t * 4.4f) * .003f * wipe); Quaternion lean = Quaternion.Slerp(Quaternion.Euler(12, 0, -34), Quaternion.Euler(-14 + Mathf.Sin(t * 1.3f) * 10, 0, -12 + Mathf.Sin(t * .9f) * 14), show); Vector3 up = lean * Vector3.up;
            Hold(0, ref p, g - up * .024f, lean, Mathf.Lerp(40, 20, show)); Vector3 rp, low; Quaternion rr, lowR; Figure.Around(1, Figure.Cup, g + up * .041f, Quaternion.AngleAxis(turn, up) * Quaternion.LookRotation(Vector3.ProjectOnPlane(new Vector3(.75f, .1f, .66f), up), up), out rp, out rr); Figure.Around(1, Figure.Cup, new Vector3(.2f, 1.09f, -.26f), Quaternion.Euler(0, 24, 20), out low, out lowR); p.R = Vector3.Lerp(rp, low, show); p.Rr = Quaternion.Slerp(rr, lowR, show); f.Grip(0, Figure.Glass, dt); f.Grip(1, Figure.Cup, dt);
            var work = Figure.Look(Figure.HeadAt(p), g, p.ChestR); p.HeadR = Casino.I == null || Casino.I.Host == null || show > .05f ? (look = Quaternion.Slerp(look, work, dt <= 0 ? 1 : 1 - Mathf.Exp(-dt * 5))) : Gaze(p.Hip + Vector3.up * .76f, p.ChestR, work, dt); f.Pose(p); f.Carry(0, Figure.Glass, glass, Vector3.down * .024f); f.Carry(1, Figure.Cup, cloth, Vector3.zero);
        }
    }
}
