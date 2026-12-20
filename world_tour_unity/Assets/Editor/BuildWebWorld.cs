// BuildWeb.BuildWorld: builds the 3D scene(s) into world/ at the repo root. Uses the allowlist, staging and publish
// code in BuildWeb.cs (this is a partial of that class), and:
//   - the output folder is only ever exactly <repo>/world (or a folder outside the repo, same rules as the path check);
//   - the scene list is every Place_*.unity that exists, in tour order (Place_Coffee first); 12.3: Place_<X>12.unity instead when the Venue12 switch says so;
//   - for the length of the build the quality levels and the default pipeline point at UniversalRP_3D (3D
//     renderer, HDR, shadows), then everything is put back;
//   - world/StreamingAssets/weeks.json and math_config.json are the MASTER copies (phase 9.1). Before the build they are
//     copied into Assets/StreamingAssets/ (WorldTour.Core.Data.WorldDataSync). world/StreamingAssets is never written: its
//     fingerprint is taken before and after, recorded in the summary (dataProof), and the original bytes are put back if
//     anything changed it. A missing world/StreamingAssets fails the build; there is no fallback.
//
//   Unity.exe -batchmode -nographics -projectPath world_tour_unity -buildTarget WebGL -executeMethod BuildWeb.BuildWorld
//       [-buildOut <dir>] [-buildStaging <dir>] [-buildSummary <file>] [-buildForceAdopt]
using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public static partial class BuildWeb
{
    const string QualityFile = "ProjectSettings/QualitySettings.asset";
    const string ProjectSettingsFile = "ProjectSettings/ProjectSettings.asset";
    // 8.4 P0a: world/ uses its own page template (WebGL context-loss handling)
    const string WorldTemplate = "PROJECT:WorldTourWorld";
    // 8.4 P0a: GPU memory caps for world/ only (the 3D pipeline asset is used by no 2D build)
    const float MaxRenderScale = 1.0f;
    const int MaxMsaa = 2, MaxShadowMap = 2048;
    const string GlobalFile = "Assets/Settings/UniversalRenderPipelineGlobalSettings.asset";
    // phase 8.2: every place scene that exists, in tour order (coffee, records, rec, rooftop, club, theater, festival, arena); WorldSpike stays out of the build
    static string[] DefaultWorldScenes
    {
        get
        {
            var list = new System.Collections.Generic.List<string>();
            foreach (var v in WorldTour.Core.Data.Venues.All)
            {
                string path = "Assets/World/Scenes/" + WorldTour.World.Gameplay.WorldPlace.LiveSceneName(v.Id) + ".unity";
                if (!File.Exists(path)) continue;
                // phase 12.3 (V12A): the switch to the new venues, see Venue12Default. "on": Place_<X>12 takes the live scene's place in the list (same tour order); "both" (scratch
                // builds): both are in, the live one plays unless ?wt_test&wt_goto=<id>12 asks (WorldTour.World.Gameplay.Venue12); "off": the live scene only. A missing
                // Place_<X>12.unity always keeps the live one.
                string twelve = path.Substring(0, path.Length - ".unity".Length) + WorldTour.World.Gameplay.Venue12.Suffix + ".unity";
                string mode = Venue12ModeFor(v.Id);
                if (mode != "off" && File.Exists(twelve))
                {
                    if (mode == "on") { list.Add(twelve); continue; }
                    list.Add(path); list.Add(twelve); continue;
                }
                list.Add(path);
            }
            if (list.Count == 0) list.Add(PlaceCoffeeBuilder.ScenePath);
            // phase 10B.1: the small interiors (the boutique off the coffee street); only ever loaded one at a time, like a place
            if (File.Exists(InteriorBoutiqueBuilder.ScenePath)) list.Add(InteriorBoutiqueBuilder.ScenePath);
            // phase 10B.2: her home (four rooms in one scene), reached from the coffee street and the tour map
            if (File.Exists(InteriorHomeBuilder.ScenePath)) list.Add(InteriorHomeBuilder.ScenePath);
            // phase 11A: the neighborhood hub (PlaceHubBuilder) and the walk-in shops off it (builder SHOP's InteriorShopBuilder); each only if it exists
            // phase 12.2 (HUB12): the switch to the new neighborhood (Hub12Wiring's Hub12.unity); see Hub12Default. With "on" the old Hub stays out of the
            // build, so the hub place (and every old save that names it) opens Hub12 (WorldPlace.HubScene); with "both" (scratch builds) the old one plays
            // unless ?wt_test&wt_goto=hub12 asks for the new one. A missing Hub12.unity always means the old Hub.
            bool hub12 = Hub12Mode != "off" && File.Exists(Hub12Wiring.ScenePath);
            if (File.Exists(PlaceHubBuilder.ScenePath) && !(hub12 && Hub12Mode == "on")) list.Add(PlaceHubBuilder.ScenePath);
            if (hub12) list.Add(Hub12Wiring.ScenePath);
            // stage 12X.1 (XMASCODE): the Christmas overlay Season12 loads additively on Hub12 when the season is on; in the list only when it exists
            if (hub12 && File.Exists(Season12OverlayPath)) list.Add(Season12OverlayPath);
            foreach (var shop in WorldTour.Core.Tour.HubRules.Shops)
            {
                string path = "Assets/World/Scenes/" + shop.Scene + ".unity";
                if (File.Exists(path) && !list.Contains(path)) list.Add(path);
            }
            // phase 12.2 (INT12): the shop interiors in the new look (Interior12Builder's Interior12_*.unity); see Interior12Default. "on": each new
            // interior replaces its live one (Interior12.SceneOf then opens it); "both" (scratch builds): both, the live ones play unless the session is on
            // Hub12 or ?wt_test&wt_goto=boutique12|furniture12|music12|pets12 asked; "off": the live ones only. A missing Interior12_ scene keeps its live one.
            string int12 = Interior12Mode;
            if (int12 != "off")
                foreach (var shop in WorldTour.Core.Tour.HubRules.Shops)
                {
                    if (!shop.Scene.StartsWith(WorldTour.World.Gameplay.Interior12.LivePrefix)) continue;
                    string live = "Assets/World/Scenes/" + shop.Scene + ".unity";
                    string twelve = "Assets/World/Scenes/" + WorldTour.World.Gameplay.Interior12.NewPrefix + shop.Scene.Substring(WorldTour.World.Gameplay.Interior12.LivePrefix.Length) + ".unity";
                    if (!File.Exists(twelve)) continue;
                    int at = list.IndexOf(live);
                    if (int12 == "on" && at >= 0) list[at] = twelve; else if (!list.Contains(twelve)) list.Add(twelve);
                }
            // phase 12.4 (HOMEROOM): her home in the new look (Home12Builder's Home12.unity); see Home12Default. "on": Home12 takes the live Home scene's place
            // (Home12.SceneOf then opens it, and HomeStock looks for the Furn12 pieces first); "both" (scratch builds): both, the live one plays unless
            // ?wt_test&wt_goto=home12 asks; "off": the live home only. A missing Home12.unity keeps the live one.
            string home12 = Home12Mode;
            if (home12 != "off" && File.Exists(Home12Builder.ScenePath))
            {
                int hat = list.IndexOf(InteriorHomeBuilder.ScenePath);
                if (home12 == "on" && hat >= 0) list[hat] = Home12Builder.ScenePath; else if (!list.Contains(Home12Builder.ScenePath)) list.Add(Home12Builder.ScenePath);
            }
            // phase 12.5 (STREETA/STREETB): the extra venue streets, see Streets125Default in BuildWebStreets125.cs ("off" adds nothing)
            Streets125Scenes(list);
            return list.ToArray();
        }
    }
    /// <summary>
    /// Phase 12.2 (HUB12): THE SWITCH between the old neighborhood (Hub.unity) and the new one (Hub12.unity). "off" = the old Hub only (the live game as it
    /// was), "on" = Hub12 instead of Hub, "both" = both (scratch builds only). The lead flips this one word to "on" when 12.2 goes live; -hub12 off|on|both
    /// overrides it for one build. Read only when the scene list is the default one (no -worldScenes).
    /// </summary>
    public const string Hub12Default = "on";
    /// <summary>Stage 12X.1 (XMASCODE): the Christmas overlay scene (Season12 loads it additively on Hub12 when the season is on); added to the build list after Hub12 when the file exists.</summary>
    public const string Season12OverlayPath = "Assets/World/Season/Christmas/Hub12_Xmas.unity";
    static string Hub12Mode
    {
        get
        {
            string a = Arg("-hub12");
            a = string.IsNullOrEmpty(a) ? Hub12Default : a.Trim().ToLowerInvariant();
            return a == "on" || a == "both" ? a : "off";
        }
    }
    /// <summary>
    /// Phase 12.3 (V12A): THE SWITCH for the eight venues in the new look (Place_Coffee12 ... Place_Arena12, built by the 12.3 builders). "off" = the live
    /// Place_*.unity only (the game as it is), "on" = each Place_<X>12.unity takes the live scene's place, "both" = both (scratch builds only). All eight
    /// go live together, so the lead flips this one word to "on" when 12.3 goes live. -venue12 off|on|both overrides it for one build;
    /// -venue12places records,rec limits the build's change to those venues for a scratch build (they get "on", or "both" when -venue12 both; the
    /// others stay live whatever the default says). Read only when the scene list is the default one (no -worldScenes). A venue without its Place_<X>12.unity keeps the live scene.
    /// </summary>
    public const string Venue12Default = "on";
    /// <summary>Phase 12 (UI12): the new interface style. "off" until the lead's go-live; -ui12 on|off overrides it for one build (Ui12Builder.cs).</summary>
    public const string Ui12Default = "on";
    /// <summary>Phase 12 (CAM12): the switch for the closer play camera (advisor point 2). "off" = today's camera, byte for byte; -cam12 on|off overrides it for one build (BuildWebCam12.cs). The lead flips this word at go-live.</summary>
    public const string Cam12Default = "on";
    static string Venue12Mode
    {
        get
        {
            string a = Arg("-venue12");
            a = string.IsNullOrEmpty(a) ? Venue12Default : a.Trim().ToLowerInvariant();
            return a == "on" || a == "both" ? a : "off";
        }
    }
    /// <summary>The mode for one venue id: the global mode, or with -venue12places only the listed venues (on, or both) and "off" for the rest.</summary>
    static string Venue12ModeFor(string id)
    {
        string places = Arg("-venue12places");
        if (string.IsNullOrWhiteSpace(places)) return Venue12Mode;
        foreach (string p in places.Split(',', ';'))
            if (string.Equals(p.Trim(), id, StringComparison.OrdinalIgnoreCase)) return Venue12Mode == "both" ? "both" : "on";
        return "off";
    }
    /// <summary>
    /// Phase 12.2 (INT12): the switch for the new-look shop interiors. "hub" (the default) = the same word as the hub switch (<see cref="Hub12Mode"/>),
    /// so the lead flips both with Hub12Default; "off" | "on" | "both" decide on their own; -int12 off|on|both|hub overrides it for one build.
    /// </summary>
    public const string Interior12Default = "hub";
    static string Interior12Mode
    {
        get
        {
            string a = Arg("-int12");
            a = string.IsNullOrEmpty(a) ? Interior12Default : a.Trim().ToLowerInvariant();
            if (a == "hub") a = Hub12Mode;
            return a == "on" || a == "both" ? a : "off";
        }
    }
    /// <summary>
    /// Phase 12.4 (HOMEROOM): the switch for her home in the new look (Home12.unity) and its 55 new furniture pieces (Resources/Furn12). "hub" = the same word as the
    /// hub switch; "off" (the default for this stage) = today's home and today's prefabs, byte for byte; "on" = Home12 instead of Home; "both" = both (scratch
    /// builds only). The lead flips this one word at go-live, when every piece and the room are done; -home12 off|on|both|hub overrides it for one build.
    /// </summary>
    public const string Home12Default = "on";   // lead, 12.4 go-live 2026-12-05
    /// <summary>
    /// Stage 13 (BATTLE13): THE SWITCH for gremlins in the hub and the eight venues, the battle system, the bosses and their rewards (the code is in Assets/World/Gremlins13, the data in
    /// StreamingAssets/gremlins13.json). "off" = exactly today's game (the Christmas hunt included); "on" = the stage 13 battle system. It stays "off" until the advisor approves the gremlin look;
    /// the lead flips this one word at go-live (and copies gremlins13.json into world/StreamingAssets). -gremlins13 on|off overrides it for one build (BuildWebGremlins13.cs).
    /// </summary>
    public const string Gremlins13Default = "on";
    static string Home12Mode
    {
        get
        {
            string a = Arg("-home12");
            a = string.IsNullOrEmpty(a) ? Home12Default : a.Trim().ToLowerInvariant();
            if (a == "hub") a = Hub12Mode;
            return a == "on" || a == "both" ? a : "off";
        }
    }
    // 8.1 builder B: -worldScenes "a.unity;b.unity" overrides the list (the gameplay was tested on WorldSpike before Place_Coffee existed)
    // 8.3: the WorldAudioBank scene (the cue clips, kept out of Resources) is always last in the world build and is never in the 2D build list
    static string[] WorldScenes
    {
        get
        {
            string a = Arg("-worldScenes");
            var list = new System.Collections.Generic.List<string>(string.IsNullOrEmpty(a) ? DefaultWorldScenes : a.Split(';'));
            if (File.Exists(WorldAudioBankBuilder.ScenePath) && !list.Contains(WorldAudioBankBuilder.ScenePath)) list.Add(WorldAudioBankBuilder.ScenePath);
            return list.ToArray();
        }
    }

    public static void BuildWorld()
    {
        var summary = new Summary { startedAt = Now() };
        bool ok = false;
        string defaultSummary = null, summaryPath = null;
        var savedRefs = new System.Collections.Generic.List<UnityEngine.Object>();
        SerializedObject qualitySO = null;
        byte[] qualityBytes = null, globalBytes = null;
        var savedAA = new System.Collections.Generic.List<int>();
        int savedGlobalAA = 0;
        RenderPipelineAsset savedDefault = null;
        bool swapped = false;
        string savedTemplate = null;
        byte[] projectBytes = null;
        var masterBytes = new System.Collections.Generic.Dictionary<string, byte[]>();
        UniversalRenderPipelineAsset capPipe = null;
        float savedScale = 0; int savedMsaa = 0, savedMain = 0, savedAdd = 0;
        WebGLMemoryGrowthMode savedGrowth = default; int savedStep = 0; bool growthSet = false;
        try
        {
            string project = Directory.GetCurrentDirectory();
            defaultSummary = Path.Combine(project, "Temp", "BuildWorld-summary.json");
            summaryPath = defaultSummary;
            string outDir = Path.GetFullPath(Arg("-buildOut") ?? Path.Combine(project, "..", "world"));
            string staging = Path.GetFullPath(Arg("-buildStaging") ?? Path.Combine(project, "Temp", "BuildWorld-staging"));
            summary.outputDir = outDir;
            summary.stagingDir = staging;
            summaryPath = ResolveSummaryPath(project, outDir, staging, defaultSummary, summary);

            if (!CheckPaths(project, outDir, staging, summary, "world")) throw new Exception("path check failed");
            // 9.1: world/StreamingAssets is the master. Fail clearly if it is missing; remember its bytes so it stays identical.
            string deployedSA = Path.Combine(outDir, "StreamingAssets");
            foreach (var line in WorldTour.Core.Data.WorldDataSync.SyncToProject(deployedSA, Path.Combine(project, "Assets", "StreamingAssets")))
            {
                summary.streamingAssetsSynced.Add(line);
                Debug.Log("BuildWorld: " + line);
            }
            foreach (var name in WorldTour.Core.Data.WorldDataSync.Files) masterBytes[name] = File.ReadAllBytes(Path.Combine(deployedSA, name));
            summary.dataProof.Add("before: " + string.Join(" ", WorldTour.Core.Data.WorldDataSync.Fingerprint(deployedSA)));
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            CleanStaleWorldBuild(outDir, summary);

            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.WebGL &&
                !EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.WebGL, BuildTarget.WebGL))
                throw new Exception("could not switch the active build target to Web");
            UnityEditor.WebGL.UserBuildSettings.codeOptimization = UnityEditor.WebGL.WasmCodeOptimization.DiskSizeLTO;
            // Stage 21 (IPAD2): -webglTex astc|etc2|dxt|generic picks the WebGL texture compression for this build (EditorUserBuildSettings, kept in Library/, so ProjectSettings is not touched). Without the flag the setting stays as it is.
            string texArg = Arg("-webglTex");
            if (!string.IsNullOrEmpty(texArg))
            {
                WebGLTextureSubtarget want;
                switch (texArg.ToLowerInvariant())
                {
                    case "astc": want = WebGLTextureSubtarget.ASTC; break;
                    case "etc2": want = WebGLTextureSubtarget.ETC2; break;
                    case "dxt": want = WebGLTextureSubtarget.DXT; break;
                    case "generic": want = WebGLTextureSubtarget.Generic; break;
                    default: throw new Exception("-webglTex must be astc, etc2, dxt or generic, not " + texArg);
                }
                Debug.Log("WT_WEBGLTEX was " + EditorUserBuildSettings.webGLBuildSubtarget + " now " + want);
                EditorUserBuildSettings.webGLBuildSubtarget = want;
            }
            Debug.Log("WT_WEBGLTEX subtarget=" + EditorUserBuildSettings.webGLBuildSubtarget);
            EditorUserBuildSettings.development = false;
            string[] playerScenes = WorldScenes;
            string[] bundleScenes = SplitBundleScenes126(ref playerScenes);   // 12.6 (SPEED126): empty unless -bundles126 on
            summary.scenes.AddRange(playerScenes);
            var web = UnityEditor.Build.NamedBuildTarget.WebGL;
            void S(string n, object v) => summary.settings.Add(new Setting { name = n, value = v?.ToString() ?? "null" });
            S("compressionFormat", PlayerSettings.WebGL.compressionFormat);
            S("decompressionFallback", PlayerSettings.WebGL.decompressionFallback);
            S("graphicsAPIs", string.Join(",", PlayerSettings.GetGraphicsAPIs(BuildTarget.WebGL)));
            S("managedStrippingLevel", PlayerSettings.GetManagedStrippingLevel(web));
            S("stripEngineCode", PlayerSettings.stripEngineCode);
            // 11A: emissive Lit materials keep their _EMISSION keyword (URP's validation drops it in batch runs when no emissive GI flag is set)
            S("emissionGuardFixed", EmissionGuard.Run());

            var pipe = AssetDatabase.LoadAssetAtPath<RenderPipelineAsset>(WorldSpikeBuilder.PipelinePath);
            if (pipe == null) throw new Exception("missing " + WorldSpikeBuilder.PipelinePath + " (run WorldSpikeBuilder.CreateAll)");

            // Point every quality level and the default at the 3D pipeline; restored in finally. Read and written
            // through the serialized QualitySettings so the restore is exact (customRenderPipeline per level).
            savedDefault = GraphicsSettings.defaultRenderPipeline;
            qualitySO = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/QualitySettings.asset")[0]);
            var levels = qualitySO.FindProperty("m_QualitySettings");
            for (int i = 0; i < levels.arraySize; i++)
                savedRefs.Add(levels.GetArrayElementAtIndex(i).FindPropertyRelative("customRenderPipeline").objectReferenceValue);
            // URP copies the pipeline asset's MSAA setting into QualitySettings.antiAliasing when the pipeline changes, so the 0 the
            // quality levels have flips to 2 and Unity saves it at exit. Remember every level's value and put it back (8.1 housekeeping).
            savedGlobalAA = QualitySettings.antiAliasing;
            for (int i = 0; i < levels.arraySize; i++)
                savedAA.Add(levels.GetArrayElementAtIndex(i).FindPropertyRelative("antiAliasing").intValue);
            Debug.Log("BuildWorld: saved quality pipelines: " + string.Join(", ", savedRefs.Select(r => r == null ? "null" : r.name)));
            qualityBytes = File.ReadAllBytes(QualityFile);
            globalBytes = File.ReadAllBytes(GlobalFile);
            swapped = true;
            GraphicsSettings.defaultRenderPipeline = pipe;
            for (int i = 0; i < levels.arraySize; i++)
                levels.GetArrayElementAtIndex(i).FindPropertyRelative("customRenderPipeline").objectReferenceValue = pipe;
            qualitySO.ApplyModifiedPropertiesWithoutUndo();

            // GPU memory caps (render scale 1.0, MSAA 2x, shadow maps 2048) on the 3D pipeline asset; put back in finally
            capPipe = pipe as UniversalRenderPipelineAsset;
            if (capPipe != null)
            {
                savedScale = capPipe.renderScale; savedMsaa = capPipe.msaaSampleCount;
                savedMain = capPipe.mainLightShadowmapResolution; savedAdd = capPipe.additionalLightsShadowmapResolution;
                capPipe.renderScale = Mathf.Min(capPipe.renderScale, MaxRenderScale);
                capPipe.msaaSampleCount = Mathf.Min(capPipe.msaaSampleCount, MaxMsaa);
                capPipe.mainLightShadowmapResolution = Mathf.Min(capPipe.mainLightShadowmapResolution, MaxShadowMap);
                capPipe.additionalLightsShadowmapResolution = Mathf.Min(capPipe.additionalLightsShadowmapResolution, MaxShadowMap);
                Debug.Log("BuildWorld: caps renderScale=" + capPipe.renderScale + " msaa=" + capPipe.msaaSampleCount
                    + " mainShadow=" + capPipe.mainLightShadowmapResolution + " addShadow=" + capPipe.additionalLightsShadowmapResolution);
                S("renderScale", capPipe.renderScale); S("msaa", capPipe.msaaSampleCount);
                S("mainLightShadowmapResolution", capPipe.mainLightShadowmapResolution);
            }
            // own page template for world/ only
            projectBytes = File.ReadAllBytes(ProjectSettingsFile);
            savedTemplate = PlayerSettings.WebGL.template;
            PlayerSettings.WebGL.template = WorldTemplate;
            S("template", PlayerSettings.WebGL.template);

            // 12.6 (SPEED126): SCRATCH-ONLY memory growth test: -memlinear sets Linear growth with a 16 MB step for this build; both values are put back in finally (and ProjectSettings.asset's bytes are written back if they differ)
            if (System.Environment.GetCommandLineArgs().Contains("-memlinear"))
            {
                savedGrowth = PlayerSettings.WebGL.memoryGrowthMode; savedStep = PlayerSettings.WebGL.linearMemoryGrowthStep; growthSet = true; Debug.Log("WT_MEMLINEAR was mode=" + savedGrowth + " (" + (int)savedGrowth + ") step=" + savedStep);
                PlayerSettings.WebGL.memoryGrowthMode = WebGLMemoryGrowthMode.Linear; PlayerSettings.WebGL.linearMemoryGrowthStep = 16;
                S("memoryGrowthMode", PlayerSettings.WebGL.memoryGrowthMode); S("linearMemoryGrowthStep", PlayerSettings.WebGL.linearMemoryGrowthStep);
                Debug.Log("WT_MEMLINEAR growth Linear 16 MB for this build (restored afterwards)");
            }
            // 12.6 step 1: the scene bundles are built (and the embedded index written) before the player, so the player knows its bundles
            string bundleWork = Path.Combine(project, "Temp", "Bundles126-work");
            if (bundleScenes.Length > 0 && !BuildBundles126(bundleScenes, bundleWork, summary)) throw new Exception("scene bundles failed");
            S("bundles126", bundleScenes.Length > 0 ? "on:" + bundleScenes.Length : "off");
            string player = PrepareStaging(project, staging);
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = playerScenes,
                locationPathName = player,
                target = BuildTarget.WebGL,
                targetGroup = BuildTargetGroup.WebGL,
                options = BuildOptions.None,
            });
            if (bundleScenes.Length > 0 && Directory.Exists(bundleWork)) CopyBundles126(bundleWork, player, summary);
            foreach (var step in report.steps)
                foreach (var m in step.messages)
                    if (m.type == LogType.Error || m.type == LogType.Exception || m.type == LogType.Assert)
                        summary.errors.Add(m.content);
            foreach (var f in Directory.GetFiles(player, "*", SearchOption.AllDirectories).OrderBy(p => p, StringComparer.Ordinal))
            {
                long len = new FileInfo(f).Length;
                summary.files.Add(new FileEntry { path = Rel(player, f), size = len });
                summary.totalBytes += len;
            }
            if (report.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded)
                summary.errors.Add("build result: " + report.summary.result);
            else if (!File.Exists(Path.Combine(player, "index.html")) || !Directory.Exists(Path.Combine(player, "Build")))
                summary.errors.Add("staging has no index.html or Build/");
            else if (summary.errors.Count > 0)
                summary.errors.Add("errors were logged during the build; world/ was not touched");
            else
            {
                if (summary.errors.Count == 0) Publish(player, outDir, summary);
            }
            // 9.1 proof: the master copies are byte-identical after the build; if not, put the originals back and say so.
            string saDir = Path.Combine(outDir, "StreamingAssets");
            bool altered = false;
            foreach (var kv in masterBytes)
            {
                string mp = Path.Combine(saDir, kv.Key);
                if (!File.Exists(mp) || !File.ReadAllBytes(mp).AsSpan().SequenceEqual(kv.Value))
                {
                    File.WriteAllBytes(mp, kv.Value);
                    altered = true;
                    summary.warnings.Add("world/StreamingAssets/" + kv.Key + " changed during the build; the original bytes were put back");
                }
            }
            if (masterBytes.Count > 0)
            {
                summary.dataProof.Add("after:  " + string.Join(" ", WorldTour.Core.Data.WorldDataSync.Fingerprint(saDir)));
                summary.dataProof.Add(altered ? "world/StreamingAssets was altered and restored" : "world/StreamingAssets identical before and after");
            }
            ok = summary.errors.Count == 0;
        }
        catch (Exception e)
        {
            summary.errors.Add(e.ToString());
            Debug.LogError("BuildWorld failed: " + e);
            ok = false;
        }
        finally
        {
            try
            {
                if (savedTemplate != null) PlayerSettings.WebGL.template = savedTemplate;
                if (growthSet) { PlayerSettings.WebGL.memoryGrowthMode = savedGrowth; PlayerSettings.WebGL.linearMemoryGrowthStep = savedStep; }
                RemoveEmbeddedIndex126();
                if (capPipe != null)
                {
                    capPipe.renderScale = savedScale; capPipe.msaaSampleCount = savedMsaa;
                    capPipe.mainLightShadowmapResolution = savedMain; capPipe.additionalLightsShadowmapResolution = savedAdd;
                }
            }
            catch (Exception e)
            {
                summary.errors.Add("could not restore the template or pipeline caps: " + e.Message);
                ok = false;
            }
            if (swapped)
            {
                try
                {
                    qualitySO.Update();
                    var levels = qualitySO.FindProperty("m_QualitySettings");
                    for (int i = 0; i < levels.arraySize && i < savedRefs.Count; i++)
                        levels.GetArrayElementAtIndex(i).FindPropertyRelative("customRenderPipeline").objectReferenceValue = savedRefs[i];
                    for (int i = 0; i < levels.arraySize && i < savedAA.Count; i++)
                        levels.GetArrayElementAtIndex(i).FindPropertyRelative("antiAliasing").intValue = savedAA[i];
                    qualitySO.ApplyModifiedPropertiesWithoutUndo();
                    GraphicsSettings.defaultRenderPipeline = savedDefault;
                    QualitySettings.antiAliasing = savedGlobalAA;
                    AssetDatabase.SaveAssets();
                    // Belt and braces: if the file on disk still differs from what it was, put the original bytes back.
                    if (qualityBytes != null && !File.ReadAllBytes(QualityFile).AsSpan().SequenceEqual(qualityBytes))
                    {
                        File.WriteAllBytes(QualityFile, qualityBytes);
                        summary.warnings.Add("QualitySettings.asset on disk differed after the restore; the original bytes were written back");
                    }
                    // Unity renumbers a managed-reference id in the URP global settings on load; harmless, put the file back.
                    if (projectBytes != null && !File.ReadAllBytes(ProjectSettingsFile).AsSpan().SequenceEqual(projectBytes))
                    {
                        File.WriteAllBytes(ProjectSettingsFile, projectBytes);
                        summary.warnings.Add("ProjectSettings.asset differed after the restore (template); the original bytes were written back");
                    }
                    if (globalBytes != null && !File.ReadAllBytes(GlobalFile).AsSpan().SequenceEqual(globalBytes))
                        File.WriteAllBytes(GlobalFile, globalBytes);
                }
                catch (Exception e)
                {
                    summary.errors.Add("could not restore the render pipeline settings: " + e.Message);
                    ok = false;
                }
            }
        }

        if (summary.errors.Count > 0) ok = false;
        summary.result = ok ? "Succeeded" : "Failed";
        summary.errorCount = summary.errors.Count;
        summary.endedAt = Now();
        if (!WriteSummary(summaryPath, summary) &&
            !(defaultSummary != null && summaryPath != defaultSummary && WriteSummaryFallback(summaryPath, defaultSummary, summary)))
            ok = false;
        EditorApplication.Exit(ok ? 0 : 1);
    }

    static readonly System.Text.RegularExpressions.Regex HashedBuildFile = new System.Text.RegularExpressions.Regex(
        @"^[0-9a-f]{32}\.(loader\.js|framework\.js|data|wasm)(\.unityweb|\.br|\.gz)?$");

    /// <summary>
    /// A build that failed half way through publishing can leave hash-named Build/ files that no manifest lists. Before a new
    /// build, delete only files that are provably this builder's: the folder's build.json is written by BuildWeb, the file is
    /// in Build/, its name is the 32-hex-digit name a Unity Web build gives its loader, framework, data and wasm, it is in
    /// neither the current nor the previous set, and the live index.html does not mention it. Nothing else is ever touched.
    /// </summary>
    static void CleanStaleWorldBuild(string outDir, Summary summary)
    {
        string manifestPath = Path.Combine(outDir, "build.json"), buildDir = Path.Combine(outDir, "Build");
        if (!File.Exists(manifestPath) || !Directory.Exists(buildDir)) return;
        Manifest m;
        try { m = JsonUtility.FromJson<Manifest>(File.ReadAllText(manifestPath)); } catch { return; }
        if (m == null || m.writer != WriterId || m.current == null) return;
        var known = new System.Collections.Generic.HashSet<string>(BuildFiles(m.current));
        if (m.previous != null) known.UnionWith(BuildFiles(m.previous));
        string indexPath = Path.Combine(outDir, "index.html");
        string index = File.Exists(indexPath) ? File.ReadAllText(indexPath) : "";
        foreach (var f in Directory.GetFiles(buildDir))
        {
            string name = Path.GetFileName(f), rel = Rel(outDir, f);
            if (known.Contains(rel) || !HashedBuildFile.IsMatch(name) || index.Contains(name)) continue;
            File.Delete(f);
            summary.pruned.Add(rel);
            Debug.Log("BuildWorld: removed stale " + rel + " (listed in no build.json set, not used by index.html)");
        }
    }
}
