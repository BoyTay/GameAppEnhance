using UnityEngine;

/// <summary>
/// Small synthesized sound effects (dry-fire click, melee whoosh/hit, ammo pickup)
/// so the out-of-ammo features need no extra audio files.
/// </summary>
public static class ProceduralSfx
{
    private const int SampleRate = 44100;
    private static AudioClip dryClick;
    private static AudioClip swing;
    private static AudioClip hit;
    private static AudioClip pickup;

    public static AudioClip DryClick
    {
        get
        {
            if (dryClick == null)
            {
                dryClick = Make("DryFireClick", 0.09f, (t, rnd) =>
                {
                    // Two very short metallic ticks: hammer falling on an empty chamber.
                    float a = t < 0.012f ? Mathf.Exp(-t * 450f) : 0f;
                    float t2 = t - 0.035f;
                    float b = t2 > 0f ? Mathf.Exp(-t2 * 300f) * 0.7f : 0f;
                    float tone = Mathf.Sin(2f * Mathf.PI * 3200f * t) * 0.5f + Mathf.Sin(2f * Mathf.PI * 5100f * t) * 0.3f;
                    return (a + b) * (tone + rnd * 0.6f) * 0.9f;
                });
            }

            return dryClick;
        }
    }

    public static AudioClip Swing
    {
        get
        {
            if (swing == null)
            {
                float lp = 0f;
                swing = Make("MeleeSwing", 0.22f, (t, rnd) =>
                {
                    // Filtered noise that sweeps up then fades: a quick whoosh.
                    float env = Mathf.Sin(Mathf.Clamp01(t / 0.22f) * Mathf.PI);
                    float k = Mathf.Lerp(0.05f, 0.35f, t / 0.22f);
                    lp += (rnd - lp) * k;
                    return lp * env * 1.6f;
                });
            }

            return swing;
        }
    }

    public static AudioClip Hit
    {
        get
        {
            if (hit == null)
            {
                float lp = 0f;
                hit = Make("MeleeHit", 0.25f, (t, rnd) =>
                {
                    // Low body thud plus a wet crunch.
                    float thud = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(140f, 55f, t / 0.25f) * t) * Mathf.Exp(-t * 18f);
                    lp += (rnd - lp) * 0.25f;
                    float crunch = lp * Mathf.Exp(-t * 35f) * 1.4f;
                    return Mathf.Clamp(thud * 0.9f + crunch, -1f, 1f);
                });
            }

            return hit;
        }
    }

    public static AudioClip Pickup
    {
        get
        {
            if (pickup == null)
            {
                pickup = Make("AmmoPickup", 0.28f, (t, rnd) =>
                {
                    // Magazine "clack" followed by a short rising chime.
                    float clack = t < 0.03f ? rnd * Mathf.Exp(-t * 160f) : 0f;
                    float f = t < 0.12f ? 660f : 990f;
                    float chime = t > 0.05f ? Mathf.Sin(2f * Mathf.PI * f * t) * Mathf.Exp(-(t - 0.05f) * 12f) * 0.35f : 0f;
                    return clack * 0.8f + chime;
                });
            }

            return pickup;
        }
    }

    private static AudioClip Make(string name, float length, System.Func<float, float, float> sample)
    {
        int count = Mathf.CeilToInt(length * SampleRate);
        float[] data = new float[count];
        System.Random random = new System.Random(name.GetHashCode());
        for (int i = 0; i < count; i++)
        {
            float rnd = (float)(random.NextDouble() * 2.0 - 1.0);
            data[i] = sample(i / (float)SampleRate, rnd);
        }

        AudioClip clip = AudioClip.Create(name, count, 1, SampleRate, false);
        clip.SetData(data, 0);
        return clip;
    }
}
