using UnityEngine;
using UnityEngine.UI;

/// <summary>Button that puts every key binding back to the game's defaults.</summary>
[RequireComponent(typeof(Button))]
public class KeyRebindReset : MonoBehaviour
{
    private void Awake()
    {
        GetComponent<Button>().onClick.AddListener(GameInput.ResetToDefaults);
    }
}
