using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Access to the game's input actions plus saving/loading of the player's
/// custom key bindings (stored in PlayerPrefs, applied before any scene loads).
/// </summary>
public static class GameInput
{
    private const string OverridesKey = "KeyBindingOverrides";

    /// <summary>Raised after bindings change (rebind or reset) so labels can refresh.</summary>
    public static event System.Action BindingsChanged;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void LoadSavedBindings()
    {
        InputActionAsset actions = InputSystem.actions;
        if (actions == null)
        {
            return;
        }

        actions.RemoveAllBindingOverrides();
        string json = PlayerPrefs.GetString(OverridesKey, string.Empty);
        if (!string.IsNullOrEmpty(json))
        {
            actions.LoadBindingOverridesFromJson(json);
        }
    }

    public static InputAction Find(string actionName)
    {
        return InputSystem.actions != null ? InputSystem.actions.FindAction("Player/" + actionName) : null;
    }

    /// <summary>Finds an action and makes sure it is enabled.</summary>
    public static InputAction Enabled(string actionName)
    {
        InputAction action = Find(actionName);
        if (action != null && !action.enabled)
        {
            action.Enable();
        }

        return action;
    }

    public static void Save()
    {
        if (InputSystem.actions == null)
        {
            return;
        }

        PlayerPrefs.SetString(OverridesKey, InputSystem.actions.SaveBindingOverridesAsJson());
        PlayerPrefs.Save();
        BindingsChanged?.Invoke();
    }

    public static void ResetToDefaults()
    {
        if (InputSystem.actions != null)
        {
            InputSystem.actions.RemoveAllBindingOverrides();
        }

        PlayerPrefs.DeleteKey(OverridesKey);
        PlayerPrefs.Save();
        BindingsChanged?.Invoke();
    }

    /// <summary>
    /// Index of the keyboard/mouse binding of an action. For a composite such as
    /// Move, pass the part name ("up", "down", "left", "right").
    /// </summary>
    public static int KeyboardMouseBinding(InputAction action, string compositePart)
    {
        if (action == null)
        {
            return -1;
        }

        bool wantPart = !string.IsNullOrEmpty(compositePart);
        for (int i = 0; i < action.bindings.Count; i++)
        {
            InputBinding binding = action.bindings[i];
            if (binding.isComposite)
            {
                continue;
            }

            if (wantPart != binding.isPartOfComposite)
            {
                continue;
            }

            if (wantPart && !string.Equals(binding.name, compositePart, System.StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            string path = binding.path ?? string.Empty;
            if (path.StartsWith("<Keyboard>") || path.StartsWith("<Mouse>"))
            {
                return i;
            }
        }

        return -1;
    }

    public static string DisplayName(InputAction action, int bindingIndex)
    {
        if (action == null || bindingIndex < 0)
        {
            return "-";
        }

        string path = action.bindings[bindingIndex].effectivePath;
        switch (path)
        {
            case "<Mouse>/leftButton": return "LEFT MOUSE";
            case "<Mouse>/rightButton": return "RIGHT MOUSE";
            case "<Mouse>/middleButton": return "MIDDLE MOUSE";
            case "<Mouse>/forwardButton": return "MOUSE 4";
            case "<Mouse>/backButton": return "MOUSE 5";
        }

        string text = InputControlPath.ToHumanReadableString(path, InputControlPath.HumanReadableStringOptions.OmitDevice);
        return string.IsNullOrEmpty(text) ? "-" : text.ToUpperInvariant();
    }
}
