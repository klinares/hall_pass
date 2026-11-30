using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using UnityEngine;
using UnityEngine.Profiling;
using WorldTour.Core.Meta;
using WorldTour.World.Wardrobe;

namespace WorldTour.World.Characters12
{
    /// <summary>
    /// Phase 12.0/12.1 (test only): the stage for the character shots, under the coffee street's light. 12.1 sets: the new Star (x 30) in her new-save look beside a
    /// measuring board (one band per head), Bellatrix sitting beside her looking up; a second Bellatrix alone (x 40) for the side, front, paw and night shots;
    /// a line-up of the crew, the townspeople and a Star for scale (x 46 on); the old live Star, Riff and crew (x -30) for comparison. Driven from the browser:
    /// SendMessage('Char12Stage', 'Cmd', ...): 'star default' | 'star set &lt;slot&gt; &lt;id&gt; &lt;colour&gt; [pattern]' | 'guitar on|off' | 'dog &lt;id&gt; &lt;colour&gt;' | 'sit 0|1' |
    /// 'time day|night' | 'view &lt;preset&gt;' | 'blink on|off' | 'metrics'. Each answers WT_C12_DONE after three frames. Logs WT_WORLD_GAME_READY when the sets stand.
    /// </summary>
    public sealed class Char12Stage : MonoBehaviour
    {
        public GameObject newStar, newRiff;
        public GameObject[] newCrew = new GameObject[0], town = new GameObject[0];
        public GameObject oldStar, oldRiff;
        public GameObject[] oldCrew = new GameObject[0];
        public Camera cam;
        public Light sun, lamp;
        public Material material;

        const float StarX = 30f, SoloX = 40f, LineX = 46f, OldX = -30f;
        GameObject _star, _dog, _solo, _lineStar, _oldStar, _board;
        readonly List<GameObject> _line = new List<GameObject>();
        readonly List<Animator> _anims = new List<Animator>();
        Color _sunC, _ambSky, _ambEq, _ambGround; float _sunI, _ambI; Material _sky; Quaternion _sunR;

        public static AvatarLook StarLook() { return Look12Default().ToAvatar(); }
        static Look12 Look12Default()
        {
            return new Look12
            {
                top = "top:sweatshirt", topColor = AvatarCatalogue.Navy, bottom = "bottom:denimshorts", bottomColor = 13, shoes = "shoes:clogs", shoesColor = 15,
                hair = "hair:straight", hairColor = AvatarCatalogue.Espresso, hat = "hat:none", face = "face:smile", skin = 2, bag = "bag:waistbag", bagColor = 15, dog = "dog:buckle", dogColor = 16,   // 12.2 (POLISH12): espresso, as AvatarLook.NewSave
            };
        }

        /// <summary>The 12.0 slice looks, kept for the editor measure and old comparisons.</summary>
        public static AvatarLook SliceLook(int outfit, int hair)
        {
            string[] tops = { "top:zipjacket", "top:hoodie", "top:tee" }, bots = { "bottom:jeans", "bottom:shorts", "bottom:skirt" }, shoes = { "shoes:boots", "shoes:sneakers", "shoes:flats" };
            string[] hairs = { "hair:bob", "hair:ponytail", "hair:afro" };
            AvatarLook l = AvatarLook.Default();
            l.Top = new AvatarPick(tops[outfit], outfit == 1 ? 13 : (outfit == 2 ? 7 : 0), outfit == 1 ? 1 : 0);
            l.Bottom = new AvatarPick(bots[outfit], outfit == 2 ? 16 : 2, outfit == 2 ? 2 : 0);
            l.Shoes = new AvatarPick(shoes[outfit], outfit == 0 ? 19 : (outfit == 1 ? 20 : 5));
            l.Hair = new AvatarPick(hairs[hair], hair == 1 ? AvatarCatalogue.Honey : (hair == 2 ? AvatarCatalogue.Brown : AvatarCatalogue.Chestnut));
            l.HairColor = l.Hair.Color;
            l.Skin = hair == 0 ? 0 : (hair == 1 ? 3 : 6);
            return l;
        }

