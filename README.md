# CalGalDelParPan — San Vicente Survival Shooter

A 2D top-down shooter for PC built in **Unity 6 (6000.6.11f1, URP 2D)**, implemented from the team's
`documentation.pdf` (Game Design Document) and `character_reference.pdf`.

San Vicente has been overrun. Play as **Adul**, the masked survivor, and fight across 10 levels on 3 maps
— the **School & Plaza**, the **Hospital District** and the **Police Station & Boardwalk** — beating a mini boss on
Level 5, the hospital boss on Level 7 and the final boss on Level 10.

Developers (from the GDD): Cala-or · Delos Reyes · Galapon · Panotolan · Parpan

**▶ Play in your browser: <https://calgaldelparpan.vercel.app>**
(desktop, phone or tablet; landscape on touch devices; the first load downloads about 33 MB)

---

## 1. Install and run (group members, read this first)

### What you need

| Tool | Version | Why |
|---|---|---|
| **Unity Editor** | **6000.6.11f1** exactly, installed through Unity Hub | The project, URP 17.6 and its packages were made with this version. An older Unity 6 (for example 6000.0 LTS) can fail to compile and show an empty game. |
| **Git** | any recent version | To clone and pull the project |
| **Git LFS** | 3.x ([git-lfs.com](https://git-lfs.com); included with Git for Windows and GitHub Desktop) | **Every image, sound and font (142 files) is stored with Git LFS.** Without it you get tiny placeholder files and every sprite, map and sound is missing. |

Unity downloads the packages listed in `Packages/manifest.json` (URP, TextMesh Pro, Input System…) by itself the
first time the project opens. Nothing else needs installing.

### First-time setup

Clone into a **short folder path** such as `C:\Projects`. Windows has a 260-character path limit, and some of
Unity's package files are deeply nested inside `Library/`.

```powershell
git lfs install
cd C:\Projects
git clone https://github.com/Gdelrey00/CalGalDelParPan.git
cd CalGalDelParPan
git lfs pull
```

> **Do not use GitHub's green "Code → Download ZIP" button.** The ZIP contains Git LFS placeholders instead of the
> real images and audio, so the game opens with an empty scene.

Then:

1. **Unity Hub → Add → Add project from disk** and pick the `CalGalDelParPan` folder (the one containing `Assets/`,
   `Packages/` and `ProjectSettings/`). Hub should show **6000.6.11f1** next to it; install that version if Hub asks.
2. Open the project. The first import takes several minutes while Unity builds its `Library` cache.
3. The **Main Menu** scene opens automatically. If it doesn't, open `Assets/Scenes/MainMenu.unity`
   (or use the menu **CalGalDelParPan → Open Main Menu Scene**).
4. Press **Play**. To jump straight into Level 1 you can instead open `Assets/barilgame.unity` (the GDD's scene name) and press Play.
5. Optional: run **CalGalDelParPan → Check Project Setup**. Every line should say **OK**.

> **Why was the scene blank before?** Unity stores "the last scene you had open" in the `Library` folder, which
> is not on GitHub. A fresh clone therefore opens an empty **Untitled** scene even though all the scenes are there.
> The project now opens the Main Menu automatically in that case. If the scene still looks empty or sprites are
> missing, see *Troubleshooting* below.

### Getting updates

```powershell
git switch main
git pull
git lfs pull
```

Close Unity before pulling changes to scenes, or let Unity reload the scene when it asks.

### Git workflow for the group

- `main` always holds the working game. Don't commit to it directly; work on a branch:
  ```powershell
  git switch main
  git pull
  git switch -c your-name/what-you-are-doing
  ```
- Commit often, with **both** each asset and its `.meta` file (Unity's ID for the asset). A missing `.meta` breaks
  every reference to that asset on other people's computers.
- Save the scene in Unity (**Ctrl+S**) before committing; unsaved scene changes are not in the file.
- Push your branch and open a Pull Request into `main`:
  ```powershell
  git add -A
  git commit -m "Describe the change"
  git push -u origin your-name/what-you-are-doing
  ```
- Avoid two people editing the same scene (`barilgame.unity`, `MainMenu.unity`) at the same time. Scene merges
  are painful. Tell the group before you edit a scene.
- **CalGalDelParPan → Build Everything** regenerates both scenes from code. Run it only if you mean to, and commit
  the result.
- Never force-push (`git push --force`) to `main`.
- Never commit `Library/`, `Temp/`, `Logs/`, `UserSettings/`, `obj/`, `Build/`, `*.csproj` or `*.sln`; `.gitignore`
  already excludes them.

### Troubleshooting

| Symptom | Cause | Fix |
|---|---|---|
| Empty scene called **Untitled**, Hierarchy only shows a camera or nothing | No scene opened yet (fresh `Library`) | Open `Assets/Scenes/MainMenu.unity`, or **CalGalDelParPan → Open Main Menu Scene** |
| Scene opens but there are no characters, maps, icons or sounds; Console says files are "Git LFS placeholders" or "Could not create asset from … .png" | Git LFS files weren't downloaded (no Git LFS, or Download ZIP) | `git lfs install` then `git lfs pull` in the project folder; return to Unity |
| A `.png` in `Assets/Art` is only about 130 bytes | Same as above | Same as above |
| Many red compile errors; nothing works | Wrong Unity version | Open with **6000.6.11f1** from Unity Hub |
| "Missing (Script)" on objects, or pink or missing sprites after pulling | Someone committed an asset without its `.meta`, or you have local unsaved changes | `git status`, then `git pull` again; ask the author to commit the `.meta` files |
| Packages fail to resolve | First open needs internet access to download Unity packages | Connect to the internet and reopen the project; if it persists, delete the `Library` folder (not tracked) and reopen |
| Console shows `DirectoryNotFoundException` / `FileNotFoundException` for a file under `Library\PackageCache\…` | The project folder path is too long for Windows (260-character limit) | Move or clone the project to a short path such as `C:\Projects\CalGalDelParPan` |
| Text shows as squares or is missing | TextMesh Pro font not imported | The font is in the repository under `Assets/TextMesh Pro`; run `git lfs pull` |

**Play in a web browser / deploy to Vercel:** see [DEPLOYMENT.md](DEPLOYMENT.md) (menu **CalGalDelParPan → Build Web (WebGL for Vercel)**).

**Build a standalone game:** File → Build Profiles → Windows → Build. The scene list is already set:
`Scenes/MainMenu` (index 0) then `barilgame` (index 1).

### Controls

| Action | Keyboard & mouse | Touch (phones and tablets) |
|---|---|---|
| Move | WASD / Arrow keys | **Left stick** (bottom-left; touch anywhere on the left side) |
| Aim | Mouse | **Right stick** (bottom-right) |
| Shoot | Left click or Ctrl (hold for automatic fire) | Push the right stick **past half-way**; release to stop |
| Reload | R (it also reloads automatically when the magazine is empty) | **RELOAD** button |
| Pause / back | Esc or P (in browser fullscreen the first Esc leaves fullscreen) | **II** button (top-right) |
| Advance / skip a story line | Click / Space / Enter; Esc skips | Tap; **SKIP >>** (top-right) skips |
| Revive the support companion | Stand next to it and hold E | Stand next to it and hold **REVIVE** (appears only then) |
| Menus, Resume, Restart, Settings | Mouse | Tap the buttons |

**One game for every device.** The same build and URL work on desktop browsers, phones and tablets:

- **Switching controls.** The game picks the controls automatically. A touch shows the on-screen sticks; pressing a key or moving a mouse hides them again (hybrid laptops and tablets with keyboards). **Settings → CONTROLS** cycles *Auto → Touch → Keyboard & Mouse* to force one.
- **Simultaneous touch.** Both sticks and the buttons can be held at the same time, so you can move and shoot together.
- **Landscape only on touch devices.** In portrait the page shows *"Please rotate your device to landscape mode for the best gaming experience."* and the game pauses. It resumes automatically in landscape.
- **Touch-mode HUD.** In touch mode the health, companion and ammo panels move to the top corners so your thumbs don't cover them, and the whole UI is drawn larger on small screens.
- **Settings → GRAPHICS** (*Low / Medium / High*) reduces visual effects and caps Low at 30 FPS for older phones. It never changes gameplay or difficulty. The default is Medium on phones and tablets, High elsewhere.
- **Leaving the game.** Switching tab or app pauses the game, and held controls are released.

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

### Support companion (emergency reinforcement)

An AI ally, drawn from the team's companion reference photo, is sent in when a fight gets hard.
It never appears at the start of a run.

- **When it arrives.** Any one of these summons it, from Level 2 onward:
  - your health drops to 30% or lower;
  - 5 or more enemies are within about 3 units of you for ¾ of a second;
  - on a level flagged as difficult (4, 7, 9 and 10), the wave ramps up (45% of the kill quota reached);
  - on a difficult boss level (7 and 10), 2.5 s after the boss fight starts.
- **Arrival.** It beams in at a safe, walkable spot near you, behind you and away from enemies. A
  **"SUPPORT REINFORCEMENT ARRIVED!"** notification shows why it came and how many reinforcements are left.
- **Limits.** One companion at a time, one per level and 4 per run. Retry Level refunds that level's reinforcement.
  It stays until the level is cleared (then it beams out) or it is incapacitated.
- **Movement.** It follows you, standing behind and to one side of where you aim so it never blocks your shots.
  It does not collide with you, finds its way around buildings, warps back if it gets far away, and returns to
  your side when there are no enemies around.
- **Combat.** It targets enemies near you, threats closest to you first, then fights the boss.
  - It fires one shot every 0.5 s (0.8 s at bosses), compared with the player's 0.16 s, so it deals roughly a quarter of your damage.
  - It only engages enemies within 8 units of you, so it helps rather than clearing the level for you.
  - There is no friendly fire either way.
- **Healing.**
  - When your health is **below 50%** it moves into range, channels briefly and restores **exactly 3 HP**, never above your max.
  - A green "+3 HP" (or the smaller amount needed) floats above you, with green particles and a chime.
  - Heals have a **10-second cooldown**.
  - At critical health (30% or lower) it stops shooting and rushes to heal you.
- **Survival.**
  - It has its own 8 HP. Enemies hurt it by touching it and with their projectiles.
  - At 0 HP it falls down and greys out, and stops shooting and healing.
  - **Stand next to it and hold E for 1.6 s** to revive it at half health.
- **HUD.** While a companion is active, a panel above your health bar shows its portrait, health, heal-cooldown dial
  and status ("HEAL READY", "HEALING…", "DOWN · HOLD E", "REVIVING 60%"). The panel is hidden the rest of the time.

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
    Companion/ CompanionController (reusable ally AI), CompanionManager (summon rules), CompanionHUD, CompanionData
    FX/        FXManager, CharacterAnimator, SimpleParticle
    UI/        UIManager, HealthBarUI, StoryDialogUI, MainMenuController, SettingsPanel, UIButtonFX, MenuBackground
    Editor/    GameBuilder (menu: CalGalDelParPan > Build Everything / Rebuild Data),
               ProjectSetupCheck (opens the Main Menu on a fresh clone, detects missing Git LFS files)
  Data/        ScriptableObject configs: Enemies/, Bosses/, Levels/Level_01..10, Maps/, Companion/SupportCompanion
  Prefabs/     Bullet, EnemyBullet, Enemy, Boss, PickUp, SupportCompanion
  Resources/   GameAssets.asset (runtime registry for prefabs, sprites, font)
  Art/         Characters/, Portraits/, Story/, Maps/, Pixel/, UI/, Fonts/
  Audio/       SFX/ (24 clips), Music/ (menu, school, hospital, police, boss)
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
| Collision system | Physics layers Player / Enemy / Wall / Pickup / Boss / Companion with a custom collision matrix; bullets use `CircleCast` against layer masks (`Layers` in `GameSettings.cs`); `MapRuntime` builds wall colliders from data |
| Game manager | `GameManager`: game state, score, pause, game over, victory, scene flow |
| Level manager | `LevelManager`: 10-level loop, map switching, story, boss levels, checkpoints |
| Audio manager | `AudioManager`: pooled SFX, music cross-fade, volume settings |
| UI manager | `UIManager`: HUD, boss bar, banners, damage flash, end panels; `StoryDialogUI`, `MainMenuController`, `SettingsPanel` |
| Asset manager | `GameAssets` (Resources registry), plus the `GameBuilder` editor pipeline |
| Support companion | `CompanionManager` (summon conditions, safe spawn point, limits, level hooks), `CompanionController` (reusable ally AI: follow, pathfinding, targeting, healing, downed and revive; driven by a `CompanionData` asset), `CompanionHUD` |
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
- **Support companion** (`Assets/Data/Companion/SupportCompanion.asset`): every summon condition (and toggles for each),
  earliest level, per-level and per-run limits, movement speed and follow distances, attack damage, fire rate, range and
  leash, heal amount, cooldown, threshold and range, companion health, and revive key, time and range.
  Mark a level as hard with **Difficult Level** on its `Level_XX` asset.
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
| Support companion sprite and HUD portrait | Companion reference photo supplied by the team (`Tools/AssetGen/source/companion.png`) | Cut out as a sticker with a green outline and white rim, so it reads as an ally. The portrait is a head-and-shoulders crop. |
| Heal "+" particle, heal icon | Procedural (`generate_art.py`) | Original pixel art |
| Gun, bullet tracer, orbs, muzzle flash, sparks, rings, shadow, crosshair, pickups | Procedural (`generate_art.py`) | Original pixel art |
| UI: panels, buttons, bars, heart / boss heart / skull / bullet icons, checker trim, vignette | Procedural (`generate_art.py`) | Original pixel art |
| 24 sound effects (including companion heal, arrival, downed and revive), 5 music loops | Synthesized (`generate_audio.py`) | Original chiptune-style audio |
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
| Companion: no summon on Level 1 even at 3 HP (earliest level 2) | Pass |
| Companion: low health (3/10) on Level 2 → summoned next to the player with the "SUPPORT REINFORCEMENT ARRIVED!" notification | Pass |
| Companion: "surrounded" trigger during real play on Level 4 | Pass |
| Companion: Level 7 boss → summoned 2.5 s into the fight; shoots the boss | Pass |
| Companion heal: 4 → 7 HP and 1 → 4 HP (exactly +3), "+3 HP" pop-up, 10 s cooldown shown in the HUD | Pass |
| Companion shoots nearby enemies with green tracers; no damage to the player | Pass |
| Companion collision: walls and enemies yes; player, pickups and boss no | Pass |
| Companion downed at 0 HP: falls over, stops shooting and healing, "DOWN · HOLD E" in the HUD and above it | Pass |
| Companion revived at 4/8 HP and fights again | Pass (revive step called directly; the E-key hold itself could not be simulated from the CLI) |
| Companion beams out on level clear; none carried into the next level; HUD panel hidden | Pass |
| Retry Level refunds the level's reinforcement; no summon once the run's 4 are used | Pass |

Fresh-clone test (to reproduce what a group member gets):

| Check | Result |
|---|---|
| Clone without Git LFS (`GIT_LFS_SKIP_SMUDGE=1`) | `player.png` is a 130-byte text pointer: **this is the missing-sprites cause** |
| Clone with Git LFS | All 142 LFS files downloaded (`player.png` 48,969 bytes); working tree matches `main` |
| First import in batch mode, then **Check Project Setup** | All checks OK: Unity 6000.6.11f1, no LFS placeholders, build scenes, all sprites load, no missing scripts, GameAssets wired; packages restored from the Unity registry |
| Clone opened in the editor with no remembered scene (`sceneSetups: []`) | Opens **MainMenu** automatically, instead of the blank Untitled scene |
| Play from the clone | Main menu, story, Level 1 (player, enemies, map, HUD), Level 7 boss with boss bar and support companion, pause and resume, the Level 7 → 8 map change with its story, game over, and the final boss → victory (checkpoint reset, high score saved) |
| Console in the clone | No errors from game code. Errors seen came from the test clone's very long folder path (Windows path limit) and from Unity's URP package import |

Bugs found and fixed during testing:
- Semi-transparent UI looked too faint because the project renders in Linear colour space. Overlay alphas are now corrected in the builder and the panels are opaque.
- The boss could still take damage and award points after the player died, and boss adds could kill the player during the boss's death animation. The boss now ignores damage outside active play, its death clears the adds and protects the player, and score is locked after Game Over or Victory.
- The story coroutine could not start on an inactive panel.
- On the main menu, the QUIT button overlapped the "HIGH SCORE" line whenever the CONTINUE button was shown. The button column now starts higher.

## 9. Known limitations

- Characters are single cut-out images animated procedurally. There are no hand-drawn walk cycles or directional sprite sheets; sprites flip to face the aim direction.
- Map collision uses rectangles fitted by hand to the map images, so some small props (trees, cars, benches) can be walked through.
- The map's aspect ratio (≈1.56) differs from 16:9, so boss fights show thin side margins.
- Only keyboard and mouse are supported, using the legacy Input Manager (Active Input Handling = Both).
- Music and SFX are synthesized and simple compared to composed audio.
- There are no automated tests; verification was play-testing in the Editor. The standalone Windows build was not tested.
- Running **Build Everything** overwrites the scenes. The original `barilgame` scene is still in git (commit `5c8d62c`):
  `git checkout 5c8d62c -- Assets/barilgame.unity`.
- The support companion follows the player using the enemies' flow field, which always leads to the player. It can briefly hug a
  wall before going around, and it warps back if it is more than 14 units away.
- Enemies don't deliberately hunt the companion. They hurt it when they bump into it or when their shots hit it.
- Errors in the Editor console about "connection.state_change" come from the Unity AI Assistant package, not the game.
