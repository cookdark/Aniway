using System.Collections.Generic;
using UnityEngine;

namespace AniWay
{
    [CreateAssetMenu(menuName = "AniWay/적/보스 패턴 - 꼬리치기")]
    public sealed class BossTailSweepPattern : BossPatternData
    {
        [Min(0)] public int Damage = 10;
        [Min(0f)] public float Radius = 1.15f;
        [Range(0f, 180f)] public float HalfAngle = 22f;

        [Header("근접 연계")]
        public BossAreaPattern Bite;
        public BossAreaPattern DeathRoll;
        [Range(0f, 1f), Tooltip("데스롤 사거리에서 물어뜯기가 선택됐을 때 연계할 확률입니다.")]
        public float ComboChance = 0.45f;

        internal override float MinimumTelegraph => 0.01f;

        // 일반 공격 목록에서는 꼬리치기가 단독으로 뽑히지 않습니다.
        public override bool CanUse(BossBrain boss) => false;

        public override BossCast ShowTelegraph(BossBrain boss)
        {
            // 플레이어가 어디로 움직이든, 예고는 직전에 바라보던 방향의 뒤쪽으로 고정합니다.
            var cast = new BossCast { Dir = -boss.RenderedFacing };
            boss.Telegraphs[0].ShowSector(boss.Position, cast.Dir, Radius, HalfAngle);
            return cast;
        }

        public override void Perform(BossBrain boss, BossCast cast)
        {
            // 예고에서 고정한 방향과 표시한 범위를 타격에도 사용합니다.
            var hits = new List<IDamageable>();
            HitScan.Sector(boss.Position, cast.Dir, Radius, HalfAngle, boss.TargetLayers, hits);
            var damage = new DamageInfo
            {
                Amount = Damage,
                AttackName = PatternName,
                Element = boss.Data.Element,
                Source = boss.gameObject
            };
            foreach (var hit in hits)
                hit.TakeDamage(damage);
        }
    }
}
