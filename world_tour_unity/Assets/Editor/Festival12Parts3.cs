// Phase 12.3 (V12C): the festival's ferris wheel, big top, ground fill and people. Part of Festival12Builder.
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using WorldTour.World;
using WorldTour.World.Art12;
using WorldTour.World.Places;
using static Slice12Kit;
using static V12C;

public static partial class Festival12Builder
{
    // ---------- the ferris wheel (turns; the cabins hang level) ----------

    static GameObject Cabin(Transform parent, Material body, string name)
    {
        var g = new Group("cabin", parent, false) { shadows = true };
        Bx(g[body], Matrix4x4.identity, V(0, -0.8f, 0), V(1.3f, 1.0f, 1.0f), 0.2f, 2);
        Bx(g[pCream], Matrix4x4.identity, V(0, -0.2f, 0), V(1.5f, 0.12f, 1.2f), 0.05f, 1);
        Bx(g[mGlowBulb], Matrix4x4.identity, V(0, -0.72f, -0.51f), V(0.95f, 0.45f, 0.03f), 0.03f, 1);
        Bx(g[mGlowBulb], Matrix4x4.identity, V(0, -0.72f, 0.51f), V(0.95f, 0.45f, 0.03f), 0.03f, 1);
        Rod(g[mSteel], V(0, -0.2f, 0), V(0, 0.15f, 0), 0.05f);
        return g.FlushAs(name);
    }

    static void Wheel(Transform parent, Vector3 baseP, float radius)
    {
        float cy = radius + 1.8f;
        var root = Node("FerrisWheel12", parent);
        var wheel = Node("Wheel", root); wheel.position = baseP + V(0, cy, 0);
        var spin = wheel.gameObject.AddComponent<PlaceMotion>(); spin.kind = PlaceMotion.Kind.Spin; spin.axis = Vector3.forward; spin.speed = 4f;
        var g = new Group("wheelrim", wheel, false) { shadows = false };
        // built in the wheel's own frame (origin at the hub, the rim in x/y, depth along z)
        var zm = Matrix4x4.TRS(Vector3.zero, Quaternion.Euler(90, 0, 0), Vector3.one);   // a lathe's y axis along z
        foreach (float z in new[] { -0.5f, 0.5f }) g[cWhite].Lathe(At(zm, V(0, z, 0)), Torus(radius, 0.13f, 8), 40);
        for (int i = 0; i < 12; i++)
        {
            float a = i / 12f * Mathf.PI * 2f;
            Vector3 rimP = V(Mathf.Cos(a) * radius, Mathf.Sin(a) * radius, 0);
            foreach (float z in new[] { -0.5f, 0.5f }) Rod(g[mSteel], V(0, 0, z), rimP + V(0, 0, z), 0.07f, 1);
            Rod(g[mSteel], rimP + V(0, 0, -0.5f), rimP + V(0, 0, 0.5f), 0.07f, 1);
        }
        g[cWhite].Lathe(zm * Matrix4x4.Translate(V(0, -0.7f, 0)), Cyl(0.6f, 1.4f), 14);
        for (int i = 0; i < 48; i++)
        {
            float a = i / 48f * Mathf.PI * 2f;
            g[mGlowBulb].Ball(V(Mathf.Cos(a) * (radius + 0.3f), Mathf.Sin(a) * (radius + 0.3f), 0), V(0.22f, 0.22f, 0.22f), 6);
        }
        g.Flush();
        // the cabins: pivots on the rim that turn the other way, so every cabin hangs level
        Material[] bodies = { pCoral, pYellow, pTeal, pPink, pLilac, pOrange };
        for (int i = 0; i < 12; i++)
        {
            float a = i / 12f * Mathf.PI * 2f;
            var pivot = Node("CabinPivot", wheel);
            pivot.localPosition = V(Mathf.Cos(a) * radius, Mathf.Sin(a) * radius, 0);
            var back = pivot.gameObject.AddComponent<PlaceMotion>(); back.kind = PlaceMotion.Kind.Spin; back.axis = Vector3.forward; back.speed = -4f;
            Cabin(pivot, bodies[i % bodies.Length], "Cabin" + i);
        }
        Dynamic(wheel);
        // the A-frame legs and a booth, static, in world space
        var lg = new Group("wheelframe", root, true, 0.4f);
        foreach (float z in new[] { -0.9f, 0.9f })
        {
            Rod(lg[cWhite], baseP + V(-4.2f, 0.3f, z), baseP + V(0, cy, z), 0.3f);
            Rod(lg[cWhite], baseP + V(4.2f, 0.3f, z), baseP + V(0, cy, z), 0.3f);
        }
        Rod(lg[cWhite], baseP + V(-4.2f, 0.4f, -0.9f), baseP + V(-4.2f, 0.4f, 0.9f), 0.3f);
        Rod(lg[cWhite], baseP + V(4.2f, 0.4f, -0.9f), baseP + V(4.2f, 0.4f, 0.9f), 0.3f);
        Bx(lg[pCoral], Matrix4x4.identity, baseP + V(-6.5f, 0.95f, -1f), V(2f, 1.9f, 2f), 0.2f, 2);
        BxR(lg[aRedWhite], Matrix4x4.identity, baseP + V(-6.5f, 2.0f, -1.4f), V(-15, 0, 0), V(2.4f, 0.06f, 1.3f), 0.02f, 1);
        lg.Flush();
    }