        IEnumerator Start()
        {
            Char12Body.BlinksOff = true;
            _sunC = sun != null ? sun.color : Color.white; _sunI = sun != null ? sun.intensity : 1f; _sunR = sun != null ? sun.transform.rotation : Quaternion.identity;
            _ambSky = RenderSettings.ambientSkyColor; _ambEq = RenderSettings.ambientEquatorColor; _ambGround = RenderSettings.ambientGroundColor; _ambI = RenderSettings.ambientIntensity; _sky = RenderSettings.skybox;
            if (newStar != null) { _star = Spawn(newStar, new Vector3(StarX, 0f, 0f), -10f, "new_Star"); Look(_star, StarLook()); }
            if (newRiff != null)
            {
                _dog = Spawn(newRiff, new Vector3(StarX + 0.72f, 0f, 0.42f), 0f, "new_Bellatrix");
                FaceNose(_dog, new Vector3(-1f, 0f, 0.45f));
                _solo = Spawn(newRiff, new Vector3(SoloX, 0f, 0f), 0f, "solo_Bellatrix");
                FaceNose(_solo, Vector3.left);
            }
            // the line-up: crew, townspeople and the Star, mixed so heights and ages sit side by side
            var order = new List<GameObject>();
            if (town.Length >= 6 && newCrew.Length >= 3)
                order.AddRange(new[] { town[3], town[0], town[5], newCrew[0], null, town[4], town[1], town[2], newCrew[1], newCrew[2] });
            for (int i = 0; i < order.Count; i++)
            {
                Vector3 p = new Vector3(LineX + i * 0.78f, 0f, (i % 2) * 0.25f);
                GameObject g = order[i] == null ? (_lineStar = Spawn(newStar, p, 0f, "line_Star")) : Spawn(order[i], p, (i - 4.5f) * -2.5f, "line_" + order[i].name);
                if (order[i] == null) Look(g, StarLook());
                _line.Add(g);
            }
            if (oldStar != null) { _oldStar = Spawn(oldStar, new Vector3(OldX, 0f, 0f), -10f, "old_Star"); StarWardrobe.On(_oldStar).Apply(AvatarLook.Default()); }
            _board = Board(new Vector3(StarX - 0.62f, 0f, -0.25f));
            yield return null;
            yield return new WaitForSeconds(1f);
            Freeze();
            Sit(1f);
            View("default");
            yield return null; yield return null;
            UnityEngine.Debug.Log("WT_WORLD_GAME_READY place=char12stage");
        }

        GameObject Spawn(GameObject prefab, Vector3 p, float yaw, string name)
        {
            GameObject g = Instantiate(prefab, p, Quaternion.Euler(0f, yaw, 0f));
            g.name = name;
            foreach (var c in g.GetComponentsInChildren<MonoBehaviour>(true)) if (c is PlayerController || c.GetType().Name == "LookAtPlayer") c.enabled = false;
            return g;
        }

        /// <summary>Turns a dog so her nose points along <paramref name="dir"/> (her nose is the root's -z).</summary>
        static void FaceNose(GameObject dog, Vector3 dir) { dog.transform.rotation = Quaternion.LookRotation(-dir.normalized, Vector3.up); }

