using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using WorldTour.Core.Meta;

namespace WorldTour.World.Wardrobe
{
    /// <summary>
    /// Phase 11A (catalogue sweep), test only: made when the page URL has <c>wt_sweep</c> (with wt_test). The browser suite world_sweep.mjs drives it with
    /// <c>SendMessage('AvatarSweep', method, arg)</c> to put items on the Star one at a time through the real try-on path (<see cref="AvatarPreview.TryOn"/>, so the rig still
    /// applies at most one look a frame), point a camera at her and log what <see cref="AvatarSweepCheck"/> finds:
    /// <list type="bullet">
    /// <item><c>Base("default")</c>: the default look (nothing saved). Logs WT_SWEEP base.</item>
    /// <item><c>Wear("id|color|pattern")</c>: one item on the base look (a hair pick also sets the hair colour). Logs WT_SWEEP wear id=.. c=.. p=.. parts=.. applies=.. faults=..</item>
    /// <item><c>Combo("hair:x|hat:y|hc|n")</c>: a hair style under a hat (n = the style's part count without a hat). Logs WT_SWEEP combo ... faults=..</item>
    /// <item><c>View("slot|turn")</c> / <c>View("off")</c>: the sweep camera on the slot's part of her from a turn (degrees) round her. Logs WT_SWEEP view.</item>
    /// <item><c>Now("tag")</c>: what she wears now, slot by slot, without changing anything (after a reload). Logs WT_SWEEP_NOW tag slot=.. id=.. parts=.. faults=..</item>
    /// <item><c>Faces("tag")</c> (11A builder FACE): every face in the place (the Star, crew, townspeople, keepers, shopkeepers) through the game's own camera, so the quality
    /// level, SSAO, post and the time of day all count: each face is drawn as is, without its decal and with its head plain white, and <see cref="AvatarSweepCheck.FaceFaults"/>
    /// judges it against the skin tone (the Star's look; a crew head's own texture). Logs WT_FACE tag who=.. skin=.. face=.. head=.. white=.. q=.. faults=.. per face,
    /// then WT_FACE tag done n=.. bad=..</item>
    /// <item><c>FaceView("name")</c>: the game camera held on one face (the first whose name contains it) for a screenshot, until <c>View("off")</c>. Logs WT_FACE view.</item>
    /// <item><c>RiffView("")</c>: the game camera held on riff's face as the Editor closeup frames it, until <c>View("off")</c>. Logs WT_FACE riffview.</item>
    /// </list>
    /// Nothing is saved.
    /// </summary>
    public sealed class AvatarSweepHook : MonoBehaviour
    {
        public const string ObjectName = "AvatarSweep";
        AvatarLook _base;
        Camera _cam;
        readonly List<Canvas> _hidden = new List<Canvas>();
        int _busy;

        static bool Wanted
        {
            get { string u = Application.absoluteURL; return !string.IsNullOrEmpty(u) && u.IndexOf("wt_sweep", System.StringComparison.OrdinalIgnoreCase) >= 0; }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Make()
        {
            if (!Wanted) return;
            var g = new GameObject(ObjectName);
            DontDestroyOnLoad(g);
            g.AddComponent<AvatarSweepHook>();
            Debug.Log("WT_SWEEP_READY");
        }

        static WardrobeRig Rig { get { return AvatarPreview.Rig; } }
        static StarWardrobe Star { get { return Rig != null ? Rig.Star : null; } }

        static int Int(string s, int d) { int n; return int.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out n) ? n : d; }

        AvatarLook BaseLook()
        {
            if (_base != null) return _base.Clone();
            return Rig != null && Rig.CurrentAvatar != null ? Rig.CurrentAvatar.Clone() : AvatarLook.Default();
        }

        /// <summary>(SendMessage picks a method by name, so no other member of this class may be called Base, Wear, Combo, View or Now.)</summary>
        public void Base(string arg)
        {
            _base = AvatarLook.Default();
            StartCoroutine(Put(_base.Clone(), null, "base", -1));
        }

        public void Wear(string arg)
        {
            string[] a = (arg ?? "").Split('|');
            AvatarItem it = AvatarCatalogue.ById(a[0]);
            if (it == null) { Debug.Log("WT_SWEEP wear id=" + a[0] + " faults=unknown_item"); return; }
            int color = a.Length > 1 ? Int(a[1], 0) : 0, pattern = a.Length > 2 ? Int(a[2], 0) : 0;
            AvatarLook l = BaseLook();
            l.Set(it.Slot, new AvatarPick(it.Id, color, pattern));
            if (it.Slot == AvatarCatalogue.Hair) l.HairColor = color;
            StartCoroutine(Put(l, it.Slot, "wear id=" + it.Id + " c=" + color + " p=" + pattern, -1));
        }