    // ---------- the big top ----------

    static void BigTop(Transform parent, Vector3 c)
    {
        var g = new Group("bigtop", parent, false) { shadows = true };
        g[aRedWhite].Lathe(c, new[] { V2(6f, 0), V2(6f, 3.6f), V2(6.45f, 3.75f), V2(0.15f, 10.5f) }, 28);
        g[aRedWhite].Lathe(c + V(0, 3.6f, 0), new[] { V2(6.45f, -0.35f), V2(6.3f, -0.55f), V2(6.0f, -0.35f) }, 28);
        Rod(g[mBrass], c + V(0, 10.4f, 0), c + V(0, 12.0f, 0), 0.14f);
        g[mBrass].Ball(c + V(0, 12.2f, 0), V(0.4f, 0.4f, 0.4f), 8);
        var fm = Matrix4x4.TRS(c + V(0, 12.0f, 0), Quaternion.Euler(0, 90, 0), Vector3.one);
        g[pYellow].Extrude(fm, new[] { V2(0, 0), V2(0, -0.6f), V2(1.7f, -0.3f) }, 0.03f);
        for (int i = 0; i < 40; i++)
        {
            float a = i / 40f * Mathf.PI * 2f;
            g[mGlowBulb].Ball(c + V(Mathf.Cos(a) * 6.5f, 3.35f, Mathf.Sin(a) * 6.5f), V(0.2f, 0.2f, 0.2f), 6);
        }
        g.Flush();
    }

    // ---------- ground fill: no empty 4 m square of grass ----------

    static int s_EmptyBefore, s_EmptyAfter, s_Filled;

    static IEnumerable<Vector3> Cells()
    {
        for (float x = -22f; x <= 22.1f; x += 4f)
            for (float z = -16f; z <= 24f; z += 4f) yield return V(x, 0, z);
    }

    static bool Covered(Vector3 c)
    {
        if (OnDesigned(c)) return true;
        foreach (var m in Marks) if (new Vector2(m.x - c.x, m.y - c.z).magnitude < m.z + 1.2f) return true;
        return false;
    }

