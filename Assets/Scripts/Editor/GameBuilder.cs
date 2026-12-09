using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Builds the whole game from Assets/Art, Assets/Audio and Tools/AssetGen/map_obstacles.json:
// import settings, physics layers, data assets, prefabs, the MainMenu and barilgame scenes, and the UI.
// Menu: CalGalDelParPan > Build Everything. Safe to re-run; data assets that already exist are kept
// (so Inspector tuning survives) unless "Rebuild Data" is used.
public static class GameBuilder
{
    const string ArtDir = "Assets/Art";
    const string DataDir = "Assets/Data";
    const string PrefabDir = "Assets/Prefabs";
    const string GameScenePath = "Assets/barilgame.unity";
    const string MenuScenePath = "Assets/Scenes/MainMenu.unity";
    const int PlayerLayer = 6, EnemyLayer = 7, WallLayer = 8, PickupLayer = 9, BossLayer = 10, CompanionLayer = 11;

    static readonly Color Ink = new Color(0.07f, 0.06f, 0.1f);
    static readonly Color Gold = new Color(1f, 0.85f, 0.29f);
    static readonly Color Red = new Color(0.92f, 0.25f, 0.28f);

    static TMP_FontAsset font;
    static Material outlineMat;
    static Sprite panelSprite, panelLightSprite, buttonSprite, buttonHoverSprite, buttonDarkSprite, barBgSprite, barFillSprite, checkerSprite;

    [MenuItem("CalGalDelParPan/Build Everything")]
    public static void BuildAll() => Build(false);

    [MenuItem("CalGalDelParPan/Rebuild Data (overwrite tuning)")]
    public static void RebuildData() => Build(true);

    // Split entry points so long imports can run as separate steps from the command line.
    public static string StepSettingsAndImport()
    {
        SetupLayers();
        ImportArt();
        return "layers + import done";
    }

    public static string StepContent(bool overwriteData)
    {
        BuildContent(overwriteData);
        return "content built";
    }

    static void Build(bool overwriteData)
    {
        if (EditorApplication.isPlaying) { Debug.LogWarning("Stop Play mode first."); return; }
        EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo();
        SetupLayers();
        ImportArt();
        BuildContent(overwriteData);
    }

    static void BuildContent(bool overwriteData)
    {
        LoadShared();
        var assets = CreateData(overwriteData);
        CreatePrefabs(assets);
        BuildMenuScene();
        BuildGameScene(assets);
        EditorBuildSettings.scenes = new[]
        {
            new EditorBuildSettingsScene(MenuScenePath, true),
            new EditorBuildSettingsScene(GameScenePath, true),
        };
        PlayerSettings.productName = "CalGalDelParPan";
        AssetDatabase.SaveAssets();
        EditorSceneManager.OpenScene(MenuScenePath);
        Debug.Log("[CalGalDelParPan] Build complete.");
    }

    // ================================================================== project settings
    static void SetupLayers()
    {
        var tagManager = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
        var layers = tagManager.FindProperty("layers");
        string[] names = { Layers.Player, Layers.Enemy, Layers.Wall, Layers.Pickup, Layers.Boss, Layers.Companion };
        for (int i = 0; i < names.Length; i++)
            layers.GetArrayElementAtIndex(PlayerLayer + i).stringValue = names[i];

        var tags = tagManager.FindProperty("tags");
        bool hasEnemy = false;
        for (int i = 0; i < tags.arraySize; i++) if (tags.GetArrayElementAtIndex(i).stringValue == "Enemy") hasEnemy = true;
        if (!hasEnemy)
        {
            tags.InsertArrayElementAtIndex(tags.arraySize);
            tags.GetArrayElementAtIndex(tags.arraySize - 1).stringValue = "Enemy";
        }
        tagManager.ApplyModifiedPropertiesWithoutUndo();

        int[] ours = { PlayerLayer, EnemyLayer, WallLayer, PickupLayer, BossLayer, CompanionLayer };
        foreach (int a in ours)
            for (int b = 0; b < 32; b++)
                Physics2D.IgnoreLayerCollision(a, b, true);
        void Collide(int a, int b) => Physics2D.IgnoreLayerCollision(a, b, false);
        Collide(PlayerLayer, EnemyLayer);
        Collide(PlayerLayer, WallLayer);
        Collide(PlayerLayer, PickupLayer);
        Collide(EnemyLayer, EnemyLayer);
        Collide(EnemyLayer, WallLayer);
        // support companion: blocked by walls, bumped (and hurt) by enemies, never collides with the player
        Collide(CompanionLayer, WallLayer);
        Collide(CompanionLayer, EnemyLayer);
        // Boss: no physical collisions (bullets find it with casts; contact damage is distance based)
    }

    // ================================================================== import settings
    static void ImportArt()
    {
        AssetDatabase.Refresh();
        var ppu = new Dictionary<string, float>
        {
            { "gun", 24 }, { "bullet", 32 }, { "orb_red", 32 }, { "orb_pink", 32 }, { "orb_blue", 32 },
            { "fireball", 100 }, { "muzzle_flash", 24 }, { "spark", 5 }, { "circle", 16 }, { "ring", 32 },
            { "shadow", 24 }, { "square", 4 }, { "crosshair", 100 },
            { "pickup_heal", 28 }, { "pickup_rapid", 28 }, { "pickup_spread", 28 }, { "pickup_shield", 28 }, { "plus", 32 },
        };
        // batch all re-imports into one pass
        AssetDatabase.StartAssetEditing();
        try
        {
            ImportArtInner(ppu);
        }
        finally
        {
            AssetDatabase.StopAssetEditing();
        }
    }