        /// <summary>A measuring board behind the Star: one band per head (her height over her head count), alternating light and dark, with thin dark lines between.</summary>
        GameObject Board(Vector3 at)
        {
            if (material == null) return null;
            var b = new Build12(4096, 16384);
            Prop12 gp = Prop12.Of(Body12.Girl);
            float h = gp.World / gp.Heads;   // 12.1 r3: one band per head (5.5 heads: the top band is half a head)
            var rings = new List<Ring>();
            int bands = Mathf.CeilToInt(gp.Heads - 0.01f);
            for (int i = 0; i < bands; i++)
            {
                Color c = i % 2 == 0 ? new Color(0.93f, 0.9f, 0.84f) : new Color(0.72f, 0.78f, 0.86f);
                rings.Clear();
                float bh = Mathf.Min(h, gp.World - i * h);
                Vector3 c0 = new Vector3(0f, i * h + bh * 0.5f, 0f);
                Kit12.Path(rings, new[] { c0 - Vector3.forward * 0.01f, c0 + Vector3.forward * 0.01f }, 2, Vector3.right, t => new Vector2(0.16f, bh * 0.5f - 0.004f), Mat12.Gloss(c, 0.1f), true, true, 0.12f, null, 2);
                Kit12.Sweep(b, rings, 24);
            }
            var go = new GameObject("HeadBoard");
            go.transform.position = at;
            var mesh = new Mesh { name = "HeadBoard" };
            b.ToStaticMesh(mesh);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = material;
            return go;
        }

        void Freeze()
        {
            _anims.Clear();
            foreach (var a in FindObjectsByType<Animator>(FindObjectsSortMode.None)) _anims.Add(a);
            foreach (Animator a in _anims)
            {
                if (a.runtimeAnimatorController == null || a.GetComponentInParent<DogFollower>() != null) continue;
                if (a.HasState(0, Animator.StringToHash("Move"))) a.Play("Move", 0, 0.3f);
                a.Update(0f);
                a.speed = 0f;
            }
        }

        static void Look(GameObject g, AvatarLook l)
        {
            var body = g.GetComponent<Char12Body>();
            if (body != null) { body.Apply(l); body.BuildNow(); }
        }

        void Sit(float s)
        {
            foreach (GameObject d in new[] { _dog, _solo })
            {
                if (d == null) continue;
                var p = d.GetComponent<Bella12Pose>();
                if (p == null) continue;
                p.forceSit = d == _solo ? 0f : s;
                p.lookAt = d == _dog && _star != null ? _star.transform.position + Vector3.up * 1.32f : Vector3.zero;
            }
        }

        public void Cmd(string cmd) { StartCoroutine(Run(cmd)); }

        IEnumerator Run(string cmd)
        {
            string[] a = cmd.Split(' ');
            int I(int k, int d) { int v; return a.Length > k && int.TryParse(a[k], NumberStyles.Integer, CultureInfo.InvariantCulture, out v) ? v : d; }
            switch (a[0])
            {
                case "star":
                    if (a[1] == "default") Look(_star, StarLook());
                    else if (a[1] == "set")
                    {
                        AvatarLook l = StarLook();
                        if (a[2] == "hat" || a[2] == "glasses" || a[2] == "hair") { l.Bag = new AvatarPick("bag:none", 0); }
                        l.Set(a[2], new AvatarPick(a[3], I(4, 0), I(5, 0)));
                        if (a[2] == "hair") l.HairColor = I(4, l.HairColor);
                        Look(_star, l);
                    }
                    break;
                case "guitar": { var bd = _star.GetComponent<Char12Body>(); bd.ShowGuitar(a[1] == "on"); bd.BuildNow(); break; }
                case "dog":
                    foreach (GameObject d in new[] { _dog, _solo })
                    {
                        if (d == null) continue;
                        AvatarLook l = StarLook(); l.Dog = new AvatarPick(a[1], I(2, 16));
                        Look(d, l);
                    }
                    break;
                case "sit":
                    if (_solo != null) { var p = _solo.GetComponent<Bella12Pose>(); p.forceSit = a[1] == "1" ? 1f : 0f; p.lookAt = _solo.transform.position + new Vector3(-0.9f, 1.32f, 0.1f); }
                    break;
                case "trot":   // 12.1 r4: 'trot <m/s> [phase]': the solo Bellatrix trots in place (0 stops); a phase holds that moment of the stride
                    if (_solo != null)
                    {
                        var p = _solo.GetComponent<Bella12Pose>();
                        float sp, ph;
                        p.forceTrot = a.Length > 1 && float.TryParse(a[1], NumberStyles.Float, CultureInfo.InvariantCulture, out sp) ? sp : 0f;
                        p.trotPhase = a.Length > 2 && float.TryParse(a[2], NumberStyles.Float, CultureInfo.InvariantCulture, out ph) ? ph : -1f;
                        if (p.forceTrot > 0f) p.forceSit = 0f;
                        p.lookAt = Vector3.zero;
                    }
                    break;
                case "pose":   // 12.1 r4: 'pose walk' freezes the Star mid-stride (the widest step with both feet low, as the editor stills pick it); 'pose idle' back
                    if (_star != null) PoseStar(a.Length > 1 && a[1] == "walk");
                    break;
                case "time": SetTime(a[1] == "night"); break;
                case "view": View(a[1]); break;
                case "blink": Char12Body.BlinksOff = a[1] == "off"; break;
                case "metrics": yield return StartCoroutine(Metrics()); break;
            }
            yield return null; yield return null; yield return null;
            yield return new WaitForEndOfFrame();
            UnityEngine.Debug.Log("WT_C12_DONE " + cmd);
        }