    static void FillEmpty(Group gp)
    {
        s_EmptyBefore = 0; s_EmptyAfter = 0; s_Filled = 0;
        foreach (var kz in s_Keep) Mark(kz.p, Mathf.Min(kz.r, 2.0f));   // the spots where she stands and talks and the wardrobe trunk are occupied ground too
        int k = 0;
        foreach (var c in Cells())
        {
            if (Covered(c)) continue;
            s_EmptyBefore++;
            Vector3 p = c + V(Rnd(-0.6f, 0.6f), 0, Rnd(-0.6f, 0.6f));
            bool walk = Mathf.Abs(p.x) < 14f && p.z > -14f && p.z < 14f;
            if (walk && !Ok(p, 1.0f)) { p = c; if (!Ok(p, 1.0f)) { s_EmptyAfter++; continue; } }
            switch (k++ % 5)
            {
                case 0: FlowerBed(gp, p, 2.4f, 1.0f, Rnd(0, 180)); if (walk) Blk(p.x, p.z, 0.8f); break;
                case 1: Blanket(gp, p, Rnd(0, 90), k % 2 == 0 ? kRed : kTeal, kCream); break;
                case 2:
                    { var m = TR(p, Rnd(0, 360)); Bx(gp[mHay], m, V(0, 0.23f, 0), V(0.9f, 0.46f, 0.46f), 0.05f, 1); Bx(gp[mHay], m, V(0.95f, 0.23f, 0), V(0.9f, 0.46f, 0.46f), 0.05f, 1);
                      Bx(gp[mHay], m, V(0.48f, 0.69f, 0), V(0.9f, 0.46f, 0.46f), 0.05f, 1); Mark(p, 1.2f); if (walk) Blk(p.x, p.z, 0.8f); break; }
                case 3: Pot(gp, p, 1.5f); Pot(gp, p + V(0.9f, 0, 0.3f), 1.2f); if (walk) { Blk(p.x, p.z, 0.5f); Blk(p.x + 0.9f, p.z + 0.3f, 0.4f); } break;
                default:
                    { var m = TR(p, Rnd(0, 360)); Bx(gp[mWoodWarm], m, V(0, 0.3f, 0), V(0.6f, 0.6f, 0.6f), 0.04f, 1); Bx(gp[mWoodWarm], m, V(0.7f, 0.22f, 0.2f), V(0.5f, 0.44f, 0.5f), 0.04f, 1);
                      gp[pCoral].Lathe(P3(m, V(-0.7f, 0, 0.1f)), new[] { V2(0, 0), V2(0.28f, 0), V2(0.3f, 0.5f), V2(0.28f, 0.9f), V2(0, 0.9f) }, 12);
                      Mark(p, 1.2f); if (walk) Blk(p.x, p.z, 0.8f); break; }
            }
            s_Filled++;
        }
        foreach (var c in Cells()) if (!Covered(c)) s_EmptyAfter++;
        Debug.Log("WT_FESTIVAL12_DENSITY cells=" + Cells().Count() + " empty_before=" + s_EmptyBefore + " filled=" + s_Filled + " empty_after=" + s_EmptyAfter);
    }

    // ---------- people ----------

    static Mesh s_BlobQuad;

