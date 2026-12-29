using System;
using System.Diagnostics;
using UnityEngine;
using UnityEngine.Profiling;
using UnityEngine.Rendering;
using WorldTour.Core.Meta;

namespace WorldTour.World.Characters12
{
    /// <summary>Phase 12.0: a look that can be set in the Inspector (the prefabs' starting looks). Same ids, colors and patterns as <see cref="AvatarLook"/>.</summary>
    [Serializable]
    public sealed class Look12
    {
        public string top = "top:zipjacket"; public int topColor = AvatarCatalogue.Pink, topPattern;
        public string bottom = "bottom:jeans"; public int bottomColor = AvatarCatalogue.Navy, bottomPattern;
        public string shoes = "shoes:boots"; public int shoesColor = AvatarCatalogue.Brown;
        public string hair = "hair:bob"; public int hairColor = AvatarCatalogue.Chestnut;
        public string hat = "hat:none"; public int hatColor;
        public string face = "face:smile";
        public int skin;
        // 12.1: what she carries and wears on her face, and the dog's look (Bellatrix wears the dog slot)
        public string glasses = "glasses:none"; public int glassesColor;
        public string bag = "bag:none"; public int bagColor;
        public string guitar = "guitar:acoustic"; public int guitarColor = AvatarCatalogue.Honey;
        public string dog = "dog:none"; public int dogColor;

        public AvatarLook ToAvatar()
        {
            AvatarLook l = AvatarLook.Default();
            l.Top = new AvatarPick(top, topColor, topPattern);
            l.Bottom = new AvatarPick(bottom, bottomColor, bottomPattern);
            l.Shoes = new AvatarPick(shoes, shoesColor);
            l.Hair = new AvatarPick(hair, hairColor);
            l.Hat = new AvatarPick(hat, hatColor);
            l.Face = new AvatarPick(face, 0);
            l.Glasses = new AvatarPick(string.IsNullOrEmpty(glasses) ? "glasses:none" : glasses, glassesColor);
            l.Bag = new AvatarPick(string.IsNullOrEmpty(bag) ? "bag:none" : bag, bagColor);
            l.Guitar = new AvatarPick(string.IsNullOrEmpty(guitar) ? "guitar:acoustic" : guitar, guitarColor);
            l.Dog = new AvatarPick(string.IsNullOrEmpty(dog) ? "dog:none" : dog, dogColor);
            l.Skin = skin; l.HairColor = hairColor;
            return l;
        }
    }

    /// <summary>
    /// Phase 12.0: a character in the new look. Put on the root of a rigged character (the Star's Rogue rig, a crew rig, Riff's dog rig) with the rig's <see cref="Rest12"/>:
    /// it adds one SkinnedMeshRenderer "Body12" bound to the rig's bones and builds its mesh from the look. <see cref="Apply"/> queues a look; it is built once in the
    /// frame's late update however many came in (the 10B.1 rule: one apply per frame). Eyes blink by the "Blink" blend shape.
    /// </summary>
    /// <remarks>
    /// 12.1 r4 (CHAR12d): bodies build into the shared buffers of <see cref="Char12Queue"/> (none of their own); <see cref="queued"/> bodies wait their turn (one
    /// build a frame for a crowd) and <see cref="shareMesh"/> bodies with the same look share one mesh. After the Animator, people get the calm walk
    /// (<see cref="PostAnimate"/>: lower knee lift and step, shorter stride, softer arm swing, soles planted in the idle) and the relaxed arms.
    /// </remarks>
    [DisallowMultipleComponent]
    public sealed partial class Char12Body : MonoBehaviour   // PEOPLE38: Body38.cs
    {
        public enum Kind { Human, Dog }

        public Kind kind = Kind.Human;
        public Rest12 rest;
        public Material material;
        public Look12 look = new Look12();
        public bool blink = true;
        [Tooltip("12.1 r3: people only. The KayKit clips hold the arms about 40 degrees out from the body (made for the chibi's round torso); after the Animator, the arms are brought in to hang beside her (elbows in, wrists at hip height). Arms raised above the shoulder (cheer, guitar) are left alone.")]
        public bool relaxArms = true;
        [Tooltip("12.1: her guitar hangs on her (stage shows); changing it rebuilds once.")]
        public bool guitar;
        [Tooltip("Model-space bounds of the body (the rig moves inside them).")]
        public Bounds bounds = new Bounds(new Vector3(0f, 1.05f, 0f), new Vector3(2.4f, 2.5f, 2.4f));

        [Header("12.1 r4: crowds")]
        [Tooltip("Builds wait their turn (Char12Queue.PerFrame a frame, after any unqueued body): the town's people. The Star and Bellatrix build at once.")]
        public bool queued;
        [Tooltip("Takes the mesh of any body with the same rest and look instead of building one (the town's people).")]
        public bool shareMesh;

        [Header("12.1 r4: the calm walk (people)")]
        [Tooltip("After the Animator: the KayKit walk's knee lift, step height and stride are lowered, the arm swing softened, and in the idle the soles are planted on the floor.")]
        public bool calmWalk = true;
        [Tooltip("Swing foot height kept (1 = the clip's).")]
        [Range(0.2f, 1f)] public float stepHeight = 0.42f;
        [Tooltip("Stride kept (1 = the clip's).")]
        [Range(0.5f, 1f)] public float stride = 0.78f;
        [Tooltip("Forward and back arm swing kept while walking (1 = the clip's).")]
        [Range(0.2f, 1f)] public float armSwing = 0.55f;

