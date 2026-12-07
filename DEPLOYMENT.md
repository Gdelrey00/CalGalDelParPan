# Deploying CalGalDelParPan to the web (Vercel)

The game is a **Unity 6 (6000.6.11f1, URP 2D)** project. Unity exports it for browsers as a **WebGL**
build: an `index.html`, a `Build/` folder (WebAssembly code, game data, JavaScript loader) and
`TemplateData/` (page styling). Vercel then hosts that folder as a plain static website.

Vercel cannot run Unity, so **the web build is made on a team member's computer and committed to Git**
in the `WebBuild/` folder. Vercel serves that folder and redeploys automatically whenever it changes on `main`.

```
Unity project (Assets/ …) --[CalGalDelParPan > Build Web]--> WebBuild/ --git push--> GitHub main --> Vercel (static)
```

---

## 1. Requirements

| Tool | Version | Notes |
|---|---|---|
| Unity Editor | **6000.6.11f1** | Install the **Web Build Support** module in Unity Hub (Installs → ⚙ → Add modules). |
| Git + Git LFS | any recent | See README §1. The Unity assets use LFS; the `WebBuild/` folder deliberately does **not**. |
| Python 3 | optional | Only for the local test server `Tools/Web/serve.py` (standard library only). |
| Vercel account | Hobby (free) is enough | No backend, database, functions or paid add-ons are used. |

## 2. What is in the repository for the web

| Path | Purpose |
|---|---|
| `Assets/Scripts/Editor/WebBuild.cs` | Menu **CalGalDelParPan → Build Web (WebGL for Vercel)**. Applies the web player settings below, cleans `WebBuild/`, builds, copies `vercel.json` and prints file sizes. |
| `Assets/WebGLTemplates/CalGalDelParPan/` | The page around the game: full-window canvas, loading bar, fullscreen button, error box, keyboard/scroll handling, "leave site?" guard. |
| `Tools/Web/vercel.json` | Vercel headers (copied into `WebBuild/` by every build). |
| `Tools/Web/serve.py` | Local test server that applies the same headers as Vercel. |
| `WebBuild/` | **The deployable site** (generated; commit it after each build). |
| `.gitattributes` | `WebBuild/** -filter …` keeps the build out of Git LFS so Vercel receives real files. |

### Web player settings applied by the build script

| Setting | Value | Why |
|---|---|---|
| WebGL template | `PROJECT:CalGalDelParPan` | Responsive full-window page with fullscreen button |
| Compression format | **Gzip** | Smaller download |
| Decompression fallback | **On** | The loader can decompress by itself, so the game still starts on a host that doesn't send `Content-Encoding` (no blank page) |
| Data caching | On | Returning players don't re-download the game data |
| Name files as hashes | Off | Stable file names (`WebBuild.data.unityweb` …) |
| Exception support | Explicitly thrown only | Smaller, faster code |
| Managed stripping | Low | Smaller code without stripping anything the game uses |
| Power preference | High performance | Uses the dedicated GPU on laptops |
| Scenes | `Assets/Scenes/MainMenu.unity` (start), `Assets/barilgame.unity` | From Build Profiles; the Main Menu is the startup scene |

### Browser-specific behaviour (gameplay unchanged)

- **QUIT buttons are hidden** in the browser: a web page can't close its own tab. Everything else is identical.
- **P** pauses as well as **ESC**: in browser fullscreen the first ESC press is used by the browser to leave fullscreen.
- **Ctrl** still fires (GDD control). Browsers reserve **Ctrl+W** (close tab) and **Ctrl+R** (reload), and pages can't block them.
  The page asks *"Leave site?"* before closing, but players should prefer **left click** to shoot.
- Arrow keys and Space don't scroll the page; right-click doesn't open the context menu over the game.
- Sound starts after the first click, tap or key press (browser autoplay rule).

### Phones and tablets (same build, same URL)

How it works:

| Piece | Where | What it does |
|---|---|---|
| `GameInput` | `Assets/Scripts/Core/GameInput.cs` | Single input layer. It returns the original keyboard/mouse controls on desktop, or the touch controls on phones and tablets. *Auto* mode switches to whatever the player last used: a touch, or a key press / real mouse movement. |
| `TouchControls`, `VirtualJoystick`, `TouchButton` | `Assets/Scripts/UI/` | Twin-stick controls: left stick moves, right stick aims and fires past its fire dead zone. RELOAD, Pause, and hold-to-REVIVE (only next to a downed companion). Multi-touch, with no stuck inputs. In touch mode the HUD panels move to the top corners. Size, opacity, sensitivity and dead zones are Inspector fields. |
| `WebBridge` | `Assets/Scripts/Core/WebBridge.cs` + `Assets/Plugins/WebGL/CalGalWeb.jslib` | Pauses when the tab or app is hidden or focus is lost, and releases held inputs. Pauses in portrait on touch devices and resumes in landscape. Applies the graphics setting. Tells the page where the fullscreen button may appear. |
| `ResponsiveCanvas` | `Assets/Scripts/UI/ResponsiveCanvas.cs` | Larger UI on short touch screens. The game world isn't affected. |
| Web page | `Assets/WebGLTemplates/CalGalDelParPan/` | "Please rotate your device to landscape mode…" screen in portrait. Blocks pinch/double-tap zoom, scrolling, text selection and the long-press menu over the game. Respects notches (`safe-area-inset`). Fullscreen with landscape lock where supported. |
| Settings | in game | **CONTROLS** *Auto / Touch / Keyboard & Mouse* and **GRAPHICS** *Low / Medium / High* (effects density, and a 30 FPS cap on Low). |

Performance measures:
- Bullets are pooled (`Bullet.Spawn` / `Release`); effects were already pooled.
- Particle counts follow the graphics setting.
- Render resolution is capped at 1.25× on touch devices and 1.5× on desktops.
- Tablets narrower than 16:9 zoom out slightly instead of losing the sides of the play area.
- Gameplay uses `Time.deltaTime` and `FixedUpdate`, so speed and difficulty don't depend on frame rate or device.

Engine and browser limitations:

- Unity 6 web builds need **WebGL 2**, which is available in current Chrome, Edge, Firefox and Safari (iOS/iPadOS 15+).
  Very old phones without WebGL 2 can't run the game.
- **iPhone Safari has no fullscreen API** for web pages, so the fullscreen button is hidden there. Players can use
  *Share → Add to Home Screen* to launch it without the browser bars. iPadOS and Android support fullscreen.
- **Orientation lock** only works inside fullscreen on Android Chrome. Elsewhere the rotate screen asks the player to turn the device.
- The first visit downloads about 33 MB. Later visits load from the browser cache.
- Mobile browsers limit memory. The game stays small (about 23 MB of data), but very low-end phones may still reload the page under memory pressure.
- High score, checkpoint and settings are saved in the browser (PlayerPrefs → IndexedDB), per browser and site.

## 3. Making a web build

1. Open the project in Unity **6000.6.11f1** and wait for it to finish importing.
2. Menu **CalGalDelParPan → Build Web (WebGL for Vercel)**.
   The first web build takes a long time (IL2CPP + WebAssembly compile, 10–30 min); later ones are faster.
   Unity switches the active platform to *Web* for the build. You can keep working on that platform,
   or switch back in **File → Build Profiles**.
