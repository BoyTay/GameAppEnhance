using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ZombieMenu
{
    /// <summary>
    /// Game-over screen animation. Runs on unscaled time because the game is
    /// paused (timeScale 0) while this screen is up: the screen fades in, the
    /// title slams down, the score counts up and the buttons rise into place.
    /// </summary>
    [RequireComponent(typeof(CanvasGroup))]
    public class DeathScreenFX : MonoBehaviour
    {
        public RectTransform title;
        public TMP_Text scoreText;
        public TMP_Text bestText;
        public RectTransform[] buttons;
        public Image redFlash;
        public AudioClip stinger;
        [Range(0f, 1f)] public float stingerVolume = 0.8f;

        public float fadeTime = 0.9f;
        public float titleDelay = 0.25f;
        public float scoreDelay = 0.8f;
        public float countTime = 0.9f;
        public float buttonsDelay = 1.3f;

        CanvasGroup group;
        AudioSource audioSource;
        Vector3 titleScale = Vector3.one;
        Vector2[] buttonPos;
        float start;
        int score, best;
        bool newBest;

        void Awake()
        {
            group = GetComponent<CanvasGroup>();
            audioSource = GetComponent<AudioSource>();
            if (title != null) titleScale = title.localScale;
            buttonPos = new Vector2[buttons != null ? buttons.Length : 0];
            for (int i = 0; i < buttonPos.Length; i++)
                if (buttons[i] != null) buttonPos[i] = buttons[i].anchoredPosition;
        }

        void OnEnable()
        {
            start = Time.unscaledTime;
            GameManager gm = GameManager.instance;
            score = gm != null ? gm.currentScore : 0;
            best = gm != null ? gm.highScore : score;
            newBest = gm != null && score > gm.HighScoreAtStart;

            group.alpha = 0f;
            group.interactable = false;
            group.blocksRaycasts = true;

            if (audioSource != null && stinger != null)
            {
                audioSource.ignoreListenerPause = true;
                audioSource.PlayOneShot(stinger, stingerVolume);
            }

            Animate(0f);
        }

        void LateUpdate()
        {
            Animate(Time.unscaledTime - start);
        }

        void Animate(float t)
        {
            group.alpha = Mathf.Clamp01(t / fadeTime);
            group.interactable = t >= buttonsDelay;

            if (redFlash != null)
            {
                // A short red hit when the screen opens, then it settles.
                Color c = redFlash.color;
                c.a = Mathf.Clamp01(0.55f * (1f - t / 0.7f));
                redFlash.color = c;
            }

            if (title != null)
            {
                float k = Mathf.Clamp01((t - titleDelay) / 0.35f);
                float ease = 1f - Mathf.Pow(1f - k, 3f);
                float s = Mathf.Lerp(1.9f, 1f, ease);
                // Small bounce as it lands.
                if (k >= 1f) s += 0.04f * Mathf.Exp(-(t - titleDelay - 0.35f) * 9f) * Mathf.Sin((t - titleDelay - 0.35f) * 40f);
                title.localScale = titleScale * s;
                CanvasGroupAlpha(title, k);
            }

            if (scoreText != null)
            {
                float k = Mathf.Clamp01((t - scoreDelay) / countTime);
                int shown = Mathf.RoundToInt(score * (1f - Mathf.Pow(1f - k, 2f)));
                string value = "SCORE  <b>" + shown + "</b>";
                if (scoreText.text != value) scoreText.text = value;
                CanvasGroupAlpha(scoreText.rectTransform, Mathf.Clamp01((t - scoreDelay) / 0.3f));
            }

            if (bestText != null)
            {
                bool done = t >= scoreDelay + countTime;
                string value = newBest && done ? "NEW BEST!" : "BEST  " + best;
                if (bestText.text != value) bestText.text = value;
                Color c = newBest && done ? new Color(1f, 0.25f, 0.15f, 1f) : new Color(0.75f, 0.7f, 0.68f, 1f);
                c.a = Mathf.Clamp01((t - scoreDelay) / 0.3f);
                if (newBest && done) c.a *= 0.7f + 0.3f * Mathf.Sin(Time.unscaledTime * 6f);
                bestText.color = c;
            }

            for (int i = 0; i < buttonPos.Length; i++)
            {
                if (buttons[i] == null) continue;
                float k = Mathf.Clamp01((t - buttonsDelay - i * 0.12f) / 0.4f);
                float ease = 1f - Mathf.Pow(1f - k, 3f);
                buttons[i].anchoredPosition = buttonPos[i] + new Vector2(0f, -40f * (1f - ease));
                CanvasGroupAlpha(buttons[i], ease);
            }
        }

        static void CanvasGroupAlpha(Transform target, float alpha)
        {
            CanvasGroup cg = target.GetComponent<CanvasGroup>();
            if (cg == null) cg = target.gameObject.AddComponent<CanvasGroup>();
            cg.alpha = alpha;
        }
    }
}