        [Header("12.1 r5: planted feet (people)")]
        [Tooltip("The walk clip plays this much faster while the calm walk is on: the shorter stride needs more steps a second for the same speed, or the feet skate (TESTER 12.1 P1-3).")]
        [Range(1f, 1.6f)] public float walkRate = 1.4f;
        [Tooltip("The run clip's playback rate (1 = the clip's); set so the stance foot does not slide at a run of 5 m/s.")]
        [Range(0.6f, 1.6f)] public float runRate = 1f;
        [Tooltip("In the run the hips come down until the lowest sole of the last stride touches the floor (TESTER 12.1 P1-4: the retargeted run floated 8.6 cm).")]
        public bool plantRun = true;
        [Tooltip("How much deeper than the stride's lowest sole the run's hips come down (fraction of her height); the held foot stands on the floor meanwhile.")]
        [Range(0f, 0.05f)] public float runSink = 0.02f;
        [Tooltip("While walking, a foot the clip has down stays where it touched down (its height follows the clip): no sliding whatever the clip's timing.")]
        public bool footLock = true;
        [Tooltip("A foot counts as down while its ankle is less than this (fraction of her height) above its standing height.")]
        [Range(0.002f, 0.04f)] public float lockHeight = 0.012f;
        [Tooltip("The walk's forward lean taken out (degrees, at a full walk): the KayKit walk bends her forward at the hips.")]
        [Range(0f, 15f)] public float walkUpright = 0f;

        [Header("12.2 (POLISH12): standing tall in the idle (people)")]
        [Tooltip("In the idle (the Move state at Speed 0, fading out by Speed 0.6): the hips go over the feet and up until the legs are nearly straight (the feet stay where the clip put them), and the head comes over the hips. The retargeted KayKit idle stands her on bent knees, sitting back (advisor 07:20).")]
        public bool idleUpright = true;
        [Tooltip("How straight the longer standing leg ends up (1 = locked straight).")]
        [Range(0.9f, 1f)] public float idleStraight = 0.99f;
        [Tooltip("How far the hip joints stand ahead of the ankles in the idle (fraction of her height).")]
        [Range(-0.03f, 0.03f)] public float idleHipAhead = 0.006f;
        [Tooltip("Forward lean of the line from the hips to the head in the idle (degrees; 0 = the head straight above the hips).")]
        [Range(-5f, 10f)] public float idleLean = 2f;

        /// <summary>Stops every blink (shots and tests).</summary>
        public static bool BlinksOff;

        SkinnedMeshRenderer _smr;
        Mesh _mesh;
        string _sharedKey;
        Human12.Rig _hr;
        Dog12.Rig _dr;
        AvatarLook _pending, _applied;
        bool _dirty, _waiting;
        float _nextBlink, _blinkT = -1f;
        bool _double, _builtGuitar;
        int _blinkIdx = -1;

        public int Vertices { get; private set; }
        public int Triangles { get; private set; }
        public float LastMs { get; private set; }
        /// <summary>Managed bytes the last build allocated (mono-used counter), and its two parts: making the shape and writing the mesh.</summary>
        public long LastGarbage { get; private set; }
        public long LastGarbageShape { get; private set; }
        public long LastGarbageMesh { get; private set; }
        public int Applies { get; private set; }
        public SkinnedMeshRenderer Renderer { get { return _smr; } }
        public Mesh Mesh { get { return _mesh; } }
        public AvatarLook Applied { get { return _applied; } }
        /// <summary>12.1 r4: built (or given a shared mesh) and nothing queued.</summary>
        public bool IsBuilt { get { return _mesh != null && !_dirty; } }
        /// <summary>12.1 r4: its mesh is shared with other bodies of the same look.</summary>
        public bool SharesMesh { get { return _sharedKey != null; } }

        void Awake()
        {
            if (Application.isPlaying) LifeRoster.AddBody(transform, kind == Kind.Dog);   // LIFE1
            if (_pending == null) _pending = look.ToAvatar();
            MarkDirty();
            EnsureShape();
            if (kind == Kind.Dog && Application.isPlaying && GetComponent<Bella12Pose>() == null) gameObject.AddComponent<Bella12Pose>();   // she is posed by code (r4)
            if (rest != null && (!queued || !Application.isPlaying)) BuildNow();
            _nextBlink = Time.time + UnityEngine.Random.Range(1.5f, 4f);
        }

        /// <summary>12.1 r5 (CHAR12e): edit-mode tests only. While set, edit mode behaves like play mode for building: Apply queues, <see cref="TestLateUpdate"/>
        /// builds (one apply a frame, the queue's turns, shared meshes).</summary>
        internal static bool TestDefer;
        static bool Live { get { return Application.isPlaying || TestDefer; } }

        /// <summary>12.1 r5: edit-mode tests only: what the late update does about building.</summary>
        internal void TestLateUpdate() { if (_dirty && Char12Queue.Take(queued)) BuildNow(); }

        /// <summary>12.1 r5: edit-mode tests only (OnDestroy does not run in edit mode): what destroying the body does to the queue and the shared meshes.</summary>
        internal void TestDrop() { OnDestroy(); }

        void MarkDirty()
        {
            _dirty = true;
            if (queued && Live && !_waiting) { _waiting = true; Char12Queue.Waiting++; }
        }

        /// <summary>Queues a look (people: the whole look; Bellatrix: its dog slot). Built in this frame's late update (queued bodies: when their turn comes).</summary>
        public void Apply(AvatarLook l)
        {
            if (l == null) return;
            _pending = l.Clone(); MarkDirty();
            if (!Live) BuildNow();
        }

        /// <summary>
        /// 12.1 (CHAR12c): makes sure the rig under this root has the rest's shape (the body type's skeleton, the dog's skeleton and model scale) before the mesh is bound to it.
        /// Cheap when it already has (no rebind, no change); a guard for any copy of a prefab saved or spawned with the old skeleton.
        /// </summary>
        public void EnsureShape()
        {
            if (rest != null && (rest.shapeNames.Length > 0 || rest.avatar != null || !string.IsNullOrEmpty(rest.scaleChild))) rest.Reshape(transform);
        }

        /// <summary>12.1: hangs her guitar on her or takes it off (one rebuild, only when it changes).</summary>
        public void ShowGuitar(bool on) { if (guitar == on && _builtGuitar == on) return; guitar = on; MarkDirty(); if (!Live) BuildNow(); }

        /// <summary>Rebuilds with what it has (after its rest pose or material was set from code).</summary>
        public void Rebuild() { MarkDirty(); if (!Live) BuildNow(); }