        void PoseStar(bool walk)
        {
            Animator an = _star.GetComponentInChildren<Animator>();
            if (an == null || !an.HasState(0, Animator.StringToHash("Move"))) return;
            Transform fl = null, fr = null;
            foreach (Transform t in _star.GetComponentsInChildren<Transform>(true)) { if (t.name == "foot.l") fl = t; else if (t.name == "foot.r") fr = t; }
            an.speed = 1f;
            an.SetFloat("Speed", walk ? 2f : 0f);
            float bestT = 0.3f, best = -1f;
            if (walk && fl != null && fr != null)
                for (int k = 0; k < 24; k++)
                {
                    an.Play("Move", 0, k / 24f); an.Update(0f);
                    float sep = Mathf.Abs(fl.position.z - fr.position.z) - 2.5f * Mathf.Max(fl.position.y, fr.position.y);
                    if (sep > best) { best = sep; bestT = k / 24f; }
                }
            an.Play("Move", 0, bestT); an.Update(0f);
            an.speed = 0f;
        }

        void SetTime(bool night)
        {
            if (sun != null)
            {
                sun.color = night ? new Color(0.55f, 0.65f, 1f) : _sunC;
                sun.intensity = night ? 0.22f : _sunI;
                sun.transform.rotation = night ? Quaternion.Euler(38f, 140f, 0f) : _sunR;
            }
            if (lamp != null) lamp.gameObject.SetActive(night);
            float k = night ? 0.22f : 1f;
            RenderSettings.ambientSkyColor = _ambSky * k + (night ? new Color(0.02f, 0.03f, 0.08f) : Color.clear);
            RenderSettings.ambientEquatorColor = _ambEq * k; RenderSettings.ambientGroundColor = _ambGround * k;
            RenderSettings.skybox = night ? null : _sky;
            if (cam != null) { cam.clearFlags = night ? CameraClearFlags.SolidColor : CameraClearFlags.Skybox; cam.backgroundColor = new Color(0.03f, 0.05f, 0.12f); }
            DynamicGI.UpdateEnvironment();
        }

        /// <summary>The middle of the Star's head (her standing proportions: a sixth of 1.50 m below the crown, halved), not the head bone, which sits at the chin.</summary>
        Vector3 HeadOf(GameObject s)
        {
            Prop12 p = Prop12.Of(Body12.Girl);
            return s.transform.position + Vector3.up * (p.World - p.World / p.Heads * 0.5f);
        }

