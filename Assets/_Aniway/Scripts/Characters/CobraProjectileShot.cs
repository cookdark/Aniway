using UnityEngine;

namespace AniWay
{
    // 발사 준비를 시작할 때 수치를 복사합니다. 비행 중 데이터 에셋이 바뀌어도 피해가 달라지지 않습니다.
    public struct CobraProjectileShot
    {
        public DamageInfo Damage;
        public float Speed, Range, Radius;
        public int PoisonStacks;
        public PlayerBasicAttackContext BasicAttack;
        public PlayerSkillHitContext SkillHit;
        internal bool IsFangShot;
        internal IDamageable IgnoreTarget;
    }
}
