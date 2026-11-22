using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace AniWay
{
    /// <summary>직선 공격: 바라보는 방향으로 Length 길이, Width 폭의 직사각형을 한 번에 때린다. (예: 거북이 적의 물대포)</summary>
    [CreateAssetMenu(menuName = "AniWay/적/공격 - 직선", fileName = "Attack_Line")]
    public class LineAttackData : EnemyAttackData
    {
        [Header("직선")]
        public float Length = 6f;
        public float Width = 0.8f;

        static readonly List<IDamageable> _hits = new List<IDamageable>();

        public override void ShowTelegraph(AttackTelegraph telegraph, EnemyBrain owner, Vector2 aimDir, Vector2 aimPoint)
        {
            telegraph.ShowLine(owner.Position, aimDir, Length, Width);
        }

        public override IEnumerator Perform(EnemyBrain owner, Vector2 aimDir, Vector2 aimPoint)
        {
            EnemyAttackFx.Line(owner, aimDir, Length);
            HitScan.Box(owner.Position, aimDir, Length, Width, owner.TargetLayers, _hits);
            for (int i = 0; i < _hits.Count; i++) Hit(_hits[i], owner);
            EliteEnemy.LeaveZone(owner, this, owner.Position, aimDir, Length, Width);   // 엘리트면 때린 직사각형 자리에 장판
            yield return new WaitForSeconds(0.1f);
        }
    }
}