        public void Combo(string arg)
        {
            string[] a = (arg ?? "").Split('|');
            if (a.Length < 2 || AvatarCatalogue.ById(a[0]) == null || AvatarCatalogue.ById(a[1]) == null) { Debug.Log("WT_SWEEP combo " + arg + " faults=unknown_item"); return; }
            AvatarLook l = BaseLook();
            int hc = a.Length > 2 ? Int(a[2], AvatarCatalogue.Chestnut) : AvatarCatalogue.Chestnut;
            l.Hair = new AvatarPick(a[0], hc, 0); l.HairColor = hc;
            l.Hat = new AvatarPick(a[1], AvatarCatalogue.Navy, 0);
            StartCoroutine(Put(l, AvatarCatalogue.Hair, "combo hair=" + a[0] + " hat=" + a[1], a.Length > 3 ? Int(a[3], 0) : 0));
        }

        IEnumerator Put(AvatarLook look, string slot, string what, int hairParts)
        {
            WardrobeRig rig = Rig;
            if (rig == null || rig.Star == null) { Debug.Log("WT_SWEEP " + what + " faults=no_star"); yield break; }
            _busy++;
            int before = rig.AppliedCount;
            AvatarPreview.TryOn(look);
            bool guitar = slot == AvatarCatalogue.Guitar;
            if (guitar || (rig.Star.GuitarShown && !guitar)) rig.ShowGuitar(guitar);
            int frames = 0;
            while (rig.AppliedCount == before && frames < 30) { frames++; yield return null; }
            int applied = rig.AppliedCount - before;
            yield return null;   // Destroy of the old parts lands at the end of the frame
            yield return null;
            _busy--;
            StarWardrobe w = rig.Star;
            if (slot == null) { Debug.Log("WT_SWEEP " + what + " applies=" + applied + " faults=" + AvatarSweepCheck.Join(AvatarSweepCheck.Leftovers(w))); yield break; }
            List<string> f = AvatarSweepCheck.Check(w, slot, w.AppliedAvatar ?? look);
            if (hairParts >= 0) f.AddRange(AvatarSweepCheck.HairUnderHat(w, w.AppliedAvatar ?? look, hairParts));
            if (applied > 1 + frames) f.Add("applies:" + applied);
            Debug.Log("WT_SWEEP " + what + " parts=" + AvatarSweepCheck.Renderers(w, slot).Count + " applies=" + applied + " faults=" + AvatarSweepCheck.Join(f));
        }

        public void View(string arg)
        {
            if (arg == "off" && _held != null) { ReleaseGameCamera(); ShowCanvases(); Debug.Log("WT_SWEEP view off"); return; }
            if (arg == "off" || Star == null)
            {
                if (_cam != null) Destroy(_cam.gameObject);
                _cam = null;
                ShowCanvases();
                Debug.Log("WT_SWEEP view off");
                return;
            }
            string[] a = arg.Split('|');
            float turn = 0f;
            if (a.Length > 1) float.TryParse(a[1], NumberStyles.Float, CultureInfo.InvariantCulture, out turn);
            if (_cam == null)
            {
                var g = new GameObject("SweepCam");
                g.transform.SetParent(transform, false);
                _cam = g.AddComponent<Camera>();
                _cam.depth = 90f;
                _cam.clearFlags = CameraClearFlags.SolidColor;
                _cam.backgroundColor = new Color(0.86f, 0.88f, 0.92f);
                _cam.allowHDR = false;
            }
            HideCanvases();
            AvatarSweepCheck.Frame(_cam, Star, a[0], turn);
            Debug.Log("WT_SWEEP view " + a[0] + " " + turn.ToString("0", CultureInfo.InvariantCulture));
        }

