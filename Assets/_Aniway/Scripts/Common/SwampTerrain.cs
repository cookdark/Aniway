using UnityEngine;

namespace AniWay
{
    // 몸체를 막는 늪 지형입니다. 투사체는 벽만 검사합니다.
    internal static class SwampTerrain
    {
        internal static readonly int Mask = LayerMask.GetMask("Water");
    }
}
