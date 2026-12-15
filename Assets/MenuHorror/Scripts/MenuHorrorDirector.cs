using System.Collections;
using UnityEngine;

namespace ZombieMenu
{
    /// <summary>
    /// Runs the main menu's horror ambience: zombie groans from random directions,
    /// flickering red lights, and the occasional lightning strike.
    /// </summary>
    public class MenuHorrorDirector : MonoBehaviour
    {
        [Header("Groans")]
        public AudioClip[] groans;
        [Tooltip("3D sources placed near the zombies. One is picked at random for each groan.")]
        public AudioSource[] groanSources;
        public Vector2 groanInterval = new Vector2(3f, 8f);
        public Vector2 groanVolume = new Vector2(0.55f, 1f);
        public Vector2 groanPitch = new Vector2(0.8f, 1.08f);

        [Header("Flickering lights")]
        public Light[] flickerLights;
        public float flickerAmount = 0.35f;
        public float flickerSpeed = 7f;

        [Header("Lightning")]
        public Light lightningLight;
        public float lightningIntensity = 3f;
        public Vector2 lightningInterval = new Vector2(9f, 20f);
        public HeartbeatVignette vignette;
        public AudioSource thunderSource;
        public AudioClip[] thunderClips;

        float[] lightBase;
        float nextGroan, nextLightning;

        void Start()
        {
            lightBase = new float[flickerLights != null ? flickerLights.Length : 0];
            for (int i = 0; i < lightBase.Length; i++)
                if (flickerLights[i] != null) lightBase[i] = flickerLights[i].intensity;
            if (lightningLight != null) lightningLight.intensity = 0f;
            nextGroan = Time.unscaledTime + Random.Range(0.8f, 2f);
            nextLightning = Time.unscaledTime + Random.Range(4f, lightningInterval.y);
        }

        void Update()
        {
            float now = Time.unscaledTime;

            if (now >= nextGroan)
            {
                Groan();
                nextGroan = now + Random.Range(groanInterval.x, groanInterval.y);
            }

            if (now >= nextLightning && lightningLight != null)
            {
                StartCoroutine(Lightning());
                nextLightning = now + Random.Range(lightningInterval.x, lightningInterval.y);
            }

            for (int i = 0; i < lightBase.Length; i++)
            {
                if (flickerLights[i] == null) continue;
                float n = Mathf.PerlinNoise(now * flickerSpeed, i * 13.7f);
                // Rare hard drop-outs, like a failing bulb.
                float drop = Mathf.PerlinNoise(now * 2.3f, i * 5.1f) > 0.82f ? 0.25f : 1f;
                flickerLights[i].intensity = lightBase[i] * drop * (1f - flickerAmount + flickerAmount * 2f * n);
            }
        }

        public void Groan()
        {
            if (groans == null || groans.Length == 0 || groanSources == null || groanSources.Length == 0) return;
            AudioSource src = groanSources[Random.Range(0, groanSources.Length)];
            if (src == null || !src.isActiveAndEnabled) return;
            src.pitch = Random.Range(groanPitch.x, groanPitch.y);
            src.PlayOneShot(groans[Random.Range(0, groans.Length)], Random.Range(groanVolume.x, groanVolume.y));
        }

        IEnumerator Lightning()
        {
            if (vignette != null) vignette.Flash(0.25f);
            float[] pattern = { 1f, 0.15f, 0.8f, 0.05f, 0.5f };
            foreach (float p in pattern)
            {
                lightningLight.intensity = lightningIntensity * p;
                yield return new WaitForSecondsRealtime(Random.Range(0.04f, 0.09f));
            }
            float t = 0f;
            while (t < 0.6f)
            {
                t += Time.unscaledDeltaTime;
                lightningLight.intensity = Mathf.Lerp(lightningIntensity * 0.5f, 0f, t / 0.6f);
                yield return null;
            }
            lightningLight.intensity = 0f;

            if (thunderSource != null && thunderClips != null && thunderClips.Length > 0)
            {
                yield return new WaitForSecondsRealtime(Random.Range(0.3f, 1.2f));
                thunderSource.PlayOneShot(thunderClips[Random.Range(0, thunderClips.Length)]);
            }
            else
            {
                Groan(); // a startled zombie answers the flash
            }
        }
    }
}
