using TMPro;
using UnityEngine;

// Shows keyboard/mouse wording or touch wording on a text label, following the current input mode
// (e.g. "ESC or P to resume" vs "Tap RESUME").
[RequireComponent(typeof(TMP_Text))]
public class InputHintText : MonoBehaviour
{
    [TextArea] public string desktopText;
    [TextArea] public string touchText;

    TMP_Text label;
    bool? shownTouch;

    void Awake() => label = GetComponent<TMP_Text>();
    void OnEnable() => Refresh();
    void Update() => Refresh();

    void Refresh()
    {
        bool touch = GameInput.TouchMode;
        if (shownTouch == touch) return;
        shownTouch = touch;
        label.text = touch ? touchText : desktopText;
    }
}
