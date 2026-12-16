using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// One row of the Key Bindings page. Click it, then press a key or mouse button
/// to bind that control to the action. Esc cancels. A key already used by another
/// row is refused so two actions never share a key.
/// </summary>
[RequireComponent(typeof(Button))]
public class KeyRebindButton : MonoBehaviour
{
    [SerializeField] private string actionName = "Jump";
    [Tooltip("Part of a composite binding, e.g. up/down/left/right for Move. Empty for normal actions.")]
    [SerializeField] private string compositePart = "";
    [SerializeField] private TMP_Text keyText;

    private static KeyRebindButton active;

    private InputActionRebindingExtensions.RebindingOperation operation;
    private float messageUntil;

    public void Setup(string action, string part, TMP_Text label)
    {
        actionName = action;
        compositePart = part;
        keyText = label;
    }

    private void Awake()
    {
        if (keyText == null)
        {
            keyText = GetComponentInChildren<TMP_Text>(true);
        }

        GetComponent<Button>().onClick.AddListener(StartRebind);
    }

    private void OnEnable()
    {
        GameInput.BindingsChanged += Refresh;
        Refresh();
    }

    private void OnDisable()
    {
        GameInput.BindingsChanged -= Refresh;
        CancelRebind();
    }

    private void Update()
    {
        if (messageUntil > 0f && Time.unscaledTime >= messageUntil)
        {
            messageUntil = 0f;
            Refresh();
        }
    }

    private InputAction Action => GameInput.Find(actionName);

    public void Refresh()
    {
        if (keyText == null || operation != null || messageUntil > 0f)
        {
            return;
        }

        InputAction action = Action;
        keyText.text = GameInput.DisplayName(action, GameInput.KeyboardMouseBinding(action, compositePart));
    }

    private void StartRebind()
    {
        InputAction action = Action;
        int index = GameInput.KeyboardMouseBinding(action, compositePart);
        if (action == null || index < 0)
        {
            return;
        }

        if (active != null && active != this)
        {
            active.CancelRebind();
        }

        active = this;
        string previousOverride = action.bindings[index].overridePath;
        bool wasEnabled = action.enabled;
        action.Disable();
        if (keyText != null)
        {
            keyText.text = "PRESS A KEY...";
        }

        operation = action.PerformInteractiveRebinding(index)
            .WithControlsHavingToMatchPath("<Keyboard>")
            .WithControlsHavingToMatchPath("<Mouse>")
            .WithControlsExcluding("<Mouse>/position")
            .WithControlsExcluding("<Mouse>/delta")
            .WithControlsExcluding("<Mouse>/scroll")
            .WithControlsExcluding("<Keyboard>/anyKey")
            .WithCancelingThrough("<Keyboard>/escape")
            .OnMatchWaitForAnother(0.05f)
            .OnComplete(op => Finish(action, index, previousOverride, wasEnabled, true))
            .OnCancel(op => Finish(action, index, previousOverride, wasEnabled, false))
            .Start();
    }

    private void Finish(InputAction action, int index, string previousOverride, bool wasEnabled, bool completed)
    {
        operation?.Dispose();
        operation = null;
        if (active == this)
        {
            active = null;
        }

        if (completed)
        {
            string newPath = action.bindings[index].effectivePath;
            if (IsUsedElsewhere(newPath))
            {
                // Undo: put back whatever was there before.
                if (string.IsNullOrEmpty(previousOverride))
                {
                    action.RemoveBindingOverride(index);
                }
                else
                {
                    action.ApplyBindingOverride(index, previousOverride);
                }

                ShowMessage("ALREADY USED");
            }
            else
            {
                GameInput.Save();
            }
        }

        if (wasEnabled)
        {
            action.Enable();
        }

        Refresh();
    }

    // Every control the Key Bindings page lets the player change.
    private static readonly string[,] AllBindings =
    {
        { "Move", "up" }, { "Move", "down" }, { "Move", "left" }, { "Move", "right" },
        { "Jump", "" }, { "Attack", "" }, { "Reload", "" }, { "Scope", "" }, { "Melee", "" },
        { "Weapon1", "" }, { "Weapon2", "" }, { "Weapon3", "" }, { "Weapon4", "" },
    };

    private bool IsUsedElsewhere(string path)
    {
        for (int i = 0; i < AllBindings.GetLength(0); i++)
        {
            string otherAction = AllBindings[i, 0];
            string otherPart = AllBindings[i, 1];
            if (otherAction == actionName && string.Equals(otherPart, compositePart ?? string.Empty, System.StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            InputAction other = GameInput.Find(otherAction);
            int index = GameInput.KeyboardMouseBinding(other, otherPart);
            if (index >= 0 && other.bindings[index].effectivePath == path)
            {
                return true;
            }
        }

        return false;
    }

    private void CancelRebind()
    {
        if (operation != null)
        {
            operation.Cancel();
        }
    }

    private void ShowMessage(string message)
    {
        if (keyText != null)
        {
            keyText.text = message;
        }

        messageUntil = Time.unscaledTime + 1.2f;
    }
}
