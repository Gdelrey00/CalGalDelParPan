using TMPro;
using UnityEngine;

// Asset manager: one place that references the shared prefabs, sprites and font,
// loaded from Resources/GameAssets so any script can reach them.
[CreateAssetMenu(menuName = "CalGalDelParPan/Game Assets", fileName = "GameAssets")]
public class GameAssets : ScriptableObject
{
    static GameAssets instance;
    public static GameAssets I
    {
        get
        {
            if (instance == null) instance = Resources.Load<GameAssets>("GameAssets");
            return instance;
        }
    }

    [Header("Prefabs")]
    public GameObject enemyPrefab;
    public GameObject bossPrefab;
    public GameObject playerBulletPrefab;
    public GameObject enemyBulletPrefab;
    public GameObject pickupPrefab;

    [Header("Pick-up icons")]
    public Sprite healSprite;
    public Sprite rapidSprite;
    public Sprite spreadSprite;
    public Sprite shieldSprite;

    [Header("Effects")]
    public Sprite circle;
    public Sprite spark;
    public Sprite square;
    public Sprite ring;
    public Sprite shadow;

    [Header("Projectiles")]
    public Sprite orbRed;
    public Sprite orbPink;
    public Sprite orbBlue;
    public Sprite fireball;

    [Header("Text")]
    public TMP_FontAsset font;
    public Material fontOutlineMaterial;
}