    static void ImportArtInner(Dictionary<string, float> ppu)
    {
        foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { ArtDir }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            var ti = AssetImporter.GetAtPath(path) as TextureImporter;
            if (ti == null) continue;
            string name = Path.GetFileNameWithoutExtension(path);
            string folder = Path.GetFileName(Path.GetDirectoryName(path));

            ti.textureType = TextureImporterType.Sprite;
            ti.spriteImportMode = SpriteImportMode.Single;
            ti.mipmapEnabled = false;
            ti.alphaIsTransparency = true;
            ti.textureCompression = TextureImporterCompression.Uncompressed;
            ti.wrapMode = TextureWrapMode.Clamp;
            var s = new TextureImporterSettings();
            ti.ReadTextureSettings(s);
            s.spriteAlignment = (int)SpriteAlignment.Center;
            s.spriteMeshType = SpriteMeshType.FullRect;
            s.spriteGenerateFallbackPhysicsShape = false;
            ti.SetTextureSettings(s);

            switch (folder)
            {
                case "Maps":
                    ti.spritePixelsPerUnit = 50;
                    ti.filterMode = FilterMode.Bilinear;
                    ti.maxTextureSize = 2048;
                    break;
                case "Characters":
                case "Portraits":
                case "Story":
                    ti.spritePixelsPerUnit = 100;
                    ti.filterMode = FilterMode.Bilinear;
                    ti.maxTextureSize = 2048;
                    break;
                case "Pixel":
                    ti.spritePixelsPerUnit = ppu.TryGetValue(name, out float p) ? p : 32;
                    ti.filterMode = name == "fireball" ? FilterMode.Bilinear : FilterMode.Point;
                    break;
                case "UI":
                    ti.spritePixelsPerUnit = 100;
                    ti.filterMode = name == "vignette" ? FilterMode.Bilinear : FilterMode.Point;
                    if (name.StartsWith("panel") || name.StartsWith("button")) ti.spriteBorder = new Vector4(5, 5, 5, 5);
                    else if (name.StartsWith("bar_")) ti.spriteBorder = new Vector4(2, 2, 2, 2);
                    break;
                case "Upgrades":
                    // 16x16 pixel icons drawn at 8x by Tools/AssetGen/generate_upgrade_icons.py
                    ti.spritePixelsPerUnit = 100;
                    ti.filterMode = FilterMode.Point;
                    break;
            }
            ti.SaveAndReimport();
        }
    }

    static Sprite Spr(string relative) => AssetDatabase.LoadAssetAtPath<Sprite>(ArtDir + "/" + relative);
    static AudioClip Clip(string relative) => AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/" + relative);

    static void LoadShared()
    {
        font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset");
        if (font == null) font = TMP_Settings.defaultFontAsset;

        Directory.CreateDirectory(ArtDir + "/Fonts");
        string matPath = ArtDir + "/Fonts/LiberationSans SDF - Game Outline.mat";
        outlineMat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
        if (outlineMat == null)
        {
            outlineMat = new Material(font.material);
            AssetDatabase.CreateAsset(outlineMat, matPath);
        }
        outlineMat.shader = font.material.shader;
        outlineMat.CopyPropertiesFromMaterial(font.material);
        outlineMat.EnableKeyword("OUTLINE_ON");
        outlineMat.SetFloat("_OutlineWidth", 0.22f);
        outlineMat.SetColor("_OutlineColor", Ink);
        outlineMat.SetFloat("_FaceDilate", 0.12f);
        outlineMat.EnableKeyword("UNDERLAY_ON");
        outlineMat.SetColor("_UnderlayColor", new Color(0, 0, 0, 0.75f));
        outlineMat.SetFloat("_UnderlayOffsetX", 0.7f);
        outlineMat.SetFloat("_UnderlayOffsetY", -0.7f);
        outlineMat.SetFloat("_UnderlaySoftness", 0f);
        EditorUtility.SetDirty(outlineMat);

        panelSprite = Spr("UI/panel.png");
        panelLightSprite = Spr("UI/panel_light.png");
        buttonSprite = Spr("UI/button.png");
        buttonHoverSprite = Spr("UI/button_hover.png");
        buttonDarkSprite = Spr("UI/button_dark.png");
        barBgSprite = Spr("UI/bar_bg.png");
        barFillSprite = Spr("UI/bar_fill.png");
        checkerSprite = Spr("UI/checker.png");
    }

    // ================================================================== data assets
    class Built
    {
        public EnemyData underlingA, underlingB;
        public BossData bossPkk, bossWard, bossFinal;
        public MapDefinition[] maps;
        public LevelData[] levels;
        public GameAssets gameAssets;
        public PhysicsMaterial2D slippery;
        public CompanionData companion;
        public GameObject companionPrefab;
        public UpgradeDatabase upgrades;
    }

    static T LoadOrCreate<T>(string path, bool overwrite, out bool created) where T : ScriptableObject
    {
        var a = AssetDatabase.LoadAssetAtPath<T>(path);
        created = a == null || overwrite;
        if (a == null)
        {
            a = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(a, path);
        }
        return a;
    }

    [System.Serializable]
    class ObstacleFile { public ObstacleMap[] maps; }
    [System.Serializable]
    class ObstacleMap { public string id; public float[] player; public float[] boss; public float[] rects; }

    static Built CreateData(bool overwrite)
    {
        Directory.CreateDirectory(DataDir + "/Enemies");
        Directory.CreateDirectory(DataDir + "/Bosses");
        Directory.CreateDirectory(DataDir + "/Maps");
        Directory.CreateDirectory(DataDir + "/Levels");
        Directory.CreateDirectory("Assets/Resources");
        var b = new Built();

        b.slippery = AssetDatabase.LoadAssetAtPath<PhysicsMaterial2D>(DataDir + "/Slippery.physicsMaterial2D");
        if (b.slippery == null)
        {
            b.slippery = new PhysicsMaterial2D("Slippery") { friction = 0f, bounciness = 0f };
            AssetDatabase.CreateAsset(b.slippery, DataDir + "/Slippery.physicsMaterial2D");
        }

        // ---- enemies (underlings lvl 1-7 / lvl 7-10 from the character reference)
        // Combat scale: the player's base attack is 10 per bullet, so enemy and boss HP are 10x the
        // number of base hits needed (this leaves room for +2 attack, x1.25 and x1.5 upgrade bonuses).
        b.underlingA = LoadOrCreate<EnemyData>(DataDir + "/Enemies/UnderlingA.asset", overwrite, out bool c);
        if (c)
        {
            var e = b.underlingA;
            e.displayName = "Underling"; e.visualHeight = 1.05f; e.colliderRadius = 0.38f;
            e.maxHealth = 30; e.moveSpeed = 2.3f; e.contactDamage = 1; e.attackCooldown = 0.8f;
            e.scoreValue = 10; e.knockbackResistance = 0f; e.weaveAmount = 0.3f; e.ability = EnemyAbility.None;
        }
        b.underlingA.sprite = Spr("Characters/underling_a.png");
        EditorUtility.SetDirty(b.underlingA);

        b.underlingB = LoadOrCreate<EnemyData>(DataDir + "/Enemies/UnderlingB.asset", overwrite, out c);
        if (c)
        {
            var e = b.underlingB;
            e.displayName = "Elite Underling"; e.visualHeight = 1.15f; e.colliderRadius = 0.4f;
            e.maxHealth = 50; e.moveSpeed = 2.6f; e.contactDamage = 2; e.attackCooldown = 0.9f;
            e.scoreValue = 20; e.knockbackResistance = 0.35f; e.weaveAmount = 0.2f;
            e.ability = EnemyAbility.Lunge; e.attackRange = 4f; e.abilityCooldown = 3.2f;
            e.windUpTime = 0.5f; e.lungeSpeed = 10f; e.lungeDuration = 0.35f;
        }
        b.underlingB.sprite = Spr("Characters/underling_b.png");
        EditorUtility.SetDirty(b.underlingB);

        // ---- bosses
        b.bossPkk = LoadOrCreate<BossData>(DataDir + "/Bosses/Boss_L5_PKK.asset", overwrite, out c);
        if (c)
        {
            var d = b.bossPkk;
            d.bossName = "PKK BOSS"; d.visualHeight = 3f; d.maxHealth = 1150; d.moveSpeed = 1.6f; d.preferredDistance = 4.5f;
            d.contactDamage = 2; d.contactRadius = 1.1f; d.scoreValue = 1000;
            d.projectileScale = 1f; d.projectileFacesDirection = true; d.projectileSpeed = 6.0f; d.projectileDamage = 1; d.shotSound = Sfx.Fireball;
            d.patterns = new[] { BossPattern.AimedSpread, BossPattern.RadialRing, BossPattern.Charge, BossPattern.Burst };
            d.attackCooldown = 1.5f; d.phaseThresholds = new[] { 0.6f, 0.3f }; d.summonCount = 3;
        }
        b.bossPkk.sprite = Spr("Characters/boss_pkk.png");
        b.bossPkk.projectileSprite = Spr("Pixel/fireball.png");
        b.bossPkk.summonType = b.underlingA;
        EditorUtility.SetDirty(b.bossPkk);

        b.bossWard = LoadOrCreate<BossData>(DataDir + "/Bosses/Boss_L7_Ward.asset", overwrite, out c);
        if (c)
        {
            var d = b.bossWard;
            d.bossName = "WARD BOSS"; d.visualHeight = 3.1f; d.maxHealth = 1650; d.moveSpeed = 1.8f; d.preferredDistance = 5f;
            d.contactDamage = 2; d.contactRadius = 1.1f; d.scoreValue = 1500;
            d.projectileScale = 1.3f; d.projectileFacesDirection = false; d.projectileSpeed = 5.2f; d.projectileDamage = 1; d.shotSound = Sfx.EnemyShot;
            d.patterns = new[] { BossPattern.Spiral, BossPattern.Summon, BossPattern.AimedSpread, BossPattern.RadialRing };
            d.attackCooldown = 1.4f; d.phaseThresholds = new[] { 0.6f, 0.3f }; d.summonCount = 2;
            d.enrageTint = new Color(1f, 0.6f, 0.8f);
        }
        b.bossWard.sprite = Spr("Characters/boss_hospital.png");
        b.bossWard.projectileSprite = Spr("Pixel/orb_pink.png");
        b.bossWard.summonType = b.underlingB;
        EditorUtility.SetDirty(b.bossWard);

        b.bossFinal = LoadOrCreate<BossData>(DataDir + "/Bosses/Boss_L10_Final.asset", overwrite, out c);
        if (c)
        {
            var d = b.bossFinal;
            d.bossName = "THE FINAL BOSS"; d.visualHeight = 3.6f; d.maxHealth = 2650; d.moveSpeed = 2f; d.preferredDistance = 5f;
            d.contactDamage = 2; d.contactRadius = 1.3f; d.scoreValue = 3000;
            d.projectileScale = 1.4f; d.projectileFacesDirection = false; d.projectileSpeed = 5.8f; d.projectileDamage = 2; d.shotSound = Sfx.EnemyShot;
            d.patterns = new[] { BossPattern.Spiral, BossPattern.AimedSpread, BossPattern.Charge, BossPattern.RadialRing, BossPattern.Summon, BossPattern.Burst };
            d.attackCooldown = 1.15f; d.phaseThresholds = new[] { 0.66f, 0.33f }; d.summonCount = 3;
            d.enrageTint = new Color(1f, 0.5f, 0.45f);
        }
        b.bossFinal.sprite = Spr("Characters/boss_final.png");
        b.bossFinal.projectileSprite = Spr("Pixel/orb_blue.png");
        b.bossFinal.summonType = b.underlingB;
        EditorUtility.SetDirty(b.bossFinal);

        // ---- maps
        var file = JsonUtility.FromJson<ObstacleFile>(File.ReadAllText("Tools/AssetGen/map_obstacles.json"));
        string[] ids = { "map_school", "map_hospital", "map_police" };
        string[] names = { "School & Plaza", "Hospital District", "Police Station & Boardwalk" };
        string[] music = { "music_school", "music_hospital", "music_police" };
        string[] story = { "story_school", "story_hospital", "story_police" };
        string[] portraits = { "npc_neighbor", "npc_nurse", "npc_adul" };
        Color[] bg = { new Color(0.1f, 0.22f, 0.12f), new Color(0.3f, 0.28f, 0.27f), new Color(0.12f, 0.27f, 0.42f) };
        StoryLine[][] lines =
        {
            new[]
            {
                new StoryLine { speaker = "", text = "San Vicente wakes to chaos. Overnight, grinning chrome faces poured in from the tree line and the shore." },
                new StoryLine { speaker = "", text = "The radios went silent. Everyone ran. Everyone except Adul." },
                new StoryLine { speaker = "Neighbor", text = "Tinolang may pork cubes..." },
                new StoryLine { speaker = "", text = "Hold the schoolyard, the church and the plaza. Every one you put down buys the town more time." },
            },
            new[]
            {
                new StoryLine { speaker = "", text = "The hospital district. Ambulances abandoned mid-call, and the parking lot is crawling with them." },
                new StoryLine { speaker = "Nurse", text = "Bakit amoy aso?" },
                new StoryLine { speaker = "", text = "Push through the streets past the gym and the market. Something bigger is waiting here." },
            },
            new[]
            {
                new StoryLine { speaker = "", text = "The police station by the beachfront. The last ground worth holding." },
                new StoryLine { speaker = "Adul", text = "May sisig kayo yah?" },
                new StoryLine { speaker = "", text = "Whatever is leading them is out there. End it, and San Vicente sees morning." },
            },
        };
        b.maps = new MapDefinition[3];
        for (int i = 0; i < 3; i++)
        {
            var m = LoadOrCreate<MapDefinition>(DataDir + "/Maps/" + ids[i] + ".asset", overwrite, out c);
            m.mapSprite = Spr("Maps/" + ids[i] + ".png");
            m.music = Clip("Music/" + music[i] + ".wav");
            m.storyBackground = Spr("Story/" + story[i] + ".jpg");
            m.storyPortrait = Spr("Portraits/" + portraits[i] + ".png");
            if (c)
            {
                m.displayName = names[i];
                m.pixelsPerUnit = 50f;
                m.imageSize = new Vector2(1400, 896);
                m.backgroundColor = bg[i];
                m.story = lines[i];
                ObstacleMap om = System.Array.Find(file.maps, x => x.id == ids[i]);
                m.playerSpawnPx = new Vector2(om.player[0], om.player[1]);
                m.bossSpawnPx = new Vector2(om.boss[0], om.boss[1]);
                var rects = new List<Rect>();
                for (int r = 0; r + 3 < om.rects.Length; r += 4)
                    rects.Add(new Rect(om.rects[r], om.rects[r + 1], om.rects[r + 2] - om.rects[r], om.rects[r + 3] - om.rects[r + 1]));
                m.obstaclesPx = rects.ToArray();
            }
            EditorUtility.SetDirty(m);
            b.maps[i] = m;
        }

        // ---- levels: 1-5 School (5 = mini boss), 6-7 Hospital (7 = boss), 8-10 Police (10 = main boss)
        b.levels = new LevelData[10];
        for (int i = 0; i < 10; i++)
        {
            var l = LoadOrCreate<LevelData>(DataDir + "/Levels/Level_" + (i + 1).ToString("00") + ".asset", overwrite, out c);
            l.levelNumber = i + 1;
            if (c) ConfigureLevel(l, i, b);
            EditorUtility.SetDirty(l);
            b.levels[i] = l;
        }

        // ---- support companion (tuning is kept when the asset already exists)
        Directory.CreateDirectory(DataDir + "/Companion");
        b.companion = LoadOrCreate<CompanionData>(DataDir + "/Companion/SupportCompanion.asset", overwrite, out c);
        b.companion.sprite = Spr("Characters/companion.png");
        b.companion.portrait = Spr("Portraits/companion_face.png");
        EditorUtility.SetDirty(b.companion);

        b.upgrades = CreateUpgrades(overwrite);

        // ---- asset registry
        b.gameAssets = LoadOrCreate<GameAssets>("Assets/Resources/GameAssets.asset", true, out c);
        var g = b.gameAssets;
        g.healSprite = Spr("Pixel/pickup_heal.png");
        g.rapidSprite = Spr("Pixel/pickup_rapid.png");
        g.spreadSprite = Spr("Pixel/pickup_spread.png");
        g.shieldSprite = Spr("Pixel/pickup_shield.png");
        g.circle = Spr("Pixel/circle.png");
        g.spark = Spr("Pixel/spark.png");
        g.square = Spr("Pixel/square.png");
        g.ring = Spr("Pixel/ring.png");
        g.shadow = Spr("Pixel/shadow.png");
        g.orbRed = Spr("Pixel/orb_red.png");
        g.orbPink = Spr("Pixel/orb_pink.png");
        g.orbBlue = Spr("Pixel/orb_blue.png");
        g.fireball = Spr("Pixel/fireball.png");
        g.font = font;
        g.fontOutlineMaterial = outlineMat;
        EditorUtility.SetDirty(g);
        AssetDatabase.SaveAssets();
        return b;
    }

    // ---- upgrades: one UpgradeData asset per upgrade + the database (in Resources, read at runtime)
    struct UpgradeDef
    {
        public UpgradeType type; public string name; public UpgradeRarity rarity; public float value; public int max; public string desc;
        public UpgradeDef(UpgradeType t, string n, UpgradeRarity r, float v, int m, string d) { type = t; name = n; rarity = r; value = v; max = m; desc = d; }
    }

    // Values follow the design brief; stack limits were lowered where the game's small numbers would
    // break (Vitality 3 instead of 5: +5 HP is +50% of the base 10 HP; Fortitude 1 instead of 3: enemies
    // hit for 1-2 and every hit deals at least 1, so a second point of defense could never do anything).
    static readonly UpgradeDef[] UpgradeDefs =
    {
        new UpgradeDef(UpgradeType.Vitality, "Vitality", UpgradeRarity.Common, 5, 3, "Increases maximum HP by {0} and restores {0} HP."),
        new UpgradeDef(UpgradeType.Strength, "Strength", UpgradeRarity.Common, 2, 5, "Increases attack damage by {0}."),
        new UpgradeDef(UpgradeType.Fortitude, "Fortitude", UpgradeRarity.Rare, 1, 1, "Increases defense by {0}. Every hit deals {0} less damage (never below 1)."),
        new UpgradeDef(UpgradeType.Recovery, "Recovery", UpgradeRarity.Common, 5, 0, "Immediately restores {0} HP. Does not raise maximum HP."),
        new UpgradeDef(UpgradeType.Agility, "Agility", UpgradeRarity.Common, 10, 3, "Move {0}% faster (of base speed)."),
        new UpgradeDef(UpgradeType.RapidFire, "Rapid Fire", UpgradeRarity.Rare, 15, 4, "Fire {0}% faster (of base fire rate)."),
        new UpgradeDef(UpgradeType.Precision, "Precision", UpgradeRarity.Common, 5, 5, "+{0}% critical hit chance. Critical hits deal x1.5 damage."),
        new UpgradeDef(UpgradeType.Multishot, "Multishot", UpgradeRarity.Epic, 1, 2, "Fire {0} extra projectile per shot, in a small fan."),
        new UpgradeDef(UpgradeType.PiercingShot, "Piercing Shot", UpgradeRarity.Rare, 1, 3, "Shots pass through {0} more enemy. Walls still stop them."),
        new UpgradeDef(UpgradeType.Regeneration, "Regeneration", UpgradeRarity.Rare, 1, 1, "Restores {0} HP every 30 seconds of play."),
        new UpgradeDef(UpgradeType.Berserker, "Berserker", UpgradeRarity.Epic, 25, 1, "+{0}% damage while your HP is below 30%."),
        new UpgradeDef(UpgradeType.SecondChance, "Second Chance", UpgradeRarity.Legendary, 1, 1, "Survive one fatal hit with 1 HP. Once per run."),
    };

    static string IconName(UpgradeType t)
    {
        string n = t.ToString();
        var sb = new System.Text.StringBuilder();
        for (int i = 0; i < n.Length; i++)
        {
            if (i > 0 && char.IsUpper(n[i])) sb.Append('_');
            sb.Append(char.ToLowerInvariant(n[i]));
        }
        return "upgrade_" + sb;
    }

    static UpgradeDatabase CreateUpgrades(bool overwrite)
    {
        Directory.CreateDirectory(DataDir + "/Upgrades");
        var list = new List<UpgradeData>();
        foreach (var d in UpgradeDefs)
        {
            var u = LoadOrCreate<UpgradeData>(DataDir + "/Upgrades/" + d.type + ".asset", overwrite, out bool c);
            u.type = d.type;
            if (c)
            {
                u.displayName = d.name; u.rarity = d.rarity; u.value = d.value; u.maxStacks = d.max; u.description = d.desc;
            }
            u.icon = Spr("UI/Upgrades/" + IconName(d.type) + ".png");
            EditorUtility.SetDirty(u);
            list.Add(u);
        }
        var db = LoadOrCreate<UpgradeDatabase>("Assets/Resources/UpgradeDatabase.asset", overwrite, out bool created);
        if (created)
        {
            var fresh = ScriptableObject.CreateInstance<UpgradeDatabase>(); // class defaults (60/25/12/3, x1.5 crit...)
            EditorUtility.CopySerialized(fresh, db);
            db.name = "UpgradeDatabase";
            Object.DestroyImmediate(fresh);
        }
        db.upgrades = list.ToArray();
        EditorUtility.SetDirty(db);
        return db;
    }

    static void ConfigureLevel(LevelData l, int i, Built b)
    {
        var A = b.underlingA;
        var B = b.underlingB;
        l.boss = null;
        l.bossHealthMultiplier = 1f;
        l.pickupDropChance = 0.12f;
        // hard levels for the support companion: last school wave, the hospital boss, the last police wave, the final boss
        l.difficultLevel = i == 3 || i == 6 || i == 8 || i == 9;
        switch (i)
        {
            case 0: Set(l, 0, "The Schoolyard", new[] { A }, null, 12, 1.5f, 0.8f, 6, 1f, 1f); break;
            case 1: Set(l, 0, "Church Grounds", new[] { A }, null, 18, 1.3f, 0.7f, 8, 1f, 1.05f); break;
            case 2: Set(l, 0, "The Plaza", new[] { A }, null, 24, 1.1f, 0.6f, 10, 1.2f, 1.1f); break;
            case 3: Set(l, 0, "Track & Field", new[] { A }, null, 30, 1.0f, 0.5f, 12, 1.35f, 1.15f); break;
            // From Level 5 on the player has upgrades, so enemy HP and boss HP rise a little more per level
            // (and Elite Underlings join the Hospital waves). Scaling follows the level, never the picks.
            case 4:
                Set(l, 0, "", new[] { A }, null, 0, 4.5f, 3.5f, 5, 1.3f, 1.1f);
                l.boss = b.bossPkk; l.bossHealthMultiplier = 1.1f; l.bossAddsInterval = 5.5f; l.bossAddsMaxAlive = 4; l.pickupDropChance = 0.2f;
                break;
            case 5: Set(l, 1, "The Parking Lot", new[] { A, B }, new[] { 0.8f, 0.2f }, 30, 0.95f, 0.5f, 12, 1.6f, 1.15f); break;
            case 6:
                Set(l, 1, "", new[] { A, B }, new[] { 0.6f, 0.4f }, 0, 4.5f, 3.5f, 5, 1.65f, 1.15f);
                l.boss = b.bossWard; l.bossHealthMultiplier = 1.15f; l.bossAddsInterval = 5.5f; l.bossAddsMaxAlive = 4; l.pickupDropChance = 0.2f;
                break;
            case 7: Set(l, 2, "The Beachfront", new[] { B }, null, 32, 0.9f, 0.45f, 13, 1.8f, 1.2f); break;
            case 8: Set(l, 2, "The Boardwalk", new[] { B }, null, 38, 0.8f, 0.4f, 15, 2.1f, 1.25f); break;
            case 9:
                Set(l, 2, "", new[] { B }, null, 0, 4f, 3f, 6, 2.0f, 1.2f);
                l.boss = b.bossFinal; l.bossHealthMultiplier = 1.2f; l.bossAddsInterval = 5f; l.bossAddsMaxAlive = 5; l.pickupDropChance = 0.22f;
                break;
        }
    }

    static void Set(LevelData l, int map, string subtitle, EnemyData[] types, float[] weights, int kills,
        float interval, float minInterval, int maxAlive, float hp, float speed)
    {
        l.mapIndex = map;
        l.subtitle = subtitle;
        l.enemyTypes = types;
        l.enemyWeights = weights ?? new float[0];
        l.killsRequired = kills;
        l.spawnInterval = interval;
        l.minSpawnInterval = minInterval;
        l.maxAlive = maxAlive;
        l.healthMultiplier = hp;
        l.speedMultiplier = speed;
    }

    // ================================================================== prefabs
    static GameObject SpriteChild(Transform parent, string name, Sprite sprite, Vector3 localPos, int order = 0)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.sortingOrder = order;
        return go;
    }

    static GameObject SavePrefab(GameObject go, string path)
    {
        var prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
        Object.DestroyImmediate(go);
        return prefab;
    }

    static CharacterAnimator AddCharacterVisuals(GameObject root, Sprite sprite, float height)
    {
        var shadow = SpriteChild(root.transform, "Shadow", Spr("Pixel/shadow.png"), new Vector3(0, -height * 0.46f, 0));
        float sw = shadow.GetComponent<SpriteRenderer>().sprite.bounds.size.x;
        shadow.transform.localScale = Vector3.one * (height * 0.75f / sw);
        var visual = SpriteChild(root.transform, "Visual", sprite, Vector3.zero);
        if (sprite != null) visual.transform.localScale = Vector3.one * (height / sprite.bounds.size.y);
        var anim = root.AddComponent<CharacterAnimator>();
        anim.body = visual.GetComponent<SpriteRenderer>();
        anim.shadow = shadow.GetComponent<SpriteRenderer>();
        anim.rb = root.GetComponent<Rigidbody2D>();
        return anim;
    }

    static void CreatePrefabs(Built b)
    {
        Directory.CreateDirectory(PrefabDir);

        // player bullet (keeps the original Bullet.prefab asset)
        var bullet = new GameObject("Bullet");
        var bs = bullet.AddComponent<Bullet>();
        bs.fromPlayer = true; bs.speed = 18f; bs.lifeTime = 1.2f; bs.damage = 10; bs.radius = 0.1f;
        bs.hitColor = new Color(1f, 0.85f, 0.3f);
        SpriteChild(bullet.transform, "Sprite", Spr("Pixel/bullet.png"), new Vector3(-0.15f, 0, 0), 2000);
        b.gameAssets.playerBulletPrefab = SavePrefab(bullet, PrefabDir + "/Bullet.prefab");

        var eb = new GameObject("EnemyBullet");
        var ebs = eb.AddComponent<Bullet>();
        ebs.fromPlayer = false; ebs.speed = 6f; ebs.lifeTime = 6f; ebs.damage = 1; ebs.radius = 0.13f; ebs.faceDirection = false;
        ebs.hitColor = new Color(1f, 0.4f, 0.4f);
        SpriteChild(eb.transform, "Sprite", Spr("Pixel/orb_red.png"), Vector3.zero, 2100);
        b.gameAssets.enemyBulletPrefab = SavePrefab(eb, PrefabDir + "/EnemyBullet.prefab");

        // enemy (keeps the original Enemy.prefab asset)
        var enemy = new GameObject("Enemy");
        enemy.tag = "Enemy";
        enemy.layer = EnemyLayer;
        var rb = enemy.AddComponent<Rigidbody2D>();
        rb.gravityScale = 0f; rb.freezeRotation = true; rb.interpolation = RigidbodyInterpolation2D.Interpolate;
        rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous; rb.mass = 1f;
        var col = enemy.AddComponent<CircleCollider2D>();
        col.radius = b.underlingA.colliderRadius; col.sharedMaterial = b.slippery;
        AddCharacterVisuals(enemy, b.underlingA.sprite, b.underlingA.visualHeight);
        var es = enemy.AddComponent<Enemy>();
        es.data = b.underlingA;
        b.gameAssets.enemyPrefab = SavePrefab(enemy, PrefabDir + "/Enemy.prefab");

        // boss
        var boss = new GameObject("Boss");
        boss.tag = "Enemy";
        boss.layer = BossLayer;
        var brb = boss.AddComponent<Rigidbody2D>();
        brb.bodyType = RigidbodyType2D.Kinematic; brb.interpolation = RigidbodyInterpolation2D.Interpolate;
        var bcol = boss.AddComponent<CircleCollider2D>();
        bcol.radius = 1.1f; bcol.isTrigger = true;
        var banim = AddCharacterVisuals(boss, b.bossPkk.sprite, 3f);
        banim.bobHeight = 0.12f; banim.swayAngle = 4f; banim.bobSpeed = 6f;
        boss.AddComponent<BossController>().data = b.bossPkk;
        b.gameAssets.bossPrefab = SavePrefab(boss, PrefabDir + "/Boss.prefab");

        // pickup
        var pickup = new GameObject("PickUp");
        pickup.layer = PickupLayer;
        var pcol = pickup.AddComponent<CircleCollider2D>();
        pcol.isTrigger = true; pcol.radius = 0.4f;
        var psh = SpriteChild(pickup.transform, "Shadow", Spr("Pixel/shadow.png"), new Vector3(0, -0.22f, 0));
        psh.transform.localScale = Vector3.one * 0.6f;
        SpriteChild(pickup.transform, "Visual", Spr("Pixel/pickup_heal.png"), new Vector3(0, 0.12f, 0), 50);
        pickup.AddComponent<PickUp>();
        b.gameAssets.pickupPrefab = SavePrefab(pickup, PrefabDir + "/PickUp.prefab");

        b.companionPrefab = CreateCompanionPrefab(b);

        EditorUtility.SetDirty(b.gameAssets);
        AssetDatabase.SaveAssets();
    }

    static GameObject CreateCompanionPrefab(Built b)
    {
        var data = b.companion;
        var go = new GameObject("SupportCompanion");
        go.layer = CompanionLayer;
        var rb = go.AddComponent<Rigidbody2D>();
        rb.gravityScale = 0f; rb.freezeRotation = true; rb.interpolation = RigidbodyInterpolation2D.Interpolate;
        rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous; rb.mass = 1.5f;
        var col = go.AddComponent<CircleCollider2D>();
        col.radius = data.colliderRadius; col.sharedMaterial = b.slippery;

        // green team ring under the feet so the ally never reads as an enemy
        var ring = SpriteChild(go.transform, "TeamRing", Spr("Pixel/ring.png"), new Vector3(0, -data.visualHeight * 0.46f, 0));
        ring.transform.localScale = new Vector3(1.05f, 0.5f, 1f);
        ring.GetComponent<SpriteRenderer>().color = new Color(0.35f, 1f, 0.5f, 0.6f);

        var anim = AddCharacterVisuals(go, data.sprite, data.visualHeight);
        anim.bobHeight = 0.06f;

        var aimPivot = new GameObject("AimPivot").transform;
        aimPivot.SetParent(go.transform, false);
        aimPivot.localPosition = new Vector3(0, -0.1f, 0);
        var gun = SpriteChild(aimPivot, "Gun", Spr("Pixel/gun.png"), new Vector3(0.4f, 0, 0));
        gun.transform.localScale = Vector3.one * 0.85f;
        var firePoint = new GameObject("FirePoint").transform;
        firePoint.SetParent(gun.transform, false);
        firePoint.localPosition = new Vector3(0.42f, 0.02f, 0);
        var flash = SpriteChild(gun.transform, "MuzzleFlash", Spr("Pixel/muzzle_flash.png"), new Vector3(0.6f, 0.02f, 0), 2500);
        flash.GetComponent<SpriteRenderer>().color = new Color(0.7f, 1f, 0.75f);
        flash.SetActive(false);

        var aura = SpriteChild(go.transform, "HealAura", Spr("Pixel/ring.png"), Vector3.zero, 2400);
        aura.GetComponent<SpriteRenderer>().color = new Color(0.4f, 1f, 0.55f, 0.85f);
        aura.GetComponent<SpriteRenderer>().enabled = false;

        // name tag / "HOLD E TO REVIVE" prompt
        var labelGo = new GameObject("Label");
        labelGo.transform.SetParent(go.transform, false);
        labelGo.transform.localPosition = new Vector3(0, data.visualHeight * 0.62f, 0);
        var label = labelGo.AddComponent<TextMeshPro>();
        label.font = font;
        label.fontSharedMaterial = outlineMat;
        label.fontSize = 2.2f;
        label.fontStyle = FontStyles.Bold;
        label.alignment = TextAlignmentOptions.Center;
        label.textWrappingMode = TextWrappingModes.NoWrap;
        label.rectTransform.sizeDelta = new Vector2(5f, 0.6f);
        label.sortingOrder = 3000;
        label.text = data.displayName;

        // revive progress bar
        var bar = new GameObject("ReviveBar").transform;
        bar.SetParent(go.transform, false);
        bar.localPosition = new Vector3(0, data.visualHeight * 0.44f, 0);
        bar.localScale = new Vector3(1.1f, 0.14f, 1f);
        var bg = SpriteChild(bar, "Bg", Spr("Pixel/square.png"), Vector3.zero, 3001);
        bg.GetComponent<SpriteRenderer>().color = new Color(0.05f, 0.05f, 0.08f, 0.9f);
        var fill = SpriteChild(bar, "Fill", Spr("Pixel/square.png"), Vector3.zero, 3002);
        fill.GetComponent<SpriteRenderer>().color = new Color(0.4f, 1f, 0.5f);
        bar.gameObject.SetActive(false);

        var cc = go.AddComponent<CompanionController>();
        cc.data = data;
        cc.anim = anim;
        cc.aimPivot = aimPivot;
        cc.gunRenderer = gun.GetComponent<SpriteRenderer>();
        cc.firePoint = firePoint;
        cc.muzzleFlash = flash;
        cc.teamRing = ring.GetComponent<SpriteRenderer>();
        cc.healAura = aura.GetComponent<SpriteRenderer>();
        cc.label = label;
        cc.reviveBar = bar;
        cc.reviveFill = fill.GetComponent<SpriteRenderer>();
        cc.bulletPrefab = b.gameAssets.playerBulletPrefab;
        cc.plusSprite = Spr("Pixel/plus.png");
        return SavePrefab(go, PrefabDir + "/SupportCompanion.prefab");
    }

    // ================================================================== shared scene pieces
    static Camera MakeCamera(float size, Color bg)
    {
        var go = new GameObject("Main Camera");
        go.tag = "MainCamera";
        go.transform.position = new Vector3(0, 0, -10);
        var cam = go.AddComponent<Camera>();
        cam.orthographic = true;
        cam.orthographicSize = size;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = bg;
        cam.nearClipPlane = 0.3f;
        cam.farClipPlane = 100f;
        go.AddComponent<AudioListener>();
        return cam;
    }

    static void MakeGlobalLight()
    {
        var go = new GameObject("Global Light 2D");
        var light = go.AddComponent<Light2D>();
        light.lightType = Light2D.LightType.Global;
        light.intensity = 1f;
    }

    static AudioManager MakeAudio()
    {
        var go = new GameObject("AudioManager");
        var am = go.AddComponent<AudioManager>();
        string[] sfx =
        {
            "shoot", "reload", "empty", "enemy_hit", "enemy_die", "player_hurt", "pickup", "powerup", "ui_hover", "ui_click",
            "fireball", "enemy_shot", "explosion", "boss_roar", "dash_warn", "level_clear", "game_over", "victory", "level_start", "typewriter",
            "heal", "reinforce", "companion_down", "revive",
        };
        am.sfxClips = new AudioClip[sfx.Length];
        for (int i = 0; i < sfx.Length; i++) am.sfxClips[i] = Clip("SFX/" + sfx[i] + ".wav");
        am.menuMusic = Clip("Music/music_menu.wav");
        am.bossMusic = Clip("Music/music_boss.wav");
        return am;
    }

    static Canvas MakeCanvas()
    {
        var go = new GameObject("Canvas", typeof(RectTransform));
        var canvas = go.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = go.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;
        go.AddComponent<GraphicRaycaster>();
        go.AddComponent<ResponsiveCanvas>(); // larger UI on small touch screens

        var es = new GameObject("EventSystem");
        es.AddComponent<EventSystem>();
        es.AddComponent<StandaloneInputModule>();
        return canvas;
    }

    // ---- UI helpers
    static RectTransform UI(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        go.layer = 5;
        return (RectTransform)go.transform;
    }

    static RectTransform Place(RectTransform rt, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size)
    {
        rt.anchorMin = rt.anchorMax = anchor;
        rt.pivot = pivot;
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        return rt;
    }

    static RectTransform Stretch(RectTransform rt, float l = 0, float r = 0, float t = 0, float b = 0)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.offsetMin = new Vector2(l, b);
        rt.offsetMax = new Vector2(-r, -t);
        return rt;
    }

    static Image Img(string name, Transform parent, Sprite sprite, Color color, bool sliced = false, float ppuMul = 0.3f)
    {
        var rt = UI(name, parent);
        var img = rt.gameObject.AddComponent<Image>();
        img.sprite = sprite;
        img.color = color;
        img.raycastTarget = false;
        if (sliced)
        {
            img.type = Image.Type.Sliced;
            img.pixelsPerUnitMultiplier = ppuMul;
        }
        return img;
    }

    static Image Filled(string name, Transform parent, Color color)
    {
        var img = Img(name, parent, barFillSprite, color);
        img.type = Image.Type.Filled;
        img.fillMethod = Image.FillMethod.Horizontal;
        img.fillOrigin = 0;
        img.fillAmount = 1f;
        return img;
    }

    static TextMeshProUGUI Txt(string name, Transform parent, string text, float size, Color color,
        TextAlignmentOptions align = TextAlignmentOptions.Center, bool outline = true, FontStyles style = FontStyles.Bold)
    {
        var rt = UI(name, parent);
        var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
        t.font = font;
        if (outline) t.fontSharedMaterial = outlineMat;
        t.text = text;
        t.fontSize = size;
        t.color = color;
        t.alignment = align;
        t.fontStyle = style;
        t.raycastTarget = false;
        t.textWrappingMode = TextWrappingModes.NoWrap;
        t.overflowMode = TextOverflowModes.Overflow;
        return t;
    }

    static Button Btn(string name, Transform parent, string label, UnityAction action, Vector2 size, float fontSize = 40, bool dark = false)
    {
        var img = Img(name, parent, dark ? buttonDarkSprite : buttonSprite, Color.white, true, 0.22f);
        img.raycastTarget = true;
        img.rectTransform.sizeDelta = size;
        var btn = img.gameObject.AddComponent<Button>();
        btn.transition = Selectable.Transition.None;
        var nav = btn.navigation;
        nav.mode = Navigation.Mode.None;
        btn.navigation = nav;
        if (action != null) UnityEventTools.AddPersistentListener(btn.onClick, action);
        var fx = img.gameObject.AddComponent<UIButtonFX>();
        fx.normalSprite = dark ? buttonDarkSprite : buttonSprite;
        fx.hoverSprite = dark ? buttonSprite : buttonHoverSprite;
        var t = Txt("Label", img.transform, label, fontSize, Color.white);
        Stretch(t.rectTransform, 10, 10, 4, 10);
        var le = img.gameObject.AddComponent<LayoutElement>();
        le.preferredWidth = size.x;
        le.preferredHeight = size.y;
        return btn;
    }

    static Slider MakeSlider(string name, Transform parent, Vector2 size, Color fill, bool interactive)
    {
        var rt = UI(name, parent);
        rt.sizeDelta = size;
        var slider = rt.gameObject.AddComponent<Slider>();
        var bg = Img("Background", rt, barBgSprite, Color.white, true, 0.12f);
        Stretch(bg.rectTransform);
        var area = UI("Fill Area", rt);
        Stretch(area, 6, 6, 6, 6);
        var f = Img("Fill", area, barFillSprite, fill, true, 0.12f);
        Stretch(f.rectTransform);
        slider.fillRect = f.rectTransform;
        slider.direction = Slider.Direction.LeftToRight;
        slider.minValue = 0f;
        slider.maxValue = 1f;
        slider.value = 1f;
        slider.transition = Selectable.Transition.None;
        slider.interactable = interactive;
        var nav = slider.navigation;
        nav.mode = Navigation.Mode.None;
        slider.navigation = nav;
        if (interactive)
        {
            bg.raycastTarget = true;
            var handleArea = UI("Handle Slide Area", rt);
            Stretch(handleArea, 14, 14, 0, 0);
            var h = Img("Handle", handleArea, buttonHoverSprite, Color.white, true, 0.18f);
            h.raycastTarget = true;
            h.rectTransform.sizeDelta = new Vector2(30, size.y + 18);
            slider.handleRect = h.rectTransform;
            slider.targetGraphic = h;
        }
        return slider;
    }

    static Toggle MakeToggle(string name, Transform parent, string label)
    {
        var rt = UI(name, parent);
        rt.sizeDelta = new Vector2(520, 56);
        var toggle = rt.gameObject.AddComponent<Toggle>();
        var box = Img("Box", rt, buttonDarkSprite, Color.white, true, 0.2f);
        Place(box.rectTransform, new Vector2(1, 0.5f), new Vector2(1, 0.5f), Vector2.zero, new Vector2(56, 56));
        box.raycastTarget = true;
        var check = Img("Check", box.transform, buttonHoverSprite, Color.white, true, 0.2f);
        Stretch(check.rectTransform, 10, 10, 10, 10);
        toggle.graphic = check;
        toggle.targetGraphic = box;
        toggle.transition = Selectable.Transition.None;
        var nav = toggle.navigation;
        nav.mode = Navigation.Mode.None;
        toggle.navigation = nav;
        var t = Txt("Label", rt, label, 34, Color.white, TextAlignmentOptions.MidlineLeft);
        Stretch(t.rectTransform, 0, 70, 0, 0);
        return toggle;
    }

    // The project renders in Linear colour space, where UI alpha blending looks much weaker than the
    // same alpha in an image editor. Convert a "designer" (gamma) alpha for dark overlays so they
    // darken the screen as intended.
    static Color Over(Color c)
    {
        if (PlayerSettings.colorSpace == ColorSpace.Linear)
            c.a = 1f - Mathf.Pow(1f - c.a, 2.2f);
        return c;
    }

    static RectTransform Dim(string name, Transform parent, Color color)
    {
        var img = Img(name, parent, null, Over(color));
        img.raycastTarget = true; // block clicks to whatever is behind
        Stretch(img.rectTransform);
        return img.rectTransform;
    }

    static RectTransform Box(Transform parent, Vector2 size, bool light = false)
    {
        var img = Img("Box", parent, light ? panelLightSprite : panelSprite, Color.white, true, 0.18f);
        Place(img.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, size);
        return img.rectTransform;
    }

    static Image Checker(string name, Transform parent, float height)
    {
        var img = Img(name, parent, checkerSprite, Color.white);
        img.type = Image.Type.Tiled;
        img.pixelsPerUnitMultiplier = 100f / (height * 1f) * 0.16f;
        return img;
    }

    static VerticalLayoutGroup Column(RectTransform rt, float spacing)
    {
        var v = rt.gameObject.AddComponent<VerticalLayoutGroup>();
        v.spacing = spacing;
        v.childAlignment = TextAnchor.UpperCenter;
        v.childControlWidth = false;
        v.childControlHeight = false;
        v.childForceExpandWidth = false;
        v.childForceExpandHeight = false;
        return v;
    }

    static SettingsPanel MakeSettings(Transform parent)
    {
        var root = Dim("Settings", parent, new Color(0, 0, 0, 0.6f));
        var box = Box(root, new Vector2(720, 800));
        var title = Txt("Title", box, "SETTINGS", 64, Gold);
        Place(title.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -36), new Vector2(600, 80));
        var sp = root.gameObject.AddComponent<SettingsPanel>();

        var ml = Txt("MusicLabel", box, "MUSIC", 32, Color.white, TextAlignmentOptions.MidlineLeft);
        Place(ml.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -150), new Vector2(560, 40));
        sp.musicSlider = MakeSlider("MusicSlider", box, new Vector2(560, 34), Red, true);
        Place((RectTransform)sp.musicSlider.transform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -196), new Vector2(560, 34));
        UnityEventTools.AddPersistentListener(sp.musicSlider.onValueChanged, sp.OnMusicChanged);

        var sl = Txt("SfxLabel", box, "SOUND EFFECTS", 32, Color.white, TextAlignmentOptions.MidlineLeft);
        Place(sl.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -256), new Vector2(560, 40));
        sp.sfxSlider = MakeSlider("SfxSlider", box, new Vector2(560, 34), Red, true);
        Place((RectTransform)sp.sfxSlider.transform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -302), new Vector2(560, 34));
        UnityEventTools.AddPersistentListener(sp.sfxSlider.onValueChanged, sp.OnSfxChanged);

        sp.shakeToggle = MakeToggle("ShakeToggle", box, "SCREEN SHAKE");
        Place((RectTransform)sp.shakeToggle.transform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -370), new Vector2(560, 56));
        UnityEventTools.AddPersistentListener(sp.shakeToggle.onValueChanged, sp.OnShakeChanged);

        sp.fullscreenToggle = MakeToggle("FullscreenToggle", box, "FULLSCREEN");
        Place((RectTransform)sp.fullscreenToggle.transform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -440), new Vector2(560, 56));
        UnityEventTools.AddPersistentListener(sp.fullscreenToggle.onValueChanged, sp.OnFullscreenChanged);

        // input mode (Auto / Touch / Keyboard & Mouse) and graphics quality (Low / Medium / High)
        var ctl = Btn("ControlsButton", box, "CONTROLS:  AUTO", sp.CycleControls, new Vector2(560, 62), 28, true);
        Place((RectTransform)ctl.transform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -515), new Vector2(560, 62));
        sp.controlsLabel = ctl.GetComponentInChildren<TextMeshProUGUI>();
        var gfx = Btn("GraphicsButton", box, "GRAPHICS:  HIGH", sp.CycleGraphics, new Vector2(560, 62), 28, true);
        Place((RectTransform)gfx.transform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -592), new Vector2(560, 62));
        sp.graphicsLabel = gfx.GetComponentInChildren<TextMeshProUGUI>();

        var back = Btn("BackButton", box, "BACK", sp.Close, new Vector2(360, 80));
        Place((RectTransform)back.transform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 40), new Vector2(360, 80));
        root.gameObject.SetActive(false);
        return sp;
    }

    // ================================================================== main menu scene
    static void BuildMenuScene()
    {
        Directory.CreateDirectory("Assets/Scenes");
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        var cam = MakeCamera(6f, new Color(0.08f, 0.15f, 0.09f));
        var bgCtl = cam.gameObject.AddComponent<MenuBackground>();
        bgCtl.rangeX = 3f; bgCtl.rangeY = 2.5f;
        MakeGlobalLight();
        var map = new GameObject("MenuMap");
        var msr = map.AddComponent<SpriteRenderer>();
        msr.sprite = Spr("Maps/map_school.png");
        msr.sortingOrder = -100;
        MakeAudio();

        var canvas = MakeCanvas();
        var c = canvas.transform;
        var menu = canvas.gameObject.AddComponent<MainMenuController>();

        var dim = Img("Dim", c, null, Over(new Color(0.03f, 0.03f, 0.08f, 0.55f)));
        Stretch(dim.rectTransform);
        var vig = Img("Vignette", c, Spr("UI/vignette.png"), Over(new Color(0, 0, 0, 0.9f)));
        Stretch(vig.rectTransform);

        // hero characters on the right
        var heroes = UI("Heroes", c);
        Place(heroes, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-120, -20), new Vector2(760, 760));
        var ua = Img("UnderlingA", heroes, Spr("Characters/underling_a.png"), new Color(1, 1, 1, 0.9f));
        ua.preserveAspect = true;
        Place(ua.rectTransform, new Vector2(0, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(110, 160), new Vector2(240, 300));
        ua.rectTransform.localRotation = Quaternion.Euler(0, 0, 12);
        var ub = Img("UnderlingB", heroes, Spr("Characters/underling_b.png"), new Color(1, 1, 1, 0.9f));
        ub.preserveAspect = true;
        Place(ub.rectTransform, new Vector2(1, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-90, 210), new Vector2(230, 300));
        ub.rectTransform.localRotation = Quaternion.Euler(0, 0, -10);
        var hero = Img("Adul", heroes, Spr("Characters/player.png"), Color.white);
        hero.preserveAspect = true;
        Place(hero.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -40), new Vector2(440, 560));
        var gun = Img("Gun", hero.transform, Spr("Pixel/gun.png"), Color.white);
        gun.preserveAspect = true;
        Place(gun.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(210, -150), new Vector2(220, 110));
        gun.rectTransform.localRotation = Quaternion.Euler(0, 0, 18);
        menu.heroImage = hero.rectTransform;

        // title
        var title = UI("Title", c);
        Place(title, new Vector2(0, 1), new Vector2(0, 1), new Vector2(110, -90), new Vector2(980, 300));
        var ct = Checker("CheckerTop", title, 26);
        Place(ct.rectTransform, new Vector2(0, 1), new Vector2(0, 1), Vector2.zero, new Vector2(820, 26));
        var tt = Txt("TitleText", title, "CalGalDelParPan", 124, Color.white, TextAlignmentOptions.TopLeft);
        Place(tt.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, -34), new Vector2(980, 150));
        var st = Txt("Subtitle", title, "SAN VICENTE SURVIVAL SHOOTER", 38, Gold, TextAlignmentOptions.TopLeft);
        Place(st.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(6, -180), new Vector2(980, 50));
        var cb = Checker("CheckerBottom", title, 26);
        Place(cb.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, -240), new Vector2(820, 26));
        menu.titleBlock = title;

        // buttons
        var col = UI("Buttons", c);
        // starts high enough that all five buttons (with CONTINUE shown) clear the high-score line
        Place(col, new Vector2(0, 0.5f), new Vector2(0, 1), new Vector2(120, 110), new Vector2(520, 480));
        var v = Column(col, 18);
        v.childAlignment = TextAnchor.UpperLeft;
        Btn("PlayButton", col, "PLAY", menu.Play, new Vector2(500, 92), 48);
        var cont = Btn("ContinueButton", col, "CONTINUE", menu.Continue, new Vector2(500, 76), 34, true);
        menu.continueButton = cont;
        menu.continueLabel = cont.GetComponentInChildren<TextMeshProUGUI>();
        Btn("SettingsButton", col, "SETTINGS", menu.OpenSettings, new Vector2(500, 76), 34, true);
        Btn("HowToButton", col, "HOW TO PLAY", menu.OpenHowTo, new Vector2(500, 76), 34, true);
        Btn("QuitButton", col, "QUIT", menu.Quit, new Vector2(500, 76), 34, true);

        var hs = Txt("HighScore", c, "HIGH SCORE 0", 30, Gold, TextAlignmentOptions.BottomLeft);
        Place(hs.rectTransform, new Vector2(0, 0), new Vector2(0, 0), new Vector2(120, 40), new Vector2(700, 40));
        menu.highScoreText = hs;
        var credits = Txt("Credits", c, "A game by Cala-or · Delos Reyes · Galapon · Panotolan · Parpan", 22, new Color(1, 1, 1, 0.75f), TextAlignmentOptions.BottomRight);
        Place(credits.rectTransform, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-40, 30), new Vector2(1000, 32));

        // how to play
        var how = Dim("HowToPlay", c, new Color(0, 0, 0, 0.65f));
        var hbox = Box(how, new Vector2(1180, 760));
        var ht = Txt("Title", hbox, "HOW TO PLAY", 64, Gold);
        Place(ht.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -34), new Vector2(900, 80));
        var controls = Txt("Controls", hbox,
            "<color=#FFD84A>WASD / ARROWS</color>   Move\n" +
            "<color=#FFD84A>MOUSE</color>   Aim\n" +
            "<color=#FFD84A>LEFT CLICK / CTRL</color>   Shoot\n" +
            "<color=#FFD84A>R</color>   Reload\n" +
            "<color=#FFD84A>ESC / P</color>   Pause\n\n" +
            "Survive 10 levels across the school, the hospital and the police station. " +
            "Clear each level's quota, beat the bosses on Levels 5, 7 and 10, and don't let them touch you. " +
            "After each level, pick one of three upgrades.",
            32, Color.white, TextAlignmentOptions.TopLeft, true, FontStyles.Normal);
        controls.textWrappingMode = TextWrappingModes.Normal;
        Place(controls.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(70, -140), new Vector2(620, 520));
        var howHint = controls.gameObject.AddComponent<InputHintText>();
        howHint.desktopText = controls.text;
        howHint.touchText =
            "<color=#FFD84A>LEFT STICK</color>   Move\n" +
            "<color=#FFD84A>RIGHT STICK</color>   Aim (push further to shoot)\n" +
            "<color=#FFD84A>R BUTTON</color>   Reload\n" +
            "<color=#FFD84A>II BUTTON</color>   Pause\n" +
            "<color=#FFD84A>HOLD REVIVE</color>   Revive your support\n\n" +
            "Play in landscape. Survive 10 levels across the school, the hospital and the police station. " +
            "Clear each level's quota, beat the bosses on Levels 5, 7 and 10, and don't let them touch you. " +
            "After each level, tap one of three upgrades.";
        string[] pick = { "pickup_heal", "pickup_rapid", "pickup_spread", "pickup_shield" };
        string[] pickText = { "HEAL  +3 HP", "RAPID FIRE", "SPREAD SHOT", "SHIELD" };
        for (int i = 0; i < 4; i++)
        {
            var icon = Img("Pickup" + i, hbox, Spr("Pixel/" + pick[i] + ".png"), Color.white);
            Place(icon.rectTransform, new Vector2(1, 1), new Vector2(0, 1), new Vector2(-430, -150 - i * 100), new Vector2(76, 76));
            var lbl = Txt("PickupLabel" + i, hbox, pickText[i], 30, Color.white, TextAlignmentOptions.MidlineLeft);
            Place(lbl.rectTransform, new Vector2(1, 1), new Vector2(0, 1), new Vector2(-336, -158 - i * 100), new Vector2(320, 60));
        }
        var hback = Btn("BackButton", hbox, "BACK", menu.CloseHowTo, new Vector2(360, 80));
        Place((RectTransform)hback.transform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 40), new Vector2(360, 80));
        how.gameObject.SetActive(false);
        menu.howToPanel = how.gameObject;

        menu.settingsPanel = MakeSettings(c).gameObject;

        EditorSceneManager.SaveScene(scene, MenuScenePath);
    }

    // ================================================================== gameplay scene
    static void BuildGameScene(Built b)
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var cam = MakeCamera(4.6f, b.maps[0].backgroundColor);
        var camCtl = cam.gameObject.AddComponent<CameraController>();
        MakeGlobalLight();
        MakeAudio();

        // ---- maps
        var mapRoots = new MapRuntime[3];
        string[] mapNames = { "Map_School", "Map_Hospital", "Map_Police" };
        for (int i = 0; i < 3; i++)
        {
            var go = new GameObject(mapNames[i]);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = b.maps[i].mapSprite;
            sr.sortingOrder = -30000;
            var mr = go.AddComponent<MapRuntime>();
            mr.definition = b.maps[i];
            mr.mapRenderer = sr;
            mr.RebuildWalls();
            go.SetActive(i == 0);
            mapRoots[i] = mr;
        }

        // ---- player
        var player = new GameObject("Player");
        player.tag = "Player";
        player.layer = PlayerLayer;
        player.transform.position = b.maps[0].PxToWorld(b.maps[0].playerSpawnPx);
        var prb = player.AddComponent<Rigidbody2D>();
        prb.gravityScale = 0f; prb.freezeRotation = true; prb.interpolation = RigidbodyInterpolation2D.Interpolate;
        prb.collisionDetectionMode = CollisionDetectionMode2D.Continuous; prb.mass = 2f;
        var pcol = player.AddComponent<CircleCollider2D>();
        pcol.radius = 0.36f; pcol.sharedMaterial = b.slippery;
        var panim = AddCharacterVisuals(player, Spr("Characters/player.png"), 1.15f);
        panim.sortingOffset = 1;

        var aimPivot = new GameObject("AimPivot").transform;
        aimPivot.SetParent(player.transform, false);
        aimPivot.localPosition = new Vector3(0, -0.12f, 0);
        var gun = SpriteChild(aimPivot, "Gun", Spr("Pixel/gun.png"), new Vector3(0.48f, 0, 0));
        var firePoint = new GameObject("FirePoint").transform;
        firePoint.SetParent(gun.transform, false);
        firePoint.localPosition = new Vector3(0.42f, 0.02f, 0);
        var flash = SpriteChild(gun.transform, "MuzzleFlash", Spr("Pixel/muzzle_flash.png"), new Vector3(0.6f, 0.02f, 0), 2500);
        flash.SetActive(false);
        var shield = SpriteChild(player.transform, "Shield", Spr("Pixel/ring.png"), Vector3.zero, 2400);
        shield.GetComponent<SpriteRenderer>().color = new Color(0.35f, 1f, 0.6f, 0.8f);
        shield.transform.localScale = Vector3.one * 1.5f;
        shield.SetActive(false);

        var pc = player.AddComponent<PlayerController>();
        pc.moveSpeed = 5f;
        var ps = player.AddComponent<PlayerShooting>();
        ps.bulletPrefab = b.gameAssets.playerBulletPrefab;
        ps.firePoint = firePoint;
        ps.aimPivot = aimPivot;
        ps.gunRenderer = gun.GetComponent<SpriteRenderer>();
        ps.muzzleFlash = flash;
        ps.bulletDamage = 10;
        var ph = player.AddComponent<PlayerHealth>();
        ph.shieldVisual = shield;
        player.AddComponent<PlayerStats>();
        camCtl.target = player.transform;

        // ---- systems
        var gmGo = new GameObject("GameManager");
        var gm = gmGo.AddComponent<GameManager>();
        var spawnerGo = new GameObject("Spawner");
        var spawner = spawnerGo.AddComponent<EnemySpawner>();
        spawner.enemyPrefab = b.gameAssets.enemyPrefab;
        var pathfinder = new GameObject("Pathfinder").AddComponent<Pathfinder>();
        new GameObject("FXManager").AddComponent<FXManager>();
        var lmGo = new GameObject("LevelManager");
        var lm = lmGo.AddComponent<LevelManager>();
        lm.levels = b.levels;
        lm.maps = mapRoots;
        lm.player = pc;
        lm.spawner = spawner;
        lm.pathfinder = pathfinder;
        lm.cameraController = camCtl;
        var cm = new GameObject("CompanionManager").AddComponent<CompanionManager>();
        cm.data = b.companion;
        cm.companionPrefab = b.companionPrefab;
        cm.player = ph;
        var um = new GameObject("UpgradeManager").AddComponent<UpgradeManager>();
        um.database = b.upgrades;
        um.player = ph;

        // ---- UI
        var canvas = MakeCanvas();
        var c = canvas.transform;
        var ui = canvas.gameObject.AddComponent<UIManager>();
        BuildHud(c, ui);
        cm.hud = BuildCompanionHud(c.Find("HUD"), c);
        BuildTouchControls(c);
        lm.story = BuildStory(c);
        um.selectionUI = BuildUpgradeScreen(c);
        BuildPause(c, ui, gm);
        BuildEndPanels(c, ui, gm);
        var cross = Img("Crosshair", c, Spr("Pixel/crosshair.png"), Color.white);
        Place(cross.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(52, 52));
        ui.crosshair = cross.rectTransform;

        gm.pauseMenuPanel = ui.pausePanel;
        gm.gameOverPanel = ui.gameOverPanel;

        EditorSceneManager.SaveScene(scene, GameScenePath);
    }

    static void BuildHud(Transform c, UIManager ui)
    {
        var hud = Stretch(UI("HUD", c));
        ui.hudGroup = hud.gameObject.AddComponent<CanvasGroup>();
        ui.hudGroup.blocksRaycasts = false;

        // damage vignette (behind everything else in the HUD)
        var flash = Img("DamageFlash", hud, Spr("UI/vignette.png"), new Color(0.9f, 0.08f, 0.1f, 0f));
        Stretch(flash.rectTransform);
        ui.damageFlash = flash;

        // health (bottom-left), as in the storyboard: heart badge + red bar
        var hg = UI("HealthGroup", hud);
        Place(hg, Vector2.zero, Vector2.zero, new Vector2(36, 34), new Vector2(600, 110));
        var slider = MakeSlider("HealthSlider", hg, new Vector2(460, 44), Red, false);
        var srt = (RectTransform)slider.transform;
        Place(srt, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(80, -12), new Vector2(460, 44));
        var trail = Filled("Trail", srt, new Color(1f, 0.85f, 0.45f));
        Stretch(trail.rectTransform, 6, 6, 6, 6);
        trail.transform.SetSiblingIndex(1);
        var hb = hg.gameObject.AddComponent<HealthBarUI>();
        hb.healthSlider = slider;
        hb.trailFill = trail;
        hb.fillImage = slider.fillRect.GetComponent<Image>();
        var htxt = Txt("Health", srt, "10 / 10", 28, Color.white);
        Stretch(htxt.rectTransform, 0, 0, 0, 2);
        hb.healthText = htxt;
        var badge = Img("HeartBadge", hg, Spr("UI/heart_badge.png"), Color.white);
        Place(badge.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(0, -12), new Vector2(104, 104));
        ui.healthBar = hb;

        // power-ups above the health bar
        var pw = UI("PowerUps", hg);
        Place(pw, new Vector2(0, 1), new Vector2(0, 0), new Vector2(110, -8), new Vector2(300, 50));
        var hl = pw.gameObject.AddComponent<HorizontalLayoutGroup>();
        hl.spacing = 12; hl.childControlWidth = false; hl.childControlHeight = false; hl.childForceExpandWidth = false;
        Image Power(string n, string sprite, Color col, out Image fill)
        {
            var icon = Img(n, pw, Spr("Pixel/" + sprite + ".png"), Color.white);
            icon.rectTransform.sizeDelta = new Vector2(46, 46);
            var bg = Img("TimerBg", icon.transform, barBgSprite, Color.white, true, 0.1f);
            Place(bg.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 1), new Vector2(0, -2), new Vector2(46, 10));
            fill = Filled("Timer", bg.transform, col);
            Stretch(fill.rectTransform, 2, 2, 2, 2);
            icon.gameObject.SetActive(false);
            return icon;
        }
        ui.rapidIcon = Power("RapidFire", "pickup_rapid", Gold, out ui.rapidFill);
        ui.spreadIcon = Power("SpreadShot", "pickup_spread", new Color(0.4f, 0.6f, 1f), out ui.spreadFill);
        ui.shieldIcon = Power("Shield", "pickup_shield", new Color(0.35f, 0.95f, 0.6f), out ui.shieldFill);

        // ammo (bottom-right)
        var ag = Img("AmmoGroup", hud, panelSprite, Color.white, true, 0.18f);
        Place(ag.rectTransform, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-36, 34), new Vector2(330, 116));
        var al = Txt("AmmoLabel", ag.transform, "AMMO", 22, new Color(1, 1, 1, 0.6f), TextAlignmentOptions.TopLeft, false);
        Place(al.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(26, -14), new Vector2(200, 30));
        var bi = Img("BulletIcon", ag.transform, Spr("UI/icon_bullet.png"), Color.white);
        Place(bi.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(28, -12), new Vector2(22, 44));
        var at = Txt("Ammo", ag.transform, "12 / 12", 54, Color.white, TextAlignmentOptions.MidlineRight);
        Place(at.rectTransform, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-26, -10), new Vector2(250, 64));
        ui.ammoText = at;
        var rg = UI("ReloadBar", ag.transform);
        Place(rg, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 12), new Vector2(280, 12));
        var rbg = Img("Bg", rg, barBgSprite, Color.white, true, 0.1f);
        Stretch(rbg.rectTransform);
        ui.reloadFill = Filled("Fill", rg, Gold);
        Stretch(ui.reloadFill.rectTransform, 2, 2, 2, 2);
        ui.reloadGroup = rg.gameObject;
        var rh = Txt("ReloadHint", hud, "R  RELOAD", 20, new Color(1, 1, 1, 0.55f), TextAlignmentOptions.BottomRight, false);
        Place(rh.rectTransform, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-40, 154), new Vector2(300, 28));

        // level / objective (top-left)
        var lg = Img("LevelGroup", hud, panelSprite, Color.white, true, 0.18f);
        Place(lg.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(36, -30), new Vector2(480, 158));
        var lt = Txt("Level", lg.transform, "LEVEL 1", 50, Color.white, TextAlignmentOptions.TopLeft);
        Place(lt.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(26, -14), new Vector2(430, 60));
        ui.levelText = lt;
        var mt = Txt("Map", lg.transform, "SCHOOL & PLAZA", 24, Gold, TextAlignmentOptions.TopLeft, false);
        Place(mt.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(28, -72), new Vector2(430, 30));
        ui.mapText = mt;
        var sk = Img("SkullIcon", lg.transform, Spr("UI/icon_skull.png"), Color.white);
        Place(sk.rectTransform, new Vector2(0, 0), new Vector2(0, 0), new Vector2(28, 22), new Vector2(34, 30));
        var ot = Txt("Objective", lg.transform, "DEFEAT 0 / 12", 28, Color.white, TextAlignmentOptions.BottomLeft);
        Place(ot.rectTransform, new Vector2(0, 0), new Vector2(0, 0), new Vector2(74, 18), new Vector2(380, 38));
        ui.objectiveText = ot;

        BuildUpgradeHud(hud);

        // score (top-right)
        var sg = Img("ScoreGroup", hud, panelSprite, Color.white, true, 0.18f);
        Place(sg.rectTransform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-36, -30), new Vector2(380, 158));
        var sl = Txt("ScoreLabel", sg.transform, "SCORE", 22, new Color(1, 1, 1, 0.6f), TextAlignmentOptions.TopRight, false);
        Place(sl.rectTransform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-26, -14), new Vector2(300, 30));
        var sv = Txt("Score", sg.transform, "0", 62, Gold, TextAlignmentOptions.TopRight);
        Place(sv.rectTransform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-26, -40), new Vector2(330, 70));
        ui.scoreText = sv;
        var best = Txt("Best", sg.transform, "BEST 0", 22, new Color(1, 1, 1, 0.7f), TextAlignmentOptions.BottomRight, false);
        Place(best.rectTransform, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-26, 16), new Vector2(300, 30));
        ui.highScoreText = best;

        // boss bar (top-centre): red pixel name over a long bar with a pixel heart, as in the storyboard
        var bg2 = UI("BossGroup", hud);
        Place(bg2, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -26), new Vector2(1000, 130));
        var bn = Txt("BossName", bg2, "PKK BOSS", 52, new Color(0.96f, 0.26f, 0.26f));
        Place(bn.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(40, 0), new Vector2(800, 60));
        ui.bossNameText = bn;
        var bar = Img("BossBar", bg2, barBgSprite, Color.white, true, 0.1f);
        Place(bar.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(40, -66), new Vector2(880, 44));
        ui.bossTrail = Filled("Trail", bar.transform, new Color(1f, 0.85f, 0.5f));
        Stretch(ui.bossTrail.rectTransform, 6, 6, 6, 6);
        ui.bossFill = Filled("Fill", bar.transform, new Color(0.62f, 0.52f, 0.78f));
        Stretch(ui.bossFill.rectTransform, 6, 6, 6, 6);
        var heart = Img("BossHeart", bg2, Spr("UI/icon_boss_heart.png"), Color.white);
        Place(heart.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(-440, -50), new Vector2(96, 84));
        ui.bossGroup = bg2.gameObject;

        // level banner (centre)
        var banner = UI("Banner", c);
        Place(banner, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 120), new Vector2(2400, 230));
        ui.bannerGroup = banner.gameObject.AddComponent<CanvasGroup>();
        ui.bannerGroup.blocksRaycasts = false;
        var bbg = Img("Bg", banner, null, Over(new Color(0.04f, 0.04f, 0.08f, 0.72f)));
        Stretch(bbg.rectTransform);
        var top = Checker("CheckerTop", banner, 18);
        Place(top.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 0), Vector2.zero, new Vector2(2400, 18));
        var bot = Checker("CheckerBottom", banner, 18);
        Place(bot.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 1), Vector2.zero, new Vector2(2400, 18));
        var btitle = Txt("Title", banner, "LEVEL 1", 112, Color.white);
        Place(btitle.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 26), new Vector2(1600, 130));
        ui.bannerTitle = btitle;
        var bsub = Txt("Subtitle", banner, "", 38, Gold);
        Place(bsub.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -62), new Vector2(1600, 50));
        ui.bannerSubtitle = bsub;
    }

    // Companion panel (bottom-left, above the health bar) and the reinforcement toast (top-centre).
    static CompanionHUD BuildCompanionHud(Transform hud, Transform canvas)
    {
        var green = new Color(0.45f, 1f, 0.55f);
        var host = UI("CompanionHUD", hud);
        Stretch(host);
        var ch = host.gameObject.AddComponent<CompanionHUD>();

        var panel = Img("CompanionPanel", host, panelSprite, Color.white, true, 0.18f);
        Place(panel.rectTransform, Vector2.zero, Vector2.zero, new Vector2(36, 214), new Vector2(470, 118));
        ch.panel = panel.gameObject;

        var frame = Img("PortraitFrame", panel.transform, Spr("UI/button_dark.png"), new Color(0.35f, 0.9f, 0.5f), true, 0.2f);
        Place(frame.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(12, 0), new Vector2(96, 96));
        var face = Img("Portrait", frame.transform, CompanionPortrait, Color.white);
        Stretch(face.rectTransform, 6, 6, 6, 6);
        face.preserveAspect = true;
        ch.portrait = face;

        var nm = Txt("Name", panel.transform, "SUPPORT", 26, green, TextAlignmentOptions.TopLeft);
        Place(nm.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(122, -12), new Vector2(220, 32));
        ch.nameText = nm;

        var bar = Img("HealthBar", panel.transform, barBgSprite, Color.white, true, 0.1f);
        Place(bar.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(122, -48), new Vector2(250, 30));
        var fill = Filled("Fill", bar.transform, green);
        Stretch(fill.rectTransform, 4, 4, 4, 4);
        ch.healthFill = fill;
        var ht = Txt("HP", bar.transform, "8 / 8", 20, Color.white);
        Stretch(ht.rectTransform, 0, 0, 0, 1);
        ch.healthText = ht;

        var st = Txt("Status", panel.transform, "HEAL READY", 19, green, TextAlignmentOptions.BottomLeft, false);
        Place(st.rectTransform, new Vector2(0, 0), new Vector2(0, 0), new Vector2(124, 10), new Vector2(330, 26));
        ch.statusText = st;

        // heal cooldown dial
        var icon = Img("HealIcon", panel.transform, Spr("UI/icon_heal.png"), Color.white);
        Place(icon.rectTransform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-14, -16), new Vector2(66, 66));
        ch.healIcon = icon;
        var dial = Img("Cooldown", icon.transform, Spr("Pixel/circle.png"), new Color(0.03f, 0.03f, 0.06f, 0.72f));
        Stretch(dial.rectTransform, 3, 3, 3, 3);
        dial.type = Image.Type.Filled;
        dial.fillMethod = Image.FillMethod.Radial360;
        dial.fillOrigin = (int)Image.Origin360.Top;
        dial.fillClockwise = false;
        dial.fillAmount = 0f;
        ch.healCooldownFill = dial;
        var tt = Txt("Timer", icon.transform, "", 30, Color.white);
        Stretch(tt.rectTransform);
        ch.healTimerText = tt;
        var hl = Txt("HealLabel", panel.transform, "HEAL", 16, new Color(1, 1, 1, 0.6f), TextAlignmentOptions.Bottom, false);
        Place(hl.rectTransform, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-14, 8), new Vector2(66, 22));

        // reinforcement toast
        var toast = UI("CompanionToast", canvas);
        Place(toast, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -186), new Vector2(1060, 112));
        ch.toastGroup = toast.gameObject.AddComponent<CanvasGroup>();
        ch.toastGroup.blocksRaycasts = false;
        var tbg = Img("Bg", toast, panelSprite, Color.white, true, 0.18f);
        Stretch(tbg.rectTransform);
        var accent = Img("Accent", toast, null, green);
        Place(accent.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(10, 0), new Vector2(10, 84));
        ch.toastAccent = accent;
        var ticon = Img("Icon", toast, CompanionPortrait, Color.white);
        ticon.preserveAspect = true;
        Place(ticon.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(30, 0), new Vector2(86, 86));
        var title = Txt("Title", toast, "SUPPORT REINFORCEMENT ARRIVED!", 44, green, TextAlignmentOptions.Left);
        Place(title.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(132, -10), new Vector2(900, 56));
        ch.toastTitle = title;
        var sub = Txt("Subtitle", toast, "", 24, new Color(1, 1, 1, 0.85f), TextAlignmentOptions.Left, false);
        Place(sub.rectTransform, new Vector2(0, 0), new Vector2(0, 0), new Vector2(134, 12), new Vector2(900, 34));
        ch.toastSubtitle = sub;
        return ch;
    }

    static Sprite CompanionPortrait => Spr("Portraits/companion_face.png");

    // Twin-stick touch controls (shown only in touch mode during play) and the touch-mode HUD layout.
    static void BuildTouchControls(Transform c)
    {
        var layer = UI("TouchLayer", c);
        Stretch(layer);
        var tc = layer.gameObject.AddComponent<TouchControls>();

        var controls = UI("Controls", layer);
        Stretch(controls);
        tc.root = controls.gameObject.AddComponent<CanvasGroup>();

        Sprite circle = Spr("Pixel/circle.png"), ring = Spr("Pixel/ring.png");
        const float radius = 120f;

        VirtualJoystick Stick(string name, Vector2 zoneMin, Vector2 zoneMax, Vector2 homeAnchor, Vector2 home, Color knobColor, string caption)
        {
            var zone = Img(name, controls, null, new Color(0, 0, 0, 0)); // invisible touch area
            zone.raycastTarget = true;
            zone.rectTransform.anchorMin = zoneMin;
            zone.rectTransform.anchorMax = zoneMax;
            zone.rectTransform.offsetMin = zone.rectTransform.offsetMax = Vector2.zero;
            var js = zone.gameObject.AddComponent<VirtualJoystick>();

            var stickBase = UI("Base", zone.transform);
            Place(stickBase, homeAnchor, new Vector2(0.5f, 0.5f), home, new Vector2(radius * 2 + 40, radius * 2 + 40));
            js.group = stickBase.gameObject.AddComponent<CanvasGroup>();
            js.group.blocksRaycasts = false;
            var fill = Img("Fill", stickBase, circle, new Color(0.05f, 0.05f, 0.1f, 0.45f));
            Stretch(fill.rectTransform);
            var rim = Img("Rim", stickBase, ring, new Color(1f, 1f, 1f, 0.8f));
            Stretch(rim.rectTransform);
            var knob = Img("Knob", stickBase, circle, knobColor);
            Place(knob.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(120, 120));
            var knobRim = Img("KnobRim", knob.transform, ring, new Color(0.08f, 0.06f, 0.1f, 0.9f));
            Stretch(knobRim.rectTransform);
            var cap = Txt("Caption", stickBase, caption, 22, new Color(1, 1, 1, 0.85f), TextAlignmentOptions.Center, true);
            Place(cap.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 1), new Vector2(0, -6), new Vector2(300, 30));

            js.stickBase = stickBase;
            js.knob = knob.rectTransform;
            js.radius = radius;
            return js;
        }

        tc.moveStick = Stick("MoveZone", new Vector2(0, 0), new Vector2(0.45f, 0.62f), new Vector2(0, 0), new Vector2(230, 230), new Color(1f, 1f, 1f, 0.95f), "MOVE");
        tc.aimStick = Stick("AimZone", new Vector2(0.55f, 0), new Vector2(1, 0.62f), new Vector2(1, 0), new Vector2(-230, 230), new Color(0.95f, 0.3f, 0.3f, 0.95f), "AIM + FIRE");

        TouchButton Button(string name, Vector2 anchor, Vector2 pos, float size, Color color, string label, Sprite icon)
        {
            var bg = Img(name, controls, circle, color);
            bg.raycastTarget = true;
            Place(bg.rectTransform, anchor, new Vector2(0.5f, 0.5f), pos, new Vector2(size, size));
            var rim = Img("Rim", bg.transform, ring, new Color(1f, 1f, 1f, 0.85f));
            Stretch(rim.rectTransform);
            if (icon != null)
            {
                var ic = Img("Icon", bg.transform, icon, Color.white);
                ic.preserveAspect = true;
                Place(ic.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 12), new Vector2(size * 0.42f, size * 0.42f));
            }
            var t = Txt("Label", bg.transform, label, 22, Color.white, TextAlignmentOptions.Center, true);
            Place(t.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, icon != null ? -size * 0.25f : 0), new Vector2(size * 1.2f, 60));
            var tb = bg.gameObject.AddComponent<TouchButton>();
            tb.group = bg.gameObject.AddComponent<CanvasGroup>();
            return tb;
        }

        tc.reloadButton = Button("ReloadButton", new Vector2(1, 0), new Vector2(-500, 110), 130, new Color(0.18f, 0.2f, 0.32f, 0.9f), "RELOAD", Spr("UI/icon_bullet.png"));
        tc.reviveButton = Button("ReviveButton", new Vector2(1, 0), new Vector2(-500, 290), 150, new Color(0.16f, 0.55f, 0.3f, 0.95f), "HOLD\nREVIVE", Spr("UI/icon_heal.png"));
        tc.reviveButton.gameObject.SetActive(false);

        // pause: under the score and ammo panels in the top-right column
        var pauseBg = Img("PauseButton", controls, panelSprite, Color.white, true, 0.18f);
        pauseBg.raycastTarget = true;
        Place(pauseBg.rectTransform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-36, -280), new Vector2(104, 104));
        foreach (float x in new[] { -15f, 15f })
        {
            var bar = Img("Bar", pauseBg.transform, null, Color.white);
            Place(bar.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(x, 0), new Vector2(18, 50));
        }
        tc.pauseButton = pauseBg.gameObject.AddComponent<TouchButton>();
        tc.pauseButton.group = pauseBg.gameObject.AddComponent<CanvasGroup>();
        tc.pauseButton.idleOpacity = 0.85f;

        // touch-mode HUD: bottom panels move to the top corners, away from the thumbs
        TouchControls.HudPlacement H(string path, Vector2 anchor, Vector2 pivot, Vector2 pos, float scale, bool hide = false)
        {
            var t = c.Find(path) as RectTransform;
            if (t == null) Debug.LogWarning("[Touch HUD] missing " + path);
            return new TouchControls.HudPlacement { target = t, anchor = anchor, pivot = pivot, position = pos, scale = scale, hideInTouch = hide };
        }
        Vector2 TL = new Vector2(0, 1), TR = new Vector2(1, 1);
        tc.hudPlacements.Add(H("HUD/LevelGroup", TL, TL, new Vector2(36, -24), 0.8f));
        tc.hudPlacements.Add(H("HUD/HealthGroup", TL, TL, new Vector2(36, -196), 0.8f));
        tc.hudPlacements.Add(H("HUD/CompanionHUD/CompanionPanel", TL, TL, new Vector2(36, -300), 0.8f));
        tc.hudPlacements.Add(H("HUD/UpgradeStats", TL, TL, new Vector2(36, -404), 0.8f));
        tc.hudPlacements.Add(H("HUD/ScoreGroup", TR, TR, new Vector2(-36, -24), 0.8f));
        tc.hudPlacements.Add(H("HUD/AmmoGroup", TR, TR, new Vector2(-36, -160), 0.8f));
        tc.hudPlacements.Add(H("HUD/ReloadHint", TR, TR, Vector2.zero, 1f, true));

        controls.gameObject.SetActive(false);
    }

    static StoryDialogUI BuildStory(Transform c)
    {
        var root = UI("Story", c);
        Stretch(root);
        root.gameObject.AddComponent<CanvasGroup>();
        var blocker = root.gameObject.AddComponent<Image>();
        blocker.color = Color.black;
        var story = root.gameObject.AddComponent<StoryDialogUI>();
        story.root = root.gameObject;

        var bg = Img("Background", root, null, Color.white);
        Stretch(bg.rectTransform);
        var fit = bg.gameObject.AddComponent<AspectRatioFitter>();
        fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
        fit.aspectRatio = 16f / 9f;
        story.background = bg;
        var shade = Img("Shade", root, Spr("UI/vignette.png"), Over(new Color(0, 0, 0, 0.6f)));
        Stretch(shade.rectTransform);

        var titleBar = Img("MapTitleBar", root, null, Over(new Color(0.04f, 0.04f, 0.08f, 0.75f)));
        Place(titleBar.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, -50), new Vector2(900, 90));
        var tch = Checker("Checker", titleBar.transform, 14);
        Place(tch.rectTransform, new Vector2(0, 0), new Vector2(0, 1), Vector2.zero, new Vector2(900, 14));
        var mt = Txt("MapTitle", titleBar.transform, "SCHOOL & PLAZA", 52, Color.white, TextAlignmentOptions.MidlineLeft);
        Stretch(mt.rectTransform, 60, 20, 0, 4);
        story.mapTitle = mt;
        var skip = Txt("SkipHint", root, "ESC  SKIP", 24, new Color(1, 1, 1, 0.7f), TextAlignmentOptions.TopRight, false);
        var skipHint = skip.gameObject.AddComponent<InputHintText>();
        skipHint.desktopText = "ESC  SKIP";
        skipHint.touchText = "SKIP  >>";
        Place(skip.rectTransform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-40, -26), new Vector2(300, 60));
        // tappable on touch screens (ESC still skips on keyboards)
        skip.raycastTarget = true;
        var skipButton = skip.gameObject.AddComponent<Button>();
        skipButton.transition = Selectable.Transition.None;
        UnityEventTools.AddPersistentListener(skipButton.onClick, story.Skip);

        // portrait card (left), like the reference: a framed picture beside the speech box
        var frame = Img("PortraitFrame", root, panelLightSprite, Color.white, true, 0.18f);
        Place(frame.rectTransform, new Vector2(0, 0), new Vector2(0, 0), new Vector2(70, 50), new Vector2(430, 470));
        var portrait = Img("Portrait", frame.transform, null, Color.white);
        Stretch(portrait.rectTransform, 16, 16, 16, 16);
        portrait.preserveAspect = true;
        story.portrait = portrait;
        story.portraitFrame = frame.gameObject;

        var box = Img("TextBox", root, panelLightSprite, Color.white, true, 0.18f);
        Place(box.rectTransform, new Vector2(0, 0), new Vector2(0, 0), new Vector2(540, 60), new Vector2(1310, 290));
        var tag = Img("SpeakerTag", box.transform, buttonSprite, Color.white, true, 0.2f);
        Place(tag.rectTransform, new Vector2(0, 1), new Vector2(0, 0.5f), new Vector2(40, 0), new Vector2(320, 64));
        var sp = Txt("Speaker", tag.transform, "NEIGHBOR", 34, Color.white);
        Stretch(sp.rectTransform, 10, 10, 2, 8);
        story.speakerTag = tag.gameObject;
        story.speakerText = sp;
        var body = Txt("Body", box.transform, "", 44, new Color(0.08f, 0.08f, 0.12f), TextAlignmentOptions.TopLeft, false);
        body.textWrappingMode = TextWrappingModes.Normal;
        Stretch(body.rectTransform, 50, 50, 56, 50);
        story.bodyText = body;
        var hint = Txt("Continue", box.transform, "CLICK  >>", 26, Red, TextAlignmentOptions.BottomRight, false);
        var contHint = hint.gameObject.AddComponent<InputHintText>();
        contHint.desktopText = "CLICK  >>";
        contHint.touchText = "TAP  >>";
        Place(hint.rectTransform, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-36, 18), new Vector2(300, 34));
        story.continueHint = hint;
        root.gameObject.SetActive(false);
        return story;
    }

    static void BuildPause(Transform c, UIManager ui, GameManager gm)
    {
        var root = Dim("PauseMenu", c, new Color(0.02f, 0.02f, 0.06f, 0.7f));
        var box = Box(root, new Vector2(620, 790));
        var title = Txt("Title", box, "PAUSED", 80, Gold);
        Place(title.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -36), new Vector2(560, 100));
        var col = UI("Buttons", box);
        Place(col, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -170), new Vector2(440, 510));
        Column(col, 20);
        Btn("ResumeButton", col, "RESUME", gm.Resume, new Vector2(420, 84), 40);
        Btn("UpgradesButton", col, "UPGRADES", ui.OpenUpgrades, new Vector2(420, 76), 34, true);
        Btn("SettingsButton", col, "SETTINGS", ui.OpenSettings, new Vector2(420, 76), 34, true);
        Btn("MainMenuButton", col, "MAIN MENU", gm.LoadMainMenu, new Vector2(420, 76), 34, true);
        Btn("QuitButton", col, "QUIT", gm.QuitGame, new Vector2(420, 76), 34, true);
        var hint = Txt("Hint", box, "ESC or P to resume", 22, new Color(1, 1, 1, 0.55f), TextAlignmentOptions.Bottom, false);
        var pauseHint = hint.gameObject.AddComponent<InputHintText>();
        pauseHint.desktopText = "ESC or P to resume";
        pauseHint.touchText = "Tap RESUME to continue";
        Place(hint.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 26), new Vector2(500, 30));
        root.gameObject.SetActive(false);
        ui.pausePanel = root.gameObject;
        ui.settingsPanel = MakeSettings(c).gameObject;
        ui.upgradesPanel = BuildUpgradesPanel(c, ui);
    }

    static void BuildEndPanels(Transform c, UIManager ui, GameManager gm)
    {
        // Game Over
        var go = Dim("Game Over", c, new Color(0.18f, 0.0f, 0.02f, 0.78f));
        var box = Box(go, new Vector2(820, 720));
        var t = Txt("Title", box, "GAME OVER", 112, Red);
        Place(t.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -40), new Vector2(780, 130));
        ui.gameOverScore = Txt("FinalScore", box, "FINAL SCORE 0", 44, Color.white);
        Place(ui.gameOverScore.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -180), new Vector2(760, 56));
        ui.gameOverDetail = Txt("Detail", box, "", 30, new Color(1, 1, 1, 0.8f), TextAlignmentOptions.Top, false);
        Place(ui.gameOverDetail.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -250), new Vector2(760, 90));
        var col = UI("Buttons", box);
        Place(col, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 40), new Vector2(460, 300));
        var v = Column(col, 18);
        v.childAlignment = TextAnchor.LowerCenter;
        Btn("RetryButton", col, "RETRY LEVEL", gm.RetryLevel, new Vector2(440, 84), 40);
        Btn("RestartButton", col, "RESTART", gm.RestartGame, new Vector2(440, 76), 34, true);
        Btn("MainMenuButton", col, "MAIN MENU", gm.LoadMainMenu, new Vector2(440, 76), 34, true);
        go.gameObject.SetActive(false);
        ui.gameOverPanel = go.gameObject;

        // Victory
        var vic = Dim("Victory", c, new Color(0.02f, 0.05f, 0.1f, 0.78f));
        var vbox = Box(vic, new Vector2(980, 760));
        var vch = Checker("Checker", vbox, 22);
        Place(vch.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -24), new Vector2(900, 22));
        var vt = Txt("Title", vbox, "VICTORY!", 120, Gold);
        Place(vt.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -56), new Vector2(900, 140));
        var vs = Txt("Subtitle", vbox, "San Vicente sees morning.", 40, Color.white, TextAlignmentOptions.Center, true, FontStyles.Italic);
        Place(vs.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -200), new Vector2(900, 56));
        ui.victoryScore = Txt("FinalScore", vbox, "FINAL SCORE 0", 46, Color.white);
        Place(ui.victoryScore.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -290), new Vector2(900, 60));
        ui.victoryDetail = Txt("Detail", vbox, "", 30, new Color(1, 1, 1, 0.8f), TextAlignmentOptions.Top, false);
        Place(ui.victoryDetail.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -360), new Vector2(900, 50));
        var vcol = UI("Buttons", vbox);
        Place(vcol, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 44), new Vector2(460, 200));
        var vv = Column(vcol, 18);
        vv.childAlignment = TextAnchor.LowerCenter;
        Btn("PlayAgainButton", vcol, "PLAY AGAIN", gm.RestartGame, new Vector2(440, 84), 40);
        Btn("MainMenuButton", vcol, "MAIN MENU", gm.LoadMainMenu, new Vector2(440, 76), 34, true);
        vic.gameObject.SetActive(false);
        ui.victoryPanel = vic.gameObject;
    }

    // ================================================================== upgrade system UI
    static Sprite UpgradeIcon(UpgradeType t) => Spr("UI/Upgrades/" + IconName(t) + ".png");

    // "LEVEL X COMPLETE!" screen with three upgrade cards (hidden until a level is cleared).
    static UpgradeSelectionUI BuildUpgradeScreen(Transform c)
    {
        var host = Stretch(UI("UpgradeScreen", c));
        var sel = host.gameObject.AddComponent<UpgradeSelectionUI>();
        var root = Dim("Panel", host, new Color(0.02f, 0.02f, 0.07f, 0.82f));
        sel.root = root.gameObject;
        sel.rootGroup = root.gameObject.AddComponent<CanvasGroup>();

        var top = Checker("CheckerTop", root, 18);
        Place(top.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -40), new Vector2(900, 18));
        var title = Txt("Title", root, "LEVEL 1 COMPLETE!", 92, Gold);
        Place(title.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -64), new Vector2(1600, 110));
        sel.title = title;
        var sub = Txt("Subtitle", root, "CHOOSE ONE UPGRADE", 38, Color.white);
        Place(sub.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -176), new Vector2(1600, 50));
        sel.subtitle = sub;

        var row = UI("Cards", root);
        Place(row, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -70), new Vector2(1420, 640));
        sel.cardRow = row;
        sel.cardWidth = 440f;
        sel.cardSpacing = 50f;
        sel.cards = new UpgradeCardUI[3];
        for (int i = 0; i < 3; i++) sel.cards[i] = BuildUpgradeCard(row, i);

        var empty = UI("Empty", root);
        Place(empty, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -40), new Vector2(1000, 260));
        var et = Txt("Text", empty, "You already have every upgrade you can take.", 34, Color.white, TextAlignmentOptions.Top, false, FontStyles.Normal);
        Place(et.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), Vector2.zero, new Vector2(1000, 60));
        var cont = Btn("ContinueButton", empty, "CONTINUE", null, new Vector2(420, 84), 40);
        Place((RectTransform)cont.transform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 20), new Vector2(420, 84));
        sel.emptyGroup = empty.gameObject;
        sel.continueButton = cont;
        empty.gameObject.SetActive(false);

        var hint = Txt("Hint", root, "", 26, new Color(1, 1, 1, 0.6f), TextAlignmentOptions.Bottom, false);
        Place(hint.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 30), new Vector2(1400, 34));
        var hintText = hint.gameObject.AddComponent<InputHintText>();
        hintText.desktopText = "CLICK A CARD OR PRESS 1, 2 OR 3";
        hintText.touchText = "TAP A CARD TO CHOOSE";
        sel.hint = hint;

        root.gameObject.SetActive(false);
        return sel;
    }

    static UpgradeCardUI BuildUpgradeCard(RectTransform row, int index)
    {
        const float W = 440f, H = 640f;
        var cardRt = UI("Card" + (index + 1), row);
        Place(cardRt, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(W, H));
        var hit = cardRt.gameObject.AddComponent<Image>();
        hit.color = new Color(0, 0, 0, 0); // invisible click / tap area covering the whole card
        hit.raycastTarget = true;
        var btn = cardRt.gameObject.AddComponent<Button>();
        btn.transition = Selectable.Transition.None;
        btn.targetGraphic = hit;
        var nav = btn.navigation;
        nav.mode = Navigation.Mode.None;
        btn.navigation = nav;
        var card = cardRt.gameObject.AddComponent<UpgradeCardUI>();
        card.button = btn;
        card.group = cardRt.gameObject.AddComponent<CanvasGroup>();

        var content = UI("Content", cardRt);
        Place(content, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(W, H));
        card.content = content;

        var grey = new Color(0.62f, 0.64f, 0.68f);
        card.glow = Img("Glow", content, null, new Color(grey.r, grey.g, grey.b, 0f));
        Stretch(card.glow.rectTransform, -14, -14, -14, -14);
        card.frame = Img("Frame", content, null, grey);
        Stretch(card.frame.rectTransform);
        var body = Img("Body", content, null, new Color(0.085f, 0.085f, 0.13f));
        Stretch(body.rectTransform, 6, 6, 6, 6);

        card.ribbon = Img("Ribbon", content, null, grey);
        Place(card.ribbon.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -6), new Vector2(W - 12, 50));
        card.rarityText = Txt("Rarity", card.ribbon.transform, "COMMON", 28, Ink, TextAlignmentOptions.Center, false);
        Stretch(card.rarityText.rectTransform, 0, 0, 0, 2);

        var iconBg = Img("IconBg", content, Spr("Pixel/circle.png"), new Color(1f, 1f, 1f, 0.04f));
        Place(iconBg.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -74), new Vector2(190, 190));
        card.icon = Img("Icon", content, UpgradeIcon(UpgradeType.Vitality), Color.white);
        card.icon.preserveAspect = true;
        Place(card.icon.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -86), new Vector2(166, 166));

        card.nameText = Txt("Name", content, "VITALITY", 46, Color.white);
        Place(card.nameText.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -278), new Vector2(W - 30, 56));
        card.nameText.enableAutoSizing = true; card.nameText.fontSizeMin = 30; card.nameText.fontSizeMax = 46;
        card.statText = Txt("Stat", content, "", 30, new Color(0.72f, 0.74f, 0.8f), TextAlignmentOptions.Center, false);
        Place(card.statText.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -340), new Vector2(W - 40, 42));
        card.statText.enableAutoSizing = true; card.statText.fontSizeMin = 20; card.statText.fontSizeMax = 30;
        card.descriptionText = Txt("Description", content, "", 26, new Color(1f, 1f, 1f, 0.88f), TextAlignmentOptions.Top, false, FontStyles.Normal);
        card.descriptionText.textWrappingMode = TextWrappingModes.Normal;
        Place(card.descriptionText.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -396), new Vector2(W - 56, 110));
        card.stacksText = Txt("Stacks", content, "", 24, new Color(1f, 1f, 1f, 0.55f), TextAlignmentOptions.Center, false);
        Place(card.stacksText.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 110), new Vector2(W - 30, 32));

        card.selectButton = Img("SelectButton", content, buttonSprite, Color.white, true, 0.22f);
        Place(card.selectButton.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 26), new Vector2(320, 72));
        card.selectLabel = Txt("Label", card.selectButton.transform, "SELECT", 34, Color.white);
        Stretch(card.selectLabel.rectTransform, 6, 6, 4, 8);
        var keyHint = card.selectLabel.gameObject.AddComponent<InputHintText>();
        keyHint.desktopText = "SELECT  [" + (index + 1) + "]";
        keyHint.touchText = "SELECT";
        return card;
    }

    // HUD panel under the level panel: ATK / DEF / CRIT and the icons of the upgrades owned.
    static void BuildUpgradeHud(RectTransform hud)
    {
        var g = Img("UpgradeStats", hud, panelSprite, Color.white, true, 0.18f);
        Place(g.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(36, -200), new Vector2(390, 150));
        var uh = g.gameObject.AddComponent<UpgradeHUD>();
        uh.statsText = Txt("Stats", g.transform, "ATK 10   DEF 0   CRIT 0%", 25, Color.white, TextAlignmentOptions.TopLeft);
        Place(uh.statsText.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(22, -12), new Vector2(350, 34));

        var grid = UI("Icons", g.transform);
        Place(grid, new Vector2(0, 1), new Vector2(0, 1), new Vector2(20, -52), new Vector2(350, 88));
        var gl = grid.gameObject.AddComponent<GridLayoutGroup>();
        gl.cellSize = new Vector2(40, 40);
        gl.spacing = new Vector2(8, 6);
        gl.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        gl.constraintCount = 7;
        gl.childAlignment = TextAnchor.UpperLeft;

        int count = System.Enum.GetValues(typeof(UpgradeType)).Length;
        uh.icons = new Image[count];
        uh.stackTexts = new TMP_Text[count];
        uh.timerFills = new Image[count];
        for (int i = 0; i < count; i++)
        {
            var t = (UpgradeType)i;
            var icon = Img(t.ToString(), grid, UpgradeIcon(t), Color.white);
            icon.preserveAspect = true;
            var st = Txt("Stacks", icon.transform, "", 18, Color.white, TextAlignmentOptions.BottomRight);
            Place(st.rectTransform, new Vector2(1, 0), new Vector2(1, 0), new Vector2(4, -4), new Vector2(40, 22));
            uh.icons[i] = icon;
            uh.stackTexts[i] = st;
            if (t == UpgradeType.Regeneration)
            {
                var bg = Img("TimerBg", icon.transform, barBgSprite, Color.white, true, 0.1f);
                Place(bg.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 1), new Vector2(0, -1), new Vector2(40, 7));
                var fill = Filled("Timer", bg.transform, new Color(0.45f, 1f, 0.55f));
                Stretch(fill.rectTransform, 1, 1, 1, 1);
                fill.fillAmount = 0f;
                uh.timerFills[i] = fill;
            }
            icon.gameObject.SetActive(false);
        }
        uh.emptyText = Txt("Empty", g.transform, "NO UPGRADES YET", 20, new Color(1, 1, 1, 0.45f), TextAlignmentOptions.TopLeft, false);
        Place(uh.emptyText.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(24, -62), new Vector2(340, 30));
    }

    // Pause menu > UPGRADES: current attributes and every upgrade taken this run.
    static UpgradesPanelUI BuildUpgradesPanel(Transform c, UIManager ui)
    {
        var root = Dim("UpgradesMenu", c, new Color(0.02f, 0.02f, 0.06f, 0.75f));
        var panel = root.gameObject.AddComponent<UpgradesPanelUI>();
        panel.root = root.gameObject;
        var box = Box(root, new Vector2(1460, 940));
        panel.box = box;
        var title = Txt("Title", box, "UPGRADES", 72, Gold);
        Place(title.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -28), new Vector2(1200, 90));

        var sl = Txt("StatsLabel", box, "CURRENT STATS", 30, Color.white, TextAlignmentOptions.TopLeft);
        Place(sl.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(60, -136), new Vector2(480, 40));
        panel.statsText = Txt("Stats", box, "", 28, Color.white, TextAlignmentOptions.TopLeft, false, FontStyles.Normal);
        panel.statsText.lineSpacing = 18f;
        Place(panel.statsText.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(60, -190), new Vector2(500, 560));

        var ll = Txt("ListLabel", box, "UPGRADES TAKEN", 30, Color.white, TextAlignmentOptions.TopLeft);
        Place(ll.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(620, -136), new Vector2(760, 40));
        int count = System.Enum.GetValues(typeof(UpgradeType)).Length;
        panel.rows = new GameObject[count];
        panel.rowIcons = new Image[count];
        panel.rowNames = new TMP_Text[count];
        panel.rowEffects = new TMP_Text[count];
        for (int i = 0; i < count; i++)
        {
            var r = UI("Row" + (i + 1), box);
            Place(r, new Vector2(0, 1), new Vector2(0, 1), new Vector2(620, -186 - i * 56), new Vector2(780, 52));
            var icon = Img("Icon", r, null, Color.white);
            icon.preserveAspect = true;
            Place(icon.rectTransform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), Vector2.zero, new Vector2(46, 46));
            var n = Txt("Name", r, "", 26, Color.white, TextAlignmentOptions.TopLeft);
            Place(n.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(60, 0), new Vector2(720, 30));
            var e = Txt("Effect", r, "", 20, new Color(1f, 1f, 1f, 0.75f), TextAlignmentOptions.TopLeft, false, FontStyles.Normal);
            Place(e.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(60, -28), new Vector2(720, 26));
            panel.rows[i] = r.gameObject;
            panel.rowIcons[i] = icon;
            panel.rowNames[i] = n;
            panel.rowEffects[i] = e;
            r.gameObject.SetActive(false);
        }
        panel.emptyText = Txt("Empty", box, "No upgrades yet. Clear a level to choose one.", 26, new Color(1, 1, 1, 0.6f), TextAlignmentOptions.TopLeft, false, FontStyles.Normal);
        Place(panel.emptyText.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(620, -190), new Vector2(760, 40));

        var back = Btn("BackButton", box, "BACK", ui.CloseUpgrades, new Vector2(360, 80));
        Place((RectTransform)back.transform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 34), new Vector2(360, 80));
        root.gameObject.SetActive(false);
        return panel;
    }
}
