using UnityEngine;
using UnityEngine.Scripting;
using UnityEngine.InputSystem;
using WorldTour.World.Gameplay;

namespace WorldTour.World.Steam15
{
    /// <summary>
    /// Stage 15B box 2: the scene's own brain. (1) Walk heights: the game's walker keeps her on y = 0, so this lifts her (and Bellatrix) onto the hand-placed walk surfaces
    /// (dock deck, ramp, platforms, steps), found by a ray against a short list of BoxColliders (no Physics layers, no MeshCollider). (2) The way back: a spot near the arrival
    /// where E says "leave" and takes her to the neighborhood. (3) Small settings for a place this wide (walk bounds, no occluder fading over thousands of renderers).
    /// </summary>
    [DefaultExecutionOrder(-50)]
    [Preserve]
    public sealed class Steam15Place : MonoBehaviour
    {
        public Collider[] surfaces = new Collider[0];
        public Transform leaveSpot;
        public float walkBounds = 95f;
        [Header("walk mask (baked by the builder): 1 = she can stand here")]
        public byte[] mask; public float maskX0, maskZ0, maskCell = 0.25f; public int maskW, maskH;
        public float leaveReach = 2.4f;
        float _hPlayer, _hDog;
        WorldUi _ui;
        public static float PlayerHeight { get; private set; }

        float HeightAt(Vector3 p, float from)
        {
            float best = float.NegativeInfinity;
            var ray = new Ray(new Vector3(p.x, from + 1.25f, p.z), Vector3.down);
            for (int i = 0; i < surfaces.Length; i++)
            {
                var c = surfaces[i]; if (c == null) continue;
                RaycastHit hit; if (c.Raycast(ray, out hit, 4.5f) && hit.point.y > best) best = hit.point.y;
            }
            return best == float.NegativeInfinity ? 0f : best;
        }

        /// <summary>15D: the walking surface height at a point (the highest surface under it), 0 when none. For the townspeople's paths and the stickers' floor spots.</summary>
        public float GroundAt(Vector3 p)
        {
            float best = float.NegativeInfinity;
            var ray = new Ray(new Vector3(p.x, 12f, p.z), Vector3.down);
            for (int i = 0; i < surfaces.Length; i++)
            {
                var c = surfaces[i]; if (c == null) continue;
                RaycastHit hit; if (c.Raycast(ray, out hit, 14f) && hit.point.y > best) best = hit.point.y;
            }
            return best == float.NegativeInfinity ? 0f : best;
        }

        /// <summary>ART-J: test moves only. Puts her and the dog on the top walking surface at once, so a hook that places her under the airship deck does not photograph her inside it.</summary>
        public void SnapHeight(Vector3 p) { _hPlayer = _hDog = GroundAt(p); }

        /// <summary>15D: true when she (or a townsperson) can stand here with this much room round it (the walk mask; false with no mask baked).</summary>
        public bool IsStandable(Vector3 p, float margin) { return mask != null && mask.Length > 0 && !Blocked(p, margin); }

        bool Open(float x, float z)
        {
            int ix = Mathf.FloorToInt((x - maskX0) / maskCell), iz = Mathf.FloorToInt((z - maskZ0) / maskCell);
            return ix >= 0 && iz >= 0 && ix < maskW && iz < maskH && mask[ix + iz * maskW] == 1;
        }

        /// <summary>The planner's blocked test: the point or any of the eight points a margin round it is off the mask.</summary>
        bool Blocked(Vector3 p, float margin)
        {
            if (!Open(p.x, p.z)) return true;
            float m = margin, d = margin * 0.7071f;
            return !Open(p.x + m, p.z) || !Open(p.x - m, p.z) || !Open(p.x, p.z + m) || !Open(p.x, p.z - m) || !Open(p.x + d, p.z + d) || !Open(p.x - d, p.z + d) || !Open(p.x + d, p.z - d) || !Open(p.x - d, p.z - d);
        }

