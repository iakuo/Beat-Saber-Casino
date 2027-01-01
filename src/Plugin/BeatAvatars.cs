using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using BeatSaber.BeatAvatarAdapter;
using BeatSaber.BeatAvatarSDK;
using UnityEngine;
using UnityEngine.AddressableAssets;
using Zenject;

namespace BeatGamesCasino
{
    /// <summary>Draws other players as the avatar they made in Beat Saber, using the game's own avatar model. Your own look is sent as part names and colours only.</summary>
    internal class BeatAvatars : IWardrobe
    {
        readonly DiContainer box; readonly AvatarDataModel model; static Task<GameObject> prefab; bool asked, warned;
        public byte[] Mine { get; private set; }
        public BeatAvatars(DiContainer box, AvatarDataModel model) { this.box = box; this.model = model; }

        /// <summary>Reads your avatar, loading it first if the game has not needed it yet.</summary>
        public async void Refresh()
        {
            if (model == null || asked) return; asked = true;
            try { if (model.avatarData == null || string.IsNullOrEmpty(model.avatarData.clothesId)) await model.LoadAsync(); if (await model.RequestIsAvatarCreatedAsync() && model.avatarData != null) { var b = Pack(model.avatarData); if (Mine == null || !Mine.SequenceEqual(b)) Plugin.Log.Info("Using your Beat Saber avatar in the casino"); Mine = b; } else { Mine = null; if (!warned) { warned = true; Plugin.Log.Info("No Beat Saber avatar made yet, others will see the simple casino figure"); } } }
            catch (Exception e) { if (!warned) { warned = true; Plugin.Log.Warn("Your avatar could not be read: " + e.Message); } }
            asked = false;
        }
        float nextOwn;
        /// <summary>Your avatar for the mirror, or null if you have not made one. Looks for changes now and then.</summary>
        public byte[] Own() { if (Time.unscaledTime > nextOwn) { nextOwn = Time.unscaledTime + 10; Refresh(); } return Mine; }
        // ---- the dressing corner. It works on a copy; the avatar of the game only changes with Save
        static readonly System.Reflection.BindingFlags Any = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance; AvatarPartsModel parts; AvatarData draft; byte[] before, packed; bool off;
        public bool Ready
        {
            get
            {
                if (off || model == null) return false; if (draft != null) return true; if (asked) return false;
                try
                {
                    if (parts == null) { parts = typeof(AvatarDataModel).GetField("_avatarPartsModel", Any).GetValue(model) as AvatarPartsModel; if (parts == null) throw new MissingMemberException("avatar parts"); }
                    if (model.avatarData == null || string.IsNullOrEmpty(model.avatarData.clothesId)) { if (Time.unscaledTime > nextOwn) { nextOwn = Time.unscaledTime + 3; Refresh(); } if (model.avatarData == null) return false; }
                    draft = model.avatarData.Clone(); if (string.IsNullOrEmpty(draft.clothesId)) AvatarRandomizer.RandomizeAll(draft, parts); before = Mine != null ? Pack(model.avatarData) : new byte[0]; Touch(); return true;
                }
                catch (Exception e) { off = true; Plugin.Log.Warn("The avatar editor is turned off: " + e.Message); return false; }
            }
        }
        void Touch() { packed = Pack(draft); }
        public byte[] Look { get { return packed; } }
        public bool Changed { get { return draft != null && !Dresser.Same(packed, before); } }
        /// <summary>One kind of part: its size, where an id is in it, and the id at a place.</summary>
        void Kind(int part, out int n, out Func<string, int> where, out Func<int, string> id)
        {
            switch (part)
            {
                case 0: Of(parts.headTopCollection, out n, out where, out id); return; case 1: Of(parts.glassesCollection, out n, out where, out id); return; case 2: Of(parts.facialHairCollection, out n, out where, out id); return; case 3: Of(parts.eyesCollection, out n, out where, out id); return;
                case 4: Of(parts.mouthCollection, out n, out where, out id); return; case 5: Of(parts.handsCollection, out n, out where, out id); return; case 6: Of(parts.clothesCollection, out n, out where, out id); return; default: n = parts.skinColors.Length; where = parts.GetColorIndexById; id = i => parts.skinColors[i].id; return;
            }
        }
        static void Of<T>(AvatarPartCollection<T> c, out int n, out Func<string, int> where, out Func<int, string> id) where T : UnityEngine.Object, IAvatarPart { n = c.count; where = c.GetIndexById; id = i => c.GetByIndex(i).id; }
        string Id(int p) { return p == 0 ? draft.headTopId : p == 1 ? draft.glassesId : p == 2 ? draft.facialHairId : p == 3 ? draft.eyesId : p == 4 ? draft.mouthId : p == 5 ? draft.handsId : p == 6 ? draft.clothesId : draft.skinColorId; }
        public int Count(int part) { int n; Func<string, int> w; Func<int, string> id; Kind(part, out n, out w, out id); return n; }
        public int Index(int part) { int n; Func<string, int> w; Func<int, string> id; Kind(part, out n, out w, out id); try { return Mathf.Clamp(w(Id(part)), 0, Math.Max(0, n - 1)); } catch (Exception) { return 0; } }
        public void Step(int part, int d)
        {
            int n; Func<string, int> w; Func<int, string> id; Kind(part, out n, out w, out id); if (n == 0) return; string s = id((Index(part) + d + n) % n); switch (part) { case 0: draft.headTopId = s; break; case 1: draft.glassesId = s; break; case 2: draft.facialHairId = s; break; case 3: draft.eyesId = s; break; case 4: draft.mouthId = s; break; case 5: draft.handsId = s; break; case 6: draft.clothesId = s; break; default: draft.skinColorId = s; break; } Touch();
        }
        public int Slots(int part) { return part == 0 ? 2 : part == 6 ? 3 : part == 1 || part == 2 || part == 5 ? 1 : 0; }
        public Color Get(int part, int slot) { return part == 0 ? slot == 0 ? draft.headTopPrimaryColor : draft.headTopSecondaryColor : part == 1 ? draft.glassesColor : part == 2 ? draft.facialHairColor : part == 5 ? draft.handsColor : slot == 0 ? draft.clothesPrimaryColor : slot == 1 ? draft.clothesSecondaryColor : draft.clothesDetailColor; }
        public void Paint(int part, int slot, Color c)
        {
            if (part == 0) { if (slot == 0) draft.headTopPrimaryColor = c; else draft.headTopSecondaryColor = c; } else if (part == 1) draft.glassesColor = c; else if (part == 2) draft.facialHairColor = c; else if (part == 5) draft.handsColor = c; else if (part == 6) { if (slot == 0) draft.clothesPrimaryColor = c; else if (slot == 1) draft.clothesSecondaryColor = c; else draft.clothesDetailColor = c; } Touch();
        }
        public void Random() { AvatarRandomizer.RandomizeAll(draft, parts); Touch(); }
        public void Undo() { draft = null; }
        static void Copy(AvatarData a, AvatarData to)
        {
            to.headTopId = a.headTopId; to.glassesId = a.glassesId; to.facialHairId = a.facialHairId; to.handsId = a.handsId; to.clothesId = a.clothesId; to.eyesId = a.eyesId; to.mouthId = a.mouthId; to.skinColorId = a.skinColorId; to.headTopPrimaryColor = a.headTopPrimaryColor; to.headTopSecondaryColor = a.headTopSecondaryColor; to.glassesColor = a.glassesColor; to.facialHairColor = a.facialHairColor; to.handsColor = a.handsColor; to.clothesPrimaryColor = a.clothesPrimaryColor; to.clothesSecondaryColor = a.clothesSecondaryColor; to.clothesDetailColor = a.clothesDetailColor;
        }
        bool saving;
        public async void Save(Action<bool> done)
        {
            if (saving || draft == null) return; saving = true; var old = model.avatarData.Clone(); var want = draft; bool ok = false;
            try { Copy(want, model.avatarData); await model.SaveAsync(); ok = true; before = Mine = Pack(want); Plugin.Log.Info("Saved your avatar from the dressing corner"); }
            catch (Exception e) { Copy(old, model.avatarData); Plugin.Log.Warn("The avatar could not be saved: " + e); }
            saving = false; done(ok);
        }
        static void Put(BinaryWriter w, string s) { w.Write(s ?? ""); }
        static void Put(BinaryWriter w, Color c) { Color32 q = c; w.Write(q.r); w.Write(q.g); w.Write(q.b); }
        static string Str(BinaryReader r) { string s = r.ReadString(); if (s.Length > 64) throw new InvalidDataException("avatar part name"); return s; }
        static Color Col(BinaryReader r) { return new Color32(r.ReadByte(), r.ReadByte(), r.ReadByte(), 255); }
        static byte[] Pack(AvatarData a)
        {
            var ms = new MemoryStream(); var w = new BinaryWriter(ms); foreach (var s in new[] { a.headTopId, a.glassesId, a.facialHairId, a.handsId, a.clothesId, a.skinColorId, a.eyesId, a.mouthId }) Put(w, s); foreach (var c in new[] { a.headTopPrimaryColor, a.headTopSecondaryColor, a.glassesColor, a.facialHairColor, a.handsColor, a.clothesPrimaryColor, a.clothesSecondaryColor, a.clothesDetailColor }) Put(w, c); w.Flush(); return ms.ToArray();
        }
        static AvatarData Unpack(byte[] b)
        {
            var r = new BinaryReader(new MemoryStream(b)); return new AvatarData { headTopId = Str(r), glassesId = Str(r), facialHairId = Str(r), handsId = Str(r), clothesId = Str(r), skinColorId = Str(r), eyesId = Str(r), mouthId = Str(r), headTopPrimaryColor = Col(r), headTopSecondaryColor = Col(r), glassesColor = Col(r), facialHairColor = Col(r), handsColor = Col(r), clothesPrimaryColor = Col(r), clothesSecondaryColor = Col(r), clothesDetailColor = Col(r) };
        }
        /// <summary>The first byte of a look says whether the suit is worn.</summary>
        public IBody Make(Transform hall, byte[] look) { return new Body(this, hall, look); }
        static byte[] Bare(byte[] look) { var o = new byte[look.Length - 1]; Array.Copy(look, 1, o, 0, o.Length); return o; }

