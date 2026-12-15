using UnityEngine;
using UnityEngine.UI;

namespace ZombieMenu
{
    /// <summary>
    /// A single drop of blood that oozes down from the top edge of the screen,
    /// hangs for a moment, fades out, then respawns somewhere else.
    /// Needs an Image (sliced drip sprite) anchored to the top-left with its pivot at the top.
    /// </summary>
    [RequireComponent(typeof(Image))]
    public class BloodDrip : MonoBehaviour
    {
        public Vector2 lengthRange = new Vector2(90f, 380f);
        public Vector2 speedRange = new Vector2(12f, 45f);
        public Vector2 widthRange = new Vector2(10f, 24f);
        public Vector2 respawnDelay = new Vector2(0.5f, 6f);
        public float holdTime = 2.5f;
        public float fadeTime = 2f;
        [Range(0f, 1f)] public float minX = 0.02f;
        [Range(0f, 1f)] public float maxX = 0.98f;

        RectTransform rt;
        RectTransform area;
        Image img;
        Color baseColor;
        float length, target, speed, timer, seed;
        int phase;

        void Awake()
        {
            rt = (RectTransform)transform;
            area = (RectTransform)rt.parent;
            img = GetComponent<Image>();
            baseColor = img.color;
            seed = Random.value * 100f;
        }

        void OnEnable()
        {
            Respawn(Random.Range(0f, respawnDelay.y));
        }

        void Respawn(float delay)
        {
            timer = -delay;
            phase = 0;
            length = 0f;
            target = Random.Range(lengthRange.x, lengthRange.y);
            speed = Random.Range(speedRange.x, speedRange.y);
            float w = Random.Range(widthRange.x, widthRange.y);
            float x = Random.Range(minX, maxX) * area.rect.width;
            rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = new Vector2(x, 2f);
            rt.sizeDelta = new Vector2(w, 0f);
            // Keep the round bulb (bottom 9-slice border) in proportion to the drip width.
            if (img.sprite != null) img.pixelsPerUnitMultiplier = img.sprite.rect.width / w;
            img.color = baseColor;
            img.enabled = false;
        }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            timer += dt;
            if (timer < 0f) return;
            img.enabled = true;

            switch (phase)
            {
                case 0: // ooze downwards, stuttering like thick liquid
                    float stutter = 0.25f + 1.5f * Mathf.PerlinNoise(Time.unscaledTime * 1.7f, seed);
                    float slow = Mathf.Lerp(1f, 0.35f, length / target);
                    length = Mathf.MoveTowards(length, target, speed * stutter * slow * dt);
                    if (length >= target) { phase = 1; timer = 0f; }
                    break;
                case 1:
                    if (timer >= holdTime) { phase = 2; timer = 0f; }
                    break;
                case 2:
                    Color c = baseColor;
                    c.a = baseColor.a * (1f - Mathf.Clamp01(timer / fadeTime));
                    img.color = c;
                    if (timer >= fadeTime) Respawn(Random.Range(respawnDelay.x, respawnDelay.y));
                    break;
            }

            rt.sizeDelta = new Vector2(rt.sizeDelta.x, length);
        }
    }
}
