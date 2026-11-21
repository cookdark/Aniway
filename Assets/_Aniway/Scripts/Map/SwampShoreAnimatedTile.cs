using UnityEngine;
using UnityEngine.Tilemaps;

namespace AniWay
{
    // Six visual frames share a conservative, fixed terrain silhouette.
    public sealed class SwampShoreAnimatedTile : AnimatedTile
    {
        [SerializeField, HideInInspector] private long[] _walkableRows;

        public long WalkableRow(int y) => _walkableRows != null && y >= 0 && y < _walkableRows.Length
            ? _walkableRows[y] : 0L;
    }
}