        /// <summary>Builds the queued look now (whatever the queue says).</summary>
        public void BuildNow()
        {
            if (!_dirty) return;
            _dirty = false;
            if (_waiting) { _waiting = false; Char12Queue.Waiting--; }
            if (rest == null) { UnityEngine.Debug.LogWarning("[char12] no rest pose on " + name); return; }
            Ensure();
            if (_pending == null) _pending = look.ToAvatar();
            long m0 = Profiler.GetMonoUsedSizeLong();
            var sw = Stopwatch.StartNew();
            bool share = shareMesh && Live;
            string key = share ? Char12Queue.Key(rest, kind == Kind.Dog, _pending, guitar && kind == Kind.Human) : null;
            Mesh shared; int tris;
            if (share && key == _sharedKey && _mesh != null) { _applied = _pending; }   // the same look again: nothing to do
            else if (share && Char12Queue.TryUse(key, out shared, out tris))
            {
                DropMesh();
                _mesh = shared; _sharedKey = key;
                _smr.sharedMesh = _mesh;
                _applied = _pending; _builtGuitar = guitar;
                Triangles = tris;
            }
            else
            {
                if (_sharedKey != null || _mesh == null) { DropMesh(); _mesh = NewMesh(); }   // never write into a shared mesh
                Build12 b = Char12Queue.Builder;
                if (kind == Kind.Dog)
                {
                    if (_dr == null) _dr = new Dog12.Rig(rest);
                    Dog12.Build(b, _dr, _pending.Dog);
                }
                else
                {
                    if (_hr == null) _hr = new Human12.Rig(rest);
                    Human12.Build(b, _hr, _pending, guitar);
                    _builtGuitar = guitar;
                }
                long m1 = Profiler.GetMonoUsedSizeLong();
                LastGarbageShape = Math.Max(0L, m1 - m0);
                _applied = _pending;
                b.ToMesh(_mesh, kind == Kind.Human ? HumanBind() : rest.bind);
                _smr.sharedMesh = _mesh;
                LastGarbageMesh = Math.Max(0L, Profiler.GetMonoUsedSizeLong() - m1);
                Triangles = b.T.Count / 3;
                Char12Queue.Built++;
                if (share) { Char12Queue.Put(key, _mesh, Triangles); _sharedKey = key; }
            }
            sw.Stop();
            LastMs = (float)sw.Elapsed.TotalMilliseconds;
            LastGarbage = Math.Max(0L, Profiler.GetMonoUsedSizeLong() - m0);
            _blinkIdx = _mesh.GetBlendShapeIndex("Blink");
            Vertices = _mesh.vertexCount;
            Applies++;
        }

        // ---------------------------------------------------------------- 12.1 r5: cloth helper bones (people)

        /// <summary>The two cloth helper bones every person's mesh is bound to after the rig's own bones (Human12.Rig.SkirtF, SkirtB).</summary>
        public const string SkirtFName = "Cloth12.F", SkirtBName = "Cloth12.B";
        Transform _skirtF, _skirtB;
        /// <summary>The cloth helpers' last angles (the editor probe).</summary>
        public string DebugCloth = "";
        public float SoleGapNow() { FindBones(); return SoleGap(); }
        Matrix4x4[] _bind;

        Transform Helper(Transform parent, string n)
        {
            Transform t = parent.Find(n);
            if (t == null) { t = new GameObject(n).transform; t.SetParent(parent, false); }
            t.localPosition = rest.At("hips"); t.localRotation = Quaternion.identity; t.localScale = Vector3.one;   // at rest: where the hips are
            return t;
        }

        /// <summary>The rest's bind poses plus the two helpers' (each at the hips' rest position, unrotated, in the root's space).</summary>
        Matrix4x4[] HumanBind() { return HumanBindOf(rest, ref _bind); }

        /// <summary>A person's bind poses (the rest's and the two cloth helpers'), into <paramref name="into"/> (made or resized when needed).</summary>
        public static Matrix4x4[] HumanBindOf(Rest12 r, ref Matrix4x4[] into)
        {
            int n = r.bind.Length;
            if (into == null || into.Length != n + 2) into = new Matrix4x4[n + 2];
            Array.Copy(r.bind, into, n);
            into[n] = into[n + 1] = Matrix4x4.Translate(-r.At("hips"));
            return into;
        }

        Mesh NewMesh()
        {
            var m = new Mesh { name = kind == Kind.Dog ? "Bellatrix12" : "Person12" };
            m.MarkDynamic();
            return m;
        }

        /// <summary>Lets go of the current mesh: a shared one is released (the last user destroys it), an own one destroyed.</summary>
        void DropMesh()
        {
            if (_sharedKey != null) { Char12Queue.Release(_sharedKey); _sharedKey = null; _mesh = null; return; }
            if (_mesh != null) { if (Application.isPlaying) Destroy(_mesh); else DestroyImmediate(_mesh); _mesh = null; }
        }

        void Ensure()
        {
            if (_smr != null) return;
            Transform t = transform.Find("Body12");
            GameObject g = t != null ? t.gameObject : new GameObject("Body12");
            g.transform.SetParent(transform, false);
            g.transform.localPosition = Vector3.zero; g.transform.localRotation = Quaternion.identity; g.transform.localScale = Vector3.one;
            _smr = g.GetComponent<SkinnedMeshRenderer>();
            if (_smr == null) _smr = g.AddComponent<SkinnedMeshRenderer>();
            Transform[] bones = rest.Find(transform);
            if (kind == Kind.Human)
            {
                // 12.1 r5 (CHAR12e): two cloth helper bones after the rig's own (Human12.Rig.SkirtF/SkirtB), children of Body12 (so they live and die with the body)
                Array.Resize(ref bones, bones.Length + 2);
                _skirtF = Helper(g.transform, SkirtFName); _skirtB = Helper(g.transform, SkirtBName);
                bones[bones.Length - 2] = _skirtF; bones[bones.Length - 1] = _skirtB;
                // the cloth blends up to four bones (hips, both thighs, a helper); WebGL's quality level skins two by default (QualitySettings High), which tore skirts
                _smr.quality = SkinQuality.Bone4;
            }
            _smr.bones = bones;
            _smr.rootBone = g.transform;
            _smr.sharedMaterial = material;
            _smr.shadowCastingMode = ShadowCastingMode.On;
            _smr.receiveShadows = true;
            _smr.updateWhenOffscreen = false;
            _smr.localBounds = bounds;
            _smr.skinnedMotionVectors = false;
            // the Animator decides culling from the renderers it found when it was enabled (the old ones, now hidden, or none): keep it animating
            Animator an = GetComponentInChildren<Animator>();
            if (an != null) an.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        }