        public void Now(string tag)
        {
            StarWardrobe w = Star;
            if (w == null || w.AppliedAvatar == null) { Debug.Log("WT_SWEEP_NOW " + tag + " faults=no_star"); return; }
            AvatarLook l = w.AppliedAvatar;
            foreach (string slot in AvatarSweepCheck.Slots)
            {
                if (slot == AvatarCatalogue.Guitar) continue;   // the guitar is only out on the stage and at the mirror
                List<string> f = AvatarSweepCheck.Check(w, slot, l, false);
                Debug.Log("WT_SWEEP_NOW " + tag + " slot=" + slot + " id=" + l.Get(slot).Id + " c=" + l.Get(slot).Color + " p=" + l.Get(slot).Pattern + " hc=" + l.HairColor
                    + " parts=" + AvatarSweepCheck.Renderers(w, slot).Count + " faults=" + AvatarSweepCheck.Join(f));
            }
            Debug.Log("WT_SWEEP_NOW " + tag + " done leftovers=" + AvatarSweepCheck.Join(AvatarSweepCheck.Leftovers(w)));
        }

        /// <summary>The screen-space HUD, name tags and hints would sit over a cell or a face: hidden while a test camera is on.</summary>
        void HideCanvases()
        {
            foreach (Canvas cv in FindObjectsByType<Canvas>(FindObjectsSortMode.None))
                if (cv.enabled && cv.isRootCanvas && cv.renderMode != RenderMode.WorldSpace && !_hidden.Contains(cv)) { cv.enabled = false; _hidden.Add(cv); }
        }

        void ShowCanvases()
        {
            foreach (Canvas cv in _hidden) if (cv != null) cv.enabled = true;   // the HUD, tags and hints come back
            _hidden.Clear();
        }

        // ---------------------------------------------------------------- faces (11A builder FACE)

        /// <summary>The game camera as it was before a face check took it (put back exactly, and the follow camera let go).</summary>
        sealed class HeldCamera
        {
            public Camera Cam; public FollowCamera Follow; public bool Frozen;
            public Vector3 Pos; public Quaternion Rot; public float Fov, Near, Far, TimeScale; public bool Ortho;
        }

        HeldCamera _held;
        bool _faceRun;
        readonly Dictionary<int, Color> _skinOf = new Dictionary<int, Color>();

        static Camera GameCamera()
        {
            Camera c = Camera.main;
            if (c != null && c.isActiveAndEnabled) return c;
            c = null;
            foreach (Camera k in Camera.allCameras) if (k.targetTexture == null && (c == null || k.depth > c.depth)) c = k;
            return c;
        }

        /// <summary>
        /// Takes the game's own camera (its renderer, SSAO, post volumes and quality level are what the player sees): the follow camera is frozen with every faded prop shown,
        /// time stops (walkers and idles hold still while faces are read) and the HUD is hidden.
        /// </summary>
        bool HoldGameCamera()
        {
            if (_held != null) return true;
            Camera cam = GameCamera();
            if (cam == null) return false;
            if (_cam != null) { Destroy(_cam.gameObject); _cam = null; }   // the sweep's own camera would draw over the game's
            var h = new HeldCamera
            {
                Cam = cam, Follow = cam.GetComponent<FollowCamera>(), Pos = cam.transform.position, Rot = cam.transform.rotation, Fov = cam.fieldOfView,
                Near = cam.nearClipPlane, Far = cam.farClipPlane, Ortho = cam.orthographic, TimeScale = Time.timeScale,
            };
            if (h.Follow != null) { h.Frozen = h.Follow.frozen; h.Follow.frozen = true; h.Follow.ShowAllOccluders(true); }
            Time.timeScale = 0f;
            _held = h;
            HideCanvases();
            return true;
        }

        void ReleaseGameCamera()
        {
            HeldCamera h = _held;
            _held = null;
            if (h == null) return;
            Time.timeScale = h.TimeScale;
            if (h.Cam != null)
            {
                h.Cam.transform.SetPositionAndRotation(h.Pos, h.Rot);
                h.Cam.fieldOfView = h.Fov; h.Cam.nearClipPlane = h.Near; h.Cam.farClipPlane = h.Far; h.Cam.orthographic = h.Ortho;
            }
            if (h.Follow != null) { h.Follow.frozen = h.Frozen; h.Follow.ResetVelocity(); }
        }

        public void Faces(string tag)
        {
            if (string.IsNullOrEmpty(tag)) tag = "faces";
            if (_faceRun) { Debug.Log("WT_FACE " + tag + " done n=0 bad=1 faults=busy"); return; }
            StartCoroutine(FaceRun(tag));
        }

