using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.UI;

/// <summary>
/// Sets up the out-of-ammo features in the open level: the ammo box prefab,
/// boxes placed around the map, zombie drops, the melee bash and the HUD warning.
/// Safe to run again; it replaces what it built before.
/// </summary>
public static class AmmoSystemBuilder
{
    private const string Folder = "Assets/Prefabs/Ammo";
    private const string PrefabPath = Folder + "/AmmoBox.prefab";
    private const int PlacedBoxes = 6;

    [MenuItem("Tools/Zombie Game/Build Ammo System In Open Level")]
    public static void BuildInOpenScene()
    {
        AmmoPickup prefab = EnsurePrefab();
        GameObject player = GameObject.FindWithTag("Player");
        if (player == null)
        {
            Debug.LogError("No object tagged Player in the open scene.");
            return;
        }

        if (player.GetComponent<MeleeAttack>() == null)
        {
            Undo.AddComponent<MeleeAttack>(player);
        }

        GameObject system = GameObject.Find("AmmoSystem");
        if (system == null)
        {
            system = new GameObject("AmmoSystem");
            Undo.RegisterCreatedObjectUndo(system, "Ammo System");
        }

        AmmoDropper dropper = system.GetComponent<AmmoDropper>();
        if (dropper == null)
        {
            dropper = system.AddComponent<AmmoDropper>();
        }

        SerializedObject so = new SerializedObject(dropper);
        so.FindProperty("ammoBoxPrefab").objectReferenceValue = prefab;
        so.ApplyModifiedPropertiesWithoutUndo();

        PlaceBoxes(system.transform, prefab, player.transform.position);
        BuildHud();
        EditorSceneManager.MarkSceneDirty(player.scene);
        Debug.Log("Ammo system built in " + player.scene.name);
    }

    private static void PlaceBoxes(Transform parent, AmmoPickup prefab, Vector3 origin)
    {
        Transform holder = parent.Find("PlacedAmmoBoxes");
        if (holder != null)
        {
            Object.DestroyImmediate(holder.gameObject);
        }

        holder = new GameObject("PlacedAmmoBoxes").transform;
        holder.SetParent(parent, false);

        // Fixed seed so the layout is the same every time the builder runs.
        System.Random random = new System.Random(1234);
        List<Vector3> spots = new List<Vector3>();
        float[] rings = { 6f, 14f, 20f, 26f, 32f, 40f };
        int attempts = 0;
        while (spots.Count < PlacedBoxes && attempts < 400)
        {
            attempts++;
            float ring = rings[Mathf.Min(spots.Count, rings.Length - 1)];
            float angle = (float)(random.NextDouble() * Mathf.PI * 2.0);
            float distance = ring * (0.8f + (float)random.NextDouble() * 0.4f);
            Vector3 guess = origin + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * distance;
            if (!NavMesh.SamplePosition(guess, out NavMeshHit hit, 4f, NavMesh.AllAreas))
            {
                continue;
            }

            if (Mathf.Abs(hit.position.y - origin.y) > 6f)
            {
                continue;
            }

            bool tooClose = false;
            foreach (Vector3 other in spots)
            {
                if ((other - hit.position).sqrMagnitude < 64f)
                {
                    tooClose = true;
                    break;
                }
            }

            if (!tooClose)
            {
                spots.Add(hit.position);
            }
        }

        for (int i = 0; i < spots.Count; i++)
        {
            GameObject box = (GameObject)PrefabUtility.InstantiatePrefab(prefab.gameObject, holder.gameObject.scene);
            box.transform.SetParent(holder, true);
            box.transform.position = spots[i];
            box.transform.rotation = Quaternion.Euler(0f, (float)(random.NextDouble() * 360.0), 0f);
            box.name = "AmmoBox_" + (i + 1);
        }
    }

