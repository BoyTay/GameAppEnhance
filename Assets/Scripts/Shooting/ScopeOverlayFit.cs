using UnityEngine;

/// <summary>
/// Sizes the sniper scope overlay to the screen: the scope circle fills most of
/// the screen height at any resolution, and the four black masks move so they
/// meet the circle's edges.
/// </summary>
[RequireComponent(typeof(RectTransform))]
public class ScopeOverlayFit : MonoBehaviour
{
    [Tooltip("Scope circle diameter as a fraction of the screen height.")]
    [SerializeField, Range(0.3f, 1.2f)] private float heightFraction = 0.96f;
    [Tooltip("Black masks are pulled this many pixels into the circle so no gap shows.")]
    [SerializeField, Min(0f)] private float overlap = 3f;
    [SerializeField] private RectTransform[] masks;

    private Vector2 lastScreen;
    private float lastFraction;

    private void OnEnable()
    {
        Fit();
    }

    private void Update()
    {
        Vector2 screen = new Vector2(Screen.width, Screen.height);
        if (screen != lastScreen || !Mathf.Approximately(lastFraction, heightFraction))
        {
            Fit();
        }
    }

    private void Fit()
    {
        RectTransform rect = (RectTransform)transform;
        Canvas canvas = GetComponentInParent<Canvas>();
        float scale = canvas != null ? canvas.rootCanvas.scaleFactor : 1f;
        if (scale <= 0f) scale = 1f;

        lastScreen = new Vector2(Screen.width, Screen.height);
        lastFraction = heightFraction;

        float size = Screen.height * heightFraction / scale;
        rect.sizeDelta = new Vector2(size, size);

        float half = size * 0.5f - overlap;
        if (masks == null) return;
        foreach (RectTransform mask in masks)
        {
            if (mask == null) continue;
            Vector2 p = mask.anchoredPosition;
            // Keep each mask on its own side (left/right/top/bottom) and move it to the circle's edge.
            if (Mathf.Abs(p.x) > Mathf.Abs(p.y)) p = new Vector2(Mathf.Sign(p.x) * half, 0f);
            else p = new Vector2(0f, Mathf.Sign(p.y) * half);
            mask.anchoredPosition = p;
        }
    }
}
