# CalGalDelParPan — San Vicente Survival Shooter

A 2D top-down shooter for PC built in **Unity 6 (6000.6.11f1, URP 2D)**, implemented from the team's
`documentation.pdf` (Game Design Document) and `character_reference.pdf`.

San Vicente has been overrun. Play as **Adul**, the masked survivor, and fight across 10 levels on 3 maps
— the **School & Plaza**, the **Hospital District** and the **Police Station & Boardwalk** — beating a mini boss on
Level 5, the hospital boss on Level 7 and the final boss on Level 10.

Developers (from the GDD): Cala-or · Delos Reyes · Galapon · Panotolan · Parpan

---

## 1. Install and run

**Requirements:** Unity Hub with **Unity 6000.6.11f1** (any Unity 6.x with URP 17 should also work), Windows PC.

1. Open Unity Hub → **Add** → select this folder (the one containing `Assets/`, `Packages/`, `ProjectSettings/`).
2. Open the project. The first import takes a few minutes.
3. Open `Assets/Scenes/MainMenu.unity` and press **Play**.
   You can also open `Assets/barilgame.unity` (the GDD's scene name) and press Play to start straight at Level 1.

**Build a standalone game:** File → Build Profiles → Windows → Build. The scene list is already set:
`Scenes/MainMenu` (index 0) then `barilgame` (index 1).

### Controls

| Action | Input |
|---|---|
| Move | WASD / Arrow keys |
| Aim | Mouse |
| Shoot | Left click or Ctrl (hold for automatic fire) |
| Reload | R (it also reloads automatically when the magazine is empty) |
| Pause / back | Esc |
| Advance a story line | Click / Space / Enter (Esc skips the scene) |

---

## 2. How the game plays

- **Main Menu** has Play, Continue (from the furthest map reached), Settings, How to Play and Quit.
- Each new map opens with a **story scene**: background art, a character portrait and a speech box with a typewriter effect.
  The lines come from the character reference: "Tinolang may pork cubes...", "Bakit amoy aso?" and "May sisig kayo yah?".
- In **normal levels** the camera follows the player, enemies spawn over time with a warning marker, and you clear the
  level by meeting the kill quota.
- In **boss levels** the camera pulls back so **the whole map is visible** ("kita lahat dapat pag boss battle"). A boss bar
  with the boss's name in red and a pixel heart appears at the top.
- Enemies drop **pickups**: Heal (+3 HP), Rapid Fire, Spread Shot and Shield (blocks one hit).
- **Game Over** freezes the game (`Time.timeScale = 0`) and shows your final score, best score, Retry Level, Restart and Main Menu.
- **Victory** follows defeating the Level 10 boss.
- The high score and the checkpoint are saved in PlayerPrefs.

| Level | Map | Objective | Enemies |
|---|---|---|---|
| 1 – 4 | School & Plaza | Defeat 12 / 18 / 24 / 30 | Underling A |
| **5** | School & Plaza | **PKK BOSS** (mini boss): fireballs, rings, charges | + Underling A adds |
| 6 | Hospital District | Defeat 30 | Underling A |
| **7** | Hospital District | **WARD BOSS**: spirals, summons | + Underling A/B adds |
| 8 – 9 | Police Station & Boardwalk | Defeat 32 / 38 | Underling B (faster, lunges) |
| **10** | Police Station & Boardwalk | **THE FINAL BOSS**: all six attack patterns, two enrage phases | + Underling B adds |

You earn 10–20 points per underling, 1,000 / 1,500 / 3,000 per boss and a `100 × level` bonus for each cleared level.

---

## 3. Folder structure

```
Assets/
  barilgame.unity            Gameplay scene (GDD name). Contains all 3 maps, the HUD, story, pause and end panels
  Scenes/MainMenu.unity      Main menu
  Scripts/
    Core/      GameManager, GameSettings (+GameSession, Layers), AudioManager, CameraController, GameAssets
    Level/     LevelManager, LevelData, MapDefinition, MapRuntime
    Player/    PlayerController, PlayerShooting, PlayerHealth
    Enemies/   Enemy, EnemyData, EnemySpawner, BossController, BossData, Pathfinder
    Combat/    Bullet, PickUp, IDamageable
    FX/        FXManager, CharacterAnimator, SimpleParticle
    UI/        UIManager, HealthBarUI, StoryDialogUI, MainMenuController, SettingsPanel, UIButtonFX, MenuBackground
    Editor/    GameBuilder (menu: CalGalDelParPan > Build Everything / Rebuild Data)
  Data/        ScriptableObject configs: Enemies/, Bosses/, Levels/Level_01..10, Maps/
  Prefabs/     Bullet, EnemyBullet, Enemy, Boss, PickUp
  Resources/   GameAssets.asset (runtime registry for prefabs, sprites, font)
  Art/         Characters/, Portraits/, Story/, Maps/, Pixel/, UI/, Fonts/
  Audio/       SFX/ (20 clips), Music/ (menu, school, hospital, police, boss)
Tools/AssetGen/
  generate_art.py            Builds Assets/Art from the reference images + procedural pixel art
  generate_audio.py          Synthesizes all SFX and music
  map_obstacles.json         Hand-fitted collision rectangles and spawn points for each map
  source/                    Images extracted from the two PDFs
Screenshots/                 Play-test captures
```

### Architecture

| Requested system | Implementation |
|---|---|
| Player manager | `PlayerController` (movement), `PlayerShooting` (weapon), `PlayerHealth` (damage, shield, death) |
| Enemy manager | `EnemySpawner` (spawning and pacing), `Enemy` (AI: chase, wind-up, lunge, shooter), `BossController` (attack patterns, phases), `Pathfinder` (flow-field around walls) |
| Weapon / projectile system | `PlayerShooting` (magazine, reload, rapid fire, spread), `Bullet` (shared by player and enemy projectiles) |
| Collision system | Physics layers Player / Enemy / Wall / Pickup / Boss with a custom collision matrix; bullets use `CircleCast` against layer masks (`Layers` in `GameSettings.cs`); `MapRuntime` builds wall colliders from data |
| Game manager | `GameManager`: game state, score, pause, game over, victory, scene flow |
| Level manager | `LevelManager`: 10-level loop, map switching, story, boss levels, checkpoints |
| Audio manager | `AudioManager`: pooled SFX, music cross-fade, volume settings |
| UI manager | `UIManager`: HUD, boss bar, banners, damage flash, end panels; `StoryDialogUI`, `MainMenuController`, `SettingsPanel` |
| Asset manager | `GameAssets` (Resources registry), plus the `GameBuilder` editor pipeline |
| VFX | `FXManager`: pooled sparks, explosions, spawn warnings, damage numbers, pop-ups; screen shake in `CameraController` |

The GDD's script names (PlayerController, PlayerShooting, PlayerHealth, Enemy, Bullet, GameManager, EnemySpawner, PickUp)
are all kept, with the GDD's behaviour as the baseline.

---

## 4. Configuration

All gameplay numbers can be edited in the Inspector without code changes:

- **Player** (`barilgame` → Player): move speed 5, acceleration, max health 10, invulnerability 0.8 s, fire rate 0.16 s,
  bullet speed and damage, magazine 12, reload 1.1 s, spread angle, power-up durations.
- **Enemies** (`Assets/Data/Enemies`): health, speed, contact damage, score, sprite, lunge or shooter ability.
- **Bosses** (`Assets/Data/Bosses`): name, health, projectile, attack pattern list, phase thresholds, score.
- **Levels** (`Assets/Data/Levels/Level_XX`): map, kill quota, spawn interval, max alive, enemy mix,
  health and speed multipliers, pickup drop chance, boss.
- **Maps** (`Assets/Data/Maps`): display name, story lines and portraits, obstacles, spawn points, music.
  After editing obstacles, right-click the map's `MapRuntime` component → **Rebuild Walls**.
- **Settings menu** (in game): music volume, SFX volume, screen shake. These are saved.

### Rebuilding generated content

- **CalGalDelParPan → Build Everything** regenerates layers, import settings, data assets, prefabs and both scenes.
  **This overwrites `barilgame.unity` and `MainMenu.unity`.** It keeps existing data assets unless you use **Rebuild Data**.
- To regenerate art or audio, run with Python 3 + Pillow, NumPy and PyMuPDF:
  `python Tools/AssetGen/generate_art.py` and `python Tools/AssetGen/generate_audio.py`.

---

## 5. Asset manifest

| Asset | Source | Notes |
|---|---|---|
| Player "Adul", Underling A and B, PKK Boss, Ward Boss (L7), Final Boss | `character_reference.pdf` (team art) | Cut out as "sticker" sprites with a white outline. The L7 card was cropped to remove its UI. The final boss's yellow background was keyed out. |
| NPC portraits (Neighbor, Nurse, Adul) | `character_reference.pdf` | Used in the story scenes |
| Story backgrounds (school, hospital, police) | `character_reference.pdf` | |
| Maps (school, hospital, police), 1400×896 | `documentation.pdf` / reference | Collision rectangles fitted by hand in `map_obstacles.json` |
| Fireball | `character_reference.pdf` | PKK Boss projectile |
| Gun, bullet tracer, orbs, muzzle flash, sparks, rings, shadow, crosshair, pickups | Procedural (`generate_art.py`) | Original pixel art |
| UI: panels, buttons, bars, heart / boss heart / skull / bullet icons, checker trim, vignette | Procedural (`generate_art.py`) | Original pixel art |
| 20 sound effects, 5 music loops | Synthesized (`generate_audio.py`) | Original chiptune-style audio |
| Font | LiberationSans SDF (TextMesh Pro default) | With a generated outline material |

> **Usage rights:** the maps and story backgrounds came from the team's PDFs. If any of them were taken from the web
> (one map file was named "800px-Map"), confirm the licence before distributing the game publicly.

---

## 6. Feature checklist against the GDD

| GDD requirement | Status |
|---|---|
| Unity 6, PC, 2D top-down | ✅ |
| Scene named `barilgame` | ✅ (plus a Main Menu scene, which the GDD suggests) |
| WASD / arrows movement via Rigidbody2D | ✅ with acceleration and knockback |
| Player aims at the mouse | ✅ with a gun pivot, aim look-ahead and an on-screen crosshair |
| Left click / Ctrl shoots from a FirePoint | ✅ |
| Bullets expire after a lifetime or when hitting a wall | ✅ |
| Enemies chase the player (FixedUpdate) and deal contact damage | ✅ with flow-field pathfinding around buildings |
| Enemies add score when killed | ✅ |
| EnemySpawner spawns over time | ✅ with ramping difficulty and spawn warnings |
| PickUp (health / ammo) | ✅ Heal, plus Rapid Fire, Spread Shot and Shield. Ammo is handled by reloading instead of ammo pickups. |
| Health bar UI | ✅ with a damage trail and low-health pulse |
| Score UI | ✅ with count-up animation and best score |
| ESC pause menu with Resume and Quit | ✅ (plus Settings and Main Menu) |
| Game Over: `timeScale = 0`, final score, Restart | ✅ (plus Retry Level and Main Menu) |
| Main Menu with Play and Quit | ✅ (plus Continue, Settings, How to Play) |
| 10 levels across 3 maps: School L1–5, Hospital L6–7, Police L8–10 | ✅ |
| Mini boss on L5, main boss on L10, win by defeating the L10 boss | ✅ |
| Underling A on L1–7, Underling B on L7–10 (character reference) | ✅ |
| Boss on L7 (character reference) | ✅ |
| Story scene per map with background, portrait and speech | ✅ |
| Camera follows the player; the whole map is visible in boss fights | ✅ |
| Boss bar with a red pixel name and a pixel heart | ✅ |

---

## 7. Assumptions

- The **L7 boss** comes from the character reference, not the GDD. It is named "WARD BOSS" because the reference gives no name.
  "PKK BOSS" is from the reference; "THE FINAL BOSS" is a placeholder title.
- The story lines beyond the three quoted lines are written for this build to give each map context.
- **Ammo pickups** were replaced by a 12-round magazine with reloading, and three power-ups were added.
- There is **no character select**, because the GDD has a single player character.
- Animations are **procedural** (bob, sway, breathing, squash on hits, hurt flash, telegraph glow, spawn and death),
  because the references contain single images rather than sprite sheets.

---

## 8. Testing results

Tested in Editor Play mode through the Unity CLI with scripted inputs, plus manual play:

| Scenario | Result |
|---|---|
| Main menu: background pan, dim and vignette, buttons, high score | Pass |
| Play → School story (typewriter, advance, skip) → Level 1 HUD | Pass |
| Enemies spawn, chase around obstacles, die, score updates | Pass |
| Shooting, magazine, auto-reload, reload bar | Pass |
| All four pickups apply (heal 7→10 HP, rapid, spread, shield timers) | Pass |
| L5 PKK Boss: full-map camera, boss bar, fireball patterns | Pass |
| L7 Ward Boss: spiral and pink-orb patterns | Pass |
| Hospital story with the Nurse portrait ("Bakit amoy aso?") | Pass |
| L7 → L8 map transition into the Police story | Pass |
| Pause menu (Esc / Resume) | Pass |
| Player death → Game Over panel, `timeScale` 0, Retry Level restores full HP at the same level | Pass |
| L10 Final Boss defeated → Victory panel, new high score saved | Pass |
| Console during play | No errors from game code |

Bugs found and fixed during testing:
- Semi-transparent UI looked too faint because the project renders in Linear colour space. Overlay alphas are now corrected in the builder and the panels are opaque.
- The boss could still take damage and award points after the player died, and boss adds could kill the player during the boss's death animation. The boss now ignores damage outside active play, its death clears the adds and protects the player, and score is locked after Game Over or Victory.
- The story coroutine could not start on an inactive panel.

## 9. Known limitations

- Characters are single cut-out images animated procedurally. There are no hand-drawn walk cycles or directional sprite sheets; sprites flip to face the aim direction.
- Map collision uses rectangles fitted by hand to the map images, so some small props (trees, cars, benches) can be walked through.
- The map's aspect ratio (≈1.56) differs from 16:9, so boss fights show thin side margins.
- Only keyboard and mouse are supported, using the legacy Input Manager (Active Input Handling = Both).
- Music and SFX are synthesized and simple compared to composed audio.
- There are no automated tests; verification was play-testing in the Editor. The standalone Windows build was not tested.
- Running **Build Everything** overwrites the scenes. The original `barilgame` scene is still in git (commit `5c8d62c`):
  `git checkout 5c8d62c -- Assets/barilgame.unity`.
- Errors in the Editor console about "connection.state_change" come from the Unity AI Assistant package, not the game.
