using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Menangani SFX hover/click serta efek hover tulisan (untuk tombol tanpa background kotak)
/// baik melalui pointer mouse maupun navigasi keyboard.
/// </summary>
[DisallowMultipleComponent]
public class MenuButtonSFX : MonoBehaviour,
    IPointerEnterHandler,
    IPointerExitHandler,
    IPointerClickHandler,
    ISelectHandler,
    IDeselectHandler,
    ISubmitHandler
{
    [Header("Text Hover Effect (aktif untuk tombol transparan)")]
    [SerializeField] private bool enableTextHover = true;
    [SerializeField] private Color hoverTextColor = new Color(0.68f, 0.14f, 0.10f, 1f);
    [SerializeField, Min(1f)] private float hoverScale = 1.14f;
    [SerializeField, Min(1f)] private float animSpeed = 14f;

    [Header("Image Scale Hover (opsional untuk tombol sprite tanpa SpriteSwap)")]
    [SerializeField] private bool enableScaleHover = false;
    [SerializeField, Min(1f)] private float imageHoverScale = 1.09f;

    private Selectable selectable;
    private Image buttonImage;
    private TMP_Text labelText;
    private Color normalTextColor;
    private Vector3 baseScale;
    private bool initialized;
    private bool isPointerOver;
    private bool isSelected;
    private bool useTextEffect;

    private void Awake()
    {
        EnsureInitialized();
    }

    private void OnEnable()
    {
        EnsureInitialized();
        isPointerOver = false;
        isSelected = false;
        ApplyImmediate(false);
    }

    private void EnsureInitialized()
    {
        if (initialized) return;
        initialized = true;

        selectable = GetComponent<Selectable>();
        buttonImage = GetComponent<Image>();
        labelText = GetComponentInChildren<TMP_Text>(true);
        baseScale = transform.localScale;

        if (labelText != null)
            normalTextColor = labelText.color;

        // Aktifkan efek hover tulisan otomatis jika tombol tidak memakai background kotak terlihat.
        useTextEffect = enableTextHover && labelText != null &&
            (buttonImage == null || buttonImage.color.a <= 0.05f);
    }

    public void RefreshVisualSetup(bool forceTextHover)
    {
        EnsureInitialized();
        if (labelText != null)
            normalTextColor = labelText.color;

        useTextEffect = forceTextHover ||
            (enableTextHover && labelText != null && (buttonImage == null || buttonImage.color.a <= 0.05f));

        ApplyImmediate(isPointerOver || isSelected);
    }

    public void EnableImageScaleHover(float scale = 1.09f)
    {
        EnsureInitialized();
        enableScaleHover = true;
        imageHoverScale = Mathf.Max(1f, scale);
        ApplyImmediate(isPointerOver || isSelected);
    }

    private void Update()
    {
        if (!useTextEffect && !enableScaleHover) return;

        bool interactable = selectable == null || selectable.IsInteractable();
        bool highlighted = interactable && (isPointerOver || isSelected);

        float scaleFactor = useTextEffect ? hoverScale : imageHoverScale;
        Vector3 targetScale = highlighted ? baseScale * scaleFactor : baseScale;
        transform.localScale = Vector3.Lerp(transform.localScale, targetScale, Time.unscaledDeltaTime * animSpeed);

        if (useTextEffect && labelText != null)
        {
            Color targetColor = highlighted ? hoverTextColor : normalTextColor;
            labelText.color = Color.Lerp(labelText.color, targetColor, Time.unscaledDeltaTime * animSpeed);
        }
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (selectable != null && !selectable.IsInteractable())
            return;

        isPointerOver = true;

        if (EventSystem.current != null && EventSystem.current.currentSelectedGameObject != gameObject)
            EventSystem.current.SetSelectedGameObject(gameObject);

        if (AudioManager.Instance != null)
            AudioManager.Instance.PlayButtonHover();
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        isPointerOver = false;
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (selectable != null && !selectable.IsInteractable())
            return;

        if (AudioManager.Instance != null)
            AudioManager.Instance.PlayButtonClick();
    }

    public void OnSelect(BaseEventData eventData)
    {
        if (selectable != null && !selectable.IsInteractable())
            return;

        isSelected = true;

        // Putar SFX hover saat berpindah tombol via keyboard (Up/Down/Left/Right).
        if (!isPointerOver && AudioManager.Instance != null)
            AudioManager.Instance.PlayButtonHover();
    }

    public void OnDeselect(BaseEventData eventData)
    {
        isSelected = false;
    }

    public void OnSubmit(BaseEventData eventData)
    {
        if (selectable != null && !selectable.IsInteractable())
            return;

        if (AudioManager.Instance != null)
            AudioManager.Instance.PlayButtonClick();
    }

    private void ApplyImmediate(bool highlighted)
    {
        if (!useTextEffect && !enableScaleHover) return;
        float scaleFactor = useTextEffect ? hoverScale : imageHoverScale;
        transform.localScale = highlighted ? baseScale * scaleFactor : baseScale;
        if (useTextEffect && labelText != null)
            labelText.color = highlighted ? hoverTextColor : normalTextColor;
    }
}
