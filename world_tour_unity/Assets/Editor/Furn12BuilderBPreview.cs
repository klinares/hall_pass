// Stage 12.4 (FURNB): editor stills of the new pieces beside the old ones (sheets at the home camera distance) and close-ups, 1280 x 720.
//   Unity.exe -batchmode -projectPath world_tour_unity -buildTarget WebGL -executeMethod Furn12BuilderB.All [-previewOut <dir>]   (build the pieces, then the stills)
using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using WorldTour.Core.Meta;

public static partial class Furn12BuilderB
{
    public static void All() { Run("Furn12BuilderB.All", () => { Prepare(); BuildAll(); Stills(); }); }

    static GameObject Spawn(string path, Vector3 pos)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (prefab == null) return null;
        var g = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        g.transform.position = pos;
        return g;
    }

    static void Shot(Camera cam, RenderTexture rt, string file)
    {
        cam.targetTexture = rt;
        cam.Render();
        cam.Render();
        RenderTexture.active = rt;
        var t = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
        t.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0); t.Apply();
        File.WriteAllBytes(file, t.EncodeToPNG());
        UnityEngine.Object.DestroyImmediate(t);
        RenderTexture.active = null; cam.targetTexture = null;
    }

    static void Stills()
    {
        ShaderUtil.allowAsyncCompilation = false;
        string outDir = Arg("-previewOut") ?? "D:/repos/hall_pass/unity_team/shots/phase124";
        Directory.CreateDirectory(outDir);
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var sky = AssetDatabase.LoadAssetAtPath<Material>("Assets/World/Art12/Materials/s12_sky_morning.mat");
        if (sky != null) RenderSettings.skybox = sky;
        RenderSettings.ambientMode = AmbientMode.Skybox; RenderSettings.ambientIntensity = 1.15f;
        RenderSettings.defaultReflectionMode = DefaultReflectionMode.Skybox; RenderSettings.reflectionIntensity = 1f;
        DynamicGI.UpdateEnvironment();
        var sunGo = new GameObject("Sun");
        var sun = sunGo.AddComponent<Light>();
        sun.type = LightType.Directional; sun.color = new Color(1f, 0.95f, 0.86f); sun.intensity = 1.5f; sun.shadows = Arg("-noShadow") != null ? LightShadows.None : LightShadows.Soft; sun.shadowStrength = 0.7f;
        sunGo.transform.rotation = Quaternion.Euler(52f, -28f, 0f);
        var floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
        floor.transform.position = V(0, -0.05f, 0); floor.transform.localScale = V(30f, 0.1f, 16f);
        floor.GetComponent<Renderer>().sharedMaterial = mWoodPale;
        var camGo = new GameObject("Cam");
        var cam = camGo.AddComponent<Camera>();
        cam.fieldOfView = 44f; cam.nearClipPlane = 0.1f; cam.farClipPlane = 80f; cam.clearFlags = CameraClearFlags.Skybox; cam.allowHDR = true;
        var rt = new RenderTexture(1280, 720, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };

        // sheets: 8 pieces each, two rows of four pairs (new on the left, old on the right), the home camera's offset and angle
        var temps = new List<GameObject>();
        int sheet = 0;
        for (int start = 0; start < (Arg("-skipSheets") != null ? 0 : Keys.Length); start += 6)
        {
            sheet++;
            foreach (var g in temps) UnityEngine.Object.DestroyImmediate(g);
            temps.Clear();
            for (int i = 0; i < 6 && start + i < Keys.Length; i++)
            {
                string key = Keys[start + i];
                HomePiece hp = HomeCatalogue.ById("furn:" + key);
                float x = -3.8f + (i % 3) * 3.8f, z = i < 3 ? 1.5f : -1.7f;
                var nu = Spawn(ResDir + "/furn12_" + key + ".prefab", V(x - 1.0f, 0, z));
                var old = Spawn(OldDir + "/furn_" + key + ".prefab", V(x + 1.0f, 0, z));
                if (nu != null) temps.Add(nu);
                if (old != null) temps.Add(old);
                if (hp != null && hp.Layer == HomeLayer.Wall)
                    foreach (float dx in new[] { -1f, 1f })
                    {
                        var w = GameObject.CreatePrimitive(PrimitiveType.Cube);
                        w.transform.position = V(x + dx, 1.3f, z + 0.275f); w.transform.localScale = V(1.9f, 2.7f, 0.05f);
                        w.GetComponent<Renderer>().sharedMaterial = mWallPlaster;
                        temps.Add(w);
                    }
            }
            Vector3 target = V(0, 0.6f, -0.1f);
            cam.transform.position = target + V(0, 6.2f, -9.8f) * 0.74f;
            cam.transform.rotation = Quaternion.LookRotation(target - cam.transform.position, Vector3.up);
            Shot(cam, rt, Path.Combine(outDir, "124_furnB_sheet_" + sheet + ".png"));
        }

        // close-ups: one piece, the camera 2.6 m away and 1 m up (a little more for the big ones)
        foreach (string key in (Arg("-closeKeys") ?? "fern,flowers,drums,tank,riff_house,poster_guitar").Split(','))
        {
            foreach (var g in temps) UnityEngine.Object.DestroyImmediate(g);
            temps.Clear();
            HomePiece hp = HomeCatalogue.ById("furn:" + key);
            var nu = Spawn(ResDir + "/furn12_" + key + ".prefab", V(0, 0, 0));
            if (nu != null) temps.Add(nu);
            float big = Mathf.Max(hp.W, hp.D) * 0.5f;
            if (hp.Layer == HomeLayer.Wall)
            {
                var w = GameObject.CreatePrimitive(PrimitiveType.Cube);
                w.transform.position = V(0, 1.3f, 0.275f); w.transform.localScale = V(4f, 2.7f, 0.05f);
                w.GetComponent<Renderer>().sharedMaterial = mWallPlaster;
                temps.Add(w);
            }
            float dist = 1.6f + 1.6f * big;
            Vector3 target = V(0, Mathf.Max(0.3f, hp.H * 0.5f), 0);
            cam.transform.position = target + V(0, 0.35f * dist, -0.93f * dist);
            cam.transform.rotation = Quaternion.LookRotation(target - cam.transform.position, Vector3.up);
            Shot(cam, rt, Path.Combine(outDir, "124_furnB_close_" + key + (Arg("-suffix") ?? "") + ".png"));
        }
        foreach (var g in temps) UnityEngine.Object.DestroyImmediate(g);
        rt.Release();
        Debug.Log("WT_FURN12B stills " + outDir);
    }
}
