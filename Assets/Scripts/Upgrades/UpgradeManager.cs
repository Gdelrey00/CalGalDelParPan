using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Attach this to an empty GameObject called "UpgradeManager" in the gameplay scene.
// Runs the level-based upgrade system:
//  - After a cleared level (not the last), LevelManager calls OfferUpgrades: the game freezes,
//    three different eligible upgrades are rolled (RaritySelector) and shown by the
//    UpgradeSelectionUI, the player picks one, it is applied once, and play continues.
//  - Runs the effects that tick during play: Regeneration (1 HP every 30 s of active play)
//    and the Berserker on/off feedback.
// The owned upgrades themselves live in UpgradeRunState so they survive scene reloads.
public class UpgradeManager : MonoBehaviour
{
    public static UpgradeManager Instance;

    public UpgradeDatabase database;
    public PlayerHealth player;
    public UpgradeSelectionUI selectionUI;

    float regenTimer;
    bool wasBerserk;
    bool offering;
    PlayerStats stats;

    public bool IsOffering => offering;
    public UpgradeDatabase Db => database != null ? database : UpgradeDatabase.I;
    // 0..1 progress to the next Regeneration tick (for the HUD)
    public float RegenProgress => UpgradeRunState.Has(UpgradeType.Regeneration) && Db != null ? Mathf.Clamp01(regenTimer / Db.regenInterval) : 0f;

    void Awake()
    {
        Instance = this;
    }

    void Start()
    {
        if (player == null)
        {
            var p = GameObject.FindGameObjectWithTag("Player");
            if (p != null) player = p.GetComponent<PlayerHealth>();
        }
        if (player != null) stats = player.GetComponent<PlayerStats>();
        wasBerserk = stats != null && stats.BerserkActive;
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
        if (offering) Time.timeScale = 1f;
    }

    // ------------------------------------------------------------------ level-clear offer
    // Rolls the cards for this screen (exposed for tests).
    public List<UpgradeData> RollChoices()
    {
        var db = Db;
        return RaritySelector.Roll(db, db != null ? db.choicesPerLevel : 3, u => UpgradeEffects.IsEligible(u, player));
    }

    public IEnumerator OfferUpgrades(int clearedLevelNumber)
    {
        if (offering || selectionUI == null || Db == null) yield break; // never two screens at once
        offering = true;

        var gm = GameManager.Instance;
        var choices = RollChoices();
        if (gm != null) gm.SetState(GameState.UpgradeSelect);
        Time.timeScale = 0f; // enemies, projectiles, timers and power-ups all stop
        Bullet.ClearEnemyProjectiles();

        bool picked = false;
        selectionUI.Show(clearedLevelNumber, choices, Db, choice =>
        {
            if (picked) return; // one upgrade per screen
            picked = true;
            if (choice != null) Select(choice);
        });
        while (!picked || selectionUI.IsOpen) yield return null;

        Time.timeScale = 1f;
        if (gm != null) gm.SetState(GameState.Transition);
        offering = false;
    }

    void Select(UpgradeData choice)
    {
        UpgradeEffects.Apply(choice, player);
        if (player != null)
        {
            Vector2 head = (Vector2)player.transform.position + Vector2.up * 1.1f;
            FXManager.Popup(head, choice.displayName.ToUpperInvariant() + "!", Db.RarityColor(choice.rarity), 4f, 1.4f);
            FXManager.Burst(player.transform.position, Db.RarityColor(choice.rarity), 18, 5f, 0.12f, 0.5f);
        }
        AudioManager.Play(Sfx.PowerUp, 0.9f, 0f);
    }

    // ------------------------------------------------------------------ ongoing effects
    void Update()
    {
        if (player == null || stats == null) return;
        var gm = GameManager.Instance;
        bool active = gm == null || gm.State == GameState.Playing;

        // Regeneration: counts only active gameplay (not banners, story, pause or upgrade screens)
        if (active && !player.IsDead && UpgradeRunState.Has(UpgradeType.Regeneration))
        {
            regenTimer += Time.deltaTime;
            float interval = Mathf.Max(1f, Db.regenInterval);
            if (regenTimer >= interval)
            {
                regenTimer -= interval;
                if (player.CurrentHealth < player.MaxHealth)
                {
                    player.Heal(stats.RegenAmount);
                    FXManager.Popup((Vector2)player.transform.position + Vector2.up * 0.9f, "+" + stats.RegenAmount + " HP", new Color(0.45f, 1f, 0.55f), 3.2f, 1f);
                    AudioManager.Play(Sfx.Heal, 0.5f, 0f);
                }
            }
        }

        // Berserker: the bonus itself is read per shot; this only announces the change once
        bool berserk = stats.BerserkActive;
        if (berserk != wasBerserk)
        {
            wasBerserk = berserk;
            if (berserk && !player.IsDead)
            {
                FXManager.Popup((Vector2)player.transform.position + Vector2.up * 1.2f, "BERSERK!", new Color(1f, 0.3f, 0.25f), 4f, 1.2f);
                FXManager.Burst(player.transform.position, new Color(1f, 0.3f, 0.25f), 14, 5f, 0.12f, 0.45f);
            }
        }
    }
}