        /// <summary>12.3 polish (POLA): logs <c>WT_OLDBODY tag n=N who=scene:root/child,...</c>, every old-style body still drawn in a *12 scene (<see cref="AvatarSweepCheck.OldBodies"/>).</summary>
        public void OldBodies(string tag)
        {
            List<string> l = AvatarSweepCheck.OldBodies();
            var sb = new System.Text.StringBuilder();
            for (int i = 0; i < l.Count && i < 12; i++) { if (i > 0) sb.Append(','); sb.Append(l[i].Replace(' ', '_')); }
            Debug.Log("WT_OLDBODY " + (string.IsNullOrEmpty(tag) ? "now" : tag) + " n=" + l.Count + " who=" + (l.Count > 0 ? sb.ToString() : "none"));
        }

        public void FaceView(string name)
        {
            if (_faceRun) { Debug.Log("WT_FACE view who=none faults=busy"); return; }
            foreach (AvatarSweepCheck.FaceSubject s in AvatarSweepCheck.FaceSubjects())
            {
                if (s.Head == null || (!string.IsNullOrEmpty(name) && s.Name.IndexOf(name, System.StringComparison.Ordinal) < 0)) continue;
                if (!HoldGameCamera()) break;
                AvatarSweepCheck.FrameFace(_held.Cam, s.Head);
                Debug.Log("WT_FACE view who=" + s.Name);
                return;
            }
            Debug.Log("WT_FACE view who=none");
        }

        /// <summary>
        /// The game camera held on riff's face, three-quarter, as RiffArtBuilder's Editor "closeup" frames it (1.5 m from his head anchor toward his nose and a little to
        /// his side, field of view 34), so 11A_riff_closeup can be taken in the build. Until <c>View("off")</c>. Logs WT_FACE riffview.
        /// </summary>
        public void RiffView(string arg)
        {
            if (_faceRun) { Debug.Log("WT_FACE riffview none faults=busy"); return; }
            DogFollower dog = FindFirstObjectByType<DogFollower>();
            if (dog == null || !HoldGameCamera()) { Debug.Log("WT_FACE riffview none"); return; }
            DogWardrobe w = DogWardrobe.On(dog.gameObject);
            Transform headA = WardrobeAnchors.Ensure(dog.gameObject, DogWardrobe.HeadAnchor);
            Vector3 target = headA != null ? headA.position + Vector3.up * 0.04f : dog.transform.position + Vector3.up * 0.8f;
            // his nose points from the middle of his body to his head (the head bone's own axis is not his nose in every pose: sitting in the build it pointed back)
            SkinnedMeshRenderer body = dog.GetComponentInChildren<SkinnedMeshRenderer>();
            Vector3 nose = body != null ? target - body.bounds.center : w.NoseDirection;
            nose.y = 0f;
            if (nose.sqrMagnitude < 1e-6f) { nose = w.NoseDirection; nose.y = 0f; }
            nose.Normalize();
            Vector3 side = Vector3.Cross(Vector3.up, nose);
            Vector3 cp = target + (nose * 0.92f + side * 0.40f).normalized * 1.5f + Vector3.up * 0.12f;
            Camera cam = _held.Cam;
            cam.orthographic = false;
            cam.fieldOfView = 34f;
            cam.nearClipPlane = 0.05f;
            cam.farClipPlane = Mathf.Max(_held.Far, 200f);
            cam.transform.SetPositionAndRotation(cp, Quaternion.LookRotation(target - cp, Vector3.up));
            Debug.Log("WT_FACE riffview at=" + cp.ToString("F2"));
        }

        static string Hex(Color c) { return "#" + ColorUtility.ToHtmlStringRGB(c); }

        /// <summary>The frame after the next: what was changed now is drawn by then (a change made at the end of one frame shows in the next).</summary>
        static IEnumerator Drawn()
        {
            yield return null;
            yield return new WaitForEndOfFrame();
        }

