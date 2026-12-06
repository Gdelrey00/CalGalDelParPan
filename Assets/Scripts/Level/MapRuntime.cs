using UnityEngine;

// Scene object for one map: shows the map sprite and owns its wall colliders.
// After editing the obstacle list on the MapDefinition, right-click this component > Rebuild Walls.
public class MapRuntime : MonoBehaviour
{
    public MapDefinition definition;
    public SpriteRenderer mapRenderer;

    public Bounds WorldBounds
    {
        get
        {
            Vector2 size = definition.WorldSize;
            return new Bounds(transform.position, new Vector3(size.x, size.y, 1f));
        }
    }

    public Vector2 PlayerSpawn => (Vector2)transform.position + definition.PxToWorld(definition.playerSpawnPx);
    public Vector2 BossSpawn => (Vector2)transform.position + definition.PxToWorld(definition.bossSpawnPx);

    [ContextMenu("Rebuild Walls")]
    public void RebuildWalls()
    {
        Transform old = transform.Find("Walls");
        if (old != null)
        {
            if (Application.isPlaying) Destroy(old.gameObject);
            else DestroyImmediate(old.gameObject);
        }

        var walls = new GameObject("Walls").transform;
        walls.SetParent(transform, false);
        int wallLayer = LayerMask.NameToLayer(Layers.Wall);
        float ppu = definition.pixelsPerUnit;

        int i = 0;
        if (definition.obstaclesPx != null)
        {
            foreach (Rect r in definition.obstaclesPx)
            {
                Vector2 center = definition.PxToWorld(r.center);
                AddBox(walls, "Obstacle_" + i++, center, new Vector2(r.width / ppu, r.height / ppu), wallLayer);
            }
        }

        // outer boundary so nothing can leave the map
        Vector2 size = definition.WorldSize;
        const float t = 2f;
        AddBox(walls, "Bound_Top", new Vector2(0, size.y / 2 + t / 2), new Vector2(size.x + 2 * t, t), wallLayer);
        AddBox(walls, "Bound_Bottom", new Vector2(0, -size.y / 2 - t / 2), new Vector2(size.x + 2 * t, t), wallLayer);
        AddBox(walls, "Bound_Left", new Vector2(-size.x / 2 - t / 2, 0), new Vector2(t, size.y), wallLayer);
        AddBox(walls, "Bound_Right", new Vector2(size.x / 2 + t / 2, 0), new Vector2(t, size.y), wallLayer);
    }

    static void AddBox(Transform parent, string name, Vector2 center, Vector2 size, int layer)
    {
        var go = new GameObject(name);
        go.layer = layer;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = center;
        var box = go.AddComponent<BoxCollider2D>();
        box.size = size;
    }
}