        void View(string preset)
        {
            if (cam == null) cam = Camera.main;
            Vector3 target, from; float fov = 30f;
            Vector3 dp = _solo != null ? _solo.transform.position : new Vector3(SoloX, 0f, 0f);
            switch (preset)
            {
                case "head": { Vector3 h = HeadOf(_star) + Vector3.up * 0.03f; target = h; from = h + new Vector3(-0.25f, 0.06f, 1.3f); fov = 22f; break; }
                case "hair": { Vector3 h = HeadOf(_star); target = h + Vector3.down * 0.2f; from = h + new Vector3(-1.2f, 0.1f, 1.3f); fov = 30f; break; }
                case "feet": target = new Vector3(StarX, 0.16f, 0.05f); from = new Vector3(StarX - 0.5f, 0.62f, 1.45f); fov = 26f; break;
                case "back": target = new Vector3(StarX, 0.95f, 0f); from = new Vector3(StarX + 1.5f, 1.35f, -2.6f); fov = 28f; break;
                case "guitar": target = new Vector3(StarX, 0.8f, 0f); from = new Vector3(StarX - 0.5f, 1.0f, 3.1f); fov = 30f; break;
                case "full": target = new Vector3(StarX, 0.76f, 0f); from = new Vector3(StarX - 0.4f, 0.95f, 3.4f); fov = 30f; break;
                case "prop": target = new Vector3(StarX - 0.3f, 0.76f, 0f); from = new Vector3(StarX - 0.3f, 0.78f, 4.2f); fov = 26f; break;
                case "default": target = new Vector3(StarX + 0.25f, 0.72f, 0.1f); from = new Vector3(StarX - 0.6f, 1.05f, 3.6f); fov = 30f; break;
                case "closeup": { Vector3 h = HeadOf(_star); target = h + Vector3.down * 0.12f; from = h + new Vector3(-0.35f, 0.0f, 1.7f); fov = 26f; break; }
                case "dog_side": target = dp + new Vector3(0f, 0.42f, 0f); from = dp + new Vector3(-0.2f, 0.62f, 2.6f); fov = 30f; break;
                case "dog_front": target = dp + new Vector3(-0.2f, 0.5f, 0f); from = dp + new Vector3(-2.3f, 0.75f, 0.55f); fov = 30f; break;
                case "dog_paws": target = dp + new Vector3(-0.08f, 0.1f, 0.05f); from = dp + new Vector3(-1.05f, 0.35f, 1.05f); fov = 30f; break;
                case "dog_head": target = dp + new Vector3(-0.45f, 0.66f, 0f); from = dp + new Vector3(-1.4f, 0.85f, 0.9f); fov = 26f; break;
                case "dog_night": target = dp + new Vector3(-0.1f, 0.45f, 0f); from = dp + new Vector3(-1.6f, 0.8f, 2.0f); fov = 30f; break;
                case "crew_town": target = new Vector3(LineX + 3.5f, 0.85f, 0.1f); from = new Vector3(LineX + 3.5f, 1.35f, 10.5f); fov = 32f; break;
                case "old_full": target = new Vector3(OldX, 0.86f, 0f); from = new Vector3(OldX - 0.45f, 1.12f, 3.6f); fov = 30f; break;
                default: target = new Vector3(StarX, 0.76f, 0f); from = new Vector3(StarX - 0.4f, 0.95f, 3.4f); break;
            }
            if (preset == "dog_night" && lamp != null) lamp.transform.position = dp + new Vector3(-0.8f, 2.2f, 1.2f);
            else if (lamp != null) lamp.transform.position = new Vector3(StarX + 1.2f, 2.4f, 1.4f);
            cam.transform.position = from;
            cam.transform.rotation = Quaternion.LookRotation(target - from, Vector3.up);
            cam.fieldOfView = fov;
        }

        // ---------------------------------------------------------------- numbers

        static string F(double v) { return v.ToString("0.##", CultureInfo.InvariantCulture); }

