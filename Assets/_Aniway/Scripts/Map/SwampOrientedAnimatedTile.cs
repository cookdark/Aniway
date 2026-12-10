using UnityEngine;
using UnityEngine.Tilemaps;

namespace AniWay
{
    // Rotation belongs to the Tile asset so it survives animation refreshes
    // and can be painted directly from the same Tile Palette.
    public sealed class SwampOrientedAnimatedTile : AnimatedTile
    {
        [SerializeField] private int _quarterTurns;
        [SerializeField] private bool _mirrorX;

        public override void GetTileData(Vector3Int position, ITilemap tilemap, ref TileData tileData)
        {
            base.GetTileData(position, tilemap, ref tileData);
            tileData.transform = Matrix4x4.TRS(Vector3.zero, Quaternion.Euler(0f, 0f, _quarterTurns * 90f),
                new Vector3(_mirrorX ? -1f : 1f, 1f, 1f));
        }
    }
}
