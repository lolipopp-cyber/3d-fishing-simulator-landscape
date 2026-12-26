using System.Collections.Generic;
using System.IO;
using System.Linq;
using FishingSim;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

/// <summary>Batch entry points: Setup imports assets and writes the scene, BuildWindows makes the player.</summary>
public static class ProjectBuilder
{
    const string Gen = "Assets/Generated", ScenePath = "Assets/Scenes/Main.unity";

    [MenuItem("Fishing/1. Setup Project")]
    public static void Setup()
    {
        foreach (var d in new[] { Gen, Gen + "/Materials", Gen + "/Animators", "Assets/Scenes" }) Directory.CreateDirectory(d);
        AssetDatabase.Refresh();
        Player();
        Pipeline();
        Textures();
        var mats = Materials();
        Models(mats);
        Scene(mats);
        AssetDatabase.SaveAssets();
        Debug.Log("SETUP_OK");
    }

    static void Player()
    {
        PlayerSettings.productName = "Dermaga Senja";
        PlayerSettings.companyName = "FishingSim";
        PlayerSettings.bundleVersion = "1.0.0";
        PlayerSettings.colorSpace = ColorSpace.Linear;
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
        PlayerSettings.allowedAutorotateToLandscapeLeft = PlayerSettings.allowedAutorotateToLandscapeRight = true;
        PlayerSettings.allowedAutorotateToPortrait = PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
        PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;
        PlayerSettings.resizableWindow = true;
        PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.fishingsim.dermagasenja");
        // this project uses the classic Input class only
        var ps = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset")[0]);
        var h = ps.FindProperty("activeInputHandler");
        if (h != null) { h.intValue = 0; ps.ApplyModifiedPropertiesWithoutUndo(); }
    }

    static T Save<T>(T o, string path) where T : Object
    {
        AssetDatabase.DeleteAsset(path);
        AssetDatabase.CreateAsset(o, path);
        return o;
    }

    static void Pipeline()
    {
        var rd = ScriptableObject.CreateInstance<UniversalRendererData>();
        rd.postProcessData = AssetDatabase.LoadAssetAtPath<PostProcessData>("Packages/com.unity.render-pipelines.universal/Runtime/Data/PostProcessData.asset");
        Save(rd, Gen + "/Renderer.asset");
        var rp = UniversalRenderPipelineAsset.Create(rd);
        rp.supportsCameraDepthTexture = true;
        rp.supportsCameraOpaqueTexture = true;
        rp.supportsHDR = true;
        rp.msaaSampleCount = 4;
        rp.shadowDistance = 45;
        rp.shadowCascadeCount = 3;
        rp.mainLightShadowmapResolution = 2048;
        Save(rp, Gen + "/Pipeline.asset");
        GraphicsSettings.defaultRenderPipeline = rp;
        int q = QualitySettings.GetQualityLevel();
        for (int i = 0; i < QualitySettings.names.Length; i++)
        {
            QualitySettings.SetQualityLevel(i, false);
            QualitySettings.renderPipeline = rp;
            QualitySettings.vSyncCount = 1;
            QualitySettings.anisotropicFiltering = AnisotropicFiltering.Enable;
        }
        QualitySettings.SetQualityLevel(q, false);
    }

