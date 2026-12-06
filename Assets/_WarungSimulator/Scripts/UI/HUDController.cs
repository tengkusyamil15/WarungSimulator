
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class HUDController : MonoBehaviour
{
    [Header("Fade In Settings")]
    [SerializeField] private float fadeDuration = 1f;

    [Header("HUD Elements")]
    [SerializeField] private List<GameObject> hudElements = new List<GameObject>();

    [Header("Slide Animation Settings")]
    [SerializeField] private float slideDistance = 300f;

    public enum SlideDirection
    {
        None,
        TopToBottom,
        LeftToRight,
        RightToLeft
    }

    [System.Serializable]
    public class SlideElement
    {
        public GameObject target;
        public SlideDirection direction = SlideDirection.None;
    }

    [SerializeField] private List<SlideElement> slideElements = new List<SlideElement>();

    [Header("Keyboard Settings")]
    [SerializeField] private KeyCode toggleKey = KeyCode.Tab;

    private bool isHUDVisible = true;
    private Coroutine fadeCoroutine;

    private class UIElementData
    {
        public Graphic graphic;
        public Color originalColor;
    }

    private class SlideElementData
    {
        public GameObject target;
        public RectTransform rect;
        public Vector2 originalPosition;
        public Vector2 hiddenPosition;
        public List<UIElementData> graphics = new List<UIElementData>();
    }

    private List<UIElementData> uiElements = new List<UIElementData>();
    private List<SlideElementData> slideData = new List<SlideElementData>();

    private void Awake()
    {
        CacheUIElements();
        CacheSlideElements();
    }

    private void Start()
    {
        // Fade In hanya untuk HUD Elements
        SetFadeAlpha(0f);

        // Slide Elements mulai dari posisi tersembunyi
        SetSlidePositions(false);
        SetSlideAlpha(0f);

        fadeCoroutine = StartCoroutine(FadeIn());
    }

    private void Update()
    {
        if (Input.GetKeyDown(toggleKey))
        {
            ToggleHUD();
        }
    }

    private void CacheUIElements()
    {
        uiElements.Clear();

        foreach (GameObject hud in hudElements)
        {
            if (hud == null) continue;

            Graphic[] graphics = hud.GetComponentsInChildren<Graphic>(true);

            foreach (Graphic graphic in graphics)
            {
                UIElementData data = new UIElementData();
                data.graphic = graphic;
                data.originalColor = graphic.color;

                uiElements.Add(data);
            }
        }
    }

    private void CacheSlideElements()
    {
        slideData.Clear();

        foreach (SlideElement element in slideElements)
        {
            if (element.target == null) continue;

            RectTransform rect = element.target.GetComponent<RectTransform>();

            if (rect == null) continue;

            Vector2 offset = Vector2.zero;

            switch (element.direction)
            {
                case SlideDirection.TopToBottom:
                    offset = new Vector2(0f, slideDistance);
                    break;

                case SlideDirection.LeftToRight:
                    offset = new Vector2(-slideDistance, 0f);
                    break;

                case SlideDirection.RightToLeft:
                    offset = new Vector2(slideDistance, 0f);
                    break;
            }

            SlideElementData data = new SlideElementData();

            data.target = element.target;
            data.rect = rect;
            data.originalPosition = rect.anchoredPosition;
            data.hiddenPosition = data.originalPosition + offset;

            Graphic[] graphics = element.target.GetComponentsInChildren<Graphic>(true);

            foreach (Graphic graphic in graphics)
            {
                UIElementData graphicData = new UIElementData();
                graphicData.graphic = graphic;
                graphicData.originalColor = graphic.color;

                data.graphics.Add(graphicData);
            }

            slideData.Add(data);
        }
    }

    private IEnumerator FadeIn()
    {
        float elapsed = 0f;

        while (elapsed < fadeDuration)
        {
            elapsed += Time.deltaTime;

            float t = fadeDuration <= 0f
                ? 1f
                : Mathf.Clamp01(elapsed / fadeDuration);

            SetFadeAlpha(t);

            yield return null;
        }

        SetFadeAlpha(1f);

        fadeCoroutine = null;
    }

    private IEnumerator AnimateHUD(bool show)
    {
        float elapsed = 0f;

        Vector2[] startPositions = new Vector2[slideData.Count];
        float[] startAlphas = new float[slideData.Count];

        for (int i = 0; i < slideData.Count; i++)
        {
            startPositions[i] = slideData[i].rect.anchoredPosition;

            startAlphas[i] = slideData[i].graphics.Count > 0 &&
                slideData[i].graphics[0].graphic != null
                ? slideData[i].graphics[0].graphic.color.a
                : (show ? 0f : 1f);

            // Aktifkan hanya GameObject yang akan ditampilkan
            if (show && slideData[i].target != null)
            {
                slideData[i].target.SetActive(true);
            }
        }

        while (elapsed < fadeDuration)
        {
            elapsed += Time.deltaTime;

            float t = fadeDuration <= 0f
                ? 1f
                : Mathf.Clamp01(elapsed / fadeDuration);

            for (int i = 0; i < slideData.Count; i++)
            {
                SlideElementData data = slideData[i];

                if (data.rect == null || data.target == null) continue;

                Vector2 targetPosition = show
                    ? data.originalPosition
                    : data.hiddenPosition;

                data.rect.anchoredPosition =
                    Vector2.Lerp(startPositions[i], targetPosition, t);

                float alpha = Mathf.Lerp(
                    startAlphas[i],
                    show ? 1f : 0f,
                    t
                );

                SetElementAlpha(data, alpha);
            }

            yield return null;
        }

        for (int i = 0; i < slideData.Count; i++)
        {
            SlideElementData data = slideData[i];

            if (data.rect == null || data.target == null) continue;

            data.rect.anchoredPosition = show
                ? data.originalPosition
                : data.hiddenPosition;

            SetElementAlpha(data, show ? 1f : 0f);

            // Nonaktifkan hanya GameObject yang di-assign
            if (!show)
            {
                data.target.SetActive(false);
            }
        }

        fadeCoroutine = null;
    }

    public void ToggleHUD()
    {
        isHUDVisible = !isHUDVisible;

        if (fadeCoroutine != null)
        {
            StopCoroutine(fadeCoroutine);
            fadeCoroutine = null;
        }

        // Hanya Slide Elements yang diproses
        fadeCoroutine = StartCoroutine(AnimateHUD(isHUDVisible));
    }

    private void SetFadeAlpha(float alpha)
    {
        foreach (UIElementData data in uiElements)
        {
            if (data.graphic == null) continue;

            Color color = data.originalColor;
            color.a = data.originalColor.a * alpha;

            data.graphic.color = color;
        }
    }

    private void SetSlideAlpha(float alpha)
    {
        foreach (SlideElementData data in slideData)
        {
            SetElementAlpha(data, alpha);
        }
    }

    private void SetElementAlpha(SlideElementData data, float alpha)
    {
        foreach (UIElementData graphicData in data.graphics)
        {
            if (graphicData.graphic == null) continue;

            Color color = graphicData.originalColor;
            color.a = graphicData.originalColor.a * alpha;

            graphicData.graphic.color = color;
        }
    }

    private void SetSlidePositions(bool show)
    {
        foreach (SlideElementData data in slideData)
        {
            if (data.rect == null) continue;

            data.rect.anchoredPosition = show
                ? data.originalPosition
                : data.hiddenPosition;
        }
    }
}