        // ---------------------------------------------------------------- after the Animator (people)

        Transform[] _arm;   // upperarm.l, lowerarm.l, wrist.l, upperarm.r, lowerarm.r, wrist.r
        Transform[] _leg;   // upperleg.l, lowerleg.l, foot.l, upperleg.r, lowerleg.r, foot.r
        Transform _hips, _spine, _head;
        Vector3[] _sole; Transform[] _soleBone;
        Vector3[] _ankleRest, _toeRest;
        Quaternion[] _footRest;
        Animator _an;
        int _speedHash;
        bool _hasSpeed, _looked;
        float _walkW;

        /// <summary>0 standing .. 1 walking (from the Animator's Speed: full at a walk, none at a run); what the calm walk used this frame.</summary>
        public float WalkWeight { get { return _walkW; } }

        void FindBones()
        {
            if (_looked) return;
            _looked = true;
            var all = GetComponentsInChildren<Transform>(true);
            Transform By(string n) { foreach (Transform t in all) if (t.name == n) return t; return null; }
            _arm = new[] { By("upperarm.l"), By("lowerarm.l"), By("wrist.l"), By("upperarm.r"), By("lowerarm.r"), By("wrist.r") };
            _leg = new[] { By("upperleg.l"), By("lowerleg.l"), By("foot.l"), By("upperleg.r"), By("lowerleg.r"), By("foot.r") };
            _hips = By("hips"); _spine = By("spine"); _head = By("head");
            _ankleRest = new Vector3[2]; _toeRest = new Vector3[2]; _footRest = new[] { Quaternion.identity, Quaternion.identity };
            if (rest != null)
            {
                _ankleRest[0] = rest.At("foot.l"); _ankleRest[1] = rest.At("foot.r"); _toeRest[0] = rest.At("toes.l"); _toeRest[1] = rest.At("toes.r");
                for (int s = 0; s < 2; s++) { int i = rest.Index(s == 0 ? "foot.l" : "foot.r"); if (i >= 0 && i < rest.bind.Length) _footRest[s] = rest.bind[i].inverse.rotation; }
            }
            // 12.1 r5: three points on each shoe's sole (heel and ball on the foot bone, the tip on the toes), in those bones' rest frames
            _sole = new Vector3[6]; _soleBone = new Transform[6];
            if (rest != null)
            {
                Prop12 pp = Prop12.Of(rest.body >= 0 ? (Body12)rest.body : Body12.Girl);
                float L = pp.Foot * pp.H;
                for (int s = 0; s < 2; s++)
                {
                    string sx = s == 0 ? ".l" : ".r";
                    int fi = rest.Index("foot" + sx), ti = rest.Index("toes" + sx);
                    Vector3 an = rest.At("foot" + sx), to = rest.At("toes" + sx);
                    if (fi < 0 || ti < 0 || fi >= rest.bind.Length || ti >= rest.bind.Length) continue;
                    _sole[s * 3] = rest.bind[fi].MultiplyPoint3x4(new Vector3(an.x, 0f, an.z - 0.1f * L)); _soleBone[s * 3] = _leg[s * 3 + 2];
                    _sole[s * 3 + 1] = rest.bind[fi].MultiplyPoint3x4(new Vector3(to.x, 0f, to.z - 0.05f * L)); _soleBone[s * 3 + 1] = _leg[s * 3 + 2];
                    // (the tip on the toes bone read low at toe-off, so the run never came down: heel and ball only)
                }
            }
            _an = GetComponentInChildren<Animator>();
            _speedHash = Animator.StringToHash("Speed");
            if (_an != null && _an.runtimeAnimatorController != null)
                foreach (AnimatorControllerParameter p in _an.parameters) if (p.nameHash == _speedHash && p.type == AnimatorControllerParameterType.Float) _hasSpeed = true;
        }

        /// <summary>
        /// 12.1 r4 (CHAR12d): what runs after the Animator on people (every late update; also called by the editor stills): the calm walk, then the relaxed arms.
        /// <para>The calm walk: the KayKit walk is a chibi's march (knees high, a long stride). Each foot keeps its place across the body from the clip, but its
        /// step height is cut to <see cref="stepHeight"/> and its distance in front of or behind the hip to <see cref="stride"/>; the hips rise as far as needed to keep
        /// the standing leg nearly straight (so the shorter step does not make her crouch), and the thigh and shin reach the new ankle with a two-bone reach, the
        /// knee bending forward. The foot keeps the clip's angle. Full at a walk (Speed 2), none at a run (5): running is untouched.</para>
        /// <para>Planted soles: whenever both ankles are above their rest height (the idle clip floats her 1.5 cm), the hips come down by the smaller gap.</para>
        /// </summary>
        public void PostAnimate() { PostAnimate(-1f); }

        /// <summary>12.1 r5: the same with this frame's time step (the editor probe and tests step time themselves; negative: the frame's own).</summary>
        public void PostAnimate(float dt)
        {
            if (kind != Kind.Human) return;
            CalmWalk(dt < 0f ? (Application.isPlaying ? Time.deltaTime : 0f) : dt);
            StandTall();
            Upright();
            RelaxArms();
            Breathe38();   // PEOPLE38
            ClothHelpers();
        }

        // ---------------------------------------------------------------- 12.1 r5 (CHAR12e): cadence, the run's planted soles, upright walk, cloth helpers

        float _animBase = 1f, _animSet = -1f;
        float _runDrop, _runLowCur = 9f, _runLowPrev = 9f, _runBucket;

        /// <summary>
        /// How much faster than the clip the Move blend tree should play at this Speed: <see cref="walkRate"/> where the calm walk is on (the stride is cut to
        /// <see cref="stride"/>, so the same speed needs more steps a second; TESTER 12.1 P1-3 measured the feet skating 17-20 percent), <see cref="runRate"/> at a run.
        /// </summary>
        public float CadenceAt(float speed)
        {
            if (!calmWalk) return 1f;
            float run = Kit12.Smooth(2.6f, 4.2f, speed);
            float walk = Kit12.Smooth(0.15f, 0.9f, speed) * (1f - run);
            return Mathf.Lerp(1f, walkRate, walk) * Mathf.Lerp(1f, runRate, run);
        }

