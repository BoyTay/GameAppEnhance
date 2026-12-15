using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.UI;
using ZombieMenu;

/// <summary>
/// Builds the zombie horror dressing for the MainMenu scene:
/// generated blood textures, blood overlay (vignette, drips, splats), Nosifer title,
/// background zombies, red lights + lightning, ash/ember/fog particles, groans and post FX.
/// Safe to re-run: it rebuilds the "MenuHorror_FX" object and updates the rest in place.
/// </summary>
public static class MenuHorrorBuilder
{
    const string Root = "Assets/MenuHorror";
    const string TexDir = Root + "/Textures";
    const string GenDir = Root + "/Generated";
    const string FxRootName = "MenuHorror_FX";

    static readonly Color Blood = new Color(0.42f, 0.02f, 0.02f, 1f);

    // ---------- Layout (world space; menu camera sits at the origin looking down +Z) ----------
    const float Ground = -10f;
    const float ZombieScale = 6.5f;
    static readonly Vector3 ScreamerPos = new Vector3(21f, Ground, 31f);
    static readonly Vector3 LurkerPos = new Vector3(-21f, Ground + 2f, 38f);
    static readonly Vector3 WalkerStart = new Vector3(3f, Ground - 1f, 56f);

    [MenuItem("Tools/Zombie Menu/Build Horror Menu")]
    public static void Build()
    {
        Directory.CreateDirectory(TexDir);
        Directory.CreateDirectory(GenDir);

        var vignette = MakeSprite("Vignette", 512, 512, VignettePixel, Vector4.zero, TextureWrapMode.Clamp);
        var drip = MakeSprite("BloodDrip", 64, 256, DripPixel, new Vector4(0, 60, 0, 0), TextureWrapMode.Clamp);
        var edge = MakeSprite("BloodEdge", 512, 128, EdgePixel(), Vector4.zero, TextureWrapMode.Repeat);
        var splats = new[]
        {
            MakeSprite("BloodSplat1", 512, 512, SplatPixel(11), Vector4.zero, TextureWrapMode.Clamp),
            MakeSprite("BloodSplat2", 512, 512, SplatPixel(37), Vector4.zero, TextureWrapMode.Clamp),
            MakeSprite("BloodSplat3", 512, 512, SplatPixel(73), Vector4.zero, TextureWrapMode.Clamp),
        };
        var softDot = MakeTexture("SoftDot", 64, 64, SoftDotPixel);

        var ashMat = MakeParticleMaterial("Ash", softDot, false);
        var emberMat = MakeParticleMaterial("Ember", softDot, true);
        var fogMat = MakeParticleMaterial("Fog", softDot, false);

        var controller = MakeZombieController();
        var titleFont = MakeTitleFont();

        var scene = EditorSceneManager.GetActiveScene();
        var old = scene.GetRootGameObjects().FirstOrDefault(g => g.name == FxRootName);
        if (old != null) Object.DestroyImmediate(old);
        var fx = new GameObject(FxRootName).transform;

        var heartbeat = BuildOverlay(fx, vignette, drip, edge, splats);
        var lights = BuildLights(fx, out var lightning);
        var groanSources = BuildZombies(fx, controller);
        BuildParticles(fx, ashMat, emberMat, fogMat);

        var director = fx.gameObject.AddComponent<MenuHorrorDirector>();
        director.groans = AssetDatabase.FindAssets("t:AudioClip", new[] { Root + "/Audio" })
            .Select(g => AssetDatabase.LoadAssetAtPath<AudioClip>(AssetDatabase.GUIDToAssetPath(g))).ToArray();
        director.groanSources = groanSources;
        director.flickerLights = lights;
        director.lightningLight = lightning;
        director.vignette = heartbeat;

        StyleMenu(titleFont, splats[0]);
        BuildAbout(titleFont, splats);
        SetupCameraAndAtmosphere(fx);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        Debug.Log("[MenuHorror] Horror menu built.");
    }

