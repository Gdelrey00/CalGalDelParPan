using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// Guards a freshly cloned copy of the project against the two things that make it look "blank":
//
// 1. Unity remembers the last open scene in Library/ (not in Git), so a fresh clone opens an
//    empty "Untitled" scene. If the editor starts on an empty untitled scene, open the Main Menu.
// 2. Images, audio and fonts are stored with Git LFS. Cloning without Git LFS (or using GitHub's
//    "Download ZIP") gives 130-byte text pointer files instead, so every sprite is missing.
//    This is detected and reported with the fix.
//
// Menu: CalGalDelParPan > Check Project Setup  (also callable from the command line:
//   Unity -batchmode -projectPath <path> -executeMethod ProjectSetupCheck.RunFromCommandLine -quit)
[InitializeOnLoad]
public static class ProjectSetupCheck
{
    public const string MainMenuScene = "Assets/Scenes/MainMenu.unity";
    public const string GameScene = "Assets/barilgame.unity";
    const string RequiredEditor = "6000.6.11f1";
    const string SessionKey = "CalGalDelParPan.StartupChecked";

    static readonly string[] LfsFolders = { "Assets/Art", "Assets/Audio", "Assets/TextMesh Pro/Fonts" };
    static readonly string[] LfsExtensions = { ".png", ".jpg", ".jpeg", ".psd", ".wav", ".mp3", ".ogg", ".ttf", ".otf" };

    static ProjectSetupCheck()
    {
        if (Application.isBatchMode) return;
        EditorApplication.delayCall += OnEditorStarted;
    }

    static void OnEditorStarted()
    {
        // once per editor session, never while entering Play mode
        if (SessionState.GetBool(SessionKey, false) || EditorApplication.isPlayingOrWillChangePlaymode) return;
        SessionState.SetBool(SessionKey, true);

        var pointers = FindLfsPointerFiles();
        if (pointers.Count > 0)
        {
            Debug.LogError(LfsMessage(pointers));
            EditorUtility.DisplayDialog("CalGalDelParPan: art and audio are missing",
                LfsMessage(pointers) + "\n\nThe full message is also in the Console.", "OK");
        }

        OpenMainMenuIfBlank();
    }

    // Opens the Main Menu when the editor is showing an empty, never-saved scene (fresh clone).
    public static bool OpenMainMenuIfBlank()
    {
        if (SceneManager.sceneCount != 1) return false;
        var active = SceneManager.GetActiveScene();
        bool untitledAndEmpty = string.IsNullOrEmpty(active.path) && !active.isDirty;
        if (!untitledAndEmpty || !File.Exists(MainMenuScene)) return false;
        EditorSceneManager.OpenScene(MainMenuScene);
        Debug.Log("[CalGalDelParPan] Opened " + MainMenuScene + ". Press Play to start the game.");
        return true;
    }

    // ------------------------------------------------------------------ checks
    public static List<string> FindLfsPointerFiles()
    {
        var found = new List<string>();
        foreach (var folder in LfsFolders)
        {
            if (!Directory.Exists(folder)) continue;
            foreach (var path in Directory.GetFiles(folder, "*", SearchOption.AllDirectories))
            {
                string ext = Path.GetExtension(path).ToLowerInvariant();
                if (System.Array.IndexOf(LfsExtensions, ext) < 0) continue;
                if (IsLfsPointer(path)) found.Add(path.Replace('\\', '/'));
            }
        }
        return found;
    }

    static bool IsLfsPointer(string path)
    {
        var info = new FileInfo(path);
        if (info.Length > 1024) return false; // real assets are much larger than a pointer file
        using (var reader = new StreamReader(path))
        {
            string first = reader.ReadLine();
            return first != null && first.StartsWith("version https://git-lfs.github.com/spec");
        }
    }

    static string LfsMessage(List<string> pointers)
    {
        return pointers.Count + " image/audio/font files are Git LFS placeholders, not the real files " +
               "(e.g. " + pointers[0] + "). Sprites, maps and sounds will be missing until you download them:\n\n" +
               "  1. Install Git LFS (https://git-lfs.com) and run:  git lfs install\n" +
               "  2. In the project folder run:  git lfs pull\n" +
               "  3. Come back to Unity (it re-imports automatically).\n\n" +
               "Do not use GitHub's \"Download ZIP\"; clone the repository with Git instead.";
    }

    [MenuItem("CalGalDelParPan/Check Project Setup")]
    public static void CheckFromMenu()
    {
        string report = BuildReport(out bool ok);
        if (ok) Debug.Log(report); else Debug.LogError(report);
        EditorUtility.DisplayDialog("CalGalDelParPan: project setup", report, "OK");
    }

