using System.Collections;
using SlimUI.ModernMenu;
using UnityEngine;

namespace ZombieMenu
{
    /// <summary>
    /// The "About" window of the main menu: lists the team members.
    /// Open() hides the other SlimUI windows (Map, Exit...) and reveals the rows one by one.
    /// </summary>
    public class AboutPanel : MonoBehaviour
    {
        public UIMenuManager menu;
        public CanvasGroup[] rows;
        public float stagger = 0.15f;
        public float duration = 0.45f;
        public float slideDistance = 140f;

        Vector2[] basePos;

        void Awake()
        {
            basePos = new Vector2[rows.Length];
            for (int i = 0; i < rows.Length; i++)
                basePos[i] = ((RectTransform)rows[i].transform).anchoredPosition;
        }

        void OnEnable()
        {
            StartCoroutine(Reveal());
        }

        public void Open()
        {
            if (menu != null)
            {
                if (menu.playMenu) menu.playMenu.SetActive(false);
                if (menu.exitMenu) menu.exitMenu.SetActive(false);
                if (menu.extrasMenu) menu.extrasMenu.SetActive(false);
            }

            if (gameObject.activeSelf)
            {
                StopAllCoroutines();
                StartCoroutine(Reveal());
            }
            else
            {
                gameObject.SetActive(true);
            }
        }

        public void Close()
        {
            gameObject.SetActive(false);
        }

        IEnumerator Reveal()
        {
            float t = 0f;
            float total = duration + stagger * rows.Length;
            while (t < total)
            {
                t += Time.unscaledDeltaTime;
                for (int i = 0; i < rows.Length; i++)
                {
                    float p = Mathf.Clamp01((t - i * stagger) / duration);
                    float e = 1f - Mathf.Pow(1f - p, 3f);
                    rows[i].alpha = e;
                    ((RectTransform)rows[i].transform).anchoredPosition = basePos[i] + new Vector2(-slideDistance * (1f - e), 0f);
                }
                yield return null;
            }
        }
    }
}
