using UnityEngine;

namespace AniWay
{
    // 보호막이 먼저 깨져도 시전 시점에 정한 시각에 퍼지는 폭발입니다. 거북이가 쓰면 젖음, 포식으로 다른 동물이 쓰면 그 동물의 속성입니다.
    public sealed class TurtleShieldBurstCast
    {
        public float BurstAt;
        public float Radius;
        public float PreviewDuration;
        public LayerMask TargetLayers;
        public Element CastElement;
        public PlayerSkillHitContext HitContext;   // 포식으로 다른 동물이 썼을 때 그 동물의 속성(시전 순간에 고정). 아니면 null
    }
}