    static void Textures()
    {
        foreach (var g in AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/Textures", "Assets/Resources/Icons" }))
        {
            var p = AssetDatabase.GUIDToAssetPath(g);
            var ti = (TextureImporter)AssetImporter.GetAtPath(p);
            bool normal = p.Contains("_Normal"), mask = p.Contains("_Mask");
            ti.textureType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
            ti.sRGBTexture = !normal && !mask;
            ti.anisoLevel = 6;
            ti.maxTextureSize = 1024;
            if (p.Contains("/Icons/")) { ti.alphaIsTransparency = true; ti.wrapMode = TextureWrapMode.Clamp; ti.npotScale = TextureImporterNPOTScale.None; ti.mipmapEnabled = true; }
            if (p.Contains("/Fish/")) ti.wrapMode = TextureWrapMode.Clamp;
            ti.SaveAndReimport();
        }
    }

    // ------------------------------------------------------------------ materials
    static Material Lit(string name, Color c, float smooth, float metal = 0, string set = null, float tx = 1, float ty = 1, bool twoSided = false, float bump = 1)
    {
        var m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        m.SetColor("_BaseColor", c);
        m.SetFloat("_Smoothness", smooth);
        m.SetFloat("_Metallic", metal);
        if (set != null)
        {
            var dir = set.StartsWith("Fish/") ? "Assets/Textures/" : "Assets/Textures/PBR/";
            Texture2D T(string s) => AssetDatabase.LoadAssetAtPath<Texture2D>(dir + set + s);
            m.SetTexture("_BaseMap", T("_Albedo.jpg") ?? T("_Albedo.png"));
            var n = T("_Normal.jpg") ?? T("_Normal.png");
            m.SetTexture("_BumpMap", n);
            m.SetFloat("_BumpScale", bump);
            m.EnableKeyword("_NORMALMAP");
            var k = T("_Mask.png");
            if (k) { m.SetTexture("_MetallicGlossMap", k); m.EnableKeyword("_METALLICSPECGLOSSMAP"); }
            m.SetTextureScale("_BaseMap", new Vector2(tx, ty));
        }
        if (twoSided) { m.SetFloat("_Cull", 0); m.doubleSidedGI = true; }
        m.enableInstancing = true;
        return Save(m, $"{Gen}/Materials/{name}.mat");
    }

    static Color C(float r, float g, float b) => new Color(r, g, b);

    static Dictionary<string, Material> Materials()
    {
        var d = new Dictionary<string, Material>();
        void A(string n, Material m) => d[n] = m;
        A("DockWood", Lit("DockWood", C(2.1f, 1.85f, 1.6f), .7f, 0, "Pile", .6f, .55f));
        A("DockPile", Lit("DockPile", C(1.45f, 1.25f, 1.05f), .8f, 0, "Pile", .7f, .6f));
        A("WoodHull", Lit("WoodHull", C(1.5f, 1.1f, .75f), .9f, 0, "Hull", .8f, .8f));
        A("WoodDeck", Lit("WoodDeck", C(2.4f, 1.9f, 1.4f), .8f, 0, "Pile", .6f, .6f));
        A("Rock", Lit("Rock", C(.85f, .85f, .85f), 1f, 0, "Rock", .8f, .8f));
        A("Sand", Lit("Sand", C(1.25f, 1.15f, 1f), .5f, 0, "Sand"));
        A("Grass", Lit("Grass", C(.95f, 1.35f, .75f), .4f, 0, "Grass"));
        A("Bark", Lit("Bark", C(1.15f, 1.05f, .95f), .5f, 0, "Bark", 1.4f, .8f));
        A("LighthouseWhite", Lit("LighthouseWhite", C(1.5f, 1.48f, 1.42f), .5f, 0, "Plaster", .25f, .25f, false, .6f));
        A("ClothShirt", Lit("ClothShirt", C(.62f, .13f, .08f), .15f, 0, "Cloth", 5, 5));
        A("ClothVest", Lit("ClothVest", C(.40f, .38f, .20f), .15f, 0, "Cloth", 5, 5));
        A("ClothPants", Lit("ClothPants", C(.17f, .22f, .34f), .15f, 0, "Cloth", 5, 5));
        A("ClothHat", Lit("ClothHat", C(.80f, .70f, .48f), .15f, 0, "Cloth", 5, 5));
        A("CanvasBlue", Lit("CanvasBlue", C(.12f, .30f, .55f), .15f, 0, "Cloth", 4, 4, true));
        // plain painted, metal, and skin surfaces
        foreach (var (n, c, s, m) in new (string, Color, float, float)[]
        {
            ("PaintTeal", C(.04f, .26f, .29f), .55f, 0), ("PaintCream", C(.80f, .73f, .58f), .5f, 0), ("PaintRed", C(.55f, .045f, .035f), .6f, 0),
            ("Steel", C(.62f, .64f, .66f), .72f, .9f), ("Brass", C(.80f, .56f, .20f), .72f, .9f), ("IronDark", C(.09f, .09f, .10f), .5f, .6f),
            ("PlasticBlack", C(.025f, .025f, .03f), .6f, 0), ("PlasticWhite", C(.85f, .87f, .89f), .6f, 0), ("Rope", C(.58f, .46f, .28f), .1f, 0),
            ("Skin", C(.60f, .35f, .22f), .42f, 0), ("Lips", C(.42f, .17f, .13f), .45f, 0), ("Hair", C(.065f, .042f, .03f), .3f, 0), ("RubberBoot", C(.08f, .11f, .06f), .62f, 0),
            ("EyeWhite", C(.90f, .90f, .88f), .85f, 0), ("EyeDark", C(.02f, .014f, .01f), .92f, 0), ("RodCarbon", C(.03f, .035f, .05f), .78f, .1f), ("Cork", C(.62f, .43f, .25f), .15f, 0),
            ("LineSpool", C(.30f, .70f, .50f), .5f, 0), ("LureBody", C(.08f, .42f, .60f), .85f, .3f), ("BucketWater", C(.08f, .20f, .24f), .95f, 0),
            ("FishEye", C(.85f, .73f, .36f), .92f, 0), ("FishPupil", C(.008f, .008f, .01f), .95f, 0), ("FishMouth", C(.22f, .05f, .05f), .6f, 0), ("FishTeeth", C(.93f, .90f, .82f), .75f, 0),
        }) A(n, Lit(n, c, s, m));
        A("PalmLeaf", Lit("PalmLeaf", C(.13f, .30f, .06f), .45f, 0, null, 1, 1, true));
        A("PineLeaf", Lit("PineLeaf", C(.05f, .16f, .06f), .2f, 0, null, 1, 1, true));
        A("GrassBlade", Lit("GrassBlade", C(.32f, .40f, .13f), .2f, 0, null, 1, 1, true));
        A("Hills", Lit("Hills", C(.13f, .22f, .14f), .05f, 0, null, 1, 1, true));
        foreach (var n in new[] { "LanternGlow", "LighthouseGlow" })
        {
            var m = Lit(n, C(1f, .80f, .50f), .5f);
            m.EnableKeyword("_EMISSION");
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeIndirectEmission;
            m.SetColor("_EmissionColor", C(.2f, .12f, .05f));
            A(n, m);
        }
        foreach (var f in GameData.Fish) A("Fish_" + f.id, Lit("Fish_" + f.id, Color.white, .68f, 0, "Fish/" + f.id));

        var w = new Material(Shader.Find("Fishing/Water"));
        w.SetTexture("_NormalTex", AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Textures/Water_Normal.png"));
        A("Water", Save(w, Gen + "/Materials/Water.mat"));
        A("Sky", Save(new Material(Shader.Find("Fishing/Sky")), Gen + "/Materials/Sky.mat"));
        A("Beam", Save(new Material(Shader.Find("Fishing/Beam")), Gen + "/Materials/Beam.mat"));
        foreach (var n in new[] { "Particle", "Line" })     // alpha-blended unlit
        {
            var p = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit"));
            p.SetFloat("_Surface", 1);
            p.SetFloat("_Blend", 0);
            p.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            p.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            p.SetFloat("_ZWrite", 0);
            p.SetOverrideTag("RenderType", "Transparent");
            p.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            p.renderQueue = (int)RenderQueue.Transparent + 5;
            A(n, Save(p, $"{Gen}/Materials/{n}.mat"));
        }
        return d;
    }

    // ------------------------------------------------------------------ models
    static void Models(Dictionary<string, Material> mats)
    {
        foreach (var g in AssetDatabase.FindAssets("t:Model", new[] { "Assets/Models" }))
        {
            var p = AssetDatabase.GUIDToAssetPath(g);
            var mi = (ModelImporter)AssetImporter.GetAtPath(p);
            bool env = p.Contains("Environment"), clips = p.Contains("Fishes") || p.Contains("Boat");
            mi.animationType = env ? ModelImporterAnimationType.None : ModelImporterAnimationType.Generic;
            mi.importAnimation = clips;
            mi.importCameras = mi.importLights = false;
            mi.optimizeGameObjects = false;
            mi.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
            mi.importTangents = ModelImporterTangents.CalculateMikk;
            mi.SaveAndReimport();

            foreach (var m in AssetDatabase.LoadAllAssetsAtPath(p).OfType<Material>().Select(m => m.name).Distinct().ToArray())
                if (mats.TryGetValue(m, out var r)) mi.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), m), r);
                else Debug.LogError($"No material mapped for '{m}' in {p}");
            if (clips)
            {
                var list = mi.defaultClipAnimations;
                foreach (var c in list)
                {
                    c.name = c.name.Substring(c.name.LastIndexOf('|') + 1);
                    c.loopTime = c.name != "Cast_Rod";
                }
                mi.clipAnimations = list;
            }
            mi.SaveAndReimport();
        }
    }

    static AnimatorController Controller(string model, string name, string first)
    {
        var path = $"{Gen}/Animators/{name}.controller";
        AssetDatabase.DeleteAsset(path);
        var ac = AnimatorController.CreateAnimatorControllerAtPath(path);
        var sm = ac.layers[0].stateMachine;
        foreach (var c in AssetDatabase.LoadAllAssetsAtPath(model).OfType<AnimationClip>().Where(c => !c.name.StartsWith("__")))
        {
            var s = sm.AddState(c.name);
            s.motion = c;
            if (c.name == first) sm.defaultState = s;
        }
        Debug.Log($"CLIPS {name}: {string.Join(", ", sm.states.Select(s => $"{s.state.name} {((AnimationClip)s.state.motion).length:0.00}s"))}");
        return ac;
    }

    static Animator Anim(GameObject g) => g.TryGetComponent<Animator>(out var a) ? a : g.AddComponent<Animator>();

    static GameObject Prefab(string model) => AssetDatabase.LoadAssetAtPath<GameObject>(model);

    static GameObject Place(string model, Transform parent = null)
    {
        var g = Object.Instantiate(Prefab(model), parent);
        g.name = Path.GetFileNameWithoutExtension(model);
        return g;
    }

    // ------------------------------------------------------------------ scene
    static void Scene(Dictionary<string, Material> mats)
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var env = Place("Assets/Models/Fishing_Environment.fbx");
        foreach (var r in env.GetComponentsInChildren<Renderer>())
        {
            r.gameObject.isStatic = true;
            if (r.name.StartsWith("Hills") || r.name == "Beach_Grass") r.shadowCastingMode = ShadowCastingMode.Off;
        }
        Bounds Bound(string n) => RodRig.Find(env.transform, n).GetComponent<Renderer>().bounds;

        var boat = new GameObject("Boat").AddComponent<BoatFloat>();
        var fb = Place("Assets/Models/Fisher_Boat.fbx", boat.transform);
        var anim = Anim(fb);
        anim.runtimeAnimatorController = Controller("Assets/Models/Fisher_Boat.fbx", "Fisher", "Idle");
        anim.applyRootMotion = false;
        anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;

        var rodGo = Place("Assets/Models/Fishing_Rod.fbx");
        var ra = rodGo.GetComponent<Animator>();
        if (ra) Object.DestroyImmediate(ra);
        var bobber = RodRig.Find(rodGo.transform, "Bobber");
        var lure = RodRig.Find(rodGo.transform, "Lure");
        bobber = Wrap(bobber, "Bobber_Root");
        lure = Wrap(lure, "Lure_Root");
        var rig = new GameObject("Rod Rig").AddComponent<RodRig>();
        rig.rod = rodGo.transform;
        rig.grip = RodRig.Find(fb.transform, "Rod_Grip");
        rig.aim = RodRig.Find(fb.transform, "Rod_Aim");
        var line = new GameObject("Fishing Line").AddComponent<LineRenderer>();
        line.sharedMaterial = mats["Line"];
        line.startWidth = .006f;
        line.endWidth = .012f;
        line.startColor = line.endColor = new Color(.92f, .97f, 1f, .75f);
        line.shadowCastingMode = ShadowCastingMode.Off;
        rig.line = line;

        var cam = new GameObject("Main Camera") { tag = "MainCamera" }.AddComponent<Camera>();
        cam.gameObject.AddComponent<AudioListener>();
        cam.nearClipPlane = .1f;
        cam.farClipPlane = 900;
        cam.fieldOfView = 50;
        cam.transform.position = new Vector3(4.6f, 1.75f, 5.4f);
        cam.transform.LookAt(new Vector3(-1.7f, 1.35f, -1.2f));
        cam.GetUniversalAdditionalCameraData().renderPostProcessing = true;

        var sun = new GameObject("Sun").AddComponent<Light>();
        sun.type = LightType.Directional;
        sun.shadows = LightShadows.Soft;
        sun.shadowStrength = .85f;
        sun.transform.rotation = Quaternion.Euler(35, 200, 0);
        RenderSettings.sun = sun;
        RenderSettings.skybox = mats["Sky"];
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Exponential;
        RenderSettings.fogDensity = .0026f;

        var world = new GameObject("World");
        var dn = world.AddComponent<DayNight>();
        dn.sun = sun;
        dn.lanternMat = mats["LanternGlow"];
        dn.lampMat = mats["LighthouseGlow"];
        dn.beamMaterial = mats["Beam"];
        dn.lighthouseTop = Bound("Lighthouse_Lamp").center;
        dn.lanternPoints = Enumerable.Range(0, 3).Select(i => { var b = Bound("Lantern" + i); return new Vector3(-3.15f, 2.47f, b.center.z); }).ToArray();
        world.AddComponent<Effects>().particleMaterial = mats["Particle"];
        world.AddComponent<AudioHub>();

        var water = new GameObject("Water", typeof(MeshFilter), typeof(MeshRenderer)) { layer = 4 };
        var wr = water.GetComponent<MeshRenderer>();
        wr.sharedMaterial = mats["Water"];
        wr.shadowCastingMode = ShadowCastingMode.Off;
        water.AddComponent<WaterSurface>().mainCamera = cam;

        // fish prefabs with their animators
        var prefabs = new List<GameObject>();
        Directory.CreateDirectory(Gen + "/Prefabs");
        foreach (var f in GameData.Fish)
        {
            var path = $"Assets/Models/Fishes/{f.id}.fbx";
            var g = Place(path);
            var a = Anim(g);
            a.runtimeAnimatorController = Controller(path, f.id, "Swim");
            a.applyRootMotion = false;
            foreach (var s in g.GetComponentsInChildren<SkinnedMeshRenderer>()) s.updateWhenOffscreen = true;
            prefabs.Add(PrefabUtility.SaveAsPrefabAsset(g, $"{Gen}/Prefabs/{f.id}.prefab"));
            Object.DestroyImmediate(g);
        }
        new GameObject("Ambient Fish").AddComponent<AmbientFish>().prefabs = prefabs.Take(3).ToArray();

        var ctl = new GameObject("Game").AddComponent<FishingController>();
        ctl.fisher = anim;
        ctl.fisherRig = RodRig.Find(fb.transform, "Fisher_Rig");
        ctl.rod = rig;
        ctl.boat = boat;
        ctl.cam = cam;
        ctl.bobber = bobber;
        ctl.lure = lure;
        ctl.fishPrefabs = prefabs.ToArray();

        new GameObject("HUD", typeof(RectTransform)).AddComponent<Hud>();
        new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));

        var prof = Save(ScriptableObject.CreateInstance<VolumeProfile>(), Gen + "/PostFX.asset");
        T Fx<T>() where T : VolumeComponent
        {
            var c = prof.Add<T>(true);
            AssetDatabase.AddObjectToAsset(c, prof);
            return c;
        }
        var bloom = Fx<Bloom>(); bloom.threshold.value = 1.05f; bloom.intensity.value = .55f; bloom.scatter.value = .65f;
        Fx<Tonemapping>().mode.value = TonemappingMode.ACES;
        var ca = Fx<ColorAdjustments>(); ca.postExposure.value = .25f; ca.contrast.value = 6; ca.saturation.value = 8;
        var vg = Fx<Vignette>(); vg.intensity.value = .22f; vg.smoothness.value = .5f;
        EditorUtility.SetDirty(prof);
        var vol = new GameObject("Post Processing").AddComponent<Volume>();
        vol.isGlobal = true;
        vol.sharedProfile = prof;

        Validate(env, fb, rodGo, bobber, prefabs, ctl, rig);
        EditorSceneManager.SaveScene(scene, ScenePath);
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
    }

    /// <summary>Reparents an imported mesh under a clean pivot, so gameplay code can set plain rotations.</summary>
    static Transform Wrap(Transform t, string name)
    {
        var p = new GameObject(name).transform;
        t.SetParent(p, true);
        t.position = Vector3.zero;
        return p;
    }

    /// <summary>Geometry checks that need no rendering: scale, facing, and wiring.</summary>
    static void Validate(GameObject env, GameObject fb, GameObject rod, Transform bobber, List<GameObject> fish, FishingController c, RodRig rig)
    {
        Bounds B(GameObject g) { var r = g.GetComponentsInChildren<Renderer>(); var b = r[0].bounds; foreach (var x in r) b.Encapsulate(x.bounds); return b; }
        string S(Vector3 v) => $"({v.x:0.00}, {v.y:0.00}, {v.z:0.00})";
        void Log(string n, Bounds b) => Debug.Log($"BOUNDS {n}: min {S(b.min)} max {S(b.max)}");
        foreach (var n in new[] { "Dock", "Lighthouse", "Beach", "Bucket", "Folding_Chair" }) Log(n, RodRig.Find(env.transform, n).GetComponent<Renderer>().bounds);
        Log("Boat", RodRig.Find(fb.transform, "Boat").GetComponent<Renderer>().bounds);
        Log("Fisher", RodRig.Find(fb.transform, "Fisher").GetComponent<Renderer>().bounds);
        Log("Rod", B(rod));
        Log("Bobber", B(bobber.gameObject));
        Debug.Log($"RODBONE Rod0 {S(RodRig.Find(rod.transform, "Rod0").position)} Rod8 {S(RodRig.Find(rod.transform, "Rod8").position)} handle {S(RodRig.Find(rod.transform, "Reel_Handle").position)}");
        for (int i = 0; i < fish.Count; i++) Log(GameData.Fish[i].id, B(fish[i]));
        foreach (var clip in fb.GetComponent<Animator>().runtimeAnimatorController.animationClips)
        {
            clip.SampleAnimation(fb, clip.length * .3f);
            Debug.Log($"POSE {clip.name}: hand {S(rig.grip.position)} rodDir {S((rig.aim.position - rig.grip.position).normalized)} head {S(RodRig.Find(fb.transform, "Head").position)}");
        }
        foreach (var clip in fb.GetComponent<Animator>().runtimeAnimatorController.animationClips) if (clip.name == "Idle") clip.SampleAnimation(fb, 0);
        if (!c.fisherRig || !rig.grip || !rig.aim || fish.Any(f => !f)) throw new System.Exception("Scene wiring incomplete");
        foreach (var r in Object.FindObjectsByType<Renderer>())
            foreach (var m in r.sharedMaterials)
                if (!m || m.shader.name == "Hidden/InternalErrorShader") Debug.LogError("Broken material on " + r.name);
    }

    [MenuItem("Fishing/2. Build Windows")]
    public static void BuildWindows()
    {
        var dir = "Build/v1.0.0/Windows";
        Directory.CreateDirectory(dir);
        var r = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = new[] { ScenePath }, locationPathName = dir + "/DermagaSenja.exe",
            target = BuildTarget.StandaloneWindows64, options = BuildOptions.CompressWithLz4HC
        });
        Debug.Log($"BUILD_{r.summary.result} errors={r.summary.totalErrors} size={r.summary.totalSize / 1048576}MB time={r.summary.totalTime}");
        if (Application.isBatchMode) EditorApplication.Exit(r.summary.result == UnityEditor.Build.Reporting.BuildResult.Succeeded ? 0 : 1);
    }
}
