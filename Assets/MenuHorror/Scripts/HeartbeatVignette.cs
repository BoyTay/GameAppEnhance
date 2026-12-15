using UnityEngine;
using UnityEngine.UI;

namespace ZombieMenu
{
    /// <summary>
    /// Full-screen blood-red vignette that pulses like a heartbeat ("lub-dub"),
    /// with an optional synthesized heartbeat sound kept in sync.
    /// </summary>
    [RequireComponent(typeof(Graphic))]
    public class HeartbeatVignette : MonoBehaviour
    {
        public float bpm = 58f;
        [Range(0f, 1f)] public float baseAlpha = 0.55f;
        [Range(0f, 1f)] public float pulseAlpha = 0.3f;
        public float pulseScale = 0.025f;

        [Header("Sound")]
        public AudioSource beatSource;
        [Range(0f, 1f)] public float beatVolume = 0.55f;

        const float DubOffset = 0.24f; // seconds between "lub" and "dub"

        Graphic graphic;
        Color baseColor;
        float t, flash;
        AudioClip beatClip;

        void Awake()
        {
            graphic = GetComponent<Graphic>();
            baseColor = graphic.color;
            beatClip = CreateHeartbeatClip();
        }

        void Update()
        {
            float period = 60f / Mathf.Max(bpm, 1f);
            t += Time.unscaledDeltaTime;
            if (t >= period)
            {
                t -= period;
                if (beatSource != null && beatSource.isActiveAndEnabled) beatSource.PlayOneShot(beatClip, beatVolume);
            }

            float lub = Mathf.Exp(-t * 9f);
            float dub = t >= DubOffset ? 0.7f * Mathf.Exp(-(t - DubOffset) * 9f) : 0f;
            float pulse = Mathf.Clamp01(lub + dub);

            flash = Mathf.MoveTowards(flash, 0f, Time.unscaledDeltaTime * 1.5f);

            Color c = baseColor;
            c.a = Mathf.Clamp01(baseAlpha + pulseAlpha * pulse + flash);
            c.r = Mathf.Clamp01(baseColor.r + flash * 0.6f);
            graphic.color = c;
            transform.localScale = Vector3.one * (1f + pulseScale * (1f - pulse));
        }

        /// <summary>Briefly floods the screen edges with red (used by lightning / scares).</summary>
        public void Flash(float amount)
        {
            flash = Mathf.Max(flash, amount);
        }

        static AudioClip CreateHeartbeatClip()
        {
            const int rate = 44100;
            const float length = 0.55f;
            int n = Mathf.CeilToInt(rate * length);
            var data = new float[n];
            for (int i = 0; i < n; i++)
            {
                float time = i / (float)rate;
                data[i] = Thump(time, 1f, 58f) + Thump(time - DubOffset, 0.65f, 50f);
            }
            var clip = AudioClip.Create("Heartbeat", n, 1, rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        static float Thump(float time, float amp, float freq)
        {
            if (time < 0f) return 0f;
            float attack = Mathf.Clamp01(time / 0.008f);
            float env = attack * Mathf.Exp(-time * 16f);
            float f = freq * (1f - 0.35f * Mathf.Clamp01(time * 6f)); // pitch drops a little
            return amp * env * Mathf.Sin(2f * Mathf.PI * f * time) * 0.9f;
        }
    }
}
