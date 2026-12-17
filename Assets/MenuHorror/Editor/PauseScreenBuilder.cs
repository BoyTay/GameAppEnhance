using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace ZombieMenu
{
    /// <summary>
    /// Builds the ESC pause screen in the open level, in the same blood style as the
    /// main menu and the game-over screen. It sits next to the DeathScreen under the
    /// same canvas. Safe to run again: it replaces what an earlier run built.
    /// </summary>
    public static class PauseScreenBuilder
    {
        const string Root = "Assets/MenuHorror/";

        [MenuItem("Tools/Zombie Game/Build Pause Screen In Open Level")]
        public static void Build()
        {
            RectTransform death = null;
            foreach (RectTransform rt in Object.FindObjectsByType<RectTransform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (rt.name == "DeathScreen") { death = rt; break; }
            }

            if (death == null)
            {
                Debug.LogError("DeathScreen not found in the open scene, so there is no canvas to put the pause screen in.");
                return;
            }

            Transform canvas = death.parent;
            Transform old = canvas.Find("PauseMenu");
            if (old != null) Object.DestroyImmediate(old.gameObject);

            TMP_FontAsset titleFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(Root + "Generated/Nosifer SDF.asset");
            Material titleMat = AssetDatabase.LoadAssetAtPath<Material>(Root + "Generated/Nosifer Blood.mat");
            TMP_FontAsset bodyFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(Root + "Generated/BeVietnamPro SDF.asset");
            Sprite vignette = DeathScreenBuilder.LoadSprite("Vignette");
            Sprite drip = DeathScreenBuilder.LoadSprite("BloodDrip");
            Sprite edge = DeathScreenBuilder.LoadSprite("BloodEdge");
            Sprite splat1 = DeathScreenBuilder.LoadSprite("BloodSplat1");
            Sprite splat2 = DeathScreenBuilder.LoadSprite("BloodSplat2");
            Sprite splat3 = DeathScreenBuilder.LoadSprite("BloodSplat3");

            // Always-active holder so PauseMenu keeps running while the panel is hidden.
            RectTransform holder = DeathScreenBuilder.NewUI("PauseMenu", canvas);
            DeathScreenBuilder.Stretch(holder);
            holder.SetAsLastSibling(); // above the HUD and crosshair

            RectTransform screen = DeathScreenBuilder.NewUI("PauseScreen", holder);
            DeathScreenBuilder.Stretch(screen);
            Image bg = screen.gameObject.AddComponent<Image>();
            bg.color = new Color(0.03f, 0f, 0f, 0.82f);
            bg.raycastTarget = true; // blocks clicks reaching anything behind
            CanvasGroup group = screen.gameObject.AddComponent<CanvasGroup>();

            int order = 0;
            Image vig = DeathScreenBuilder.MakeImage(screen, "FX_Vignette", vignette, new Color(0.35f, 0f, 0f, 1f));
            DeathScreenBuilder.Stretch(vig.rectTransform);
            vig.transform.SetSiblingIndex(order++);

            Image splatA = DeathScreenBuilder.MakeImage(screen, "FX_SplatTitle", splat1, new Color(0.38f, 0.02f, 0.02f, 0.7f));
            DeathScreenBuilder.Place(splatA.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(-10f, 250f), new Vector2(1000f, 450f));
            splatA.transform.SetSiblingIndex(order++);
            Image splatB = DeathScreenBuilder.MakeImage(screen, "FX_SplatCorner", splat2, new Color(0.45f, 0.02f, 0.02f, 0.75f));
            DeathScreenBuilder.Place(splatB.rectTransform, new Vector2(1f, 0f), new Vector2(-150f, 130f), new Vector2(460f, 460f));
            splatB.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -30f);
            splatB.transform.SetSiblingIndex(order++);
            Image splatC = DeathScreenBuilder.MakeImage(screen, "FX_SplatLeft", splat3, new Color(0.4f, 0.02f, 0.02f, 0.55f));
            DeathScreenBuilder.Place(splatC.rectTransform, new Vector2(0f, 0.3f), new Vector2(110f, 0f), new Vector2(330f, 330f));
            splatC.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 65f);
            splatC.transform.SetSiblingIndex(order++);

            RectTransform drips = DeathScreenBuilder.NewUI("FX_Drips", screen);
            DeathScreenBuilder.Stretch(drips);
            drips.SetSiblingIndex(order++);
            for (int i = 0; i < 8; i++)
            {
                Image d = DeathScreenBuilder.MakeImage(drips, "Drip" + i, drip, new Color(0.5f, 0.02f, 0.02f, 0.95f));
                d.type = Image.Type.Sliced;
                BloodDrip bd = d.gameObject.AddComponent<BloodDrip>();
                bd.lengthRange = new Vector2(80f, 360f);
                bd.speedRange = new Vector2(20f, 70f);
                bd.respawnDelay = new Vector2(0.1f, 3f);
            }

            Image edgeImg = DeathScreenBuilder.MakeImage(screen, "FX_BloodEdgeTop", edge, new Color(0.45f, 0.02f, 0.02f, 1f));
            RectTransform edgeRt = edgeImg.rectTransform;
            edgeRt.anchorMin = new Vector2(0f, 1f);
            edgeRt.anchorMax = new Vector2(1f, 1f);
            edgeRt.pivot = new Vector2(0.5f, 1f);
            edgeRt.sizeDelta = new Vector2(0f, 80f);
            edgeRt.anchoredPosition = Vector2.zero;
            edgeImg.type = Image.Type.Tiled;
            edgeImg.pixelsPerUnitMultiplier = 128f / 80f;
            edgeImg.transform.SetSiblingIndex(order++);

            TMP_Text title = DeathScreenBuilder.MakeText(screen, "Title", titleFont, 120f);
            title.text = "PAUSED";
            if (titleMat != null) title.fontSharedMaterial = titleMat;
            title.fontSize = 120f;
            title.characterSpacing = 4f;
            title.color = new Color(0.75f, 0.04f, 0.03f, 1f);
            DeathScreenBuilder.Place(title.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 250f), new Vector2(1400f, 200f));
            TitleHorrorFX tfx = title.gameObject.AddComponent<TitleHorrorFX>();
            tfx.bloodColor = new Color(0.78f, 0.04f, 0.03f, 1f);
            tfx.glowColor = new Color(1f, 0.22f, 0.12f, 1f);

            TMP_Text hint = DeathScreenBuilder.MakeText(screen, "Hint", bodyFont, 22f);
            hint.text = "PRESS ESC TO CONTINUE";
            hint.characterSpacing = 10f;
            hint.color = new Color(0.75f, 0.68f, 0.64f, 0.85f);
            DeathScreenBuilder.Place(hint.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 135f), new Vector2(900f, 36f));

            Button resume = MakeButton(screen, "ResumeBtn", "RESUME", new Vector2(0f, 50f), bodyFont, splat2);
            Button restart = MakeButton(screen, "RestartBtn", "RESTART", new Vector2(0f, -45f), bodyFont, splat3);
            Button menu = MakeButton(screen, "MenuBtn", "MAIN MENU", new Vector2(0f, -140f), bodyFont, splat2);
            Button quit = MakeButton(screen, "QuitBtn", "QUIT GAME", new Vector2(0f, -235f), bodyFont, splat3);

            PauseMenu pause = holder.gameObject.AddComponent<PauseMenu>();
            SerializedObject so = new SerializedObject(pause);
            so.FindProperty("panel").objectReferenceValue = screen.gameObject;
            so.FindProperty("panelGroup").objectReferenceValue = group;
            so.FindProperty("resumeButton").objectReferenceValue = resume;
            so.FindProperty("restartButton").objectReferenceValue = restart;
            so.FindProperty("menuButton").objectReferenceValue = menu;
            so.FindProperty("quitButton").objectReferenceValue = quit;
            so.ApplyModifiedPropertiesWithoutUndo();

            screen.gameObject.SetActive(false);
            EditorUtility.SetDirty(holder.gameObject);
            EditorSceneManager.MarkSceneDirty(holder.gameObject.scene);
            Debug.Log("Pause screen built in " + holder.gameObject.scene.name);
        }

        static Button MakeButton(Transform parent, string name, string label, Vector2 pos, TMP_FontAsset font, Sprite splat)
        {
            RectTransform rt = DeathScreenBuilder.NewUI(name, parent);
            Image img = rt.gameObject.AddComponent<Image>();
            img.color = Color.white;
            Button button = rt.gameObject.AddComponent<Button>();
            button.targetGraphic = img;

            TMP_Text text = DeathScreenBuilder.MakeText(rt, "Text", font, 28f);
            DeathScreenBuilder.Stretch(text.rectTransform);

            DeathScreenBuilder.StyleButton(button, label, pos, font, splat);
            return button;
        }
    }
}
