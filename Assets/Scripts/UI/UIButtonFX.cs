using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Game-feel for buttons: grows on hover, squashes on press, swaps to the hover sprite and plays UI sounds.
// Works while the game is paused (unscaled time).
public class UIButtonFX : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler, ISelectHandler
{
    public float hoverScale = 1.08f;
    public Sprite normalSprite;
    public Sprite hoverSprite;

    Image image;
    Vector3 target = Vector3.one;
    Button button;

    void Awake()
    {
        image = GetComponent<Image>();
        button = GetComponent<Button>();
        if (button != null) button.onClick.AddListener(() => AudioManager.Play(Sfx.UiClick, 0.8f, 0f));
    }

    void OnDisable()
    {
        target = Vector3.one;
        transform.localScale = Vector3.one;
        if (image != null && normalSprite != null) image.sprite = normalSprite;
    }

    void Update()
    {
        transform.localScale = Vector3.Lerp(transform.localScale, target, 1f - Mathf.Exp(-18f * Time.unscaledDeltaTime));
    }

    public void OnPointerEnter(PointerEventData e)
    {
        if (button != null && !button.interactable) return;
        target = Vector3.one * hoverScale;
        if (image != null && hoverSprite != null) image.sprite = hoverSprite;
        AudioManager.Play(Sfx.UiHover, 0.6f, 0f);
    }

    public void OnPointerExit(PointerEventData e)
    {
        target = Vector3.one;
        if (image != null && normalSprite != null) image.sprite = normalSprite;
    }

    public void OnPointerDown(PointerEventData e) => transform.localScale = Vector3.one * 0.94f;
    public void OnPointerUp(PointerEventData e) => target = Vector3.one * hoverScale;
    public void OnSelect(BaseEventData e) { }
}
