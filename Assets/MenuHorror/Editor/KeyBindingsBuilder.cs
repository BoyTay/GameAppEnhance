using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace ZombieMenu
{
    /// <summary>
    /// Turns the SlimUI "Visual Template Only" key bindings page into a read-only
    /// list of this game's real controls. Safe to run again.
    /// </summary>
    public static class KeyBindingsBuilder
    {
        static readonly string[,] Movement =
        {
            { "walk forward", "W" },
            { "walk backwards", "S" },
            { "strafe left", "A" },
            { "strafe right", "D" },
            { "jump", "SPACE" },
        };

        static readonly string[,] Combat =
        {
            { "shoot", "LEFT MOUSE" },
            { "reload", "R" },
            { "scope (M82 only)", "RIGHT MOUSE" },
            { "melee bash", "V" },
        };

        static readonly string[,] Weapons =
        {
            { "G36 rifle", "1" },
            { "M4 rifle", "2" },
            { "M60 machine gun", "3" },
            { "M82 sniper", "4" },
        };

        [MenuItem("Tools/Zombie Menu/Build Key Bindings Page")]
        public static void Build()
        {
            GameObject menu = GameObject.Find("Main_Menu");
            Transform page = menu != null ? menu.transform.Find("Canv_Options/PANELS/PanelKeyBindings") : null;
            if (page == null)
            {
                Debug.LogError("PanelKeyBindings not found. Open the MainMenu scene first.");
                return;
            }

            Transform temp = page.Find("TEMP");
            if (temp != null) temp.gameObject.SetActive(false);

            FillPanel(page.Find("MovementPanel"), Movement);
            FillPanel(page.Find("CombatPanel"), Combat);
            FillPanel(page.Find("GeneralPanel"), Weapons);

            Transform movementLabel = page.Find("Movement_Btn/movementtext");
            TabLabel(page.Find("Combat_Btn"), movementLabel, "COMBAT");
            TabLabel(page.Find("General_Btn"), movementLabel, "WEAPONS");

            EditorSceneManager.MarkSceneDirty(menu.scene);
            Debug.Log("Key bindings page now lists the game's real controls.");
        }

        static void FillPanel(Transform panel, string[,] rows)
        {
            if (panel == null) return;

            List<Transform> keys = panel.Cast<Transform>()
                .Where(t => t.GetComponent<Button>() != null)
                .OrderByDescending(t => ((RectTransform)t).anchoredPosition.y)
                .ToList();
            List<Transform> labels = panel.Cast<Transform>()
                .Where(t => t.GetComponent<Button>() == null && t.GetComponent<TMP_Text>() != null)
                .OrderByDescending(t => ((RectTransform)t).anchoredPosition.y)
                .ToList();

            int count = rows.GetLength(0);
            AddRows(panel, keys, count, -50.5f);
            AddRows(panel, labels, count, -50.5f);

            for (int i = 0; i < keys.Count; i++)
            {
                // Rows the game has no use for are hidden (they belong to the menu prefab, so they can't be deleted).
                keys[i].gameObject.SetActive(i < count);
                if (i >= count)
                {
                    continue;
                }

                Button button = keys[i].GetComponent<Button>();
                // The page only shows the controls; clicking a key must not open the "press a key" popup.
                for (int n = button.onClick.GetPersistentEventCount() - 1; n >= 0; n--)
                {
                    UnityEventTools.RemovePersistentListener(button.onClick, n);
                }

                TMP_Text keyText = keys[i].GetComponentInChildren<TMP_Text>(true);
                if (keyText != null)
                {
                    keyText.text = rows[i, 1];
                    EditorUtility.SetDirty(keyText);
                }

                EditorUtility.SetDirty(button);
            }

            for (int i = 0; i < labels.Count; i++)
            {
                labels[i].gameObject.SetActive(i < count);
                if (i >= count)
                {
                    continue;
                }

                TMP_Text label = labels[i].GetComponent<TMP_Text>();
                label.text = rows[i, 0];
                EditorUtility.SetDirty(label);
            }
        }

        static void AddRows(Transform panel, List<Transform> rows, int wanted, float step)
        {
            while (rows.Count > 0 && rows.Count < wanted)
            {
                Transform last = rows[rows.Count - 1];
                Transform copy = Object.Instantiate(last.gameObject, panel).transform;
                copy.name = last.name;
                RectTransform rt = (RectTransform)copy;
                rt.anchoredPosition = ((RectTransform)last).anchoredPosition + new Vector2(0f, step);
                rt.SetSiblingIndex(last.GetSiblingIndex() + 1);
                rows.Add(copy);
            }
        }

        static void TabLabel(Transform tab, Transform template, string text)
        {
            if (tab == null || template == null) return;
            Transform existing = tab.Find("tabtext");
            if (existing != null) Object.DestroyImmediate(existing.gameObject);
            Transform label = Object.Instantiate(template.gameObject, tab).transform;
            label.name = "tabtext";
            label.GetComponent<TMP_Text>().text = text;
        }
    }
}