        Vector3 PushOut(Vector3 p, float margin)
        {
            if (!Blocked(p, margin)) return p;
            for (float r = 0.25f; r <= 4f; r += 0.25f)
                for (int k = 0; k < 16; k++)
                {
                    float a = k * Mathf.PI / 8f; var q = new Vector3(p.x + Mathf.Cos(a) * r, p.y, p.z + Mathf.Sin(a) * r);
                    if (!Blocked(q, margin)) return q;
                }
            return p;
        }

        System.Func<Vector3, float, bool> _blocked; System.Func<Vector3, float, Vector3> _push;
        void OnEnable()
        {
            if (mask == null || mask.Length == 0) return;
            _blocked = Blocked; _push = PushOut; Obstacle.MaskBlocked = _blocked; Obstacle.MaskPushOut = _push;
        }
        void OnDisable()
        {
            if (_blocked != null && Obstacle.MaskBlocked == _blocked) Obstacle.MaskBlocked = null;
            if (_push != null && Obstacle.MaskPushOut == _push) Obstacle.MaskPushOut = null;
        }

        void Start() { PlayerHeight = 0f; Steam15Town.FixStickerHeights(this); Steam15Town.NameStickers(); if (Steam15Paving.On) Steam15Paving.Apply(); }   // 15D: the ten floor stickers sit on the walking surface; the book's names (text switch)
        /// <summary>ART-G: whether the walk mask is open at a point (true with no mask).</summary>
        public bool OpenAt(float x, float z) { return mask == null || mask.Length == 0 || Open(x, z); }
        System.Func<float, float, bool> _openAt;

        void OnDestroy() { Steam15LensGuard.Detach(); PlayerHeight = 0f; if (_ui != null) _ui.SetPin("s15_leave", "", Vector2.zero, false); }

        void LateUpdate()
        {
            var g = WorldGame.Instance; if (g == null) return;
            var pc = g.Player; if (pc == null) return;
            if (pc.bounds < walkBounds) pc.bounds = walkBounds;
            var f = g.Follow; if (f != null && f.fadeOccluders) f.fadeOccluders = false;
            if (_openAt == null) _openAt = OpenAt;
            Steam15LensGuard.Attach(f, _openAt);   // ART-G: the lens stays out of the buildings behind her
            Vector3 p = pc.transform.position;
            _hPlayer = Mathf.MoveTowards(_hPlayer, HeightAt(p, _hPlayer), 12f * Time.deltaTime);
            p.y = _hPlayer; pc.transform.position = p; PlayerHeight = _hPlayer;
            var dog = g.Dog;
            if (dog != null)
            {
                Vector3 q = dog.transform.position;
                _hDog = Mathf.MoveTowards(_hDog, HeightAt(q, _hDog), 12f * Time.deltaTime);
                q.y = _hDog; dog.transform.position = q;
            }
        }

        void Update()
        {
            var g = WorldGame.Instance; if (g == null || g.Player == null || g.Cam == null || leaveSpot == null) return;
            Vector3 a = g.Player.transform.position, b = leaveSpot.position; a.y = 0; b.y = 0;
            float d = Vector3.Distance(a, b);
            if (_ui == null) _ui = FindFirstObjectByType<WorldUi>();
            if (!g.IsFree) return;
            Vector3 sp = g.Cam.WorldToScreenPoint(leaveSpot.position + Vector3.up * 2.4f);
            bool show = d <= leaveReach + 4f && sp.z > 0f && sp.x > 100f && sp.x < Screen.width - 100f && sp.y > 60f && sp.y < Screen.height - 110f;
            if (d <= leaveReach) WorldInput.OfferE("s15_leave", d, "leave", new Vector2(sp.x, sp.y), false);
            if (_ui != null) _ui.SetPin("s15_leave", d <= leaveReach ? WorldInput.EText("s15_leave", "the way back") : "the way back", sp, show);
            var kb = Keyboard.current;
            if (d <= leaveReach && kb != null && kb.eKey.wasPressedThisFrame && WorldInput.EWins("s15_leave")) LeaveNow();
        }

        public static void LeaveNow()
        {
            var g = WorldGame.Instance; if (g == null) return;
            Debug.Log("S15_LEAVE_PRESSED");
            g.LeaveInterior();
        }
    }
}