        static async Task<GameObject> Prefab()
        {
            var s = Resources.FindObjectsOfTypeAll<BeatAvatarSystemSettings>().FirstOrDefault(); if (s == null) throw new InvalidOperationException("the game's avatar settings are not loaded"); var g = await Addressables.LoadAssetAsync<GameObject>(s.avatarGameplayPrefab.RuntimeKey).Task; if (g == null) throw new InvalidOperationException("the game's avatar model did not load"); return g;
        }

        class Body : IBody
        {
            GameObject go, suit; Renderer clothes; BeatAvatarVisualController dress; byte[] now; BeatAvatarPoseController pose; Transform head; Vector3 headSize; bool dead; static readonly System.Reflection.FieldInfo HeadField = typeof(BeatAvatarPoseController).GetField("_headTransform", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance); public bool Ready { get; private set; }
            static readonly System.Reflection.FieldInfo ClothesField = typeof(BeatAvatarVisualController).GetField("_bodyMeshFilter", Any);
            public Body(BeatAvatars o, Transform hall, byte[] look) { Unpack(Bare(look)); /* a bad one fails here */ now = look; Load(o, hall); }
            /// <summary>Changes clothes without making the model again.</summary>
            public void Look(byte[] look) { now = look; if (Ready) try { Wear(); } catch (Exception e) { Plugin.Log.Debug("avatar look: " + e.Message); } }
            void Wear()
            {
                dress.UpdateAvatarVisual(Unpack(Bare(now))); dress.SetLightColor(Color.white); bool on = (now[0] & 1) != 0 && clothes != null; if (on && suit == null) suit = Suit.On(clothes.transform); if (suit != null) suit.SetActive(on); if (clothes != null) clothes.forceRenderingOff = on;
                if (own && head != null) foreach (var r in head.GetComponentsInChildren<Renderer>(true)) r.gameObject.layer = Casino.ThirdPerson;
            }
            bool own; public void Own() { own = true; if (Ready) Wear(); }
            async void Load(BeatAvatars o, Transform hall)
            {
                GameObject hold = null;
                try
                {
                    if (prefab == null || prefab.IsFaulted) prefab = Prefab(); var p = await prefab; if (dead || hall == null) return; hold = new GameObject("avatar") { layer = Kit.Layer }; hold.SetActive(false); hold.transform.SetParent(hall, false); go = UnityEngine.Object.Instantiate(p, hold.transform, false);
                    // keep the model and its colouring; the parts that follow a game lobby's players have nothing to follow here
                    foreach (var m in go.GetComponentsInChildren<MonoBehaviour>(true)) if (m != null && !m.GetType().Namespace.StartsWithSafe("BeatSaber.BeatAvatarSDK")) UnityEngine.Object.DestroyImmediate(m);
                    var look = go.GetComponentInChildren<BeatAvatarVisualController>(true); pose = go.GetComponentInChildren<BeatAvatarPoseController>(true); if (look == null || pose == null) throw new MissingMemberException("avatar model parts"); head = HeadField == null ? null : HeadField.GetValue(pose) as Transform; if (head != null) headSize = head.localScale; o.box.Inject(look); foreach (var m in go.GetComponentsInChildren<MonoBehaviour>(true)) if (m != null && m != look) try { o.box.Inject(m); } catch (Exception e) { Plugin.Log.Debug("avatar part left out: " + m.GetType().Name + ", " + e.Message); if (m != pose) m.enabled = false; }
                    foreach (var t in go.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = Kit.Layer; go.transform.localPosition = Vector3.zero; go.transform.localRotation = Quaternion.identity; go.SetActive(true); hold.SetActive(true); go = hold; dress = look; var cloth = ClothesField == null ? null : ClothesField.GetValue(look) as MeshFilter; clothes = cloth == null ? null : cloth.GetComponent<Renderer>(); Wear(); Ready = true;
                }
                catch (Exception e) { Plugin.Log.Warn("A Beat Saber avatar could not be shown, using the simple figure: " + e); Ready = false; if (hold != null) UnityEngine.Object.Destroy(hold); go = null; }
            }
            public void Pose(Vector3 h, Quaternion hr, Vector3 l, Quaternion lr, Vector3 r, Quaternion rr) { if (!Ready || pose == null) return; pose.UpdateTransforms(h, l, r, hr, lr, rr); if (head != null) head.localScale = headSize * Figure.Big; }
            public void Show(bool on) { if (go != null && Ready && go.activeSelf != on) go.SetActive(on); }
            public void Destroy() { dead = true; Ready = false; if (go != null) UnityEngine.Object.Destroy(go); go = null; }
        }
    }
    static class Text_ { public static bool StartsWithSafe(this string s, string p) { return s != null && s.StartsWith(p, StringComparison.Ordinal); } }
}