        /// <summary>
        /// 12.1 r4 (CHAR12d): the cost of an apply, measured as the game applies: ONE apply a frame (in WebGL the collector runs between frames), every
        /// catalogue id through the Star, three runs; per apply the mono-used growth over the build (Char12Body.LastGarbage) and its two parts (shape, mesh).
        /// Logs WT_C12_APPLY per run with the worst sample's id, then Bellatrix's looks, the crowd queue's counters and the memory.
        /// </summary>
        IEnumerator Metrics()
        {
            if (_star != null) Count("star", _star);
            if (_dog != null) Count("bellatrix", _dog);
            if (_oldStar != null) Count("old_star", _oldStar);
            for (int i = 0; i < _line.Count; i++) Count(_line[i].name, _line[i]);
            var body = _star.GetComponent<Char12Body>();
            for (int run = 1; run <= 3; run++)
            {
                double ms = 0, maxMs = 0; long bytes = 0, maxBytes = 0, shapeB = 0, meshB = 0, maxShape = 0, maxMesh = 0; int n = 0, maxV = 0, over = 0; string worst = "";
                foreach (string slot in new[] { AvatarCatalogue.Top, AvatarCatalogue.Bottom, AvatarCatalogue.Shoes, AvatarCatalogue.Hair, AvatarCatalogue.Hat, AvatarCatalogue.Glasses, AvatarCatalogue.Bag, AvatarCatalogue.Guitar, AvatarCatalogue.Face })
                    foreach (AvatarItem it in AvatarCatalogue.InSlot(slot))
                    {
                        AvatarLook l = StarLook();
                        l.Set(slot, new AvatarPick(it.Id, 4, slot == AvatarCatalogue.Top || slot == AvatarCatalogue.Bottom ? 2 : 0));
                        if (slot == AvatarCatalogue.Guitar) body.guitar = true;
                        body.Apply(l); body.BuildNow();
                        body.guitar = false;
                        long g = body.LastGarbage;
                        ms += body.LastMs; bytes += g; shapeB += body.LastGarbageShape; meshB += body.LastGarbageMesh; n++;
                        if (g > 1024 * 1024) over++;
                        if (g > maxBytes) { maxBytes = g; worst = it.Id; maxShape = body.LastGarbageShape; maxMesh = body.LastGarbageMesh; }
                        maxMs = Math.Max(maxMs, body.LastMs); maxV = Math.Max(maxV, body.Vertices);
                        yield return null;   // one apply a frame
                    }
                UnityEngine.Debug.Log("WT_C12_APPLY who=star run=" + run + " ids=" + n + " ms_avg=" + F(ms / n) + " ms_max=" + F(maxMs) + " garbageKB_avg=" + F(bytes / 1024.0 / n)
                    + " garbageKB_max=" + F(maxBytes / 1024.0) + " worst=" + worst + " worst_shapeKB=" + F(maxShape / 1024.0) + " worst_meshKB=" + F(maxMesh / 1024.0)
                    + " shapeKB_avg=" + F(shapeB / 1024.0 / n) + " meshKB_avg=" + F(meshB / 1024.0 / n) + " over1MB=" + over + " verts_max=" + maxV + " counter=mono-used one-apply-a-frame");
            }
            Look(_star, StarLook());
            yield return null;
            var db = _dog.GetComponent<Char12Body>();
            double dms = 0, dmaxMs = 0; long dbytes = 0, dmaxBytes = 0; int dn = 0, dmaxV = 0;
            var dogIds = new List<string>();
            foreach (AvatarItem it in AvatarCatalogue.InSlot(AvatarCatalogue.Dog)) dogIds.Add(it.Id);
            if (!dogIds.Contains("dog:buckle")) dogIds.Add("dog:buckle");
            foreach (string id in dogIds)
            {
                AvatarLook l = StarLook(); l.Dog = new AvatarPick(id, 16);
                db.Apply(l); db.BuildNow();
                dms += db.LastMs; dbytes += db.LastGarbage; dn++;
                dmaxMs = Math.Max(dmaxMs, db.LastMs); dmaxBytes = Math.Max(dmaxBytes, db.LastGarbage); dmaxV = Math.Max(dmaxV, db.Vertices);
                yield return null;
            }
            UnityEngine.Debug.Log("WT_C12_APPLY who=bellatrix ids=" + dn + " ms_avg=" + F(dms / dn) + " ms_max=" + F(dmaxMs) + " garbageKB_avg=" + F(dbytes / 1024.0 / dn) + " garbageKB_max=" + F(dmaxBytes / 1024.0) + " verts_max=" + dmaxV);
            AvatarLook back = StarLook(); db.Apply(back); db.BuildNow();
            yield return null;
            // one apply per frame: five looks queued in one frame build once
            yield return StartCoroutine(Coalesce(body));
            UnityEngine.Debug.Log("WT_C12_QUEUE built=" + Char12Queue.Built + " reused=" + Char12Queue.Reused + " shared_meshes=" + Char12Queue.SharedMeshes + " waiting=" + Char12Queue.Waiting
                + " buffersMB=" + F(Char12Queue.BufferBytes / 1048576.0));
            UnityEngine.Debug.Log("WT_C12_MEMORY monoUsedMB=" + F(Profiler.GetMonoUsedSizeLong() / 1048576.0) + " monoHeapMB=" + F(Profiler.GetMonoHeapSizeLong() / 1048576.0)
                + " allocatedMB=" + F(Profiler.GetTotalAllocatedMemoryLong() / 1048576.0) + " reservedMB=" + F(Profiler.GetTotalReservedMemoryLong() / 1048576.0));
        }

