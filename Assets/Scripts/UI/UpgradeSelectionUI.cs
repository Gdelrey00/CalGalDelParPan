using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// The "LEVEL X COMPLETE - choose one upgrade" screen shown by the UpgradeManager.
// Mouse: click a card (or press 1, 2, 3). Touch: tap a card. Input is ignored for a moment after
// the screen opens, and the first choice locks every card, so a stray or double tap can't pick
// twice. With no eligible upgrades left it shows a CONTINUE button instead.
public class UpgradeSelectionUI : MonoBehaviour
{
    public GameObject root;
    public CanvasGroup rootGroup;
    public TMP_Text title;
    public TMP_Text subtitle;
    public RectTransform cardRow;
    public UpgradeCardUI[] cards;
    public float cardWidth = 440f;
    public float cardSpacing = 50f;
    public GameObject emptyGroup;
    public Button continueButton;
    public TMP_Text hint;

    public bool IsOpen { get; private set; }

    List<UpgradeData> choices;
    Action<UpgradeData> onPicked;
    bool accepting, decided;
    float openTime;
    float inputDelay;

    void Awake()
    {
        if (cards != null)
            foreach (var c in cards)
                if (c != null) c.Clicked += OnCardClicked;
        if (continueButton != null) continueButton.onClick.AddListener(ContinueWithout);
        if (root != null) root.SetActive(false);
    }

    public void Show(int clearedLevel, List<UpgradeData> options, UpgradeDatabase db, Action<UpgradeData> picked)
    {
        choices = options;
        onPicked = picked;
        decided = false;
        accepting = false;
        IsOpen = true;
        openTime = Time.unscaledTime;
        inputDelay = db != null ? db.inputDelay : 0.6f;

        root.SetActive(true);
        if (rootGroup != null) rootGroup.alpha = 0f;
        title.text = "LEVEL " + clearedLevel + " COMPLETE!";
        subtitle.text = options.Count > 0 ? "CHOOSE ONE UPGRADE" : "NO UPGRADES LEFT TO TAKE";

        var stats = PlayerStats.Instance;
        PlayerHealth player = stats != null ? stats.GetComponent<PlayerHealth>() : null;
        int n = options.Count;
        for (int i = 0; i < cards.Length; i++)
        {
            bool on = i < n;
            cards[i].gameObject.SetActive(on);
            if (!on) continue;
            var rt = (RectTransform)cards[i].transform;
            rt.anchoredPosition = new Vector2((i - (n - 1) * 0.5f) * (cardWidth + cardSpacing), 0f);
            var preview = stats != null ? UpgradeEffects.GetPreview(options[i], stats, player) : new UpgradeEffects.Preview { label = "", current = "", next = "" };
            cards[i].Setup(options[i], preview, db != null ? db.RarityColor(options[i].rarity) : Color.white, 0.12f + i * 0.09f);
        }
        if (emptyGroup != null) emptyGroup.SetActive(n == 0);
        if (continueButton != null) continueButton.interactable = false;
        FitRow(n);
        AudioManager.Play(Sfx.LevelStart, 0.6f, 0f);
    }

    void Update()
    {
        if (!IsOpen) return;
        if (rootGroup != null && !decided) rootGroup.alpha = Mathf.MoveTowards(rootGroup.alpha, 1f, Time.unscaledDeltaTime / 0.2f);

        if (!accepting && !decided && Time.unscaledTime - openTime >= inputDelay)
        {
            accepting = true;
            foreach (var c in cards) if (c.gameObject.activeSelf) c.SetInteractive(true);
            if (continueButton != null) continueButton.interactable = true;
        }
        if (!accepting) return;

        // keyboard shortcuts 1 / 2 / 3 (and Enter to continue when there is nothing to pick)
        if (choices != null)
        {
            for (int i = 0; i < choices.Count && i < 9; i++)
                if (Input.GetKeyDown(KeyCode.Alpha1 + i) || Input.GetKeyDown(KeyCode.Keypad1 + i)) { Pick(i); return; }
            if (choices.Count == 0 && (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter))) ContinueWithout();
        }
    }

    void FitRow(int n)
    {
        // shrink the row on narrow or short screens (4:3 tablets, phones in landscape) so all cards stay visible
        if (cardRow == null) return;
        var canvas = cardRow.GetComponentInParent<Canvas>();
        Rect area = canvas != null ? ((RectTransform)canvas.transform).rect : new Rect(0, 0, 1920f, 1080f);
        float row = Mathf.Max(1, n) * cardWidth + Mathf.Max(0, n - 1) * cardSpacing;
        float fitWidth = (area.width - 80f) / row;
        float fitHeight = (area.height - 380f) / cardRow.rect.height; // room left under the title and above the hint
        cardRow.localScale = Vector3.one * Mathf.Clamp(Mathf.Min(fitWidth, fitHeight), 0.5f, 1f);
    }

    void LateUpdate()
    {
        if (IsOpen && choices != null) FitRow(choices.Count);
    }

    void OnCardClicked(UpgradeCardUI card)
    {
        int i = Array.IndexOf(cards, card);
        if (i >= 0) Pick(i);
    }

    void Pick(int index)
    {
        if (!accepting || decided || choices == null || index < 0 || index >= choices.Count) return;
        decided = true;
        accepting = false;
        for (int i = 0; i < cards.Length; i++)
            if (cards[i].gameObject.activeSelf) cards[i].MarkChosen(i == index);
        onPicked?.Invoke(choices[index]); // applied immediately; the HUD updates behind the screen
        StartCoroutine(Close(0.75f));
    }

    public void ContinueWithout()
    {
        if (!accepting || decided) return;
        decided = true;
        accepting = false;
        if (continueButton != null) continueButton.interactable = false;
        onPicked?.Invoke(null);
        StartCoroutine(Close(0.1f));
    }

    IEnumerator Close(float hold)
    {
        float t = 0f;
        while (t < hold) { t += Time.unscaledDeltaTime; yield return null; }
        t = 0f;
        while (t < 0.25f)
        {
            t += Time.unscaledDeltaTime;
            if (rootGroup != null) rootGroup.alpha = 1f - t / 0.25f;
            yield return null;
        }
        root.SetActive(false);
        IsOpen = false;
    }

    // ---- used by automated play-tests
    public int ChoiceCount => choices != null ? choices.Count : 0;
    public bool Accepting => accepting;
    public void PickForTest(int index) => Pick(index);
}
