using System;
using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using WorldTour.Game.Ui;

namespace WorldTour.World.Gameplay
{
    /// <summary>
    /// Phase 11C: the writing studio on the neighborhood hub. On every hub load it dresses the lot Lot_WritingStudio (an empty "Lot_WritingStudio_Spot"
    /// made by PlaceHubBuilder) at runtime: a small open booth with a desk, a stool, an open notebook and a sign "writing studio", built from primitives
    /// that reuse the lot's own fence and sign materials (tinted with a property block, so no material is made or leaked), and hides the lot's
    /// "coming soon" sign, fence and tree. In range a tag says "writing studio (press E)"; E, or a click on the booth (she walks up first), opens the
    /// notebook (<see cref="NotebookDesk.OpenNotebook"/>). Nothing happens on a hub without the lot. Log lines: WT_NOTE_STUDIO, WT_NOTE_STUDIO_TARGET (test).
    /// </summary>
    public sealed class NotebookStudio : MonoBehaviour
    {
        public const string Lot = "Lot_WritingStudio";
        public const float Range = 2.4f;
        static readonly string[] Replaced = { "Picket", "Rail", "SignPostL", "SignPostR", "SignBoard", "SignFace", "LotTree" };
        static NotebookStudio s_Studio;

        WorldGame _game;
        WorldUi _ui;
        Transform _booth;
        Vector3 _stand;
        bool _bound, _pending;
        float _nextTarget;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { s_Studio = null; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Bootstrap()
        {
            if (s_Studio != null) return;
            if (UnityEngine.Object.FindFirstObjectByType<PlayerController>() == null) return;
            var go = new GameObject("NotebookStudio");
            DontDestroyOnLoad(go);
            s_Studio = go.AddComponent<NotebookStudio>();
        }

        void OnEnable() { SceneManager.sceneLoaded += OnScene; }
        void OnDisable() { SceneManager.sceneLoaded -= OnScene; }
        void OnScene(Scene s, LoadSceneMode m) { if (_bound) Dress(); }

        bool TryBind()
        {
            if (_bound) return true;
            if (WorldGame.Instance == null) return false;
            _ui = UnityEngine.Object.FindFirstObjectByType<WorldUi>();
            if (_ui == null || _ui.Stack == null) return false;
            _game = WorldGame.Instance;
            _bound = true;
            var prev = WorldInput.ClickUsed;
            WorldInput.ClickUsed = p => OnClick(p) || (prev != null && prev(p));
            Dress();
            return true;
        }

        void Dress()
        {
            _booth = null;
            if (_ui != null) _ui.SetPin("note_studio", "", Vector2.zero, false);
            GameObject spot = GameObject.Find(Lot + "_Spot");
            if (spot == null) return;
            Transform lot = spot.transform.parent;
            Transform made = lot != null ? lot.Find("WritingStudio") : null;
            if (made == null) made = Build(lot, spot.transform.position);
            _booth = made;
            _stand = spot.transform.position;
            Debug.Log("WT_NOTE_STUDIO at=" + F(_stand.x) + ":" + F(_stand.z));
        }

        static string F(float v) { return v.ToString("0.0", CultureInfo.InvariantCulture); }

        static Transform Build(Transform lot, Vector3 spot)
        {
            Material white = null, trim = null;
            if (lot != null)
                foreach (Transform c in lot)
                {
                    var r = c.GetComponent<Renderer>();
                    if (r != null && c.name == "Rail") white = r.sharedMaterial;
                    if (r != null && c.name == "SignBoard") trim = r.sharedMaterial;
                    if (Array.IndexOf(Replaced, c.name) >= 0 || c.name.StartsWith("Text_", StringComparison.Ordinal)) c.gameObject.SetActive(false);
                }
            var root = new GameObject("WritingStudio").transform;
            root.SetParent(lot, false);
            root.position = new Vector3(spot.x, 0f, spot.z + 1.1f);   // the lot's front line (the spot is 1.1 m in front of it)
            var pb = new MaterialPropertyBlock();
            Color wall = new Color(1f, 0.96f, 0.9f), roof = new Color(0.66f, 0.55f, 0.94f), wood = new Color(0.79f, 0.55f, 0.34f), page = Color.white;
            Box(root, "FloorDeck", new Vector3(0, 0.06f, 2.2f), new Vector3(5.6f, 0.12f, 4f), white, wall, pb);
            Box(root, "BackWall", new Vector3(0, 1.6f, 4.1f), new Vector3(5.6f, 3.2f, 0.2f), white, wall, pb);
            Box(root, "SideL", new Vector3(-2.7f, 1.6f, 2.6f), new Vector3(0.2f, 3.2f, 3.2f), white, wall, pb);
            Box(root, "SideR", new Vector3(2.7f, 1.6f, 2.6f), new Vector3(0.2f, 3.2f, 3.2f), white, wall, pb);
            Box(root, "Roof", new Vector3(0, 3.3f, 2.4f), new Vector3(6.2f, 0.25f, 4.2f), trim ?? white, roof, pb);
            Box(root, "Awning", new Vector3(0, 2.9f, 0.3f), new Vector3(6.0f, 0.12f, 1.2f), trim ?? white, roof, pb, -12f);
            Box(root, "DeskTop", new Vector3(0, 0.78f, 3.3f), new Vector3(2.2f, 0.08f, 0.9f), white, wood, pb);
            Box(root, "DeskLegL", new Vector3(-1.0f, 0.4f, 3.3f), new Vector3(0.08f, 0.76f, 0.8f), white, wood, pb);
            Box(root, "DeskLegR", new Vector3(1.0f, 0.4f, 3.3f), new Vector3(0.08f, 0.76f, 0.8f), white, wood, pb);
            Box(root, "Stool", new Vector3(0, 0.45f, 2.5f), new Vector3(0.5f, 0.1f, 0.5f), white, wood, pb);
            Box(root, "StoolLeg", new Vector3(0, 0.22f, 2.5f), new Vector3(0.12f, 0.44f, 0.12f), white, wood, pb);
            Box(root, "PageL", new Vector3(-0.22f, 0.84f, 3.2f), new Vector3(0.42f, 0.02f, 0.56f), white, page, pb, 0f, 6f);
            Box(root, "PageR", new Vector3(0.22f, 0.84f, 3.2f), new Vector3(0.42f, 0.02f, 0.56f), white, page, pb, 0f, -6f);
            Box(root, "Pencil", new Vector3(0.6f, 0.84f, 3.1f), new Vector3(0.04f, 0.04f, 0.4f), white, new Color(1f, 0.75f, 0.2f), pb, 0f, 0f, 30f);
            Box(root, "SignBoard", new Vector3(0, 3.65f, 0.35f), new Vector3(4.2f, 0.7f, 0.12f), trim ?? white, roof, pb);
            Box(root, "SignFace", new Vector3(0, 3.65f, 0.28f), new Vector3(4.0f, 0.56f, 0.03f), white, Color.white, pb);
            var sign = new GameObject("Text_WritingStudio");
            sign.transform.SetParent(root, false);
            sign.transform.localPosition = new Vector3(0, 3.65f, 0.25f);
            var tmp = sign.AddComponent<TextMeshPro>();
            TMP_FontAsset font = Theme.Font(FontRole.Display);
            if (font != null) tmp.font = font;
            tmp.text = "writing studio";
            tmp.fontSize = 4f;
            tmp.enableAutoSizing = true; tmp.fontSizeMin = 1f; tmp.fontSizeMax = 6f;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = new Color32(0x2b, 0x22, 0x40, 255);
            tmp.rectTransform.sizeDelta = new Vector2(3.7f, 0.5f);
            tmp.textWrappingMode = TextWrappingModes.NoWrap;
            return root;
        }

        static void Box(Transform root, string name, Vector3 local, Vector3 size, Material mat, Color tint, MaterialPropertyBlock pb, float tiltX = 0f, float tiltY = 0f, float tiltZ = 0f)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            var col = go.GetComponent<Collider>();
            if (col != null) Destroy(col);
            go.transform.SetParent(root, false);
            go.transform.localPosition = local;
            go.transform.localRotation = Quaternion.Euler(tiltX, tiltY, tiltZ);
            go.transform.localScale = size;
            var r = go.GetComponent<Renderer>();
            if (mat != null) r.sharedMaterial = mat;
            pb.Clear();
            pb.SetColor("_BaseColor", tint);
            pb.SetColor("_Color", tint);
            r.SetPropertyBlock(pb);
        }