        IEnumerator Coalesce(Char12Body body)
        {
            yield return null;
            int a0 = body.Applies;
            for (int i = 0; i < 5; i++) { AvatarLook l = StarLook(); l.Top = new AvatarPick(i % 2 == 0 ? "top:tee" : "top:hoodie", i, 0); body.Apply(l); }
            yield return null; yield return null;
            UnityEngine.Debug.Log("WT_C12_COALESCE queued=5 built=" + (body.Applies - a0));
            Look(_star, StarLook());
        }

        void Count(string who, GameObject g)
        {
            int renderers = 0, draws = 0, verts = 0, tris = 0, blend = 0;
            long meshBytes = 0, texBytes = 0;
            var seen = new HashSet<UnityEngine.Object>();
            foreach (Renderer r in g.GetComponentsInChildren<Renderer>(false))
            {
                if (!r.enabled || !r.gameObject.activeInHierarchy) continue;
                Mesh m = r is SkinnedMeshRenderer ? ((SkinnedMeshRenderer)r).sharedMesh : (r.GetComponent<MeshFilter>() != null ? r.GetComponent<MeshFilter>().sharedMesh : null);
                if (m == null) continue;
                renderers++;
                draws += Mathf.Max(1, Mathf.Min(m.subMeshCount, r.sharedMaterials.Length));
                verts += m.vertexCount; tris += (int)(m.GetIndexCount(0) / 3);
                blend += m.blendShapeCount;
                if (seen.Add(m)) meshBytes += Profiler.GetRuntimeMemorySizeLong(m);
                foreach (Material mat in r.sharedMaterials)
                {
                    if (mat == null) continue;
                    foreach (string p in mat.GetTexturePropertyNames())
                    {
                        Texture t = mat.GetTexture(p);
                        if (t != null && seen.Add(t)) texBytes += Profiler.GetRuntimeMemorySizeLong(t);
                    }
                }
            }
            UnityEngine.Debug.Log("WT_C12_METRICS who=" + who + " renderers=" + renderers + " drawcalls=" + draws + " verts=" + verts + " tris=" + tris + " blendshapes=" + blend
                + " meshKB=" + F(meshBytes / 1024.0) + " texKB=" + F(texBytes / 1024.0));
        }
    }
}
