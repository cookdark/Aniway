using System;
using UnityEngine;

namespace AniWay
{
    /// <summary>효과 칸 하나: 어떤 이펙트(프리팹)를 몇 배 크기로 보일지. 그림은 48px = 1m로 줄여 두었고, 여기 배율로 Unity에서 보며 바로 키우거나 줄인다.</summary>
    [Serializable]
    public class FxSlot
    {
        public FrameFx Prefab;
        [Tooltip("그림 크기에 곱하는 배율(1 = 변환한 크기 그대로). 키우면 픽셀도 같이 굵어진다")]
        [Min(0.1f)] public float Scale = 1f;
    }
}
