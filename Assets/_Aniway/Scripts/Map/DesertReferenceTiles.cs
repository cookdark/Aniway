using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace AniWay
{
    [ExecuteAlways, RequireComponent(typeof(Grid))]
    public sealed class DesertReferenceTiles : MonoBehaviour
    {
        [SerializeField] private Texture2D _floor;
        [SerializeField] private Texture2D _walls;
        [SerializeField] private Material _material;
        [SerializeField] private Vector2Int _origin = new Vector2Int(195, -18);
        private readonly List<Object> _owned = new List<Object>();
        private GameObject _generated;
        private bool _dirty;
        private const int Pixels = 48;

        private void OnEnable() => Rebuild();
        private void OnValidate() => _dirty = true;
        private void Update() { if (_dirty) Rebuild(); }
        private void OnDisable() => Clear();

        private void Rebuild()
        {
            _dirty = false;
            Clear();
            if (!gameObject.scene.IsValid() || _floor == null || _walls == null || _material == null) return;
            if (_floor.width % Pixels != 0 || _floor.height % Pixels != 0 ||
                _walls.width != _floor.width || _walls.height != _floor.height ||
                !_floor.isReadable || !_walls.isReadable)
            {
                Debug.LogError("Desert layers must be readable, equally sized, and divisible by 48 pixels.", this);
                return;
            }
            GetComponent<Grid>().cellSize = Vector3.one;
            _generated = new GameObject("Separated desert (48px tiles)");
            _generated.hideFlags = HideFlags.HideAndDontSave;
            _generated.transform.SetParent(transform, false);
            _generated.transform.localPosition = (Vector2)_origin;
            BuildLayer(_floor, "Floor", -20);
            BuildLayer(_walls, "Walls and upper ground", -5);
        }

        private void BuildLayer(Texture2D texture, string label, int order)
        {
            var go = new GameObject(label, typeof(Tilemap), typeof(TilemapRenderer));
            go.transform.SetParent(_generated.transform, false);
            go.layer = gameObject.layer;
            var map = go.GetComponent<Tilemap>();
            var renderer = go.GetComponent<TilemapRenderer>();
            renderer.sharedMaterial = _material;
            renderer.sortingOrder = order;
            var pixels = texture.GetPixels32();
            var cells = new List<Vector3Int>();
            var tiles = new List<TileBase>();
            for (int y = 0; y < texture.height; y += Pixels)
                for (int x = 0; x < texture.width; x += Pixels)
                {
                    bool visible = false;
                    for (int row = 0; row < Pixels && !visible; row++)
                        for (int column = 0; column < Pixels; column++)
                            if (pixels[(y + row) * texture.width + x + column].a != 0) { visible = true; break; }
                    if (!visible) continue;
                    var sprite = Sprite.Create(texture, new Rect(x, y, Pixels, Pixels),
                        new Vector2(.5f, .5f), Pixels, 0, SpriteMeshType.FullRect);
                    sprite.hideFlags = HideFlags.HideAndDontSave;
                    sprite.name = label + " " + x / Pixels + "," + y / Pixels;
                    var tile = ScriptableObject.CreateInstance<Tile>();
                    tile.hideFlags = HideFlags.HideAndDontSave;
                    tile.sprite = sprite;
                    tile.colliderType = Tile.ColliderType.None;
                    _owned.Add(sprite);
                    _owned.Add(tile);
                    cells.Add(new Vector3Int(x / Pixels, y / Pixels, 0));
                    tiles.Add(tile);
                }
            map.SetTiles(cells.ToArray(), tiles.ToArray());
            map.CompressBounds();
        }

        private void Clear()
        {
            if (_generated != null) Dispose(_generated);
            _generated = null;
            for (int i = transform.childCount - 1; i >= 0; i--)
            {
                var child = transform.GetChild(i);
                if (child.name == "Separated desert (48px tiles)") Dispose(child.gameObject);
            }
            foreach (var value in _owned) if (value != null) Dispose(value);
            _owned.Clear();
        }

        private static void Dispose(Object value)
        {
            if (Application.isPlaying) Destroy(value);
            else DestroyImmediate(value);
        }
    }
}
