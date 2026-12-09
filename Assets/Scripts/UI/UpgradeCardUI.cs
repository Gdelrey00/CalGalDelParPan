using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// One upgrade card on the upgrade selection screen: rarity frame and ribbon, icon, name,
// "current -> new" value, description, stack count and a SELECT button. The whole card is the
// button (a big target for touch). Handles its own entrance, hover and selection animation
// (unscaled time, because the game is frozen while the screen is open).
public class UpgradeCardUI : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler
{
    public Button button;
    public CanvasGroup group;
    public RectTransform content;   // animated part (the root keeps its layout position)
    public Image frame;             // rarity-coloured border
    public Image ribbon;            // rarity-coloured strip at the top
    public Image glow;              // rarity-coloured glow shown on hover / selection
    public TMP_Text rarityText;
    public Image icon;
    public TMP_Text nameText;
    public TMP_Text statText;
    public TMP_Text descriptionText;
    public TMP_Text stacksText;
    public Image selectButton;
    public TMP_Text selectLabel;

    public event Action<UpgradeCardUI> Clicked;

    float appear;          // 0..1 entrance progress
    float appearDelay;
    bool hovered, pressed;
    bool interactive;
    int state;             // 0 idle, 1 chosen, 2 not chosen
    float stateTime;
    Color rarityColor = Color.white;

    void Awake()
    {
        if (button != null) button.onClick.AddListener(() => { if (interactive) Clicked?.Invoke(this); });
    }

    public void Setup(UpgradeData data, UpgradeEffects.Preview preview, Color color, float delay)
    {
        rarityColor = color;
        frame.color = color;
        ribbon.color = color;
        if (glow != null) glow.color = new Color(color.r, color.g, color.b, 0f);
        rarityText.text = UpgradeDatabase.RarityName(data.rarity);
        icon.sprite = data.icon;
        icon.enabled = data.icon != null;
        nameText.text = data.displayName.ToUpperInvariant();
        statText.text = preview.label.ToUpperInvariant() + "  <color=#FFFFFF>" + preview.current + "</color> " + UpgradeEffects.Arrow + " <color=#FFD84A>" + preview.next + "</color>";
        descriptionText.text = data.Description;
        int owned = UpgradeRunState.Stacks(data.type);
        stacksText.text = data.Unlimited ? "REPEATABLE" : "STACKS  " + (owned + 1) + " / " + data.maxStacks;

        appear = 0f;
        appearDelay = delay;
        hovered = pressed = false;
        state = 0;
        SetInteractive(false);
        Apply();
    }

    public void SetInteractive(bool on)
    {
        interactive = on;
        if (button != null) button.interactable = on;
    }

    public void MarkChosen(bool chosen)
    {
        state = chosen ? 1 : 2;
        stateTime = 0f;
        SetInteractive(false);
    }

    void Update()
    {
        float dt = Time.unscaledDeltaTime;
        if (appearDelay > 0f) appearDelay -= dt;
        else appear = Mathf.MoveTowards(appear, 1f, dt / 0.35f);
        stateTime += dt;
        Apply();
    }

    void Apply()
    {
        float k = Mathf.SmoothStep(0f, 1f, appear);
        float scale = 1f;
        float alpha = k;
        float glowAlpha = 0f;
        if (state == 1)
        {
            // chosen: pop and glow
            scale = 1.1f + Mathf.Sin(Mathf.Min(stateTime, 0.3f) / 0.3f * Mathf.PI) * 0.06f;
            glowAlpha = 0.85f;
        }
        else if (state == 2)
        {
            scale = 0.92f;
            alpha = Mathf.Lerp(1f, 0.3f, Mathf.Clamp01(stateTime / 0.25f));
        }
        else
        {
            if (hovered && interactive) { scale = pressed ? 1.0f : 1.06f; glowAlpha = 0.55f; }
        }

        if (content != null)
        {
            content.anchoredPosition = new Vector2(0f, Mathf.Lerp(-140f, 0f, k));
            float s = Mathf.Lerp(0.85f, 1f, k) * scale;
            content.localScale = Vector3.Lerp(content.localScale, Vector3.one * s, 1f - Mathf.Exp(-20f * Time.unscaledDeltaTime));
            if (appear < 1f) content.localScale = Vector3.one * s;
        }
        if (group != null) group.alpha = alpha;
        if (glow != null)
        {
            var c = glow.color;
            c.a = Mathf.MoveTowards(c.a, glowAlpha, Time.unscaledDeltaTime * 4f);
            glow.color = c;
        }
        if (selectButton != null) selectButton.color = hovered && interactive ? Color.Lerp(Color.white, rarityColor, 0.35f) : Color.white;
    }

    public void OnPointerEnter(PointerEventData e)
    {
        hovered = true;
        if (interactive) AudioManager.Play(Sfx.UiHover, 0.6f, 0f);
    }

    public void OnPointerExit(PointerEventData e)
    {
        hovered = false;
        pressed = false;
    }

    public void OnPointerDown(PointerEventData e) => pressed = true;
}