        void Update()
        {
            if (!TryBind() || _booth == null || _game == null || _game.Player == null) return;
            Camera cam = _game.Cam;
            if (WorldGame.TestMode && cam != null && Time.unscaledTime >= _nextTarget)
            {
                _nextTarget = Time.unscaledTime + 0.5f;
                Vector3 s = cam.WorldToScreenPoint(_booth.position + new Vector3(0, 1.2f, 2f));
                Debug.Log("WT_NOTE_STUDIO_TARGET studio=" + Mathf.RoundToInt(s.x) + ":" + Mathf.RoundToInt(Screen.height - s.y) + ":" + (s.z > 0f ? "on" : "off") + " stand=" + F(_stand.x) + ":" + F(_stand.z));
            }
            if (!_game.IsFree) { _ui.SetPin("note_studio", "", Vector2.zero, false); return; }
            Vector3 p = _game.Player.transform.position;
            float d = Flat(p, _stand);
            bool near = d <= Range;
            if (cam != null)
            {
                Vector3 sp = cam.WorldToScreenPoint(_booth.position + Vector3.up * 2.4f);
                bool show = near && sp.z > 0f && sp.x > 140f && sp.x < Screen.width - 140f && sp.y > 60f && sp.y < Screen.height - 110f;
                if (near) WorldInput.OfferE("studio", d, "open studio", new Vector2(sp.x, sp.y), false);   // 12.5 part 3: the one E arbiter
                _ui.SetPin("note_studio", WorldInput.EText("studio", "writing studio"), sp, show);   // only in range: the painted sign already names it (advisor 19:40, tags)
            }
            Keyboard k = Keyboard.current;
            if (near && k != null && k.eKey.wasPressedThisFrame && WorldInput.EWins("studio")) { _pending = false; Open(); return; }
            if (_pending)
            {
                if (d <= Range - 0.2f) { _pending = false; Open(); }
                else if (!_game.Player.HasTarget) { _pending = false; if (d <= Range + 1.5f) Open(); }
            }
        }

        void Open()
        {
            _ui.SetPin("note_studio", "", Vector2.zero, false);
            if (NotebookDesk.Instance != null) NotebookDesk.Instance.OpenNotebook();
        }

        bool OnClick(Vector2 screen)
        {
            if (_booth == null || _game == null || !_game.IsFree || _game.Cam == null) return false;
            Vector3 a = _game.Cam.WorldToScreenPoint(_booth.position + new Vector3(0, 1.2f, 2f));
            if (a.z <= 0f || Vector2.Distance(screen, a) > Screen.height * 0.12f) return false;
            if (WorldInput.PersonNearer(screen, Vector2.Distance(screen, a))) return false;   // BUILD39: someone walking past the booth
            if (Flat(_game.Player.transform.position, _stand) <= Range - 0.2f) { Open(); return true; }
            _pending = true;
            _game.Player.WalkTo(_stand);
            return true;
        }

        static float Flat(Vector3 a, Vector3 b) { a.y = 0f; b.y = 0f; return Vector3.Distance(a, b); }
    }
}