    [MenuItem("CalGalDelParPan/Open Main Menu Scene")]
    public static void OpenMainMenu()
    {
        if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            EditorSceneManager.OpenScene(MainMenuScene);
    }

    // Text report used by the menu item and by command-line verification.
    public static string BuildReport(out bool ok)
    {
        ok = true;
        var sb = new StringBuilder();

        string version = Application.unityVersion;
        bool versionOk = version == RequiredEditor;
        sb.AppendLine((versionOk ? "OK   " : "WARN ") + "Unity " + version + (versionOk ? "" : "  (project uses " + RequiredEditor + ")"));

        var pointers = FindLfsPointerFiles();
        if (pointers.Count == 0) sb.AppendLine("OK   Git LFS files downloaded (no placeholder files)");
        else { ok = false; sb.AppendLine("FAIL " + pointers.Count + " Git LFS placeholder files: run 'git lfs install' then 'git lfs pull'"); }

        var scenes = EditorBuildSettings.scenes;
        bool scenesOk = scenes.Length >= 2 && scenes[0].path == MainMenuScene && scenes[1].path == GameScene &&
                        File.Exists(MainMenuScene) && File.Exists(GameScene);
        if (scenesOk) sb.AppendLine("OK   Build scenes: " + MainMenuScene + " (start), " + GameScene);
        else { ok = false; sb.AppendLine("FAIL Build scenes are not MainMenu then barilgame"); }

        int brokenSprites = CountSpritesThatFailedToLoad();
        if (brokenSprites == 0) sb.AppendLine("OK   All sprites in Assets/Art load");
        else { ok = false; sb.AppendLine("FAIL " + brokenSprites + " images in Assets/Art did not import as sprites"); }

        int missingScripts = CountMissingScripts(out string where);
        if (missingScripts == 0) sb.AppendLine("OK   No missing scripts in scenes or prefabs");
        else { ok = false; sb.AppendLine("FAIL " + missingScripts + " missing script references (" + where + ")"); }

        var ga = AssetDatabase.LoadAssetAtPath<GameAssets>("Assets/Resources/GameAssets.asset");
        bool assetsOk = ga != null && ga.enemyPrefab != null && ga.bossPrefab != null && ga.playerBulletPrefab != null && ga.font != null;
        if (assetsOk) sb.AppendLine("OK   GameAssets registry wired (prefabs, font)");
        else { ok = false; sb.AppendLine("FAIL Assets/Resources/GameAssets.asset is missing references"); }

        sb.Insert(0, ok ? "Project setup looks good.\n\n" : "Project setup has problems:\n\n");
        return sb.ToString();
    }

    static int CountSpritesThatFailedToLoad()
    {
        int broken = 0;
        foreach (var path in Directory.GetFiles("Assets/Art", "*.*", SearchOption.AllDirectories))
        {
            string ext = Path.GetExtension(path).ToLowerInvariant();
            if (ext != ".png" && ext != ".jpg") continue;
            if (AssetDatabase.LoadAssetAtPath<Sprite>(path.Replace('\\', '/')) == null) broken++;
        }
        return broken;
    }

    static int CountMissingScripts(out string where)
    {
        int missing = 0;
        var places = new List<string>();
        foreach (var guid in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/Prefabs" }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            var root = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            int n = CountMissingIn(root);
            if (n > 0) { missing += n; places.Add(Path.GetFileName(path)); }
        }

        // scenes: open each additively without disturbing the user's current scene
        foreach (var scenePath in new[] { MainMenuScene, GameScene })
        {
            if (!File.Exists(scenePath)) continue;
            var already = SceneManager.GetSceneByPath(scenePath);
            var scene = already.isLoaded ? already : EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Additive);
            int n = 0;
            foreach (var go in scene.GetRootGameObjects()) n += CountMissingIn(go);
            if (n > 0) { missing += n; places.Add(Path.GetFileName(scenePath)); }
            if (!already.isLoaded) EditorSceneManager.CloseScene(scene, true);
        }
        where = string.Join(", ", places);
        return missing;
    }

    static int CountMissingIn(GameObject root)
    {
        if (root == null) return 0;
        int n = 0;
        foreach (var t in root.GetComponentsInChildren<Transform>(true))
            n += GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject);
        return n;
    }

    // Unity -batchmode -projectPath <path> -executeMethod ProjectSetupCheck.RunFromCommandLine -quit
    public static void RunFromCommandLine()
    {
        string report = BuildReport(out bool ok);
        Debug.Log("[CalGalDelParPan] Project setup check\n" + report);
        EditorApplication.Exit(ok ? 0 : 1);
    }
}
