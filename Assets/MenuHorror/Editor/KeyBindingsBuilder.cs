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
            { "walk forward", "W", "Move", "up" },
            { "walk backwards", "S", "Move", "down" },
            { "strafe left", "A", "Move", "left" },
            { "strafe right", "D", "Move", "right" },
            { "jump", "SPACE", "Jump", "" },
        };

        static readonly string[,] Combat =
        {
            { "shoot", "LEFT MOUSE", "Attack", "" },
            { "reload", "R", "Reload", "" },
            { "scope (M82 only)", "RIGHT MOUSE", "Scope", "" },
            { "melee bash", "V", "Melee", "" },
        };

        static readonly string[,] Weapons =
        {
            { "G36 rifle", "1", "Weapon1", "" },
            { "M4 rifle", "2", "Weapon2", "" },
            { "M60 machine gun", "3", "Weapon3", "" },
            { "M82 sniper", "4", "Weapon4", "" },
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
            if (temp != null)
            {
                // The old "Visual Template Only" note becomes a hint.
                temp.gameObject.SetActive(true);
                TMP_Text hint = temp.GetComponent<TMP_Text>();
                hint.text = "click a key, then press the new one (Esc cancels)";
                hint.fontSize = 220f;
                EditorUtility.SetDirty(hint);
            }

            FillPanel(page.Find("MovementPanel"), Movement);
            FillPanel(page.Find("CombatPanel"), Combat);
            FillPanel(page.Find("GeneralPanel"), Weapons);

            Transform movementLabel = page.Find("Movement_Btn/movementtext");
            TabLabel(page.Find("Combat_Btn"), movementLabel, "COMBAT");
            TabLabel(page.Find("General_Btn"), movementLabel, "WEAPONS");

            BuildResetButton(page);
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

                // Clicking the key now rebinds it for real.
                KeyRebindButton rebind = keys[i].GetComponent<KeyRebindButton>();
                if (rebind == null) rebind = keys[i].gameObject.AddComponent<KeyRebindButton>();
                SerializedObject so = new SerializedObject(rebind);
                so.FindProperty("actionName").stringValue = rows[i, 2];
                so.FindProperty("compositePart").stringValue = rows[i, 3];
                so.FindProperty("keyText").objectReferenceValue = keyText;
                so.ApplyModifiedPropertiesWithoutUndo();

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

        static void BuildResetButton(Transform page)
        {
            Transform old = page.Find("Btn_ResetBindings");
            if (old != null) Object.DestroyImmediate(old.gameObject);

            Transform template = page.Find("MovementPanel").Cast<Transform>().First(t => t.GetComponent<Button>() != null);
            Transform reset = Object.Instantiate(template.gameObject, page).transform;
            reset.name = "Btn_ResetBindings";
            reset.gameObject.SetActive(true);
            Object.DestroyImmediate(reset.GetComponent<KeyRebindButton>());
            Button button = reset.GetComponent<Button>();
            for (int n = button.onClick.GetPersistentEventCount() - 1; n >= 0; n--)
            {
                UnityEventTools.RemovePersistentListener(button.onClick, n);
            }

            RectTransform rt = (RectTransform)reset;
            rt.anchoredPosition = ((RectTransform)template).anchoredPosition + new Vector2(0f, -5f * 50.5f - 20f);
            TMP_Text text = reset.GetComponentInChildren<TMP_Text>(true);
            text.text = "RESET DEFAULTS";
            reset.gameObject.AddComponent<KeyRebindReset>();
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