        void Update()
        {
            if (kind != Kind.Human || !Application.isPlaying) return;
            FindBones();
            if (_an == null || !_hasSpeed || !_an.isActiveAndEnabled) return;
            // the Animator evaluates after Update: play it faster for this frame only. LateUpdate puts the speed back unless someone else changed it meanwhile
            // (a frozen still sets 0: that stays 0). Only while the Animator plays at its normal rate: a mover that sets its own rate (TOWN12d's Town12Walker
            // matches the clip to its speed) keeps it, and can multiply by CadenceAt itself.
            if (Mathf.Abs(_an.speed - 1f) > 1e-4f) { _animSet = -1f; return; }
            _animBase = _an.speed;
            _animSet = _animBase * CadenceAt(_an.GetFloat(_speedHash));
            _an.speed = _animSet;
        }

        void OnDisable() { RestoreAnimSpeed(); }

        void RestoreAnimSpeed()
        {
            if (_an != null && _animSet >= 0f && _an.speed == _animSet) _an.speed = _animBase;
            _animSet = -1f;
        }

        /// <summary>The walk bends her forward at the hips; take most of it out (the chest and head come back over the hips).</summary>
        void Upright()
        {
            if (!calmWalk || _walkW < 0.01f || walkUpright <= 0f) return;
            Transform spine = _spine;
            if (spine == null) return;
            Vector3 right = transform.right;
            spine.rotation = Quaternion.AngleAxis(-walkUpright * _walkW, right) * spine.rotation;
        }

        /// <summary>
        /// The skirt helpers: <see cref="SkirtFName"/> moves like the hips, turned about the hip joint as far forward as the more forward thigh has swung;
        /// <see cref="SkirtBName"/> as far back as the more backward one. The front and back middle of skirts and coat skirts are bound to them, so the cloth
        /// over a stepping knee always swings out ahead of it (TESTER 12.1 P1-1: knees came through the front of skirts mid-stride).
        /// </summary>
        void ClothHelpers()
        {
            if (_skirtF == null || _skirtB == null || rest == null) return;
            FindBones();
            int hi = rest.Index("hips");
            if (_hips == null || hi < 0 || hi >= rest.bind.Length) return;
            Matrix4x4 toRoot = transform.worldToLocalMatrix;
            // r5b: the thigh's swing in her side plane (the root's y-z plane), measured from the rest skeleton's own thigh line (r5a measured it in the hips
            // bone's rest frame, which the humanoid retarget turns: a 25 degree step read as 51). The helper follows the hip joint, turned about it.
            // r5c: the cloth turns about the hip joint only as far as it must to stay in front of the knee (behind it, for the back): the knee's front plus
            // clearance, seen from the hip joint, against the rest cloth's front at that distance (about 0.11 of the height in front of the leg line)
            float angF = 0f, angB = 0f;
            Vector3 pivRest = rest.At("upperleg.l");
            Vector3 pivF = toRoot.MultiplyPoint3x4(_leg[0].position), pivB = pivF;
            Prop12 pp = Prop12.Of(rest.body >= 0 ? (Body12)rest.body : Body12.Girl);
            float clear = (pp.KneeR * 1.2f + 0.008f) * pp.H, front = 0.11f * pp.H;
            for (int s = 0; s < 2 && _leg[s * 3] != null && _leg[s * 3 + 1] != null; s++)
            {
                Vector3 hip = toRoot.MultiplyPoint3x4(_leg[s * 3].position), knee = toRoot.MultiplyPoint3x4(_leg[s * 3 + 1].position);
                Vector3 d = knee - hip;
                float down = Mathf.Max(1e-3f, -d.y), r = Mathf.Sqrt(d.y * d.y + d.z * d.z);
                float ra = Mathf.Max(r, front * 1.05f);
                float cloth = Mathf.Asin(Mathf.Clamp01(front / ra)) * Mathf.Rad2Deg;   // the rest cloth's angle from the leg line at the knee's distance
                float fa = Mathf.Atan2(d.z + clear, down) * Mathf.Rad2Deg - cloth;   // + : the knee would come through the front
                float ba = Mathf.Atan2(-d.z + clear, down) * Mathf.Rad2Deg - cloth;  // + : through the back
                if (fa > angF) { angF = fa; pivF = hip; }
                if (-ba < angB) { angB = -ba; pivB = hip; }
            }
            DebugCloth = "angF=" + angF.ToString("0.0") + " angB=" + angB.ToString("0.0");
            Matrix4x4 restH = Matrix4x4.Translate(rest.At("hips"));
            // about the root's x axis: AngleAxis about +x turns down toward -z, so a forward swing (cloth's lower edge toward +z) is the negative angle
            Vector3 pr = new Vector3(0f, pivRest.y, pivRest.z);
            float sway = toRoot.MultiplyPoint3x4(_hips.position).x - rest.At("hips").x;   // and her hips' sideways sway
            SetHelper(_skirtF, Matrix4x4.Translate(new Vector3(sway, pivF.y, pivF.z)) * Matrix4x4.Rotate(Quaternion.AngleAxis(-angF, Vector3.right)) * Matrix4x4.Translate(-pr) * restH);
            SetHelper(_skirtB, Matrix4x4.Translate(new Vector3(sway, pivB.y, pivB.z)) * Matrix4x4.Rotate(Quaternion.AngleAxis(-angB, Vector3.right)) * Matrix4x4.Translate(-pr) * restH);
        }

        static void SetHelper(Transform t, Matrix4x4 m)
        {
            t.localPosition = m.GetColumn(3);
            t.localRotation = Quaternion.LookRotation(m.GetColumn(2), m.GetColumn(1));
        }

