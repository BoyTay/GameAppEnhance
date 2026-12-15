using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// HUD feedback for ammo: the ammo box blinks red when the magazine is low or
/// empty, and a centre message says RELOADING / LOW AMMO / NO AMMO, plus a
/// short notice when an ammo box is picked up.
/// </summary>
public class AmmoWarningUI : MonoBehaviour
{
    [SerializeField] private Graphic ammoBox;
    [SerializeField] private TMP_Text ammoText;
    [SerializeField] private TMP_Text centerText;
    [SerializeField] private TMP_Text hintText;
    [SerializeField] private TMP_Text pickupText;
    [Tooltip("Radial-filled image around the crosshair that fills up while reloading.")]
    [SerializeField] private Image reloadRing;
    [SerializeField] private Graphic reloadRingBackground;
    [SerializeField, Range(0.05f, 0.5f)] private float lowAmmoFraction = 0.2f;
    [SerializeField] private Color warningColor = new Color(1f, 0.12f, 0.08f, 1f);
    [SerializeField] private Color reloadColor = new Color(1f, 0.85f, 0.35f, 1f);
    [SerializeField] private Color pickupColor = new Color(0.55f, 1f, 0.45f, 1f);

    private Color ammoBoxColor;
    private Color ammoTextColor;
    private Vector3 ammoBoxScale;
    private float dryFlashUntil;
    private float pickupUntil;
    private float meleeHintUntil;

    private void Awake()
    {
        if (ammoBox != null)
        {
            ammoBoxColor = ammoBox.color;
            ammoBoxScale = ammoBox.rectTransform.localScale;
        }

        if (ammoText != null)
        {
            ammoTextColor = ammoText.color;
        }

        SetText(centerText, string.Empty);
        SetText(hintText, string.Empty);
        SetText(pickupText, string.Empty);
        ShowRing(false);
    }

    private void OnEnable()
    {
        ShootingController.DryFired += OnDryFired;
        AmmoPickup.Collected += OnCollected;
    }

    private void OnDisable()
    {
        ShootingController.DryFired -= OnDryFired;
        AmmoPickup.Collected -= OnCollected;
    }

    private void OnDryFired(ShootingController weapon)
    {
        dryFlashUntil = Time.unscaledTime + 0.6f;
        if (weapon.IsOutOfAmmo)
        {
            meleeHintUntil = Time.unscaledTime + 3f;
        }
    }

    private void OnCollected(int rounds)
    {
        pickupUntil = Time.unscaledTime + 1.6f;
        if (pickupText == null)
        {
            return;
        }

        if (rounds > 0)
        {
            pickupText.text = "+" + rounds + " AMMO";
            pickupText.color = pickupColor;
        }
        else
        {
            pickupText.text = "AMMO FULL";
            pickupText.color = new Color(0.85f, 0.85f, 0.85f, 1f);
        }
    }

    private void LateUpdate()
    {
        ShootingController weapon = ShootingController.Active;
        bool gameOver = GameManager.instance != null && GameManager.instance.IsGameOver;
        float now = Time.unscaledTime;

        string message = string.Empty;
        string hint = string.Empty;
        Color messageColor = warningColor;
        float danger = 0f;

        if (weapon != null && !gameOver)
        {
            int lowThreshold = Mathf.Max(1, Mathf.CeilToInt(weapon.MagazineSize * lowAmmoFraction));
            if (weapon.IsReloading)
            {
                // No text while reloading: the ring around the crosshair shows progress.
                danger = 0.35f;
            }
            else if (weapon.CurrentAmmo <= 0 && weapon.ReserveAmmo <= 0)
            {
                message = "NO AMMO";
                hint = "[V] or [FIRE]: melee bash  -  find an ammo box";
                danger = 1f;
            }
            else if (weapon.CurrentAmmo <= 0)
            {
                message = "RELOAD";
                hint = "press [R]";
                danger = 1f;
            }
            else if (weapon.CurrentAmmo <= lowThreshold)
            {
                // Low ammo is shown by the blinking ammo box only.
                danger = 0.6f;
            }
            else if (weapon.ReserveAmmo <= 0)
            {
                danger = 0.25f;
            }
        }

        if (now < dryFlashUntil)
        {
            danger = 1f;
        }

        bool reloading = weapon != null && !gameOver && weapon.IsReloading;
        ShowRing(reloading);
        if (reloading && reloadRing != null)
        {
            reloadRing.fillAmount = weapon.ReloadProgress;
            reloadRing.color = reloadColor;
        }

        // Fast blink when empty, slower pulse when only low.
        float speed = danger >= 1f ? 9f : 5f;
        float pulse = danger > 0f ? 0.5f + 0.5f * Mathf.Sin(now * speed) : 0f;
        float mix = danger * pulse;

        if (ammoBox != null)
        {
            ammoBox.color = Color.Lerp(ammoBoxColor, warningColor, mix);
            float punch = now < dryFlashUntil ? 1f + 0.12f * (dryFlashUntil - now) / 0.6f : 1f;
            ammoBox.rectTransform.localScale = ammoBoxScale * punch;
        }

        if (ammoText != null)
        {
            ammoText.color = Color.Lerp(ammoTextColor, warningColor, Mathf.Clamp01(mix * 1.3f));
        }

        if (centerText != null)
        {
            SetText(centerText, message);
            Color c = messageColor;
            c.a = danger >= 1f ? 0.55f + 0.45f * pulse : 0.9f;
            centerText.color = c;
        }

        if (hintText != null)
        {
            if (now < meleeHintUntil && string.IsNullOrEmpty(hint))
            {
                hint = "[V]: melee bash";
            }

            SetText(hintText, hint);
        }

        if (pickupText != null)
        {
            float left = pickupUntil - now;
            if (left <= 0f || gameOver)
            {
                SetText(pickupText, string.Empty);
            }
            else
            {
                Color c = pickupText.color;
                c.a = Mathf.Clamp01(left / 0.5f);
                pickupText.color = c;
                pickupText.rectTransform.anchoredPosition = new Vector2(0f, -70f + (1.6f - left) * 25f);
            }
        }
    }

    private void ShowRing(bool show)
    {
        if (reloadRing != null && reloadRing.enabled != show)
        {
            reloadRing.enabled = show;
        }

        if (reloadRingBackground != null && reloadRingBackground.enabled != show)
        {
            reloadRingBackground.enabled = show;
        }
    }

    private static void SetText(TMP_Text text, string value)
    {
        if (text != null && text.text != value)
        {
            text.text = value;
        }
    }
}
