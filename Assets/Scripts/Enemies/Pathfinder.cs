using System.Collections.Generic;
using UnityEngine;

// Flow-field pathfinding over the active map. Every few frames it runs Dijkstra outward from the
// player across a walkable grid (cells blocked by Wall colliders are skipped), so any number of
// enemies can find their way around buildings by stepping to their lowest-cost neighbour.
public class Pathfinder : MonoBehaviour
{
    public static Pathfinder Instance;

    public float cellSize = 0.4f;
    [Tooltip("Clearance kept from walls (roughly an enemy's radius).")]
    public float agentRadius = 0.3f;
    public float refreshInterval = 0.25f;

    Transform target;
    Bounds bounds;
    int w, h;
    bool[] walkable;
    float[] cost;
    float timer;
    bool built;

    static readonly int[] DX = { 1, -1, 0, 0, 1, 1, -1, -1 };
    static readonly int[] DY = { 0, 0, 1, -1, 1, -1, 1, -1 };
    static readonly float[] DC = { 1, 1, 1, 1, 1.4142f, 1.4142f, 1.4142f, 1.4142f };

    void Awake() => Instance = this;

    public void Build(Bounds mapBounds, Transform player)
    {
        target = player;
        bounds = mapBounds;
        w = Mathf.CeilToInt(bounds.size.x / cellSize);
        h = Mathf.CeilToInt(bounds.size.y / cellSize);
        walkable = new bool[w * h];
        cost = new float[w * h];
        Physics2D.SyncTransforms();
        int mask = Layers.WallMask;
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
                walkable[y * w + x] = Physics2D.OverlapCircle(CellCenter(x, y), agentRadius, mask) == null;
        built = true;
        Refresh();
    }

    Vector2 CellCenter(int x, int y) => new Vector2(bounds.min.x + (x + 0.5f) * cellSize, bounds.min.y + (y + 0.5f) * cellSize);

    bool ToCell(Vector2 p, out int x, out int y)
    {
        x = Mathf.FloorToInt((p.x - bounds.min.x) / cellSize);
        y = Mathf.FloorToInt((p.y - bounds.min.y) / cellSize);
        return x >= 0 && y >= 0 && x < w && y < h;
    }

    public bool IsWalkable(Vector2 p) => built && ToCell(p, out int x, out int y) && walkable[y * w + x];

    void Update()
    {
        if (!built || target == null) return;
        timer -= Time.deltaTime;
        if (timer <= 0f)
        {
            timer = refreshInterval;
            Refresh();
        }
    }

    // ------------------------------------------------------------------ Dijkstra with a binary heap
    readonly List<(float c, int i)> heap = new List<(float, int)>();

    void Push(float c, int i)
    {
        heap.Add((c, i));
        int k = heap.Count - 1;
        while (k > 0)
        {
            int p = (k - 1) / 2;
            if (heap[p].c <= heap[k].c) break;
            (heap[p], heap[k]) = (heap[k], heap[p]);
            k = p;
        }
    }

    (float c, int i) Pop()
    {
        var top = heap[0];
        int last = heap.Count - 1;
        heap[0] = heap[last];
        heap.RemoveAt(last);
        int k = 0;
        while (true)
        {
            int l = k * 2 + 1, r = l + 1, m = k;
            if (l < heap.Count && heap[l].c < heap[m].c) m = l;
            if (r < heap.Count && heap[r].c < heap[m].c) m = r;
            if (m == k) break;
            (heap[m], heap[k]) = (heap[k], heap[m]);
            k = m;
        }
        return top;
    }

    void Refresh()
    {
        for (int i = 0; i < cost.Length; i++) cost[i] = float.MaxValue;
        if (!ToCell(target.position, out int sx, out int sy)) return;
        int start = NearestWalkable(sx, sy);
        if (start < 0) return;
        heap.Clear();
        cost[start] = 0f;
        Push(0f, start);
        while (heap.Count > 0)
        {
            var (c, i) = Pop();
            if (c > cost[i]) continue;
            int x = i % w, y = i / w;
            for (int d = 0; d < 8; d++)
            {
                int nx = x + DX[d], ny = y + DY[d];
                if (nx < 0 || ny < 0 || nx >= w || ny >= h) continue;
                int ni = ny * w + nx;
                if (!walkable[ni]) continue;
                // no cutting corners around walls
                if (d >= 4 && (!walkable[y * w + nx] || !walkable[ny * w + x])) continue;
                float nc = c + DC[d];
                if (nc < cost[ni])
                {
                    cost[ni] = nc;
                    Push(nc, ni);
                }
            }
        }
    }

    int NearestWalkable(int x, int y)
    {
        for (int r = 0; r < 6; r++)
            for (int dy = -r; dy <= r; dy++)
                for (int dx = -r; dx <= r; dx++)
                {
                    int nx = x + dx, ny = y + dy;
                    if (nx < 0 || ny < 0 || nx >= w || ny >= h) continue;
                    if (walkable[ny * w + nx]) return ny * w + nx;
                }
        return -1;
    }

    // Direction an enemy at `from` should move to reach the player.
    public Vector2 GetDirection(Vector2 from, Vector2 to, float radius)
    {
        Vector2 direct = to - from;
        if (!built) return direct.normalized;
        // straight line if nothing is in the way
        if (Physics2D.CircleCast(from, radius * 0.9f, direct.normalized, direct.magnitude, Layers.WallMask).collider == null)
            return direct.normalized;

        if (!ToCell(from, out int x, out int y)) return direct.normalized;
        int here = y * w + x;
        float best = walkable[here] ? cost[here] : float.MaxValue;
        Vector2 bestPos = to;
        bool found = false;
        for (int d = 0; d < 8; d++)
        {
            int nx = x + DX[d], ny = y + DY[d];
            if (nx < 0 || ny < 0 || nx >= w || ny >= h) continue;
            int ni = ny * w + nx;
            if (!walkable[ni] || cost[ni] >= best) continue;
            if (d >= 4 && (!walkable[y * w + nx] || !walkable[ny * w + x])) continue;
            best = cost[ni];
            bestPos = CellCenter(nx, ny);
            found = true;
        }
        if (!found && !walkable[here])
        {
            // pushed into a wall cell: step back to the nearest open cell
            int n = NearestWalkable(x, y);
            if (n >= 0) return (CellCenter(n % w, n / w) - from).normalized;
        }
        return (bestPos - from).normalized;
    }

    // A walkable point between minDist and maxDist from `around`, preferring points off camera.
    public bool TryGetSpawnPoint(Vector2 around, float minDist, float maxDist, out Vector2 point)
    {
        point = around;
        if (!built) return false;
        Camera cam = Camera.main;
        Rect view = default;
        if (cam != null)
        {
            float hh = cam.orthographicSize, hw = hh * cam.aspect;
            view = new Rect(cam.transform.position.x - hw - 0.5f, cam.transform.position.y - hh - 0.5f, hw * 2 + 1f, hh * 2 + 1f);
        }
        Vector2 fallback = Vector2.zero;
        bool haveFallback = false;
        for (int attempt = 0; attempt < 60; attempt++)
        {
            int i = Random.Range(0, walkable.Length);
            if (!walkable[i] || cost[i] == float.MaxValue) continue; // must be reachable
            Vector2 p = CellCenter(i % w, i / w);
            float d = Vector2.Distance(p, around);
            if (d < minDist || d > maxDist) continue;
            if (cam != null && view.Contains(p))
            {
                if (!haveFallback) { fallback = p; haveFallback = true; }
                continue;
            }
            point = p;
            return true;
        }
        if (haveFallback) { point = fallback; return true; }
        return false;
    }
}
