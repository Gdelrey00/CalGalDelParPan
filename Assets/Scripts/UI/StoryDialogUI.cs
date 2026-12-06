using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Visual-novel style story scene shown when a new map is reached (per the character reference:
// background art, a character portrait and a speech box). Click / Space / Enter advances,
// ESC skips the whole scene.
public class StoryDialogUI : MonoBehaviour
{
    public GameObject root;
    public Image background;
    public Image portrait;
    public GameObject portraitFrame;
    public TMP_Text speakerText;
    public GameObject speakerTag;
    public TMP_Text bodyText;
    public TMP_Text mapTitle;
    public TMP_Text continueHint;
    public float charactersPerSecond = 45f;

    public void Play(MapDefinition map, Action onDone)
    {
        // the panel starts hidden; it must be active before its coroutine can run
        root.SetActive(true);
        var group = root.GetComponent<CanvasGroup>();
        if (group != null) group.alpha = 0f;
        StartCoroutine(Run(map, onDone));
    }

    bool advanceRequested, skipRequested;

    // Hook these to on-screen buttons if needed (also used by automated play-tests).
    public void Advance() => advanceRequested = true;
    public void Skip() => skipRequested = true;

    bool AdvancePressed()
    {
        bool requested = advanceRequested;
        advanceRequested = false;
        return requested || Input.GetMouseButtonDown(0) || Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return);
    }

    bool SkipPressed()
    {
        bool requested = skipRequested;
        skipRequested = false;
        return requested || Input.GetKeyDown(KeyCode.Escape);
    }

    IEnumerator Run(MapDefinition map, Action onDone)
    {
        background.sprite = map.storyBackground;
        portrait.sprite = map.storyPortrait;
        portrait.preserveAspect = true;
        mapTitle.text = map.displayName.ToUpperInvariant();
        var group = root.GetComponent<CanvasGroup>();

        // fade in
        for (float t = 0; t < 0.4f; t += Time.unscaledDeltaTime)
        {
            if (group != null) group.alpha = t / 0.4f;
            yield return null;
        }
        if (group != null) group.alpha = 1f;

        bool skipped = false;
        advanceRequested = skipRequested = false;
        foreach (var line in map.story)
        {
            bool narration = string.IsNullOrEmpty(line.speaker);
            portraitFrame.SetActive(!narration);
            speakerTag.SetActive(!narration);
            speakerText.text = narration ? "" : line.speaker.ToUpperInvariant();
            bodyText.fontStyle = narration ? FontStyles.Italic : FontStyles.Bold;
            bodyText.text = line.text;
            bodyText.maxVisibleCharacters = 0;
            continueHint.alpha = 0f;
            yield return null;

            int total = line.text.Length;
            float shown = 0f;
            while (bodyText.maxVisibleCharacters < total)
            {
                if (SkipPressed()) { skipped = true; break; }
                if (AdvancePressed()) { bodyText.maxVisibleCharacters = total; yield return null; break; }
                int before = bodyText.maxVisibleCharacters;
                shown += Time.unscaledDeltaTime * charactersPerSecond;
                bodyText.maxVisibleCharacters = Mathf.Min(total, Mathf.FloorToInt(shown));
                if (bodyText.maxVisibleCharacters != before && bodyText.maxVisibleCharacters % 2 == 0)
                    AudioManager.Play(Sfx.Typewriter, 0.6f, 0.15f);
                yield return null;
            }
            if (skipped) break;
            bodyText.maxVisibleCharacters = total;

            while (!AdvancePressed())
            {
                if (SkipPressed()) { skipped = true; break; }
                continueHint.alpha = 0.55f + 0.45f * Mathf.Sin(Time.unscaledTime * 5f);
                yield return null;
            }
            if (skipped) break;
            AudioManager.Play(Sfx.UiClick, 0.5f, 0f);
            yield return null;
        }

        for (float t = 0; t < 0.35f; t += Time.unscaledDeltaTime)
        {
            if (group != null) group.alpha = 1f - t / 0.35f;
            yield return null;
        }
        root.SetActive(false);
        onDone?.Invoke();
    }
}
