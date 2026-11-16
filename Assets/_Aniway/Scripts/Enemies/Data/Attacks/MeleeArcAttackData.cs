using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace AniWay
{
    /// <summary>근접 부채꼴: 바라보는 방향 ±HalfAngle 안, Radius 거리까지 때린다. (예: 물기·뿔치기·발톱)</summary>
    [CreateAssetMenu(menuName = "AniWay/적/공격 - 근접 부채꼴", fileName = "Attack_MeleeArc")]
    public class MeleeArcAttackData : EnemyAttackData
    {
        [Header("부채꼴")]
        public float Radius = 1.8f;
        [Range(5f, 180f)] public float HalfAngle = 50f;

        static readonly List<IDamageable> _hits = new List<IDamageable>();

        public override void ShowTelegraph(AttackTelegraph telegraph, EnemyBrain owner, Vector2 aimDir, Vector2 aimPoint)
        {
            telegraph.ShowSector(owner.Position, aimDir, Radius, HalfAngle);
        }

        public override IEnumerator Perform(EnemyBrain owner, Vector2 aimDir, Vector2 aimPoint)
        {
            EnemyAttackFx.Melee(owner, aimDir, Radius);
            HitScan.Sector(owner.Position, aimDir, Radius, HalfAngle, owner.TargetLayers, _hits);
            for (int i = 0; i < _hits.Count; i++) Hit(_hits[i], owner);
            yield return new WaitForSeconds(0.1f);
        }
    }
}
