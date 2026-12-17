using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// ESC pauses the game and shows the pause screen; ESC again (or RESUME) continues.
/// While paused the game is frozen (timeScale 0), the cursor is free and audio is paused.
/// Other scripts check <see cref="IsPaused"/> so they ignore input while the menu is up.
/// </summary>
public class PauseMenu : MonoBehaviour
{
    [SerializeField] private GameObject panel;
    [SerializeField] private CanvasGroup panelGroup;
    [SerializeField] private Button resumeButton;
    [SerializeField] private Button restartButton;
    [SerializeField] private Button menuButton;
    [SerializeField] private Button quitButton;
    [SerializeField, Min(0.01f)] private float fadeTime = 0.18f;

    private static bool paused;
    private static int resumeFrame = -1;
    private float fade;

    /// <summary>
    /// True while paused, and for the rest of the frame in which the game was resumed,
    /// so the click that pressed RESUME is not also read as a shot.
    /// </summary>
    public static bool IsPaused => paused || Time.frameCount == resumeFrame;

    private void Awake()
    {
        paused = false;
        resumeFrame = -1;
        if (panel != null) panel.SetActive(false);
        if (resumeButton != null) resumeButton.onClick.AddListener(Resume);
        if (restartButton != null) restartButton.onClick.AddListener(Restart);
        if (menuButton != null) menuButton.onClick.AddListener(ReturnToMainMenu);
        if (quitButton != null) quitButton.onClick.AddListener(Quit);
    }

    private void OnDestroy()
    {
        if (paused)
        {
            paused = false;
            AudioListener.pause = false;
        }
    }

    private void Update()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame)
        {
            if (paused)
            {
                Resume();
            }
            else
            {
                Pause();
            }
        }

        if (paused && panelGroup != null && fade < 1f)
        {
            fade = Mathf.MoveTowards(fade, 1f, Time.unscaledDeltaTime / fadeTime);
            panelGroup.alpha = fade;
        }
    }

    public void Pause()
    {
        if (paused || (GameManager.instance != null && GameManager.instance.IsGameOver))
        {
            return;
        }

        paused = true;
        Time.timeScale = 0f;
        AudioListener.pause = true;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        fade = 0f;
        if (panelGroup != null) panelGroup.alpha = 0f;
        if (panel != null) panel.SetActive(true);
    }

    public void Resume()
    {
        if (!paused)
        {
            return;
        }

        paused = false;
        resumeFrame = Time.frameCount;
        Time.timeScale = 1f;
        AudioListener.pause = false;
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
        if (panel != null) panel.SetActive(false);
    }

    private void Restart()
    {
        LeaveLevel();
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    private void ReturnToMainMenu()
    {
        LeaveLevel();
        SceneManager.LoadScene("MainMenu");
    }

    private void Quit()
    {
        LeaveLevel();
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    private void LeaveLevel()
    {
        paused = false;
        Time.timeScale = 1f;
        AudioListener.pause = false;
    }
}