    // =====================================================================================
    // Overlay
    // =====================================================================================
    static HeartbeatVignette BuildOverlay(Transform fx, Sprite vignette, Sprite drip, Sprite edge, Sprite[] splats)
    {
        var canvasGo = new GameObject("BloodOverlay", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
        canvasGo.transform.SetParent(fx, false);
        canvasGo.layer = LayerMask.NameToLayer("UI");
        var canvas = canvasGo.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 20;
        var scaler = canvasGo.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;

        // Splats first so drips and vignette sit on top of them.
        AddSplat(canvasGo.transform, "Splat_TopRight", splats[0], new Vector2(1, 1), new Vector2(-110, -100), 560, 18f, 0.85f);
        AddSplat(canvasGo.transform, "Splat_BottomRight", splats[1], new Vector2(1, 0), new Vector2(-70, 70), 400, -35f, 0.7f);
        AddSplat(canvasGo.transform, "Splat_Left", splats[2], new Vector2(0, 0.55f), new Vector2(-40, 0), 300, 70f, 0.55f);

        var dripArea = NewUI("Drips", canvasGo.transform);
        Stretch(dripArea);
        for (int i = 0; i < 11; i++)
        {
            var d = NewUI("Drip" + i, dripArea);
            var img = d.gameObject.AddComponent<Image>();
            img.sprite = drip;
            img.type = Image.Type.Sliced;
            img.color = new Color(0.45f, 0.02f, 0.02f, 0.95f);
            img.raycastTarget = false;
            d.gameObject.AddComponent<BloodDrip>();
        }

        var edgeRt = NewUI("BloodEdgeTop", canvasGo.transform);
        edgeRt.anchorMin = new Vector2(0, 1);
        edgeRt.anchorMax = new Vector2(1, 1);
        edgeRt.pivot = new Vector2(0.5f, 1);
        edgeRt.sizeDelta = new Vector2(0, 72);
        edgeRt.anchoredPosition = Vector2.zero;
        var edgeImg = edgeRt.gameObject.AddComponent<Image>();
        edgeImg.sprite = edge;
        edgeImg.type = Image.Type.Tiled;
        edgeImg.pixelsPerUnitMultiplier = 128f / 72f;
        edgeImg.color = new Color(0.4f, 0.02f, 0.02f, 1f);
        edgeImg.raycastTarget = false;

        var vigRt = NewUI("HeartbeatVignette", canvasGo.transform);
        Stretch(vigRt);
        var vigImg = vigRt.gameObject.AddComponent<Image>();
        vigImg.sprite = vignette;
        vigImg.color = new Color(0.2f, 0f, 0f, 1f);
        vigImg.raycastTarget = false;
        var beat = vigRt.gameObject.AddComponent<AudioSource>();
        beat.playOnAwake = false;
        beat.spatialBlend = 0f;
        var hb = vigRt.gameObject.AddComponent<HeartbeatVignette>();
        hb.baseAlpha = 0.4f;
        hb.pulseAlpha = 0.25f;
        hb.beatSource = beat;
        return hb;
    }

    static void AddSplat(Transform parent, string name, Sprite s, Vector2 anchor, Vector2 pos, float size, float rot, float alpha)
    {
        var rt = NewUI(name, parent);
        rt.anchorMin = rt.anchorMax = anchor;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = new Vector2(size, size);
        rt.localEulerAngles = new Vector3(0, 0, rot);
        var img = rt.gameObject.AddComponent<Image>();
        img.sprite = s;
        img.color = new Color(Blood.r, Blood.g, Blood.b, alpha);
        img.raycastTarget = false;
    }

    // =====================================================================================
    // Lights
    // =====================================================================================
    static Light[] BuildLights(Transform fx, out Light lightning)
    {
        var parent = new GameObject("Lights").transform;
        parent.SetParent(fx, false);

        Light Point(string n, Vector3 p, Color c, float intensity, float range)
        {
            var l = new GameObject(n).AddComponent<Light>();
            l.transform.SetParent(parent, false);
            l.transform.position = p;
            l.type = LightType.Point;
            l.color = c;
            l.intensity = intensity;
            l.range = range;
            l.shadows = LightShadows.None;
            return l;
        }

        var red = new Color(1f, 0.12f, 0.06f);
        var a = Point("RedGlow_Right", ScreamerPos + new Vector3(-7f, 6f, -8f), red, 220f, 40f);
        var b = Point("RedGlow_Left", LurkerPos + new Vector3(7f, 6f, -8f), red, 180f, 40f);
        var c = Point("RedGlow_Back", new Vector3(-2f, Ground + 16f, 72f), new Color(0.9f, 0.08f, 0.04f), 260f, 55f);

        var rim = new GameObject("Rim_Directional").AddComponent<Light>();
        rim.transform.SetParent(parent, false);
        rim.type = LightType.Directional;
        rim.transform.rotation = Quaternion.Euler(15f, 200f, 0f);
        rim.color = new Color(0.75f, 0.12f, 0.08f);
        rim.intensity = 1.2f;
        rim.shadows = LightShadows.None;

        lightning = new GameObject("Lightning").AddComponent<Light>();
        lightning.transform.SetParent(parent, false);
        lightning.type = LightType.Directional;
        lightning.transform.rotation = Quaternion.Euler(40f, 160f, 0f);
        lightning.color = new Color(0.75f, 0.82f, 1f);
        lightning.intensity = 0f;
        lightning.shadows = LightShadows.None;

        return new[] { a, b, c };
    }

    // =====================================================================================
    // Zombies
    // =====================================================================================
    static AudioSource[] BuildZombies(Transform fx, AnimatorController controller)
    {
        var parent = new GameObject("Zombies").transform;
        parent.SetParent(fx, false);

        var screamer = SpawnZombie(parent, "Zombies/Prefabs/Zombie1.prefab", "Zombie_Screamer", ScreamerPos, controller,
            new[] { "Scream", "ScaryIdle", "Idle", "Agonizing" }, false);
        var lurker = SpawnZombie(parent, "Zombies/Prefabs/Zombie3.prefab", "Zombie_Lurker", LurkerPos, controller,
            new[] { "Idle", "Scratch", "ScaryIdle" }, false);
        var walker = SpawnZombie(parent, "Zombies/Prefabs/Zombie2.prefab", "Zombie_Walker", WalkerStart, controller,
            new[] { "Walk" }, true);
        walker.transform.rotation = Quaternion.Euler(0f, 186f, 0f);

        return new[] { screamer, lurker, walker }.Select(z => z.GetComponent<AudioSource>()).ToArray();
    }

    static GameObject SpawnZombie(Transform parent, string prefab, string name, Vector3 pos, AnimatorController ctrl, string[] states, bool walk)
    {
        var asset = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/" + prefab);
        var go = (GameObject)PrefabUtility.InstantiatePrefab(asset);
        PrefabUtility.UnpackPrefabInstance(go, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.position = pos;
        go.transform.localScale = Vector3.one * ZombieScale;
        var toCam = -pos;
        toCam.y = 0f;
        go.transform.rotation = Quaternion.LookRotation(toCam);

        // Strip the gameplay brain: menu zombies only act.
        foreach (var mb in go.GetComponentsInChildren<MonoBehaviour>(true)) Object.DestroyImmediate(mb);
        foreach (var agent in go.GetComponentsInChildren<UnityEngine.AI.NavMeshAgent>(true)) Object.DestroyImmediate(agent);
        foreach (var col in go.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(col);

        var anim = go.GetComponent<Animator>();
        anim.runtimeAnimatorController = ctrl;
        anim.applyRootMotion = false;
        anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;

        var actor = go.AddComponent<MenuZombieActor>();
        actor.states = states;
        actor.walkForward = walk;
        actor.walkSpeed = 2.4f;
        actor.walkDistance = 18f;

        var src = go.AddComponent<AudioSource>();
        src.playOnAwake = false;
        src.spatialBlend = 0.75f;
        src.rolloffMode = AudioRolloffMode.Linear;
        src.minDistance = 20f;
        src.maxDistance = 140f;
        return go;
    }

    static AnimatorController MakeZombieController()
    {
        string path = GenDir + "/MenuZombie.controller";
        AssetDatabase.DeleteAsset(path);
        var ctrl = AnimatorController.CreateAnimatorControllerAtPath(path);
        var sm = ctrl.layers[0].stateMachine;
        void State(string n, string fbx)
        {
            var clip = AssetDatabase.LoadAllAssetsAtPath("Assets/Zombies/" + fbx).OfType<AnimationClip>()
                .First(c => !c.name.StartsWith("__preview"));
            sm.AddState(n).motion = clip;
        }
        State("Idle", "Not So Scary Zombie Pack/zombie idle (3).fbx");
        State("ScaryIdle", "Scary Zombie Pack/zombie idle.fbx");
        State("Scream", "Scary Zombie Pack/zombie scream.fbx");
        State("Scratch", "Not So Scary Zombie Pack/zombie scratch idle.fbx");
        State("Agonizing", "Not So Scary Zombie Pack/zombie agonizing.fbx");
        State("Walk", "Scary Zombie Pack/zombie walk.fbx");
        sm.defaultState = sm.states[0].state;
        return ctrl;
    }

    // =====================================================================================
    // Particles
    // =====================================================================================
    static void BuildParticles(Transform fx, Material ash, Material ember, Material fog)
    {
        var parent = new GameObject("Particles").transform;
        parent.SetParent(fx, false);

        var a = MakePS(parent, "FallingAsh", new Vector3(0, 15, 20), new Vector3(64, 1, 26), ash,
            new Vector2(24, 30), new Vector2(0.06f, 0.16f), 30, 1000, true,
            new Color(0.5f, 0.45f, 0.42f, 0.7f), new Color(0.35f, 0.06f, 0.05f, 0.8f),
            new Vector2(-0.3f, 0.3f), new Vector2(-1.4f, -0.6f), 0.35f, 0.3f);
        a.GetComponent<ParticleSystemRenderer>().sortingFudge = 0;

        MakePS(parent, "RisingEmbers", new Vector3(0, -14, 24), new Vector3(64, 1, 22), ember,
            new Vector2(10, 16), new Vector2(0.08f, 0.2f), 24, 500, true,
            new Color(1f, 0.4f, 0.1f, 1f), new Color(1f, 0.12f, 0.03f, 1f),
            new Vector2(-0.4f, 0.4f), new Vector2(0.8f, 2.2f), 0.7f, 0.5f);

        var f = MakePS(parent, "GroundFog", new Vector3(0, Ground + 1.5f, 42), new Vector3(90, 3, 34), fog,
            new Vector2(18, 26), new Vector2(12f, 22f), 6, 200, true,
            new Color(0.45f, 0.04f, 0.04f, 0.3f), new Color(0.22f, 0.02f, 0.02f, 0.25f),
            new Vector2(0.15f, 0.5f), new Vector2(0f, 0.05f), 0.1f, 0.1f);
        var rot = f.rotationOverLifetime;
        rot.enabled = true;
        rot.z = new ParticleSystem.MinMaxCurve(-0.1f, 0.1f);
    }

    static ParticleSystem MakePS(Transform parent, string name, Vector3 pos, Vector3 box, Material mat,
        Vector2 life, Vector2 size, float rate, int max, bool prewarm, Color c1, Color c2,
        Vector2 velX, Vector2 velY, float noiseStrength, float noiseFreq)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.position = pos;
        var ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        go.GetComponent<ParticleSystemRenderer>().sharedMaterial = mat;

        var main = ps.main;
        main.loop = true;
        main.prewarm = prewarm;
        main.playOnAwake = true;
        main.startLifetime = new ParticleSystem.MinMaxCurve(life.x, life.y);
        main.startSpeed = 0f;
        main.startSize = new ParticleSystem.MinMaxCurve(size.x, size.y);
        main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        main.startColor = new ParticleSystem.MinMaxGradient(c1, c2);
        main.maxParticles = max;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.scalingMode = ParticleSystemScalingMode.Hierarchy;

        var em = ps.emission;
        em.rateOverTime = rate;

        var sh = ps.shape;
        sh.shapeType = ParticleSystemShapeType.Box;
        sh.scale = box;

        var vel = ps.velocityOverLifetime;
        vel.enabled = true;
        vel.space = ParticleSystemSimulationSpace.World;
        vel.x = new ParticleSystem.MinMaxCurve(velX.x, velX.y);
        vel.y = new ParticleSystem.MinMaxCurve(velY.x, velY.y);
        vel.z = new ParticleSystem.MinMaxCurve(-0.05f, 0.05f);

        var noise = ps.noise;
        noise.enabled = noiseStrength > 0f;
        noise.strength = noiseStrength;
        noise.frequency = noiseFreq;
        noise.scrollSpeed = 0.2f;

        var col = ps.colorOverLifetime;
        col.enabled = true;
        var g = new Gradient();
        g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.15f), new GradientAlphaKey(1f, 0.75f), new GradientAlphaKey(0f, 1f) });
        col.color = g;
        return ps;
    }

    static Material MakeParticleMaterial(string name, Texture2D tex, bool additive)
    {
        string path = GenDir + "/" + name + ".mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        var shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
        if (mat == null)
        {
            mat = new Material(shader);
            AssetDatabase.CreateAsset(mat, path);
        }
        mat.shader = shader;
        mat.SetTexture("_BaseMap", tex);
        mat.SetColor("_BaseColor", Color.white);
        mat.SetFloat("_Surface", 1f);
        mat.SetFloat("_Blend", additive ? 2f : 0f);
        mat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
        mat.SetFloat("_DstBlend", additive ? (float)BlendMode.One : (float)BlendMode.OneMinusSrcAlpha);
        mat.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
        mat.SetFloat("_DstBlendAlpha", additive ? (float)BlendMode.One : (float)BlendMode.OneMinusSrcAlpha);
        mat.SetFloat("_ZWrite", 0f);
        mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        mat.renderQueue = (int)RenderQueue.Transparent;
        EditorUtility.SetDirty(mat);
        return mat;
    }

    // =====================================================================================
    // Title, buttons, theme
    // =====================================================================================
    static TMP_FontAsset MakeTitleFont()
    {
        string path = GenDir + "/Nosifer SDF.asset";
        var fa = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path);
        if (fa != null) return fa;
        var font = AssetDatabase.LoadAssetAtPath<Font>(Root + "/Fonts/Nosifer-Regular.ttf");
        fa = TMP_FontAsset.CreateFontAsset(font, 90, 9, GlyphRenderMode.SDFAA, 1024, 1024, AtlasPopulationMode.Dynamic);
        fa.name = "Nosifer SDF";
        AssetDatabase.CreateAsset(fa, path);
        fa.atlasTextures[0].name = "Nosifer SDF Atlas";
        AssetDatabase.AddObjectToAsset(fa.atlasTextures[0], fa);
        fa.material.name = "Nosifer SDF Material";
        AssetDatabase.AddObjectToAsset(fa.material, fa);
        fa.TryAddCharacters("ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789 !?.,:-'");
        EditorUtility.SetDirty(fa);
        AssetDatabase.SaveAssets();
        return fa;
    }

    static void StyleMenu(TMP_FontAsset titleFont, Sprite splat)
    {
        var menu = GameObject.Find("Main_Menu");
        if (menu == null) { Debug.LogWarning("[MenuHorror] Main_Menu not found"); return; }

        // Title
        var title = menu.transform.Find("Canv_Main/Name");
        if (title != null)
        {
            var tmp = title.GetComponent<TMP_Text>();
            Undo.RecordObject(tmp, "Horror title");
            tmp.font = titleFont;
            tmp.fontSharedMaterial = MakeTitleMaterial(titleFont);
            tmp.enableAutoSizing = true;
            tmp.fontSizeMin = 200;
            tmp.fontSizeMax = tmp.fontSize > 0 ? tmp.fontSize : 1000;
            tmp.textWrappingMode = TextWrappingModes.NoWrap;
            tmp.color = new Color(0.6f, 0.03f, 0.03f);
            if (title.GetComponent<TitleHorrorFX>() == null)
            {
                // First build: drop the title a little so the blood edge at the top doesn't hide it.
                title.localPosition += new Vector3(0f, -90f, 0f);
                title.gameObject.AddComponent<TitleHorrorFX>();
            }
            var titleFx = title.GetComponent<TitleHorrorFX>();
            titleFx.bloodColor = new Color(0.78f, 0.04f, 0.03f, 1f);
            titleFx.glowColor = new Color(1f, 0.22f, 0.12f, 1f);
            EditorUtility.SetDirty(titleFx);
            EditorUtility.SetDirty(tmp);
        }

        // Main buttons
        var layout = menu.transform.Find("Canv_Main/MAIN/VerticalLayout");
        if (layout != null)
        {
            foreach (Transform btn in layout)
            {
                if (btn.GetComponent<Button>() == null) continue;
                var splatT = btn.Find("BloodSplat");
                Image splatImg;
                if (splatT == null)
                {
                    var rt = NewUI("BloodSplat", btn);
                    rt.SetAsFirstSibling();
                    rt.anchorMin = Vector2.zero;
                    rt.anchorMax = Vector2.one;
                    rt.offsetMin = new Vector2(-40, -30);
                    rt.offsetMax = new Vector2(40, 30);
                    splatImg = rt.gameObject.AddComponent<Image>();
                    splatImg.raycastTarget = false;
                }
                else splatImg = splatT.GetComponent<Image>();
                splatImg.sprite = splat;
                splatImg.preserveAspect = false;
                splatImg.color = new Color(0.55f, 0.02f, 0.02f, 0f);

                var hover = btn.GetComponent<BloodHoverFX>();
                if (hover == null) hover = btn.gameObject.AddComponent<BloodHoverFX>();
                hover.label = btn.GetComponentInChildren<TMP_Text>(true);
                hover.splat = splatImg;
                EditorUtility.SetDirty(hover);
            }
        }

        // SlimUI theme: gold accents -> blood red.
        var themeGuid = AssetDatabase.FindAssets("ThemeSettings_ModernMenuUI").FirstOrDefault();
        if (themeGuid != null)
        {
            var theme = AssetDatabase.LoadMainAssetAtPath(AssetDatabase.GUIDToAssetPath(themeGuid));
            var so = new SerializedObject(theme);
            var cur = so.FindProperty("currentColor");
            if (cur != null) cur.colorValue = new Color(0.72f, 0.06f, 0.04f, 1f);
            var txt = so.FindProperty("textColor");
            if (txt != null) txt.colorValue = new Color(0.93f, 0.89f, 0.84f, 1f);
            // UIMenuManager copies the "custom1" theme into currentColor on Start, so recolour that too.
            var g1 = so.FindProperty("custom1.graphic1");
            if (g1 != null) g1.colorValue = new Color(0.72f, 0.06f, 0.04f, 1f);
            var t1 = so.FindProperty("custom1.text1");
            if (t1 != null) t1.colorValue = new Color(0.93f, 0.89f, 0.84f, 1f);
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(theme);
        }
    }

    static Material MakeTitleMaterial(TMP_FontAsset fa)
    {
        string path = GenDir + "/Nosifer Blood.mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            mat = new Material(fa.material);
            AssetDatabase.CreateAsset(mat, path);
        }
        mat.shader = fa.material.shader;
        mat.SetTexture("_MainTex", fa.atlasTextures[0]);
        mat.SetFloat("_TextureWidth", fa.atlasWidth);
        mat.SetFloat("_TextureHeight", fa.atlasHeight);
        mat.SetFloat("_GradientScale", fa.atlasPadding + 1);
        mat.EnableKeyword("GLOW_ON");
        mat.SetColor("_GlowColor", new Color(1f, 0.05f, 0.02f, 0.6f));
        mat.SetFloat("_GlowOffset", 0.1f);
        mat.SetFloat("_GlowInner", 0.05f);
        mat.SetFloat("_GlowOuter", 0.45f);
        mat.SetFloat("_GlowPower", 0.6f);
        mat.EnableKeyword("UNDERLAY_ON");
        mat.SetColor("_UnderlayColor", new Color(0f, 0f, 0f, 0.85f));
        mat.SetFloat("_UnderlayOffsetX", 0.4f);
        mat.SetFloat("_UnderlayOffsetY", -0.4f);
        mat.SetFloat("_UnderlaySoftness", 0.3f);
        EditorUtility.SetDirty(mat);
        return mat;
    }


    // =====================================================================================
    // About window (team members)
    // =====================================================================================
    static readonly string[,] Team =
    {
        { "2312616", "Phan Trung Hiếu" },
        { "2312756", "Nguyễn Hưng Thịnh" },
        { "2312639", "Vũ Thế Huỳnh" },
    };

    [MenuItem("Tools/Zombie Menu/Build About Window")]
    public static void BuildAboutOnly()
    {
        var titleFont = MakeTitleFont();
        var splats = new[] { 1, 2, 3 }.Select(i => AssetDatabase.LoadAssetAtPath<Sprite>(TexDir + "/BloodSplat" + i + ".png")).ToArray();
        BuildAbout(titleFont, splats);
        var scene = EditorSceneManager.GetActiveScene();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
    }

    static TMP_FontAsset MakeNameFont()
    {
        string path = GenDir + "/BeVietnamPro SDF.asset";
        var fa = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path);
        if (fa == null)
        {
            var font = AssetDatabase.LoadAssetAtPath<Font>(Root + "/Fonts/BeVietnamPro-SemiBold.ttf");
            fa = TMP_FontAsset.CreateFontAsset(font, 90, 9, GlyphRenderMode.SDFAA, 1024, 1024, AtlasPopulationMode.Dynamic);
            fa.name = "BeVietnamPro SDF";
            AssetDatabase.CreateAsset(fa, path);
            fa.atlasTextures[0].name = "BeVietnamPro SDF Atlas";
            AssetDatabase.AddObjectToAsset(fa.atlasTextures[0], fa);
            fa.material.name = "BeVietnamPro SDF Material";
            AssetDatabase.AddObjectToAsset(fa.material, fa);
        }
        var chars = "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789 .,:-'";
        for (int i = 0; i < Team.GetLength(0); i++) chars += Team[i, 1];
        fa.TryAddCharacters(chars);
        EditorUtility.SetDirty(fa);
        AssetDatabase.SaveAssets();
        return fa;
    }

    static void BuildAbout(TMP_FontAsset idFont, Sprite[] splats)
    {
        var menu = GameObject.Find("Main_Menu");
        if (menu == null) return;
        var canv = menu.transform.Find("Canv_Main");
        var map = canv.Find("MAP");
        var mgr = menu.GetComponentInChildren<SlimUI.ModernMenu.UIMenuManager>(true);
        if (map == null || mgr == null) { Debug.LogWarning("[MenuHorror] MAP panel or UIMenuManager not found"); return; }
        var nameFont = MakeNameFont();

        var oldPanel = canv.Find("ABOUT");
        if (oldPanel != null) Object.DestroyImmediate(oldPanel.gameObject);

        // Start from a copy of the Map window so it keeps the same header, divider and pop-up animation.
        bool mapWasActive = map.gameObject.activeSelf;
        var panel = Object.Instantiate(map.gameObject, canv);
        map.gameObject.SetActive(mapWasActive);
        panel.name = "ABOUT";
        panel.transform.SetSiblingIndex(map.GetSiblingIndex() + 1);
        foreach (var mb in panel.GetComponents<MonoBehaviour>())
            if (mb.GetType().Name == "ExtraLinks") Object.DestroyImmediate(mb);
        var tooltip = panel.transform.Find("TextTooltip");
        if (tooltip != null) Object.DestroyImmediate(tooltip.gameObject);
        var grid = (RectTransform)panel.transform.Find("VerticalLayout");
        var area = NewUI("Members", panel.transform);
        area.anchorMin = grid.anchorMin; area.anchorMax = grid.anchorMax; area.pivot = new Vector2(0.5f, 0.5f);
        area.sizeDelta = grid.sizeDelta;
        area.anchoredPosition = grid.anchoredPosition + new Vector2((0.5f - grid.pivot.x) * grid.sizeDelta.x, (0.5f - grid.pivot.y) * grid.sizeDelta.y);
        Object.DestroyImmediate(grid.gameObject);

        var header = panel.transform.Find("Header");
        if (header != null)
        {
            header.GetComponent<TMP_Text>().text = "About";
            var bold = header.Find("HeaderBold");
            if (bold != null) bold.GetComponent<TMP_Text>().text = "Team";
        }

        const float rowW = 1250f, rowH = 140f, gap = 26f;
        var rows = new CanvasGroup[Team.GetLength(0)];
        for (int i = 0; i < rows.Length; i++)
        {
            var row = NewUI("Member" + (i + 1), area);
            row.anchorMin = row.anchorMax = new Vector2(0.5f, 1f);
            row.pivot = new Vector2(0.5f, 1f);
            row.sizeDelta = new Vector2(rowW, rowH);
            row.anchoredPosition = new Vector2(0f, -i * (rowH + gap) - 10f);
            rows[i] = row.gameObject.AddComponent<CanvasGroup>();
            rows[i].blocksRaycasts = false;

            var bg = row.gameObject.AddComponent<Image>();
            bg.color = new Color(0.06f, 0f, 0f, 0.65f);
            bg.raycastTarget = false;

            var splat = NewUI("Splat", row);
            splat.anchorMin = splat.anchorMax = new Vector2(0f, 0.5f);
            splat.sizeDelta = new Vector2(250f, 250f);
            splat.anchoredPosition = new Vector2(170f, 0f);
            splat.localEulerAngles = new Vector3(0, 0, 40f * i - 30f);
            var splatImg = splat.gameObject.AddComponent<Image>();
            splatImg.sprite = splats[i % splats.Length];
            splatImg.color = new Color(0.45f, 0.02f, 0.02f, 0.75f);
            splatImg.raycastTarget = false;

            var bar = NewUI("Accent", row);
            bar.anchorMin = new Vector2(0f, 0f); bar.anchorMax = new Vector2(0f, 1f);
            bar.pivot = new Vector2(0f, 0.5f);
            bar.sizeDelta = new Vector2(10f, 0f);
            bar.anchoredPosition = Vector2.zero;
            var barImg = bar.gameObject.AddComponent<Image>();
            barImg.color = new Color(0.72f, 0.06f, 0.04f, 1f);
            barImg.raycastTarget = false;

            AddRowText(row, "Id", Team[i, 0], idFont, 46f, new Color(0.9f, 0.1f, 0.06f), 45f, 400f);
            AddRowText(row, "Name", Team[i, 1], nameFont, 60f, new Color(0.94f, 0.9f, 0.85f), 470f, 760f);
        }

        var about = panel.AddComponent<AboutPanel>();
        about.menu = mgr;
        about.rows = rows;
        panel.SetActive(false);

        // Main menu button: a copy of the Map button, placed just above Exit.
        var layout = menu.transform.Find("Canv_Main/MAIN/VerticalLayout");
        var oldBtn = layout.Find("Btn_About");
        if (oldBtn != null) Object.DestroyImmediate(oldBtn.gameObject);
        var src = layout.Find("Btn_Extras");
        var exit = layout.Find("Btn_Exit");
        var btnGo = Object.Instantiate(src.gameObject, layout);
        btnGo.name = "Btn_About";
        btnGo.transform.SetSiblingIndex(exit.GetSiblingIndex());
        var btn = btnGo.GetComponent<Button>();
        while (btn.onClick.GetPersistentEventCount() > 0) UnityEventTools.RemovePersistentListener(btn.onClick, 0);
        UnityEventTools.AddVoidPersistentListener(btn.onClick, about.Open);
        foreach (var t in btnGo.GetComponentsInChildren<TMP_Text>(true)) t.text = "About";

        // The other main buttons close the About window.
        foreach (Transform other in layout)
        {
            if (other == btnGo.transform) continue;
            var ob = other.GetComponent<Button>();
            if (ob == null) continue;
            for (int k = ob.onClick.GetPersistentEventCount() - 1; k >= 0; k--)
                if (ob.onClick.GetPersistentMethodName(k) == "Close" && ob.onClick.GetPersistentTarget(k) is AboutPanel)
                    UnityEventTools.RemovePersistentListener(ob.onClick, k);
            for (int k = ob.onClick.GetPersistentEventCount() - 1; k >= 0; k--)
                if (ob.onClick.GetPersistentTarget(k) == null)
                    UnityEventTools.RemovePersistentListener(ob.onClick, k);
            UnityEventTools.AddVoidPersistentListener(ob.onClick, about.Close);
            EditorUtility.SetDirty(ob);
        }
        EditorUtility.SetDirty(btn);
    }

    static void AddRowText(RectTransform row, string name, string text, TMP_FontAsset font, float size, Color color, float x, float width)
    {
        var rt = NewUI(name, row);
        rt.anchorMin = new Vector2(0f, 0f); rt.anchorMax = new Vector2(0f, 1f);
        rt.pivot = new Vector2(0f, 0.5f);
        rt.sizeDelta = new Vector2(width, 0f);
        rt.anchoredPosition = new Vector2(x, 0f);
        var tmp = rt.gameObject.AddComponent<TextMeshProUGUI>();
        tmp.font = font;
        tmp.text = text;
        tmp.fontSize = size;
        tmp.color = color;
        tmp.alignment = TextAlignmentOptions.MidlineLeft;
        tmp.textWrappingMode = TextWrappingModes.NoWrap;
        tmp.raycastTarget = false;
    }

    // =====================================================================================
    // Camera, fog, post FX
    // =====================================================================================
    static void SetupCameraAndAtmosphere(Transform fx)
    {
        var cam = Camera.main;
        if (cam != null)
        {
            Undo.RecordObject(cam, "Horror camera");
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.035f, 0.004f, 0.004f, 1f);
            cam.farClipPlane = Mathf.Max(cam.farClipPlane, 200f);
            var data = cam.GetComponent<UniversalAdditionalCameraData>();
            if (data != null) { data.renderPostProcessing = true; EditorUtility.SetDirty(data); }
            EditorUtility.SetDirty(cam);
        }

        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Exponential;
        RenderSettings.fogDensity = 0.014f;
        RenderSettings.fogColor = new Color(0.09f, 0.012f, 0.012f);
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.24f, 0.11f, 0.1f);

        string profilePath = GenDir + "/MenuHorrorPost.asset";
        AssetDatabase.DeleteAsset(profilePath);
        var profile = ScriptableObject.CreateInstance<VolumeProfile>();
        AssetDatabase.CreateAsset(profile, profilePath);

        var bloom = profile.Add<Bloom>(true);
        bloom.intensity.Override(1.1f);
        bloom.threshold.Override(0.85f);
        bloom.tint.Override(new Color(1f, 0.45f, 0.4f));
        var grain = profile.Add<FilmGrain>(true);
        grain.type.Override(FilmGrainLookup.Medium2);
        grain.intensity.Override(0.35f);
        var ca = profile.Add<ChromaticAberration>(true);
        ca.intensity.Override(0.22f);
        var adj = profile.Add<ColorAdjustments>(true);
        adj.contrast.Override(18f);
        adj.saturation.Override(-12f);
        adj.colorFilter.Override(new Color(1f, 0.9f, 0.88f));
        // The pipeline's default profile turns on depth of field, which blurs the world-space menu.
        var dof = profile.Add<DepthOfField>(true);
        dof.mode.Override(DepthOfFieldMode.Off);
        var vig = profile.Add<Vignette>(true);
        vig.intensity.Override(0.2f);
        foreach (var comp in profile.components) AssetDatabase.AddObjectToAsset(comp, profile);
        EditorUtility.SetDirty(profile);

        var volGo = new GameObject("HorrorPostFX");
        volGo.transform.SetParent(fx, false);
        var vol = volGo.AddComponent<Volume>();
        vol.isGlobal = true;
        vol.priority = 5f;
        vol.sharedProfile = profile;
    }

    // =====================================================================================
    // Procedural textures
    // =====================================================================================
    delegate Color PixelFn(int x, int y, int w, int h);

    static Texture2D Generate(string name, int w, int h, PixelFn fn)
    {
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        var px = new Color[w * h];
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
                px[y * w + x] = fn(x, y, w, h);
        tex.SetPixels(px);
        tex.Apply();
        string path = TexDir + "/" + name + ".png";
        File.WriteAllBytes(path, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
        return null;
    }

    static Sprite MakeSprite(string name, int w, int h, PixelFn fn, Vector4 border, TextureWrapMode wrap)
    {
        Generate(name, w, h, fn);
        string path = TexDir + "/" + name + ".png";
        var imp = (TextureImporter)AssetImporter.GetAtPath(path);
        imp.textureType = TextureImporterType.Sprite;
        imp.spriteImportMode = SpriteImportMode.Single;
        imp.alphaIsTransparency = true;
        imp.mipmapEnabled = false;
        imp.wrapMode = wrap;
        imp.spriteBorder = border;
        var settings = new TextureImporterSettings();
        imp.ReadTextureSettings(settings);
        settings.spriteMeshType = SpriteMeshType.FullRect;
        imp.SetTextureSettings(settings);
        imp.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    static Texture2D MakeTexture(string name, int w, int h, PixelFn fn)
    {
        Generate(name, w, h, fn);
        string path = TexDir + "/" + name + ".png";
        var imp = (TextureImporter)AssetImporter.GetAtPath(path);
        imp.textureType = TextureImporterType.Default;
        imp.alphaIsTransparency = true;
        imp.wrapMode = TextureWrapMode.Clamp;
        imp.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    static float Smooth(float a, float b, float v) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(a, b, v));

    static Color VignettePixel(int x, int y, int w, int h)
    {
        float dx = (x + 0.5f) / w * 2f - 1f;
        float dy = (y + 0.5f) / h * 2f - 1f;
        float r = Mathf.Sqrt(dx * dx + dy * dy);
        float n = Mathf.PerlinNoise(x * 0.018f, y * 0.018f);
        float a = Smooth(0.62f, 1.38f, r + (n - 0.5f) * 0.25f);
        return new Color(1, 1, 1, a);
    }

    static float SmoothMin(float a, float b, float k)
    {
        float hh = Mathf.Clamp01(0.5f + 0.5f * (b - a) / k);
        return Mathf.Lerp(b, a, hh) - k * hh * (1f - hh);
    }

    static Color DripPixel(int x, int y, int w, int h)
    {
        const float cx = 32f, bulbY = 30f, bulbR = 25f;
        float hw = 12.5f;
        float dStem = y >= bulbY ? Mathf.Abs(x + 0.5f - cx) - hw : 999f;
        float dBulb = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(cx, bulbY)) - bulbR;
        float d = SmoothMin(dStem, dBulb, 10f);
        float a = Mathf.Clamp01(0.5f - d);
        // Wet highlight on the left of the stem and on the bulb.
        float shade = 0.72f - 0.18f * Mathf.Clamp01((x - cx) / hw);
        float stemHi = Mathf.Exp(-Mathf.Pow((x + 0.5f - (cx - hw * 0.45f)) / 2.2f, 2f));
        float bulbHi = Mathf.Exp(-Vector2.SqrMagnitude(new Vector2(x - 23f, y - 38f)) / 30f);
        float v = Mathf.Clamp01(shade + 0.35f * Mathf.Max(stemHi * (y > bulbY ? 1f : 0f), bulbHi));
        return new Color(v, v, v, a);
    }

    static PixelFn EdgePixel()
    {
        var rnd = new System.Random(5);
        int drips = 7;
        var cx = new float[drips]; var wd = new float[drips]; var len = new float[drips];
        for (int i = 0; i < drips; i++)
        {
            cx[i] = (i + (float)rnd.NextDouble() * 0.6f) * 512f / drips;
            wd[i] = 5f + (float)rnd.NextDouble() * 8f;
            len[i] = 35f + (float)rnd.NextDouble() * 75f;
        }
        return (x, y, w, h) =>
        {
            float yTop = h - 1 - y + 0.5f;
            float fx = x + 0.5f;
            float t = fx / w * Mathf.PI * 2f;
            float baseLen = 20f + 6f * Mathf.Sin(t * 2f + 1.3f) + 4f * Mathf.Sin(t * 5f + 0.4f) + 2.5f * Mathf.Sin(t * 11f + 2.1f);
            float L = baseLen;
            float bulb = 0f;
            for (int i = 0; i < drips; i++)
            {
                float dx = Mathf.Abs(fx - cx[i]);
                dx = Mathf.Min(dx, w - dx); // seamless wrap
                float bump = Mathf.Sqrt(Mathf.Max(0f, 1f - (dx / wd[i]) * (dx / wd[i])));
                L = Mathf.Max(L, baseLen + len[i] * Mathf.Pow(bump, 0.35f) * (bump > 0 ? 1f : 0f));
                float by = baseLen + len[i] - wd[i] * 0.2f;
                float db = Mathf.Sqrt(dx * dx + (yTop - by) * (yTop - by)) - wd[i] * 1.2f;
                bulb = Mathf.Max(bulb, Mathf.Clamp01(0.5f - db));
            }
            float a = Mathf.Max(Mathf.Clamp01(L - yTop + 0.5f), bulb);
            float v = Mathf.Lerp(0.95f, 0.7f, Mathf.Clamp01(yTop / 120f));
            return new Color(v, v, v, a);
        };
    }

    static PixelFn SplatPixel(int seed)
    {
        var rnd = new System.Random(seed);
        float R() => (float)rnd.NextDouble();
        var blobs = Enumerable.Range(0, 9).Select(_ => new Vector3(256 + (R() - 0.5f) * 110, 256 + (R() - 0.5f) * 110, 38 + R() * 62)).ToArray();
        var spikes = Enumerable.Range(0, 26).Select(_ =>
        {
            float ang = R() * Mathf.PI * 2f;
            float l = 120 + R() * 115;
            return new Vector4(ang, l, 5 + R() * 11, R());
        }).ToArray();
        var drops = Enumerable.Range(0, 70).Select(_ =>
        {
            float ang = R() * Mathf.PI * 2f;
            float dist = 110 + R() * 135;
            return new Vector3(256 + Mathf.Cos(ang) * dist, 256 + Mathf.Sin(ang) * dist, 1.5f + R() * R() * 9f);
        }).ToArray();

        return (x, y, w, h) =>
        {
            var p = new Vector2(x + 0.5f, y + 0.5f);
            float n = Mathf.PerlinNoise(x * 0.035f + seed, y * 0.035f) - 0.5f;
            float d = 999f;
            foreach (var b in blobs) d = SmoothMin(d, Vector2.Distance(p, new Vector2(b.x, b.y)) - b.z, 20f);
            d += n * 22f;
            foreach (var s in spikes)
            {
                var dir = new Vector2(Mathf.Cos(s.x), Mathf.Sin(s.x));
                var a0 = new Vector2(256, 256) + dir * 50f;
                var a1 = new Vector2(256, 256) + dir * s.y;
                var pa = p - a0; var ba = a1 - a0;
                float hh = Mathf.Clamp01(Vector2.Dot(pa, ba) / Vector2.Dot(ba, ba));
                float rr = Mathf.Lerp(s.z, s.z * 0.15f, hh);
                float ds = (pa - ba * hh).magnitude - rr;
                // a droplet at the end of some spikes
                if (s.w > 0.45f) ds = Mathf.Min(ds, Vector2.Distance(p, a1 + dir * s.z * 0.8f) - s.z * 0.75f);
                d = SmoothMin(d, ds, 6f);
            }
            foreach (var dr in drops) d = Mathf.Min(d, Vector2.Distance(p, new Vector2(dr.x, dr.y)) - dr.z);
            float alpha = Mathf.Clamp01(0.5f - d);
            float v = 0.75f + 0.25f * (Mathf.PerlinNoise(x * 0.05f, y * 0.05f + seed));
            return new Color(v, v, v, alpha);
        };
    }

    static Color SoftDotPixel(int x, int y, int w, int h)
    {
        float dx = (x + 0.5f) / w * 2f - 1f;
        float dy = (y + 0.5f) / h * 2f - 1f;
        float r = Mathf.Clamp01(Mathf.Sqrt(dx * dx + dy * dy));
        float a = Mathf.Pow(1f - r, 2f);
        return new Color(1, 1, 1, a);
    }

    // =====================================================================================
    // UI helpers
    // =====================================================================================
    static RectTransform NewUI(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        go.layer = LayerMask.NameToLayer("UI");
        return (RectTransform)go.transform;
    }

    static void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }
}