3. A dialog lists every file in `WebBuild/` with its size. Each file must stay **under 100 MB** (GitHub's limit);
   the script flags anything larger.

Command-line alternative (Unity must be **closed**, since the project can only be open once):

```powershell
& "C:\Program Files\Unity\Hub\Editor\6000.6.11f1\Editor\Unity.exe" -batchmode -quit -projectPath "C:\Projects\CalGalDelParPan" -buildTarget WebGL -executeMethod WebBuild.BuildFromCommandLine -logFile build-web.log
```

(Adjust the Unity path to where Unity Hub installed the editor.)

## 4. Testing the build locally (before deploying)

Browsers don't load WebAssembly from `file://`, so use the local server. It applies the same headers as `vercel.json`:

```powershell
python Tools/Web/serve.py
```

Open <http://localhost:8080>. To simulate a host that ignores the headers (fallback decompression):

```powershell
python Tools/Web/serve.py 8080 --no-headers
```

Check: the loading bar reaches 100% and the Main Menu appears; Play, story, Level 1 and the HUD work;
the browser console (F12) shows no errors.

## 5. Vercel setup (one time)

Vercel dashboard → **Add New… → Project → Import Git Repository** → `Gdelrey00/CalGalDelParPan`, then:

| Setting | Value |
|---|---|
| **Framework Preset** | **Other** |
| **Root Directory** | **`WebBuild`** |
| **Build Command** | Override → **leave empty** (nothing to build; the files are already built) |
| **Output Directory** | Override → **`.`** (the root directory itself) |
| **Install Command** | Override → **leave empty** |
| Environment Variables | none |

Click **Deploy**. When it finishes, Vercel shows the URL (`https://<project-name>.vercel.app`). This project is live at **<https://calgaldelparpan.vercel.app>** (Vercel project `calgaldelparpan`).

After the first deploy, in **Project → Settings**:

- **Git → Production Branch**: `main`. Every push to `main` that changes `WebBuild/` deploys to production
  automatically. Other branches get preview URLs.
- **Git → Git Large File Storage (LFS)**: leave **off**. The web build is not in LFS.
- *(Optional)* **Git → Ignored Build Step**: choose *"Only build if there are changes in a folder"*, or use
  `git diff --quiet HEAD^ HEAD -- .` so commits that don't touch `WebBuild/` don't create deployments.
- *(Optional)* **Deployment Protection**: Hobby projects may protect preview deployments with Vercel login.
  The production URL stays public.

`WebBuild/vercel.json` (copied from `Tools/Web/vercel.json` by every build) sets the headers:

| Files | Content-Encoding | Content-Type |
|---|---|---|
| `Build/*.data.unityweb` | gzip | application/octet-stream |
| `Build/*.wasm.unityweb` | gzip | application/wasm |
| `Build/*.js.unityweb` | gzip | application/javascript |

`index.html`, `Build/*.loader.js` and `TemplateData/*` are ordinary files, and Vercel serves them with its default types.

## 6. Deploying a game update

```powershell
git switch main
git pull
git lfs pull
```

Make and test the change in Unity, then **CalGalDelParPan → Build Web (WebGL for Vercel)**, test with
`python Tools/Web/serve.py`, and commit **both** the project change and the new `WebBuild/`:

```powershell
git switch -c your-name/what-changed
git add -A
git commit -m "Describe the change; rebuild WebBuild"
git push -u origin your-name/what-changed
```

Open a Pull Request into `main`. Vercel posts a **preview URL** on the PR. Merging it deploys to production.

Rules for the group:
- Only one person rebuilds `WebBuild/` per change. Two different builds always conflict. Take one side
  (`git checkout --theirs WebBuild` or `--ours`) and rebuild.
- Never edit files inside `WebBuild/` by hand; rebuild instead.
- Rebuild after **every** gameplay change that should go live; Vercel only serves what is in `WebBuild/`.

## 7. Troubleshooting

| Symptom | Cause | Fix |
|---|---|---|
| Vercel shows **404 NOT_FOUND** | Root Directory not set to `WebBuild`, or `WebBuild/index.html` not committed | Set Root Directory to `WebBuild`; check that `WebBuild/` is on GitHub `main` |
| Blank page, console says `createUnityInstance is not defined` or 404 for `Build/...` | `Build/` folder missing or renamed | Rebuild with the menu item and commit all of `WebBuild/` |
| Console: *"Unable to parse Build/… .unityweb"* or *"Content-Encoding"* warnings | Host didn't apply the headers | `vercel.json` must be inside `WebBuild/`. The game still loads thanks to decompression fallback, just slower |
| Files in `WebBuild/` are ~130 bytes on GitHub | They were committed through Git LFS | Make sure `.gitattributes` contains the `WebBuild/** -filter …` line, then `git rm -r --cached WebBuild`, `git add WebBuild`, commit |
| Push rejected: file larger than 100 MB | A build file exceeds GitHub's limit | Reduce texture sizes / enable texture compression for Web in the import settings, then rebuild |
| Build works locally but Vercel serves an old version | Browser cache or the commit didn't include `WebBuild/` | Hard-reload (Ctrl+F5); check the latest Vercel deployment's commit |
| No sound | Browser autoplay rule | Click or press a key once |
| Tab closes when shooting with Ctrl+W | Browser shortcut, can't be blocked | Shoot with the mouse; the page asks before leaving |
| Text/sprites missing in the editor before building | Git LFS not pulled | `git lfs install`, `git lfs pull` (README §1) |
| `DirectoryNotFoundException` under `Library\PackageCache` | Project path too long for Windows | Clone into a short path such as `C:\Projects` |
| Mobile phone: can't play | The game needs keyboard and mouse | Play on desktop; the page shows a notice on phones |

## 8. Current build and test results

Build made with Unity 6000.6.11f1, WebGL, IL2CPP, Gzip + decompression fallback (mobile-ready build: 9.5 min, cached):

| File | Size |
|---|---|
| `Build/WebBuild.data.unityweb` | 23.21 MB |
| `Build/WebBuild.wasm.unityweb` | 9.78 MB |
| `Build/WebBuild.framework.js.unityweb` | 0.08 MB |
| `Build/WebBuild.loader.js` | 0.05 MB |
| `index.html`, `TemplateData/*`, `vercel.json` | < 0.01 MB each |
| **Total** | **33.14 MB** (every file far below GitHub's 100 MB limit) |

### Desktop browser (local server with the Vercel headers, Chromium-based)

| Check | Result |
|---|---|
| Loads to the Main Menu; no touch controls; crosshair shown; fullscreen button bottom-centre | Pass |
| Keyboard movement, mouse aim, left-click shooting (ammo 12 → 11) | Pass |
| Console | No errors |

### Phone, **browser emulation** (Android Chrome user agent, 5 touch points, coarse pointer; real `TouchEvent`s sent to the canvas)

| Check | Result |
|---|---|
| Portrait 375×812 / 360×740: rotate screen with phone icon and the exact message | Pass |
| Landscape 740×360: touch mode detected automatically; canvas fills the screen; no page scrolling | Pass |
| Main menu, story box, pause menu and settings fit the short screen | Pass |
| Tap PLAY; tap SKIP (touch wording "SKIP >>") | Pass |
| **Two fingers at once**: left stick drag → move, right stick drag past the fire zone → aim and fire (ammo 12 → 5, kills scored) | Pass |
| Releasing both fingers stops movement and firing (no stuck input) | Pass |
| RELOAD button, pause button, RESUME/SETTINGS/RETRY LEVEL by tap | Pass |
| Settings shows CONTROLS: AUTO and GRAPHICS: MEDIUM (phone default) | Pass |
| Rotate to portrait during play: the game pauses; back to landscape: it resumes on its own | Pass |
| Page hidden (tab/app switch): the game pauses and stays paused until RESUME | Pass |
| Fullscreen button hidden over story / pause / settings / end screens, shown on the menu and during play | Pass |
| Console | No errors or warnings |

### Unity editor (same C# code), touch mode forced

| Check | Result |
|---|---|
| Desktop mode unchanged: touch layer hidden, crosshair on, HUD in original places | Pass |
| Touch mode: touch layer shown, crosshair off, health/companion/ammo moved to the top corners, reload hint hidden | Pass |
| Touch input moves at full speed (5 u/s) while aiming up and firing at the normal fire rate; reload queued by button | Pass |
| REVIVE appears only next to a downed companion; holding it revives (4/8 HP) | Pass |
| Bullet pooling under the Level 5 boss: 9 bullet objects reused for every shot, no errors | Pass |

### Not tested (needs real devices)

- **Real phones and tablets**: Android Chrome on a physical phone, iPhone Safari, iPad, Android tablets. Everything
  above used desktop Chromium emulating a phone. Safari (WebKit) behaviour, real multi-finger hardware, real frame rates,
  memory limits and audio interruptions (phone calls) still need a check on actual devices.
- Fullscreen and orientation lock: the test browser pane does not grant fullscreen.
- The support companion and bosses were not played through on the phone emulation. Their code is unchanged from the
  desktop version tested in the editor; only the revive input is new, and that was tested in the editor in touch mode.
- The live Vercel deployment of this version: not pushed or deployed yet.
