using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Memutar SFX hover dan click dari AudioManager ketika pointer berinteraksi dengan Button UI.
/// </summary>
[DisallowMultipleComponent]
public class MenuButtonSFX : MonoBehaviour, IPointerEnterHandler, IPointerClickHandler
{
    private Selectable selectable;

    private void Awake()
    {
        selectable = GetComponent<Selectable>();
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (selectable != null && !selectable.IsInteractable())
            return;

        if (AudioManager.Instance != null)
            AudioManager.Instance.PlayButtonHover();
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (selectable != null && !selectable.IsInteractable())
            return;

        if (AudioManager.Instance != null)
            AudioManager.Instance.PlayButtonClick();
    }
}
