using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace ZombieMenu
{
    /// <summary>
    /// Restyles the level's game-over screen (the DeathScreen object GameManager shows)
    /// in the same blood style as the main menu. Keeps the existing buttons and their
    /// Replay / ReturnToMainMenu listeners. Safe to run again.
    /// </summary>
    public static class DeathScreenBuilder
    {
        const string Root = "Assets/MenuHorror/";

        [MenuItem("Tools/Zombie Game/Build Death Screen In Open Level")]
        public static void Build()
        {
            RectTransform screen = null;
            foreach (RectTransform rt in Object.FindObjectsByType<RectTransform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (rt.name == "DeathScreen") { screen = rt; break; }
            }

            if (screen == null)
            {
                Debug.LogError("DeathScreen not found in the open scene.");
                return;
            }

            TMP_FontAsset titleFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(Root + "Generated/Nosifer SDF.asset");
            Material titleMat = AssetDatabase.LoadAssetAtPath<Material>(Root + "Generated/Nosifer Blood.mat");
            TMP_FontAsset bodyFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(Root + "Generated/BeVietnamPro SDF.asset");
            Sprite vignette = LoadSprite("Vignette");
            Sprite drip = LoadSprite("BloodDrip");
            Sprite edge = LoadSprite("BloodEdge");
            Sprite splat1 = LoadSprite("BloodSplat1");
            Sprite splat2 = LoadSprite("BloodSplat2");
            Sprite splat3 = LoadSprite("BloodSplat3");
            AudioClip stinger = AssetDatabase.LoadAssetAtPath<AudioClip>(Root + "Audio/zombie-12.wav");

            // Remove what an earlier run built.
            for (int i = screen.childCount - 1; i >= 0; i--)
            {
                Transform c = screen.GetChild(i);
                if (c.name.StartsWith("FX_")) Object.DestroyImmediate(c.gameObject);
            }

            // Full screen, dark.
            screen.anchorMin = Vector2.zero;
            screen.anchorMax = Vector2.one;
            screen.pivot = new Vector2(0.5f, 0.5f);
            screen.offsetMin = Vector2.zero;
            screen.offsetMax = Vector2.zero;
            screen.SetAsLastSibling();
            Image bg = screen.GetComponent<Image>();
            bg.sprite = null;
            bg.color = new Color(0.03f, 0f, 0f, 0.86f);
            bg.raycastTarget = true;
            if (screen.GetComponent<CanvasGroup>() == null) screen.gameObject.AddComponent<CanvasGroup>();

            int order = 0;
            Image vig = MakeImage(screen, "FX_Vignette", vignette, new Color(0.35f, 0f, 0f, 1f));
            Stretch(vig.rectTransform);
            vig.transform.SetSiblingIndex(order++);

            Image splatA = MakeImage(screen, "FX_SplatTitle", splat1, new Color(0.38f, 0.02f, 0.02f, 0.75f));
            Place(splatA.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(-20f, 150f), new Vector2(1150f, 520f));
            splatA.transform.SetSiblingIndex(order++);
            Image splatB = MakeImage(screen, "FX_SplatCorner", splat2, new Color(0.45f, 0.02f, 0.02f, 0.8f));
            Place(splatB.rectTransform, new Vector2(1f, 0f), new Vector2(-150f, 130f), new Vector2(460f, 460f));
            splatB.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -30f);
            splatB.transform.SetSiblingIndex(order++);
            Image splatC = MakeImage(screen, "FX_SplatLeft", splat3, new Color(0.4f, 0.02f, 0.02f, 0.6f));
            Place(splatC.rectTransform, new Vector2(0f, 0.3f), new Vector2(110f, 0f), new Vector2(330f, 330f));
            splatC.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 65f);
            splatC.transform.SetSiblingIndex(order++);

            RectTransform drips = NewUI("FX_Drips", screen);
            Stretch(drips);
            drips.SetSiblingIndex(order++);
            for (int i = 0; i < 10; i++)
            {
                Image d = MakeImage(drips, "Drip" + i, drip, new Color(0.5f, 0.02f, 0.02f, 0.95f));
                d.type = Image.Type.Sliced;
                BloodDrip bd = d.gameObject.AddComponent<BloodDrip>();
                bd.lengthRange = new Vector2(80f, 420f);
                bd.speedRange = new Vector2(25f, 80f);
                bd.respawnDelay = new Vector2(0.1f, 3f);
            }

            Image edgeImg = MakeImage(screen, "FX_BloodEdgeTop", edge, new Color(0.45f, 0.02f, 0.02f, 1f));
            RectTransform edgeRt = edgeImg.rectTransform;
            edgeRt.anchorMin = new Vector2(0f, 1f);
            edgeRt.anchorMax = new Vector2(1f, 1f);
            edgeRt.pivot = new Vector2(0.5f, 1f);
            edgeRt.sizeDelta = new Vector2(0f, 80f);
            edgeRt.anchoredPosition = Vector2.zero;
            edgeImg.type = Image.Type.Tiled;
            edgeImg.pixelsPerUnitMultiplier = 128f / 80f;
            edgeImg.transform.SetSiblingIndex(order++);

            // Title: reuse the old "YOU DIE" text.
            TMP_Text title = null;
            TMP_Text oldHigh = null;
            Button replay = null, menu = null;
            foreach (Transform c in screen)
            {
                if (c.name == "Text (TMP)" || c.name == "Title") title = c.GetComponent<TMP_Text>();
                if (c.name == "HighScore") oldHigh = c.GetComponent<TMP_Text>();
                if (c.name == "ReplayBtn") replay = c.GetComponent<Button>();
                if (c.name == "MenuBtn") menu = c.GetComponent<Button>();
            }

            if (title == null) title = MakeText(screen, "Title", titleFont, 120f);
            title.name = "Title";
            title.text = "YOU DIED";
            title.font = titleFont;
            if (titleMat != null) title.fontSharedMaterial = titleMat;
            title.enableAutoSizing = false;
            title.fontSize = 132f;
            title.alignment = TextAlignmentOptions.Center;
            title.textWrappingMode = TextWrappingModes.NoWrap;
            title.color = new Color(0.75f, 0.04f, 0.03f, 1f);
            title.characterSpacing = 4f;
            Place(title.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 150f), new Vector2(1400f, 220f));
            TitleHorrorFX tfx = title.GetComponent<TitleHorrorFX>();
            if (tfx == null) tfx = title.gameObject.AddComponent<TitleHorrorFX>();
            tfx.bloodColor = new Color(0.78f, 0.04f, 0.03f, 1f);
            tfx.glowColor = new Color(1f, 0.22f, 0.12f, 1f);

            TMP_Text score = MakeText(screen, "FX_Score", bodyFont, 44f);
            score.color = new Color(0.95f, 0.9f, 0.86f, 1f);
            score.characterSpacing = 8f;
            Place(score.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, -5f), new Vector2(900f, 64f));
            TMP_Text best = MakeText(screen, "FX_Best", bodyFont, 24f);
            best.characterSpacing = 10f;
            Place(best.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, -55f), new Vector2(900f, 36f));

            // GameManager still writes the old high-score text; the new lines replace it on screen.
            if (oldHigh != null) oldHigh.gameObject.SetActive(false);

            RectTransform[] buttons = new RectTransform[2];
            buttons[0] = StyleButton(replay, "PLAY AGAIN", new Vector2(-190f, -175f), bodyFont, splat2);
            buttons[1] = StyleButton(menu, "MAIN MENU", new Vector2(190f, -175f), bodyFont, splat3);

            Image flash = MakeImage(screen, "FX_RedFlash", null, new Color(0.7f, 0f, 0f, 0f));
            Stretch(flash.rectTransform);
            flash.transform.SetAsLastSibling();

            AudioSource audio = screen.GetComponent<AudioSource>();
            if (audio == null) audio = screen.gameObject.AddComponent<AudioSource>();
            audio.playOnAwake = false;
            audio.spatialBlend = 0f;

            DeathScreenFX fx = screen.GetComponent<DeathScreenFX>();
            if (fx == null) fx = screen.gameObject.AddComponent<DeathScreenFX>();
            fx.title = title.rectTransform;
            fx.scoreText = score;
            fx.bestText = best;
            fx.buttons = buttons;
            fx.redFlash = flash;
            fx.stinger = stinger;

            screen.gameObject.SetActive(false);
            EditorUtility.SetDirty(screen.gameObject);
            EditorSceneManager.MarkSceneDirty(screen.gameObject.scene);
            Debug.Log("Death screen built in " + screen.gameObject.scene.name);
        }

        internal static RectTransform StyleButton(Button button, string label, Vector2 pos, TMP_FontAsset font, Sprite splat)
        {
            if (button == null) return null;
            RectTransform rt = (RectTransform)button.transform;
            Place(rt, new Vector2(0.5f, 0.5f), pos, new Vector2(300f, 72f));

            Image img = button.GetComponent<Image>();
            img.sprite = null;
            img.color = new Color(0.08f, 0.01f, 0.01f, 0.85f);
            Outline outline = button.GetComponent<Outline>();
            if (outline == null) outline = button.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(0.6f, 0.05f, 0.04f, 0.9f);
            outline.effectDistance = new Vector2(2f, -2f);

            ColorBlock colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1f, 0.75f, 0.75f, 1f);
            colors.pressedColor = new Color(0.7f, 0.3f, 0.3f, 1f);
            colors.selectedColor = Color.white;
            button.colors = colors;

            TMP_Text text = button.GetComponentInChildren<TMP_Text>(true);
            if (text != null)
            {
                text.text = label;
                text.font = font;
                text.fontSize = 28f;
                text.fontStyle = FontStyles.Normal;
                text.characterSpacing = 6f;
                text.alignment = TextAlignmentOptions.Center;
                text.color = new Color(0.93f, 0.89f, 0.84f, 1f);
            }

            Transform old = rt.Find("BloodSplat");
            if (old != null) Object.DestroyImmediate(old.gameObject);
            Image splatImg = MakeImage(rt, "BloodSplat", splat, new Color(0.55f, 0.02f, 0.02f, 0f));
            splatImg.rectTransform.anchorMin = Vector2.zero;
            splatImg.rectTransform.anchorMax = Vector2.one;
            splatImg.rectTransform.offsetMin = new Vector2(-40f, -30f);
            splatImg.rectTransform.offsetMax = new Vector2(40f, 30f);
            splatImg.transform.SetAsFirstSibling();

            BloodHoverFX hover = button.GetComponent<BloodHoverFX>();
            if (hover == null) hover = button.gameObject.AddComponent<BloodHoverFX>();
            hover.label = text;
            hover.splat = splatImg;
            hover.hoverScale = 1.07f;

            if (button.GetComponent<CanvasGroup>() == null) button.gameObject.AddComponent<CanvasGroup>();
            return rt;
        }

        internal static Sprite LoadSprite(string name)
        {
            return AssetDatabase.LoadAssetAtPath<Sprite>(Root + "Textures/" + name + ".png");
        }

        internal static RectTransform NewUI(string name, Transform parent)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.layer = LayerMask.NameToLayer("UI");
            RectTransform rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            return rt;
        }

        internal static Image MakeImage(Transform parent, string name, Sprite sprite, Color color)
        {
            RectTransform rt = NewUI(name, parent);
            Image img = rt.gameObject.AddComponent<Image>();
            img.sprite = sprite;
            img.color = color;
            img.raycastTarget = false;
            return img;
        }

        internal static TMP_Text MakeText(Transform parent, string name, TMP_FontAsset font, float size)
        {
            RectTransform rt = NewUI(name, parent);
            TextMeshProUGUI t = rt.gameObject.AddComponent<TextMeshProUGUI>();
            if (font != null) t.font = font;
            t.fontSize = size;
            t.alignment = TextAlignmentOptions.Center;
            t.textWrappingMode = TextWrappingModes.NoWrap;
            t.raycastTarget = false;
            t.richText = true;
            return t;
        }

        internal static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        internal static void Place(RectTransform rt, Vector2 anchor, Vector2 pos, Vector2 size)
        {
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
        }
    }
}