        IEnumerator FaceRun(string tag)
        {
            _faceRun = true;
            List<AvatarSweepCheck.FaceSubject> subjects = AvatarSweepCheck.FaceSubjects();
            if (!HoldGameCamera()) { Debug.Log("WT_FACE " + tag + " done n=0 bad=1 faults=no_camera"); _faceRun = false; yield break; }
            Camera cam = _held.Cam;
            int n = 0, bad = 0;
            var grab = new Texture2D(8, 8, TextureFormat.RGB24, false);
            foreach (AvatarSweepCheck.FaceSubject s in subjects)
            {
                if (s.Head == null || cam == null) continue;
                if (!s.Star) s.Skin = SkinOf(s.Head);
                Rect px = AvatarSweepCheck.FrameFace(cam, s.Head);
                yield return Drawn();
                if (s.Head == null) continue;
                Color face = Grab(grab, px);
                Renderer decal = s.Decal;
                bool hid = decal != null && decal.enabled;
                if (hid) decal.enabled = false;
                yield return Drawn();
                Color bare = hid ? Grab(grab, px) : face;
                if (hid && decal != null) decal.enabled = true;
                if (s.Head == null) continue;
                Material[] keep = s.Head.sharedMaterials;
                Material[] white = Whites(keep);
                s.Head.sharedMaterials = white;
                yield return Drawn();
                Color lit = Grab(grab, px);
                if (s.Head != null) s.Head.sharedMaterials = keep;
                foreach (Material m in white) if (m != null) Destroy(m);
                string numbers;
                List<string> f = AvatarSweepCheck.FaceFaults(face, bare, lit, s.Skin, out numbers);
                if (s.Decal == null) f.Add("no_decal");
                if (px.width < 6f || px.height < 6f) f.Add("too_small");
                n++;
                if (f.Count > 0) bad++;
                Debug.Log("WT_FACE " + tag + " who=" + s.Name + " skin=" + Hex(s.Skin) + " face=" + Hex(face) + " head=" + Hex(bare) + " white=" + Hex(lit) + " " + numbers
                    + " px=" + (int)px.width + "x" + (int)px.height + " faults=" + AvatarSweepCheck.Join(f));
            }
            Destroy(grab);
            ReleaseGameCamera();
            ShowCanvases();
            Debug.Log("WT_FACE " + tag + " done n=" + n + " bad=" + bad);
            _faceRun = false;
        }

        /// <summary>The average of a screen rectangle (pixels from the bottom left) of what was just drawn, as shown (sRGB).</summary>
        static Color Grab(Texture2D t, Rect px)
        {
            int w = Mathf.Max(1, (int)px.width), h = Mathf.Max(1, (int)px.height);
            if (t.width != w || t.height != h) t.Reinitialize(w, h);
            t.ReadPixels(new Rect(px.x, px.y, w, h), 0, 0, false);
            return AvatarSweepCheck.CellAverage(t.GetPixels32(), w, h, new Rect(0f, 0f, 1f, 1f));
        }

        /// <summary>Copies of a head's materials drawing plain white (no texture, no tint): the head then shows only the light on it.</summary>
        static Material[] Whites(Material[] src)
        {
            var w = new Material[src.Length];
            for (int i = 0; i < src.Length; i++)
            {
                if (src[i] == null) continue;
                var m = new Material(src[i]) { name = src[i].name + "_facewhite" };
                if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", Texture2D.whiteTexture);
                if (m.HasProperty("_MainTex")) m.SetTexture("_MainTex", Texture2D.whiteTexture);
                if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", Color.white);
                if (m.HasProperty("_Color")) m.SetColor("_Color", Color.white);
                w[i] = m;
            }
            return w;
        }

        /// <summary>The skin tone a crew head should show: its texture's skin cell (<see cref="AvatarSweepCheck.SkinCellUv"/>, read back through the GPU, so the texture need not be
        /// readable) times the material's tint.</summary>
        Color SkinOf(Renderer head)
        {
            Material m = head.sharedMaterial;
            if (m == null) return Color.black;
            Texture t = m.HasProperty("_BaseMap") ? m.GetTexture("_BaseMap") : m.mainTexture;
            Color tint = m.HasProperty("_BaseColor") ? m.GetColor("_BaseColor") : Color.white;
            if (t == null) return tint;
            Color c;
            if (!_skinOf.TryGetValue(t.GetInstanceID(), out c)) { c = TextureCell(t, AvatarSweepCheck.SkinCellUv); _skinOf[t.GetInstanceID()] = c; }
            return new Color(c.r * tint.r, c.g * tint.g, c.b * tint.b, 1f);
        }

        static Color TextureCell(Texture t, Rect uv)
        {
            RenderTexture rt = RenderTexture.GetTemporary(t.width, t.height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            Graphics.Blit(t, rt);
            RenderTexture prev = RenderTexture.active;
            RenderTexture.active = rt;
            var tex = new Texture2D(t.width, t.height, TextureFormat.RGBA32, false);
            tex.ReadPixels(new Rect(0, 0, t.width, t.height), 0, 0, false);
            RenderTexture.active = prev;
            RenderTexture.ReleaseTemporary(rt);
            Color c = AvatarSweepCheck.CellAverage(tex.GetPixels32(), t.width, t.height, uv);
            Destroy(tex);
            return c;
        }
    }
}
