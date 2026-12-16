using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class SaveMenu : MonoBehaviour
{
    public const string DifficultyKey = "GameDifficulty";
    public const string HorizontalSensitivityKey = "HorizontalMouseSensitivity";
    public const string VerticalSensitivityKey = "VerticalMouseSensitivity";

    private const int NormalDifficulty = 0;
    private const int HardcoreDifficulty = 1;
    // Matches the CameraController sensitivity set in both levels.
    public const float DefaultSensitivity = 2f;
    private const float MinSensitivity = 0.2f;
    private const float MaxSensitivity = 6f;

    [Header("Menu controls")]
    [SerializeField] private TMP_Dropdown difficultyDropdown;
    [SerializeField] private Slider horizontalSensitivitySlider;
    [SerializeField] private Slider verticalSensitivitySlider;

    private int selectedDifficulty;

    private void Start()
    {
        SetupSlider(horizontalSensitivitySlider, OnHorizontalSensitivityChanged);
        SetupSlider(verticalSensitivitySlider, OnVerticalSensitivityChanged);
        LoadSettings();
    }

    private static void SetupSlider(Slider slider, UnityEngine.Events.UnityAction<float> onChanged)
    {
        if (slider == null)
        {
            return;
        }

        slider.minValue = MinSensitivity;
        slider.maxValue = MaxSensitivity;
        slider.wholeNumbers = false;
        slider.onValueChanged.AddListener(onChanged);
    }

    public void LoadSettings()
    {
        selectedDifficulty = Mathf.Clamp(
            PlayerPrefs.GetInt(DifficultyKey, NormalDifficulty),
            NormalDifficulty,
            HardcoreDifficulty);

        if (difficultyDropdown != null)
        {
            difficultyDropdown.SetValueWithoutNotify(selectedDifficulty);
        }

        if (horizontalSensitivitySlider != null)
        {
            horizontalSensitivitySlider.SetValueWithoutNotify(
                PlayerPrefs.GetFloat(HorizontalSensitivityKey, DefaultSensitivity));
        }

        if (verticalSensitivitySlider != null)
        {
            verticalSensitivitySlider.SetValueWithoutNotify(
                PlayerPrefs.GetFloat(VerticalSensitivityKey, DefaultSensitivity));
        }
    }

    public void OnDifficultyChanged(int difficultyIndex)
    {
        SetDifficulty(difficultyIndex);
    }

    public void SelectNormalDifficulty()
    {
        SetDifficulty(NormalDifficulty);
    }

    public void SelectHardcoreDifficulty()
    {
        SetDifficulty(HardcoreDifficulty);
    }

    public void OnHorizontalSensitivityChanged(float value)
    {
        float verticalSensitivity = verticalSensitivitySlider != null
            ? verticalSensitivitySlider.value
            : PlayerPrefs.GetFloat(VerticalSensitivityKey, DefaultSensitivity);
        StoreSensitivity(value, verticalSensitivity);
    }

    public void OnVerticalSensitivityChanged(float value)
    {
        float horizontalSensitivity = horizontalSensitivitySlider != null
            ? horizontalSensitivitySlider.value
            : PlayerPrefs.GetFloat(HorizontalSensitivityKey, DefaultSensitivity);
        StoreSensitivity(horizontalSensitivity, value);
    }

    // Settings are saved the moment they change, so leaving with Return keeps them too.
    private void StoreSensitivity(float horizontalSensitivity, float verticalSensitivity)
    {
        PlayerPrefs.SetFloat(HorizontalSensitivityKey, horizontalSensitivity);
        PlayerPrefs.SetFloat(VerticalSensitivityKey, verticalSensitivity);
        PlayerPrefs.Save();
        ApplySensitivity(horizontalSensitivity, verticalSensitivity);
    }

    public void SaveSettings()
    {
        if (difficultyDropdown != null)
        {
            selectedDifficulty = Mathf.Clamp(
                difficultyDropdown.value,
                NormalDifficulty,
                HardcoreDifficulty);
        }

        PlayerPrefs.SetInt(DifficultyKey, selectedDifficulty);

        float horizontalSensitivity = horizontalSensitivitySlider != null
            ? horizontalSensitivitySlider.value
            : PlayerPrefs.GetFloat(HorizontalSensitivityKey, DefaultSensitivity);
        float verticalSensitivity = verticalSensitivitySlider != null
            ? verticalSensitivitySlider.value
            : PlayerPrefs.GetFloat(VerticalSensitivityKey, DefaultSensitivity);

        PlayerPrefs.SetFloat(HorizontalSensitivityKey, horizontalSensitivity);
        PlayerPrefs.SetFloat(VerticalSensitivityKey, verticalSensitivity);
        PlayerPrefs.Save();

        ApplySensitivity(horizontalSensitivity, verticalSensitivity);
    }

    private void ApplySensitivity(float horizontalSensitivity, float verticalSensitivity)
    {
        CameraController cameraController = FindFirstObjectByType<CameraController>();
        if (cameraController != null)
        {
            cameraController.SetMouseSensitivity(
                horizontalSensitivity,
                verticalSensitivity);
        }
    }

    public static float GetDifficultyMultiplier()
    {
        return PlayerPrefs.GetInt(DifficultyKey, NormalDifficulty) == HardcoreDifficulty
            ? 2f
            : 1f;
    }

    public static bool IsHardcore()
    {
        return PlayerPrefs.GetInt(DifficultyKey, NormalDifficulty) == HardcoreDifficulty;
    }

    private void SetDifficulty(int difficulty)
    {
        selectedDifficulty = Mathf.Clamp(difficulty, NormalDifficulty, HardcoreDifficulty);
        if (difficultyDropdown != null)
        {
            difficultyDropdown.SetValueWithoutNotify(selectedDifficulty);
        }

        PlayerPrefs.SetInt(DifficultyKey, selectedDifficulty);
        PlayerPrefs.Save();
    }
}
