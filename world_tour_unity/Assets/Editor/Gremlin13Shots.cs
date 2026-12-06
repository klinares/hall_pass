// Stage 13 GREMSET: the editor shots of the game-ready set (unity_team/shots/phase13). Called by Gremlin13Builder.Shots.
using System.IO;
using UnityEditor;
using UnityEngine;
using WorldTour.World;
using C = Gremlin13Concepts;

public static class Gremlin13Shots
{
    static Vector3 V(float x, float y, float z) { return new Vector3(x, y, z); }

    static Gremlin13Look Spawn(string name, Vector3 pos, int color = 0, float seed = 0.3f)
    {
        var pf = AssetDatabase.LoadAssetAtPath<GameObject>(Gremlin13Builder.PrefabDir + "/" + name + ".prefab");
        var g = (GameObject)PrefabUtility.InstantiatePrefab(pf); g.transform.position = pos; g.transform.rotation = Quaternion.identity;
        var l = g.GetComponent<Gremlin13Look>(); l.seedOverride = seed; l.SetColorIndex(color); l.Idle();
        return l;
    }
    // runs the loop for a while on a clock that ends at endClock
    static void Run(Gremlin13Look l, float endClock, int frames = 24)
    {
        for (int i = 0; i < frames; i++) l.Step(1f / 30f, endClock - (frames - 1 - i) / 30f);
    }
    static void Cam(Vector3 at) { C.s_CamGo.transform.position = at; C.s_CamGo.tag = "MainCamera"; }

    public static void All()
    {
        C.SharedMats();
        // ---- the Fuzzballs
        C.Stage(C.Hex("#b7c4da"), false);
        Cam(V(0f, 0.9f, 6.7f));
        var xs = C.Xs(0.78f, 0.1f); string[] fz = { "fuzz_s", "fuzz_s", "fuzz_m", "fuzz_m", "fuzz_l", "fuzz_l" };
        for (int i = 0; i < 6; i++) { var l = Spawn("grem13_" + fz[i], V(xs[i], 0, -0.1f * (C.Sizes[i] - 1f)), i, i * 0.9f); Run(l, 1.3f + i); C.Blob(l.transform.position, 0.3f * C.Sizes[i], 0.22f * C.Sizes[i]); }
        C.Snap("13_set_fuzz", V(0f, 0.9f, 6.7f), V(0f, 0.62f, 0f));
        // ---- the Wireheads, with the three faces
        C.Stage(C.Hex("#c8bfd6"), false);
        Cam(V(0f, 1.0f, 6.4f));
        xs = C.Xs(0.62f, 0.12f); string[] wr = { "wire_s", "wire_s", "wire_m", "wire_m", "wire_l", "wire_l" }; int[] faces = { 0, 1, 2, 0, 1, 2 };
        for (int i = 0; i < 6; i++) { var l = Spawn("grem13_" + wr[i], V(xs[i], 0, -0.1f * (C.Sizes[i] - 1f)), i, i * 1.1f); Run(l, 1.3f + i); l.ShowFace(faces[i]); C.Blob(l.transform.position, 0.22f * C.Sizes[i], 0.2f * C.Sizes[i]); }
        C.Snap("13_set_wire", V(0f, 1.0f, 6.4f), V(0f, 0.9f, 0f));
        // ---- the bosses, four a shot, with her
        string[][] groups = { new[] { "club", "theater", "coffee", "records" }, new[] { "rec", "rooftop", "festival", "arena" } };
        for (int gi = 0; gi < 2; gi++)
        {
            C.Stage(C.Hex("#bcc3d6"), true);
            Cam(V(0.9f, 1.7f, 15.5f));
            for (int i = 0; i < 4; i++)
            {
                var l = Spawn("grem13_boss_" + groups[gi][i], V(4.4f - i * 2.95f, 0, 0), 0, 0.5f + i); Run(l, 2f + i * 0.7f);
                C.Blob(l.transform.position, 1.0f, 0.85f);
            }
            C.PlaceHer(V(7.4f, 0, 0.6f), -1.0f);
            C.Snap(gi == 0 ? "13_bosses_1" : "13_bosses_2", V(0.9f, 1.7f, 15.5f), V(0.9f, 1.2f, 0f));
        }
        // ---- the Creep and its curtain: peek, hide, flap
        C.Stage(C.Hex("#bcc3d6"), true);
        Cam(V(0f, 1.5f, 9.6f));
        var a = Spawn("grem13_boss_theater", V(-2.9f, 0, 0), 0, 0f); Run(a, 3.93f - 0.0f);
        var b = Spawn("grem13_boss_theater", V(0f, 0, 0), 0, 0f); b.Hide(true); Run(b, 1.2f, 40);
        var c = Spawn("grem13_boss_theater", V(2.9f, 0, 0), 0, 0f); Run(c, 0.507f);
        foreach (var l in new[] { a, b, c }) C.Blob(l.transform.position, 1.0f, 0.9f);
        C.Snap("13_creep_curtain", V(0f, 1.5f, 9.6f), V(0f, 1.15f, 0f));
        // ---- at the play camera: a Fuzzball, a Wirehead and a boss, with her
        C.Stage(C.Hex("#b9c8c0"), true);
        Vector3 pc = V(0f, 9.5f, 13.5f); Cam(pc);
        var f = Spawn("grem13_fuzz_m", V(-2.0f, 0, 1.0f), 3, 0f); Run(f, 1f);
        var w = Spawn("grem13_wire_m", V(0.2f, 0, 1.0f), 4, 0f); Run(w, 1f);
        var bo = Spawn("grem13_boss_club", V(3.0f, 0, 0.5f), 0, 0f); Run(bo, 1f);
        C.PlaceHer(V(-4.3f, 0, 1.2f));
        C.Snap("13_set_playcam", pc, V(0f, 0.9f, 0f));
    }
}