    static void PeopleBuild(Transform t)
    {
        var root = Node("People12", t);
        var blobMat = AssetDatabase.LoadAssetAtPath<Material>(MatDir + "/s12_contact_shadow.mat");
        if (s_BlobQuad == null) { var q = new RMB(); q.Quad(Vector3.zero, 1f); s_BlobQuad = q.SaveTo(MeshOut, "v12fe_blob_quad", false); }
        int count = 0, chatters = 0, sitters = 0;
        Transform Put(string who, Vector3 p, float yaw, float blob)
        {
            var holder = Node("Festgoer_" + (++count), root);
            holder.position = p; holder.rotation = Quaternion.Euler(0, yaw, 0);
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(Person(who), holder);
            inst.transform.localPosition = Vector3.zero; inst.transform.localRotation = Quaternion.identity;
            if (blobMat != null && blob > 0f)
            {
                var s = new GameObject("ContactShadow12"); s.transform.SetParent(holder, false);
                s.transform.localPosition = V(0, 0.02f, 0); s.transform.localScale = V(blob, 1f, blob);
                s.AddComponent<MeshFilter>().sharedMesh = s_BlobQuad;
                var r = s.AddComponent<MeshRenderer>(); r.sharedMaterial = blobMat;
                r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false; r.lightProbeUsage = LightProbeUsage.Off; r.reflectionProbeUsage = ReflectionProbeUsage.Off;
            }
            holder.gameObject.SetActive(false);   // woken one wave at a time by Town12People
            return holder;
        }
        void Stand(string who, Vector3 p, float yaw, bool block)
        {
            var h = Put(who, p, yaw, 1.1f);
            h.gameObject.AddComponent<Town12Chatter>(); chatters++;
            if (block) Blk(p.x, p.z, 0.4f);
        }
        string[] mix = { "Folk12_Mom", "Folk12_Dad", "Folk12_Kid", "Folk12_Boy", "Folk12_Grandma", "Folk12_Grandpa", "Crew12_Orange", "Crew12_Yellow", "Crew12_Mint" };
        int mi = 0;
        // a stallholder behind every counter, a customer in front of every other stall (20 people in all: each is about a hundred objects and its share of native memory)
        int si = 0;
        foreach (var s in s_Stalls)
        {
            var m = TR(s.p, s.yaw);
            Vector3 keeper = P3(m, V(0, 0, 0.15f));
            Stand(s.who, keeper, s.yaw, false);
            if (si++ % 2 == 0)
            {
                Vector3 cust = P3(m, V(-0.8f + (mi % 2) * 1.6f, 0, -2.0f));
                if (Ok(cust, 0.5f) || Mathf.Abs(cust.x) > 14f) Stand(mix[mi++ % mix.Length], cust, s.yaw + 180f + Rnd(-15, 15), Mathf.Abs(cust.x) < 13.6f);
            }
        }
        // at the trucks: one in the queue each, facing the hatches
        foreach (float tx in new[] { 4.8f, 10.2f }) Stand(mix[mi++ % mix.Length], V(tx - 0.4f, 0, -4.1f), Rnd(-10, 10), false);
        // small groups round the field's edge (outside the walk, so nobody stands in the way)
        foreach (var (p, yaw) in new[] { (V(-15.8f, 0, 4.0f), 90f), (V(15.6f, 0, -2.0f), -90f), (V(-14.8f, 0, 11.0f), 100f), (V(0.9f, 0, 18.4f), 180f) })
            Stand(mix[mi++ % mix.Length], p, yaw, false);
        // on the benches: whoever is nearest
        foreach (var b in Benches.Take(2))
        {
            var rot = Quaternion.Euler(0, b.yaw, 0);
            var h = Put(mix[mi++ % mix.Length], b.p + rot * V(0.45f, 0, 0), b.yaw, 0.9f);
            var ps = h.gameObject.AddComponent<Town12Pose>(); ps.mode = Town12Pose.Mode.Sit; ps.seat = V(0, 0.485f, -0.02f);
            sitters++;
        }
        // the festival-goers who walk the lanes behind the fences (not in the way: outside the walk)
        var walkA = new[] { V(-17.5f, 0, -12f), V(-17.5f, 0, 18f) };
        var walkB = new[] { V(17.6f, 0, 20f), V(17.6f, 0, -12f) };
        foreach (var (path, who, sp, st) in new[] { (walkA, "Folk12_Mom", 0.9f, 0f), (walkB, "Folk12_Dad", 1.0f, 3f) })
        {
            var h = Put(who, path[0], 0f, 1.1f);
            var w = h.gameObject.AddComponent<Town12Walker>();
            w.path = path; w.loop = false; w.speed = sp; w.pause = 1.5f; w.startAt = st;
        }
        var wake = Node("PeopleWake12", t).gameObject.AddComponent<Town12People>();
        wake.root = root;
        Debug.Log("WT_FESTIVAL12_PEOPLE holders=" + count + " chatters=" + chatters + " sitters=" + sitters);
    }
}