    private static void BuildHud()
    {
        TMP_Text ammoText = null;
        foreach (TMP_Text text in Object.FindObjectsByType<TMP_Text>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (text.name == "AmmoText")
            {
                ammoText = text;
                break;
            }
        }

        if (ammoText == null)
        {
            Debug.LogError("AmmoText not found; HUD warning skipped.");
            return;
        }

        Canvas canvas = ammoText.canvas != null ? ammoText.canvas.rootCanvas : ammoText.GetComponentInParent<Canvas>();
        Graphic ammoBox = ammoText.transform.parent != null ? ammoText.transform.parent.GetComponent<Graphic>() : null;

        Transform old = canvas.transform.Find("AmmoWarning");
        if (old != null)
        {
            Object.DestroyImmediate(old.gameObject);
        }

        GameObject root = new GameObject("AmmoWarning", typeof(RectTransform));
        RectTransform rootRect = (RectTransform)root.transform;
        rootRect.SetParent(canvas.transform, false);
        rootRect.anchorMin = Vector2.zero;
        rootRect.anchorMax = Vector2.one;
        rootRect.offsetMin = Vector2.zero;
        rootRect.offsetMax = Vector2.zero;

        // Keep the death screen drawn on top of the warning.
        Transform death = canvas.transform.Find("DeathScreen");
        if (death != null)
        {
            root.transform.SetSiblingIndex(death.GetSiblingIndex());
        }

        TMP_Text center = MakeText(rootRect, "CenterText", ammoText.font, 52f, new Vector2(0f, -110f), FontStyles.Bold);
        center.characterSpacing = 6f;
        TMP_Text hint = MakeText(rootRect, "HintText", ammoText.font, 22f, new Vector2(0f, -152f), FontStyles.Normal);
        hint.color = new Color(1f, 1f, 1f, 0.85f);
        TMP_Text pickup = MakeText(rootRect, "PickupText", ammoText.font, 30f, new Vector2(0f, -70f), FontStyles.Bold);

        Sprite ringSprite = EnsureRingSprite();
        Image ringBg = MakeRing(rootRect, "ReloadRingBack", ringSprite, new Color(0f, 0f, 0f, 0.45f), false);
        Image ring = MakeRing(rootRect, "ReloadRing", ringSprite, new Color(1f, 0.85f, 0.35f, 1f), true);

        AmmoWarningUI ui = root.AddComponent<AmmoWarningUI>();
        SerializedObject so = new SerializedObject(ui);
        so.FindProperty("ammoBox").objectReferenceValue = ammoBox;
        so.FindProperty("ammoText").objectReferenceValue = ammoText;
        so.FindProperty("centerText").objectReferenceValue = center;
        so.FindProperty("hintText").objectReferenceValue = hint;
        so.FindProperty("pickupText").objectReferenceValue = pickup;
        so.FindProperty("reloadRing").objectReferenceValue = ring;
        so.FindProperty("reloadRingBackground").objectReferenceValue = ringBg;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static Image MakeRing(RectTransform parent, string name, Sprite sprite, Color color, bool filled)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image));
        RectTransform rect = (RectTransform)go.transform;
        rect.SetParent(parent, false);
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = new Vector2(56f, 56f);
        rect.anchoredPosition = Vector2.zero;

        Image image = go.GetComponent<Image>();
        image.sprite = sprite;
        image.color = color;
        image.raycastTarget = false;
        if (filled)
        {
            image.type = Image.Type.Filled;
            image.fillMethod = Image.FillMethod.Radial360;
            image.fillOrigin = (int)Image.Origin360.Top;
            image.fillClockwise = true;
            image.fillAmount = 0f;
        }

        image.enabled = false;
        return image;
    }

    private static Sprite EnsureRingSprite()
    {
        string path = Folder + "/ReloadRing.png";
        if (!System.IO.File.Exists(path))
        {
            const int size = 128;
            Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            float outer = size * 0.5f - 1f;
            float inner = outer - 9f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(size * 0.5f, size * 0.5f));
                    float a = Mathf.Clamp01(outer - d + 0.5f) * Mathf.Clamp01(d - inner + 0.5f);
                    texture.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            }

            System.IO.File.WriteAllBytes(path, texture.EncodeToPNG());
            Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(path);
        }

        TextureImporter importer = (TextureImporter)AssetImporter.GetAtPath(path);
        if (importer.textureType != TextureImporterType.Sprite || importer.spriteImportMode != SpriteImportMode.Single)
        {
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.SaveAndReimport();
        }

        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    private static TMP_Text MakeText(RectTransform parent, string name, TMP_FontAsset font, float size, Vector2 position, FontStyles style)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
        RectTransform rect = (RectTransform)go.transform;
        rect.SetParent(parent, false);
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = new Vector2(900f, size * 1.4f);
        rect.anchoredPosition = position;

        TextMeshProUGUI text = go.GetComponent<TextMeshProUGUI>();
        if (font != null)
        {
            text.font = font;
        }

        text.fontSize = size;
        text.fontStyle = style;
        text.alignment = TextAlignmentOptions.Center;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.raycastTarget = false;
        text.text = string.Empty;
        return text;
    }

    private static AmmoPickup EnsurePrefab()
    {
        if (!AssetDatabase.IsValidFolder("Assets/Prefabs"))
        {
            AssetDatabase.CreateFolder("Assets", "Prefabs");
        }

        if (!AssetDatabase.IsValidFolder(Folder))
        {
            AssetDatabase.CreateFolder("Assets/Prefabs", "Ammo");
        }

        Material crate = EnsureMaterial("AmmoCrate", new Color(0.23f, 0.27f, 0.14f), Color.black, 0.35f, 0.25f);
        Material band = EnsureMaterial("AmmoBand", new Color(0.95f, 0.75f, 0.15f), new Color(1.1f, 0.7f, 0.1f), 0.6f, 0.2f);
        Material brass = EnsureMaterial("AmmoBrass", new Color(0.85f, 0.62f, 0.25f), new Color(0.35f, 0.22f, 0.03f), 0.75f, 0.9f);

        GameObject root = new GameObject("AmmoBox");
        GameObject visual = new GameObject("Visual");
        visual.transform.SetParent(root.transform, false);
        visual.transform.localPosition = new Vector3(0f, 0.3f, 0f);

        Part(visual.transform, "Crate", PrimitiveType.Cube, new Vector3(0f, 0f, 0f), new Vector3(0.6f, 0.3f, 0.34f), crate);
        Part(visual.transform, "Lid", PrimitiveType.Cube, new Vector3(0f, 0.17f, 0f), new Vector3(0.64f, 0.05f, 0.38f), crate);
        Part(visual.transform, "BandFront", PrimitiveType.Cube, new Vector3(0f, 0.02f, -0.172f), new Vector3(0.62f, 0.07f, 0.01f), band);
        Part(visual.transform, "BandBack", PrimitiveType.Cube, new Vector3(0f, 0.02f, 0.172f), new Vector3(0.62f, 0.07f, 0.01f), band);
        Part(visual.transform, "Handle", PrimitiveType.Cube, new Vector3(0f, 0.22f, 0f), new Vector3(0.22f, 0.04f, 0.05f), band);
        for (int i = 0; i < 4; i++)
        {
            Transform round = Part(visual.transform, "Round" + i, PrimitiveType.Capsule, new Vector3(-0.15f + i * 0.1f, 0.29f, 0f), new Vector3(0.05f, 0.09f, 0.05f), brass);
            round.localRotation = Quaternion.identity;
        }

        GameObject lightGo = new GameObject("Glow");
        lightGo.transform.SetParent(visual.transform, false);
        lightGo.transform.localPosition = new Vector3(0f, 0.5f, 0f);
        Light glow = lightGo.AddComponent<Light>();
        glow.type = LightType.Point;
        glow.color = new Color(1f, 0.75f, 0.25f);
        glow.range = 2.5f;
        glow.intensity = 0.8f;
        glow.shadows = LightShadows.None;

        AmmoPickup pickup = root.AddComponent<AmmoPickup>();
        SerializedObject so = new SerializedObject(pickup);
        so.FindProperty("visual").objectReferenceValue = visual.transform;
        so.ApplyModifiedPropertiesWithoutUndo();

        GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
        Object.DestroyImmediate(root);
        return saved.GetComponent<AmmoPickup>();
    }

    private static Transform Part(Transform parent, string name, PrimitiveType type, Vector3 position, Vector3 scale, Material material)
    {
        GameObject go = GameObject.CreatePrimitive(type);
        go.name = name;
        Object.DestroyImmediate(go.GetComponent<Collider>());
        go.transform.SetParent(parent, false);
        go.transform.localPosition = position;
        go.transform.localScale = scale;
        MeshRenderer renderer = go.GetComponent<MeshRenderer>();
        renderer.sharedMaterial = material;
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
        return go.transform;
    }

    private static Material EnsureMaterial(string name, Color color, Color emission, float smoothness, float metallic)
    {
        string path = Folder + "/" + name + ".mat";
        Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            material = new Material(shader);
            AssetDatabase.CreateAsset(material, path);
        }

        material.SetColor("_BaseColor", color);
        material.SetFloat("_Smoothness", smoothness);
        material.SetFloat("_Metallic", metallic);
        if (emission.maxColorComponent > 0f)
        {
            material.EnableKeyword("_EMISSION");
            material.SetColor("_EmissionColor", emission);
            material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        }
        else
        {
            material.DisableKeyword("_EMISSION");
            material.SetColor("_EmissionColor", Color.black);
        }

        EditorUtility.SetDirty(material);
        return material;
    }
}