        /// <summary>
        /// In the run: the lowest sole over the last stride (two windows of 0.45 s) is brought down to the floor, smoothly (the drop is the stride's lowest gap,
        /// not this frame's, so the run keeps its flight phase). <paramref name="dt"/> 0 (editor stills): the lowest gap seen so far, at once.
        /// </summary>
        void PlantRun(float gap, float run, float hWorld, float dt)
        {
            if (!plantRun || run < 0.01f) { _runDrop = 0f; _runLowCur = _runLowPrev = 9f; _runBucket = 0f; return; }
            _runLowCur = Mathf.Min(_runLowCur, gap);
            _runBucket += dt;
            if (_runBucket > 0.45f) { _runBucket = 0f; _runLowPrev = _runLowCur; _runLowCur = gap; }
            // the stride's lowest sole down to the floor, and 2 percent of her height more: the held stance ankle stands on the floor (Lock), so the foot is
            // down for a good part of the stance instead of one frame
            float want = Mathf.Clamp(Mathf.Min(_runLowCur, _runLowPrev) + runSink * hWorld, 0f, 0.09f * hWorld);
            _runDrop = dt > 0f ? Mathf.Lerp(_runDrop, want, 1f - Mathf.Exp(-6f * dt)) : want;
            _hips.position -= Vector3.up * _runDrop * run;
            DebugRun = "drop=" + _runDrop.ToString("0.000") + " want=" + want.ToString("0.000") + " gap=" + gap.ToString("0.000");
        }

        /// <summary>The run's last drop (the editor probe).</summary>
        public string DebugRun = "";

        /// <summary>12.1 r5: how far the lowest of the six sole points (heel, ball and tip of each shoe) is above her floor (world metres).</summary>
        float SoleGap()
        {
            float low = float.MaxValue;
            for (int i = 0; i < 6; i++)
                if (_soleBone[i] != null) low = Mathf.Min(low, _soleBone[i].localToWorldMatrix.MultiplyPoint3x4(_sole[i]).y);   // skinned as a vertex: bone x bind x rest point
            return low == float.MaxValue ? 0f : low - transform.position.y;
        }

        /// <summary>For the editor probe and tests: forget the run's lowest-sole memory.</summary>
        public void ResetMotion() { _runDrop = 0f; _runLowCur = _runLowPrev = 9f; _runBucket = 0f; _locked[0] = _locked[1] = false; _lockW[0] = _lockW[1] = 0f; }

        void CalmWalk(float dt)
        {
            if (!calmWalk) return;
            FindBones();
            if (_hips == null || _leg[0] == null || _leg[2] == null || _leg[3] == null || _leg[5] == null) return;
            float speed = _hasSpeed && _an != null && _an.isActiveAndEnabled ? _an.GetFloat(_speedHash) : 0f;
            float run = Kit12.Smooth(2.6f, 4.2f, speed);
            _walkW = Kit12.Smooth(0.15f, 0.9f, speed) * (1f - run);
            Vector3 up = Vector3.up, fwd = Vector3.ProjectOnPlane(transform.forward, up).normalized;
            float hWorld = rest != null && rest.body >= 0 ? Prop12.Of((Body12)rest.body).World : 1.5f;
            // planted soles: both ankles above their rest height -> the hips come down by the smaller gap
            float g0 = _leg[2].position.y - transform.TransformPoint(_ankleRest[0]).y, g1 = _leg[5].position.y - transform.TransformPoint(_ankleRest[1]).y;
            float gap = Mathf.Min(g0, g1);
            // and the toes (the idle clip tips the feet a little): the lowest of the four reaches the floor
            Transform toeL = _leg[2].childCount > 0 ? _leg[2].GetChild(0) : null, toeR = _leg[5].childCount > 0 ? _leg[5].GetChild(0) : null;
            if (toeL != null && toeR != null) gap = Mathf.Min(gap, Mathf.Min(toeL.position.y - transform.TransformPoint(_toeRest[0]).y, toeR.position.y - transform.TransformPoint(_toeRest[1]).y));
            // r4: and the mesh's own sole height at rest (the shoes' lowest point sits a few millimetres above the rest ankle's floor)
            if (_mesh != null && _mesh.bounds.min.y > 0f) gap += _mesh.bounds.min.y * transform.lossyScale.y * (1f - _walkW);
            float soleGap = run > 0.01f ? SoleGap() : 0f;
            if (gap > 0f) _hips.position -= up * Mathf.Min(gap, 0.03f * hWorld) * (1f - run);
            PlantRun(soleGap, run, hWorld, dt);   // 12.1 r5: the run too, from the shoes' soles (the joints read 3 cm high there)
            float lockW = footLock ? Mathf.Max(_walkW, run) : 0f;   // 12.1 r5: the stance foot is held in the run too
            _runW = run;
            if (_walkW < 0.01f && lockW < 0.01f) return;
            // the new ankle targets
            Vector3 t0 = Target(0, fwd), t1 = Target(1, fwd);
            // 12.1 r5 (TESTER 12.1 P1-3): while the clip has a foot down, that ankle stays where it touched down (its height still follows the clip), so the stance
            // foot does not slide whatever the clip's timing; it lets go when the clip lifts it and eases back onto the clip's path in 0.08 s
            if (footLock && dt > 0f)
            {
                t0 = Lock(0, t0, hWorld, dt, lockW); t1 = Lock(1, t1, hWorld, dt, lockW);
            }
            // the hips rise until the longer (standing) leg is nearly straight again
            float lift = Mathf.Min(Rise(0, t0), Rise(1, t1));
            lift = Mathf.Clamp(lift, 0f, 0.035f * hWorld) * _walkW;
            if (lift > 0f) _hips.position += up * lift;
            for (int s = 0; s < 2; s++)
            {
                Transform ul = _leg[s * 3], ll = _leg[s * 3 + 1], ft = _leg[s * 3 + 2];
                if (ul == null || ll == null || ft == null) continue;
                Quaternion keep = ft.rotation;
                Ik12.TwoBone(ul, ll, ft, s == 0 ? t0 : t1, ll.position + fwd * 0.3f, 1f);
                // the foot keeps the clip's angle, half way back toward flat (the lower step would otherwise dip the toes into the floor)
                ft.rotation = Quaternion.Slerp(keep, transform.rotation * _footRest[s], 0.5f * _walkW);
            }
        }

        readonly bool[] _locked = new bool[2];
        readonly Vector3[] _lockAt = new Vector3[2];
        readonly float[] _lockW = new float[2];
        float _runW;

