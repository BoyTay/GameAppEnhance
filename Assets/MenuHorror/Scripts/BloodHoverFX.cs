using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ZombieMenu
{
    /// <summary>
    /// Menu button hover: the label turns blood red and shivers, the button swells a little,
    /// and a blood splat fades in behind it. Uses LateUpdate so it wins over SlimUI's theme colours.
    /// </summary>
    public class BloodHoverFX : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, ISelectHandler, IDeselectHandler
    {
        public TMP_Text label;
        public Graphic splat;
        public Color hoverColor = new Color(0.9f, 0.06f, 0.04f, 1f);
        public float hoverScale = 1.05f;
        public float shake = 1.2f;
        [Range(0f, 1f)] public float splatAlpha = 0.9f;
        public float speed = 9f;

        bool hovered;
        float k;
        Vector3 baseScale;
        Vector3 labelBasePos;
        Color labelBaseColor = Color.white;

        void Awake()
        {
            if (label == null) label = GetComponentInChildren<TMP_Text>(true);
            baseScale = transform.localScale;
            if (label != null) labelBasePos = label.transform.localPosition;
            SetSplatAlpha(0f);
        }

        void Start()
        {
            if (label != null) labelBaseColor = label.color;
        }

        void OnDisable()
        {
            hovered = false;
            k = 0f;
            transform.localScale = baseScale;
            if (label != null) label.transform.localPosition = labelBasePos;
            SetSplatAlpha(0f);
            if (label != null) label.color = labelBaseColor;
        }

        public void OnPointerEnter(PointerEventData e) { hovered = true; }
        public void OnPointerExit(PointerEventData e) { hovered = false; }
        public void OnSelect(BaseEventData e) { hovered = true; }
        public void OnDeselect(BaseEventData e) { hovered = false; }

        void LateUpdate()
        {
            k = Mathf.MoveTowards(k, hovered ? 1f : 0f, Time.unscaledDeltaTime * speed);
            transform.localScale = baseScale * Mathf.Lerp(1f, hoverScale, k);
            SetSplatAlpha(k * splatAlpha);

            if (label == null) return;
            label.color = Color.Lerp(labelBaseColor, hoverColor, k);
            label.transform.localPosition = labelBasePos + (Vector3)(Random.insideUnitCircle * shake * k);
        }

        void SetSplatAlpha(float a)
        {
            if (splat == null) return;
            Color c = splat.color;
            c.a = a;
            splat.color = c;
        }
    }
}
