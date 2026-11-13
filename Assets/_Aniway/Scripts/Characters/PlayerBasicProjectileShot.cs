using UnityEngine;

namespace AniWay
{
    // 발사 순간 복사한 수치입니다. 같은 공격의 산탄은 하나의 적중 기록을 공유합니다.
    public struct PlayerBasicProjectileShot
    {
        public DamageInfo Damage;
        public float Speed, Range, Radius, SplashRadius, SplashPreviewDuration;
        public Color Color;
        public PlayerBasicAttackContext BasicAttack;
        internal IDamageable IgnoreTarget;
        internal Element VisualElement;
    }
}