        Vector3 Lock(int s, Vector3 t, float hWorld, float dt, float weight)
        {
            float lift = t.y - transform.TransformPoint(_ankleRest[s]).y;
            bool down = lift < lockHeight * hWorld;
            if (down && !_locked[s]) { _locked[s] = true; _lockAt[s] = t; }
            else if (!down) _locked[s] = false;
            _lockW[s] = _locked[s] ? 1f : Mathf.MoveTowards(_lockW[s], 0f, dt / 0.08f);   // holds at once (from where it touched down), lets go softly
            if (_runW > 0.01f) t.y = Mathf.Max(t.y, transform.TransformPoint(_ankleRest[s]).y);   // the run: a foot pressed under the floor stands on it
            if (_lockW[s] <= 0f) return t;
            return Vector3.Lerp(t, new Vector3(_lockAt[s].x, t.y, _lockAt[s].z), _lockW[s] * weight);
        }

        Vector3 Target(int s, Vector3 fwd)
        {
            Transform ul = _leg[s * 3], ft = _leg[s * 3 + 2];
            if (ul == null || ft == null) return Vector3.zero;
            Vector3 a = ft.position;
            float restY = transform.TransformPoint(_ankleRest[s]).y;
            float o = Vector3.Dot(a - ul.position, fwd);
            float lift = a.y - restY;
            float o2 = o * Mathf.Lerp(1f, stride, _walkW);
            float lift2 = lift > 0f ? lift * Mathf.Lerp(1f, stepHeight, _walkW) : lift;
            return a + fwd * (o2 - o) + Vector3.up * (lift2 - lift);
        }

        // ---------------------------------------------------------------- 12.2 (POLISH12): standing tall in the idle

        static readonly int s_MoveHash = Animator.StringToHash("Move");

        /// <summary>The idle's last correction (the editor probe): hips moved along her facing, lifted, and the head line turned (degrees).</summary>
        public string DebugIdle = "";

        /// <summary>1 in the Move state's idle (Speed 0), fading out by Speed 0.6 and across transitions to Talk, Cheer or Listen (those keep the clip's legs).</summary>
        float IdleWeight(float speed)
        {
            if (_an == null || !_an.isActiveAndEnabled || _an.runtimeAnimatorController == null) return 0f;
            float w = 1f - Kit12.Smooth(0.05f, 0.6f, speed);
            if (w <= 0f) return 0f;
            bool move = _an.GetCurrentAnimatorStateInfo(0).shortNameHash == s_MoveHash;
            if (_an.IsInTransition(0))
            {
                float k = Mathf.Clamp01(_an.GetAnimatorTransitionInfo(0).normalizedTime);
                bool next = _an.GetNextAnimatorStateInfo(0).shortNameHash == s_MoveHash;
                return w * Mathf.Clamp01((move ? 1f - k : 0f) + (next ? k : 0f));
            }
            return move ? w : 0f;
        }

        /// <summary>
        /// The retargeted KayKit idle stands her on bent knees with her hips back, sitting into them (advisor 07:20: "her idle from the side leans back with bent
        /// knees"). After the planted soles: the hip joints go over the ankles (along her facing only), the hips rise until the longer leg is
        /// <see cref="idleStraight"/> straight, both legs reach the clip's ankles again (the feet do not move, the knees bend forward), and the spine turns so the
        /// line from the hips to the head leans <see cref="idleLean"/> degrees forward. The walk and run are untouched (the weight is 0 from Speed 0.6).
        /// </summary>
        void StandTall()
        {
            if (!idleUpright || kind != Kind.Human) return;
            FindBones();
            if (_hips == null || _leg[0] == null || _leg[1] == null || _leg[2] == null || _leg[3] == null || _leg[4] == null || _leg[5] == null) return;
            float speed = _hasSpeed && _an != null && _an.isActiveAndEnabled ? _an.GetFloat(_speedHash) : 0f;
            float w = IdleWeight(speed);
            if (w < 0.01f) return;
            Vector3 up = Vector3.up, fwd = Vector3.ProjectOnPlane(transform.forward, up).normalized, right = Vector3.Cross(up, fwd);
            float hWorld = (rest != null && rest.body >= 0 ? Prop12.Of((Body12)rest.body).World : 1.5f) * Mathf.Max(0.01f, transform.lossyScale.y);
            Vector3 a0 = _leg[2].position, a1 = _leg[5].position;
            Quaternion f0 = _leg[2].rotation, f1 = _leg[5].rotation;
            // the hip joints over the ankles, along her facing (sideways stays the clip's)
            Vector3 hm = (_leg[0].position + _leg[3].position) * 0.5f, am = (a0 + a1) * 0.5f;
            float shift = Mathf.Clamp(Vector3.Dot(hm - am, fwd) - idleHipAhead * hWorld, -0.06f * hWorld, 0.06f * hWorld) * w;
            _hips.position -= fwd * shift;
            // up until the longer leg is nearly straight
            float lift = Mathf.Clamp(Mathf.Min(Rise(0, a0, idleStraight), Rise(1, a1, idleStraight)), 0f, 0.05f * hWorld) * w;
            _hips.position += up * lift;
            // both legs reach the clip's ankles again, the knees forward; the feet keep their angle
            Ik12.TwoBone(_leg[0], _leg[1], _leg[2], a0, _leg[1].position + fwd * 0.3f, 1f);
            Ik12.TwoBone(_leg[3], _leg[4], _leg[5], a1, _leg[4].position + fwd * 0.3f, 1f);
            _leg[2].rotation = f0; _leg[5].rotation = f1;
            // the head over the hips
            float turn = 0f;
            if (_spine != null && _head != null)
            {
                Vector3 v = _head.position - _hips.position;
                float ang = Mathf.Atan2(Vector3.Dot(v, fwd), Vector3.Dot(v, up)) * Mathf.Rad2Deg;   // + : leaning forward
                turn = Mathf.Clamp(idleLean - ang, -15f, 15f) * w;
                if (Mathf.Abs(turn) > 0.05f)
                {
                    Vector3 want = _hips.position + Quaternion.AngleAxis(turn, right) * v, sp = _spine.position;
                    _spine.rotation = Quaternion.FromToRotation(_head.position - sp, want - sp) * _spine.rotation;
                }
            }
            DebugIdle = "w=" + w.ToString("0.00") + " shift=" + shift.ToString("0.000") + " lift=" + lift.ToString("0.000") + " turn=" + turn.ToString("0.0");
        }

