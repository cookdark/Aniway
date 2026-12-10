using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace AniWay
{
    [ExecuteAlways, RequireComponent(typeof(Grid))]
    public sealed class DesertRoomTiles : MonoBehaviour
    {
        private const int Pixels = 48;
        [SerializeField] private Texture2D _source;
        [SerializeField] private Texture2D _floorSource;
        [SerializeField] private Texture2D _props;
        [SerializeField] private Material _material;
        [SerializeField] private Vector2Int _size;
        [SerializeField] private bool _useAuthoredTilemaps;
        private GameObject _generated;
        private bool _dirty;
        private Tile[] _floorTiles;
        internal Tilemap FloorTiles { get; private set; }
        private readonly List<Object> _owned = new List<Object>();
        private readonly List<SpriteRenderer> _renderers = new List<SpriteRenderer>();
        private readonly List<Sprite> _originals = new List<Sprite>();

        private static readonly Color32[] Palette =
        {
            new Color32(62,49,38,255), new Color32(83,65,46,255),
            new Color32(105,83,57,255), new Color32(128,103,70,255),
            new Color32(151,124,85,255), new Color32(172,144,101,255),
            new Color32(181,154,111,255), new Color32(194,167,124,255),
            new Color32(208,184,141,255), new Color32(222,201,160,255),
            new Color32(235,220,184,255), new Color32(103,71,48,255),
            new Color32(133,91,56,255), new Color32(153,113,69,255),
            new Color32(96,84,84,255), new Color32(133,110,135,255)
        };

        private void OnEnable() => Rebuild();
        private void OnValidate() => _dirty = true;
        private void Update() { if (_dirty) Rebuild(); }
        private void OnDisable() => Clear();

        internal static Color32 PixelColor(Color32 color)
        {
            if (color.a < 160) return new Color32(0,0,0,0);
            int best = int.MaxValue, selected = 0;
            for (int i = 0; i < Palette.Length; i++)
            {
                int r = color.r - Palette[i].r, g = color.g - Palette[i].g, b = color.b - Palette[i].b;
                int distance = r*r + g*g + b*b;
                if (distance < best) { best = distance; selected = i; }
            }
            return Palette[selected];
        }

        internal static int TileAt(int x, int y, int width, int height, bool walls)
        {
            if (x < -1 || x > width || y < -3 || y >= height+3) return -1;
            bool side = x == -1 || x == width;
            bool passage = side && y >= height/2-1 && y < height/2+2;
            bool floor = (x >= 0 && x < width && y >= 0 && y < height) || passage;
            uint hash = unchecked((uint)(x*73856093 ^ y*19349663));
            hash ^= hash >> 16; hash = unchecked(hash*0x7feb352du); hash ^= hash >> 15;
            if (!walls)
            {
                if (!floor) return -1;
                bool border = x == 0 || x == width-1 || y == 0 || y == height-1;
                if (border && hash%7 == 0) return 6+(int)(hash%2);
                uint pick = hash%100;
                return pick < 82 ? 0 : pick < 94 ? 1 : pick < 98 ? 2 : 3;
            }
            if (floor) return -1;
            if (side && y == height) return x < 0 ? 12 : 13;
            if (side && y == -1) return x < 0 ? 14 : 15;
            if (y == height) return 8;
            if (y == -1) return 9;
            if (y >= height || y < 0) return 4+(int)(hash%2);
            return x < 0 ? 10 : 11;
        }

        private Texture2D Texture(int width, int height, string label)
        {
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false)
            {
                name = label, filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.HideAndDontSave
            };
            _owned.Add(texture);
            return texture;
        }

        private T Own<T>(T value) where T : Object
        {
            value.hideFlags = HideFlags.HideAndDontSave;
            _owned.Add(value);
            return value;
        }

        private void Rebuild()
        {
            _dirty = false;
            if (!gameObject.scene.IsValid()) return;
            Clear();
            // Authored props keep their imported sprites so scene saves retain their references.
            if (_useAuthoredTilemaps)
            {
                FloorTiles = transform.Find("01_Sand_Floor")?.GetComponent<Tilemap>();
                return;
            }
            if (_source == null || !_source.isReadable || _size.x <= 0 || _size.y <= 0) return;
            _generated = new GameObject("Desert tiles (48px)") { hideFlags = HideFlags.HideAndDontSave };
            _generated.transform.SetParent(transform, false);
            var atlas = Texture(192,192,"Desert native 48px tiles");
            var colors = new Color32[192*192];
            int sw = _source.width/4, sh = _source.height/4;
            var tiles = new Tile[16];
            for (int i = 0; i < 16; i++)
            {
                int ax = i%4*Pixels, ay = (3-i/4)*Pixels;
                Color32 center = _source.GetPixel(i%4*sw+sw/2,(3-i/4)*sh+sh/2);
                for (int y = 0; y < Pixels; y++)
                for (int x = 0; x < Pixels; x++)
                {
                    Color32 sample = _source.GetPixel(i%4*sw+3+x*(sw-6)/Pixels,(3-i/4)*sh+3+y*(sh-6)/Pixels);
                    if (i == 4 || i == 5 || i >= 8)
                    {
                        float shade = i < 6 ? .82f : .90f;
                        sample.r = (byte)(sample.r*shade); sample.g = (byte)(sample.g*shade); sample.b = (byte)(sample.b*shade);
                    }
                    // Keep the sand quiet, like the broad flat panels of stage one.
                    int delta = Mathf.Abs(sample.r-center.r)+Mathf.Abs(sample.g-center.g)+Mathf.Abs(sample.b-center.b);
                    colors[(ay+y)*192+ax+x] = i < 4 && delta < 80 ? Palette[6] : PixelColor(sample);
                }
                var sprite = Own(Sprite.Create(atlas,new Rect(ax,ay,Pixels,Pixels),new Vector2(.5f,.5f),Pixels,0,SpriteMeshType.FullRect));
                var tile = Own(ScriptableObject.CreateInstance<Tile>());
                tile.sprite = sprite; tile.colliderType = Tile.ColliderType.None; tiles[i] = tile;
            }
            atlas.SetPixels32(colors); atlas.Apply(false,false);
            MakeFloor();
            BuildLayer("Sand floor",-12,false,tiles);
            BuildLayer("Sandstone boundary",-2,true,tiles);
            PixelProps();
        }

        internal static int FloorTileAt(int x, int y, int original)
        {
            if (original == 6) return 12;
            if (original == 7) return 11;
            return (1-(y&1))*4+(x&3);
        }

        internal static Color32 FloorColor(Color32 color)
        {
            return new Color32((byte)(color.r*.76f),(byte)(color.g*.87f),color.b,color.a);
        }

        private void MakeFloor()
        {
            if (_floorSource == null || !_floorSource.isReadable) return;
            var atlas = Texture(192,192,"Desert sand floor - native 48px");
            var pixels = new Color32[192*192];
            for (int y = 0; y < 192; y++)
            for (int x = 0; x < 192; x++)
                pixels[y*192+x] = FloorColor(_floorSource.GetPixel(x*_floorSource.width/192,y*_floorSource.height/192));
            atlas.SetPixels32(pixels); atlas.Apply(false,false);
            _floorTiles = new Tile[16];
            for (int i = 0; i < 16; i++)
            {
                var sprite = Own(Sprite.Create(atlas,new Rect(i%4*Pixels,(3-i/4)*Pixels,Pixels,Pixels),new Vector2(.5f,.5f),Pixels,0,SpriteMeshType.FullRect));
                var tile = Own(ScriptableObject.CreateInstance<Tile>());
                tile.sprite = sprite; tile.colliderType = Tile.ColliderType.None; _floorTiles[i] = tile;
            }
        }

        private void BuildLayer(string label, int order, bool walls, Tile[] tiles)
        {
            var layer = new GameObject(label,typeof(Tilemap),typeof(TilemapRenderer)) { hideFlags = HideFlags.HideAndDontSave };
            layer.transform.SetParent(_generated.transform,false);
            var map = layer.GetComponent<Tilemap>();
            if (!walls) FloorTiles = map;
            var renderer = layer.GetComponent<TilemapRenderer>();
            renderer.sharedMaterial = _material; renderer.sortingOrder = order;
            var positions = new List<Vector3Int>(); var values = new List<TileBase>();
            for (int y = -3; y < _size.y+3; y++)
            for (int x = -1; x <= _size.x; x++)
            {
                int index = TileAt(x,y,_size.x,_size.y,walls);
                if (index < 0) continue;
                positions.Add(new Vector3Int(x,y,0));
                values.Add(!walls && _floorTiles != null ? _floorTiles[FloorTileAt(x,y,index)] : tiles[index]);
            }
            map.SetTiles(positions.ToArray(),values.ToArray());
        }

        private void PixelProps()
        {
            if (_props == null || !_props.isReadable) return;
            foreach (var renderer in GetComponentsInChildren<SpriteRenderer>())
            {
                var source = renderer.sprite;
                if (source == null || source.texture != _props) continue;
                Rect rect = source.textureRect;
                Vector3 scale = renderer.transform.lossyScale;
                if (Mathf.Abs(Mathf.Abs(scale.x)-Mathf.Abs(scale.y)) > .001f) continue;
                int width = Mathf.Max(1,Mathf.RoundToInt(source.bounds.size.x*Mathf.Abs(scale.x)*Pixels));
                int height = Mathf.Max(1,Mathf.RoundToInt(source.bounds.size.y*Mathf.Abs(scale.y)*Pixels));
                var texture = Texture(width,height,"Desert prop - 48 pixels per unit");
                var colors = new Color32[width*height];
                for (int y = 0; y < height; y++)
                for (int x = 0; x < width; x++)
                    colors[y*width+x] = PixelColor(_props.GetPixel((int)rect.x+x*(int)rect.width/width,(int)rect.y+y*(int)rect.height/height));
                texture.SetPixels32(colors); texture.Apply(false,false);
                var sprite = Own(Sprite.Create(texture,new Rect(0,0,width,height),new Vector2(.5f,.5f),width/source.bounds.size.x,0,SpriteMeshType.FullRect));
                _renderers.Add(renderer); _originals.Add(source); renderer.sprite = sprite;
            }
        }

        private void Clear()
        {
            for (int i = 0; i < _renderers.Count; i++)
                if (_renderers[i] != null) _renderers[i].sprite = _originals[i];
            _renderers.Clear(); _originals.Clear();
            if (_generated != null) Dispose(_generated);
            _generated = null;
            FloorTiles = null;
            _floorTiles = null;
            foreach (var value in _owned) if (value != null) Dispose(value);
            _owned.Clear();
        }

        private static void Dispose(Object value)
        {
            if (Application.isPlaying) Destroy(value); else DestroyImmediate(value);
        }
    }
}
