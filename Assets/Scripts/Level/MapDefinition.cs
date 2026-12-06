using UnityEngine;

[System.Serializable]
public class StoryLine
{
    [Tooltip("Leave empty for narration (no portrait).")]
    public string speaker;
    [TextArea(2, 4)] public string text;
}

// Everything about one of the three town maps: art, music, story and walls.
[CreateAssetMenu(menuName = "CalGalDelParPan/Map Definition", fileName = "Map")]
public class MapDefinition : ScriptableObject
{
    public string displayName = "San Vicente";
    public Sprite mapSprite;
    public float pixelsPerUnit = 50f;
    public Vector2 imageSize = new Vector2(1400, 896);
    public Color backgroundColor = new Color(0.11f, 0.2f, 0.12f);

    [Header("Audio")]
    public AudioClip music;

    [Header("Story (shown when the map is first reached)")]
    public Sprite storyBackground;
    public Sprite storyPortrait;
    public StoryLine[] story;

    [Header("Layout, in map-image pixels (origin top-left)")]
    public Vector2 playerSpawnPx = new Vector2(700, 600);
    public Vector2 bossSpawnPx = new Vector2(700, 300);
    [Tooltip("Buildings, water and other blocking areas: x, y = top-left corner, width, height.")]
    public Rect[] obstaclesPx;

    public Vector2 PxToWorld(Vector2 px)
    {
        return new Vector2((px.x - imageSize.x * 0.5f) / pixelsPerUnit, (imageSize.y * 0.5f - px.y) / pixelsPerUnit);
    }

    public Vector2 WorldSize => imageSize / pixelsPerUnit;
}
