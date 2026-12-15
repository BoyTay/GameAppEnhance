using TMPro;
using UnityEngine;

namespace ZombieMenu
{
    /// <summary>
    /// Makes the game title feel alive: a slow blood-red glow, a faint tremble,
    /// and short "glitch" bursts where the title jerks and flickers.
    /// Runs in LateUpdate so it wins over SlimUI's themed colours.
    /// </summary>
    [RequireComponent(typeof(TMP_Text))]
    public class TitleHorrorFX : MonoBehaviour
    {
        public Color bloodColor = new Color(0.78f, 0.04f, 0.03f, 1f);
        public Color glowColor = new Color(1f, 0.22f, 0.12f, 1f);
        public float glowSpeed = 0.6f;
        [Tooltip("Idle tremble, in the text's local units.")]
        public float tremble = 1.5f;
        [Tooltip("Offset during a glitch burst, in local units.")]
        public float glitchOffset = 14f;
        public Vector2 glitchInterval = new Vector2(3f, 8f);
        public float glitchDuration = 0.18f;

        TMP_Text text;
        Vector3 basePos;
        float nextGlitch, glitchLeft, seed;

        void Awake()
        {
            text = GetComponent<TMP_Text>();
            basePos = transform.localPosition;
            seed = Random.value * 50f;
            nextGlitch = Random.Range(glitchInterval.x, glitchInterval.y);
        }

        void OnDisable()
        {
            transform.localPosition = basePos;
        }

        void LateUpdate()
        {
            float time = Time.unscaledTime;
            float dt = Time.unscaledDeltaTime;

            nextGlitch -= dt;
            if (nextGlitch <= 0f)
            {
                glitchLeft = glitchDuration;
                nextGlitch = Random.Range(glitchInterval.x, glitchInterval.y);
            }

            Vector3 offset = new Vector3(
                (Mathf.PerlinNoise(time * 3f, seed) - 0.5f) * tremble,
                (Mathf.PerlinNoise(seed, time * 3f) - 0.5f) * tremble, 0f);

            float glow = 0.5f + 0.5f * Mathf.Sin(time * glowSpeed * Mathf.PI * 2f);
            Color c = Color.Lerp(bloodColor, glowColor, glow * 0.6f);

            if (glitchLeft > 0f)
            {
                glitchLeft -= dt;
                offset += new Vector3(Random.Range(-1f, 1f) * glitchOffset, Random.Range(-0.4f, 0.4f) * glitchOffset, 0f);
                c = Random.value < 0.5f ? glowColor : new Color(c.r, c.g, c.b, Random.Range(0.2f, 0.7f));
            }

            transform.localPosition = basePos + offset;
            text.color = c;
        }
    }
}
