using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace AniWay
{
    /// <summary>주변 파동: 자기 둘레 원 안을 한 번에 때린다. (예: 오리너구리 적의 방전)</summary>
    [CreateAssetMenu(menuName = "AniWay/적/공격 - 주변 파동", fileName = "Attack_Burst")]
    public class BurstAttackData : EnemyAttackData
    {
        [Header("파동")]
        public float Radius = 1.6f;

        static readonly List<IDamageable> _hits = new List<IDamageable>();

        public override void ShowTelegraph(AttackTelegraph telegraph, EnemyBrain owner, Vector2 aimDir, Vector2 aimPoint)
        {
            telegraph.ShowCircle(owner.Position, Radius);
        }

        public override IEnumerator Perform(EnemyBrain owner, Vector2 aimDir, Vector2 aimPoint)
        {
            EnemyAttackFx.Area(owner, owner.Position, Radius);
            HitScan.Circle(owner.Position, Radius, owner.TargetLayers, _hits);
            for (int i = 0; i < _hits.Count; i++) Hit(_hits[i], owner);
            yield return new WaitForSeconds(0.1f); // 터지는 순간 잠깐 멈춘다(타격 연출 자리)
        }
    }
}
