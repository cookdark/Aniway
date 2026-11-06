using UnityEngine;

namespace AniWay
{
    // 보호막 양과 별개로 보관하는 한 번의 지연 폭발입니다.
    public sealed class TurtleShieldBurstCast
    {
        public float BurstAt;
        public float Radius;
        public float PreviewDuration;
        public LayerMask TargetLayers;
        public DamageInfo Damage;
        public PlayerSkillHitContext HitContext;
    }
}
