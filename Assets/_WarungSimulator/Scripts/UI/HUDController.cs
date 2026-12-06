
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
    private float currentAlpha = 1f;

    private class UIElementData
    {
        public Graphic graphic;
        public Color originalColor;
    }

    private class SlideElementData
    {
        public RectTransform rect;
        public Vector2 originalPosition;
        public Vector2 hiddenPosition;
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
        SetAlpha(0f);
        SetSlidePositions(false);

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

            data.rect = rect;
            data.originalPosition = rect.anchoredPosition;
            data.hiddenPosition = data.originalPosition + offset;

            slideData.Add(data);
        }
    }

    private IEnumerator FadeIn()
    {
        yield return AnimateHUD(true);
    }

    private IEnumerator AnimateHUD(bool show)
    {
        float elapsed = 0f;

        float startAlpha = currentAlpha;
        float targetAlpha = show ? 1f : 0f;

        Vector2[] startPositions = new Vector2[slideData.Count];

        for (int i = 0; i < slideData.Count; i++)
        {
            startPositions[i] = slideData[i].rect.anchoredPosition;
        }

        while (elapsed < fadeDuration)
        {
            elapsed += Time.deltaTime;

            float t = fadeDuration <= 0f
                ? 1f
                : Mathf.Clamp01(elapsed / fadeDuration);

            SetAlpha(Mathf.Lerp(startAlpha, targetAlpha, t));

            for (int i = 0; i < slideData.Count; i++)
            {
                if (slideData[i].rect == null) continue;

                Vector2 targetPosition = show
                    ? slideData[i].originalPosition
                    : slideData[i].hiddenPosition;

                slideData[i].rect.anchoredPosition =
                    Vector2.Lerp(startPositions[i], targetPosition, t);
            }

            yield return null;
        }

        SetAlpha(targetAlpha);
        SetSlidePositions(show);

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

        fadeCoroutine = StartCoroutine(AnimateHUD(isHUDVisible));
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

    private void SetAlpha(float alpha)
    {
        currentAlpha = alpha;

        foreach (UIElementData data in uiElements)
        {
            if (data.graphic == null) continue;

            Color color = data.originalColor;
            color.a = data.originalColor.a * alpha;

            data.graphic.color = color;
        }
    }
}