        /// <summary>How far the hip joint could rise before this leg (reaching <paramref name="t"/>) is 99 percent straight (negative: already past it).</summary>
        float Rise(int s, Vector3 t) { return Rise(s, t, 0.99f); }

        float Rise(int s, Vector3 t, float straight)
        {
            Transform ul = _leg[s * 3], ll = _leg[s * 3 + 1], ft = _leg[s * 3 + 2];
            if (ul == null || ll == null || ft == null) return 0f;
            float r = ((ll.position - ul.position).magnitude + (ft.position - ll.position).magnitude) * straight;
            Vector3 d = ul.position - t;
            float h2 = d.x * d.x + d.z * d.z;
            if (h2 >= r * r) return 0f;
            return Mathf.Sqrt(r * r - h2) - d.y;
        }

        /// <summary>
        /// 12.1 r3 (CHAR12c): brings the arms in toward the body after the clips have posed them: the sideways lean of the upper arm is kept to at most about
        /// 10 degrees and of the forearm to about 7, only while the arm points down. 12.1 r4: while walking the forward and back swing is softened to
        /// <see cref="armSwing"/> and the elbow opens a little. Runs every late update (the Animator rewrites the arm rotations each frame, so nothing accumulates).
        /// </summary>
        public void RelaxArms()
        {
            if (!relaxArms || kind != Kind.Human || guitar) return;
            FindBones();
            for (int s = 0; s < 2; s++)
            {
                Transform u = _arm[s * 3], l = _arm[s * 3 + 1], w = _arm[s * 3 + 2];
                if (u == null || l == null || w == null) continue;
                Bring(u, l.position - u.position, 0.18f);
                Bring(l, w.position - l.position, 0.12f);
                if (_walkW > 0.01f && calmWalk)
                {
                    Vector3 d = transform.InverseTransformDirection(l.position - u.position);
                    if (d.y < 0.3f * d.magnitude)   // 12.1 r5: walking the arms are never raised; r4's gate (pointing down) missed the arm swung far back
                    {
                        // r5: the swing ANGLE from straight down is scaled by armSwing and kept within 26 degrees (r4 scaled the forward component, which left an
                        // arm swung far back nearly level: in the r5a WebGL stills it stuck out straight behind her)
                        float sag = Mathf.Sqrt(d.y * d.y + d.z * d.z), th = Mathf.Atan2(d.z, -d.y);
                        float th2 = Mathf.Lerp(th, Mathf.Clamp(th * Swing38, -SwingLimit38, SwingLimit38), _walkW);   // PEOPLE38
                        Vector3 want = new Vector3(d.x, -Mathf.Cos(th2) * sag, Mathf.Sin(th2) * sag);
                        u.rotation = Quaternion.FromToRotation(transform.TransformDirection(d), transform.TransformDirection(want)) * u.rotation;
                        Vector3 ud = l.position - u.position, fd = w.position - l.position;
                        // 12.1 r5: the forearm opens more, most when the arm swings behind her (TESTER 12.1 P2-5: forearms far behind, elbows at 90 degrees)
                        float behind = Kit12.Smooth(0f, -0.35f, d.z / Mathf.Max(1e-5f, d.magnitude));
                        Vector3 fwant = Vector3.Slerp(fd.normalized, ud.normalized, (0.4f + 0.45f * behind) * _walkW);
                        // and the elbow bends at most about 35 degrees while she walks (the KayKit walk holds it near 90)
                        float maxBend = Mathf.Lerp(180f, 35f, _walkW);
                        if (Vector3.Angle(ud, fwant) > maxBend) fwant = Vector3.RotateTowards(ud.normalized, fwant, maxBend * Mathf.Deg2Rad, 0f);
                        Ik12.Aim(l, w, fwant.normalized * fd.magnitude, 1f);
                    }
                }
            }
        }

        void Bring(Transform bone, Vector3 world, float maxSide)
        {
            Vector3 d = transform.InverseTransformDirection(world);
            if (d.y > -0.2f * d.magnitude) return;   // raised or level: leave it
            float down = Mathf.Sqrt(d.y * d.y + d.z * d.z), lim = maxSide * down;
            if (Mathf.Abs(d.x) <= lim) return;
            Vector3 want = new Vector3(Mathf.Sign(d.x) * lim, d.y, d.z).normalized * d.magnitude;
            bone.rotation = Quaternion.FromToRotation(world, transform.TransformDirection(want)) * bone.rotation;
        }

        void LateUpdate()
        {
            RestoreAnimSpeed();
            if (_dirty && Char12Queue.Take(queued)) BuildNow();
            PostAnimate();
            if (_smr == null || _mesh == null || _blinkIdx < 0) return;
            if (!blink || BlinksOff) { if (_blinkT >= 0f) { _blinkT = -1f; _smr.SetBlendShapeWeight(_blinkIdx, 0f); } return; }
            float now = Time.time;
            if (_blinkT < 0f && now >= _nextBlink) _blinkT = 0f;
            if (_blinkT >= 0f)
            {
                _blinkT += Time.deltaTime;
                const float dur = 0.17f;
                float u = Mathf.Clamp01(_blinkT / dur);
                float w = u < 0.4f ? u / 0.4f : 1f - (u - 0.4f) / 0.6f;   // fast close, softer open
                _smr.SetBlendShapeWeight(_blinkIdx, 100f * Mathf.Clamp01(w));
                if (u >= 1f)
                {
                    _blinkT = -1f;
                    _smr.SetBlendShapeWeight(_blinkIdx, 0f);
                    if (!_double && UnityEngine.Random.value < 0.2f) { _double = true; _nextBlink = now + 0.12f; }
                    else { _double = false; _nextBlink = now + UnityEngine.Random.Range(2.5f, 6f); }
                }
            }
        }

        void OnDestroy()
        {
            if (_waiting) { _waiting = false; Char12Queue.Waiting--; }
            DropMesh();
        }
    }
}
