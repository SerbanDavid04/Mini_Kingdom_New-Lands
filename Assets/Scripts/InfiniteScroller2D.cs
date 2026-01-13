using System.Collections.Generic;
using UnityEngine;

public class InfiniteTileScroller2D : MonoBehaviour
{
    [Header("Setup")]
    public Camera cam;
    public GameObject tilePrefab;

    [Header("Motion")]
    public float speed = 0.3f; // world units / second to the left

    [Header("Coverage")]
    public int extraTiles = 2; // keep this many tiles beyond the screen edges

    float tileWidth;

    class Tile
    {
        public Transform t;
        public SpriteRenderer sr;
        public Tile(Transform t, SpriteRenderer sr) { this.t = t; this.sr = sr; }
    }

    readonly List<Tile> tiles = new();

    void Awake()
    {
        if (cam == null) cam = Camera.main;
    }

    void Start()
    {
        if (cam == null || tilePrefab == null)
        {
            Debug.LogError($"{name}: Missing Camera or tilePrefab.", this);
            enabled = false;
            return;
        }

        // Spawn ONE tile first to measure its real width in world units (including scale).
        var first = SpawnTile(transform.position.x);
        tileWidth = first.sr.bounds.size.x;

        // Place the first tile to the left, then fill right
        float startX = CamLeft() - tileWidth * extraTiles;
        first.t.position = new Vector3(startX, transform.position.y, transform.position.z);

        FillToRight();
    }

    void Update()
    {
        if (tiles.Count == 0) return;

        // Move all tiles left
        float dx = speed * Time.deltaTime;
        for (int i = 0; i < tiles.Count; i++)
            tiles[i].t.position += Vector3.left * dx;

        float destroyLine = CamLeft() - tileWidth * extraTiles;
        float spawnLine   = CamRight() + tileWidth * extraTiles;

        // Destroy tiles that are fully offscreen to the left
        while (tiles.Count > 0 && tiles[0].sr.bounds.max.x < destroyLine)
        {
            var old = tiles[0];
            tiles.RemoveAt(0);
            Destroy(old.t.gameObject);
        }

        // Spawn new tiles on the right as needed
        while (tiles.Count > 0 && tiles[tiles.Count - 1].sr.bounds.max.x < spawnLine)
        {
            float newX = tiles[tiles.Count - 1].t.position.x + tileWidth;
            SpawnTile(newX);
        }
    }

    void FillToRight()
    {
        float spawnLine = CamRight() + tileWidth * extraTiles;
        while (tiles[tiles.Count - 1].sr.bounds.max.x < spawnLine)
        {
            float newX = tiles[tiles.Count - 1].t.position.x + tileWidth;
            SpawnTile(newX);
        }
    }

    Tile SpawnTile(float x)
    {
        var go = Instantiate(tilePrefab,
            new Vector3(x, transform.position.y, transform.position.z),
            Quaternion.identity,
            transform);

        var sr = go.GetComponentInChildren<SpriteRenderer>();
        if (sr == null)
        {
            Debug.LogError($"{name}: tilePrefab must have a SpriteRenderer.", go);
        }

        var tile = new Tile(go.transform, sr);
        tiles.Add(tile);
        return tile;
    }

    float CamLeft()
    {
        float halfWidth = cam.orthographicSize * cam.aspect;
        return cam.transform.position.x - halfWidth;
    }

    float CamRight()
    {
        float halfWidth = cam.orthographicSize * cam.aspect;
        return cam.transform.position.x + halfWidth;
    }
}
