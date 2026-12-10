using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace AniWay
{
    /// <summary>돌진: 예고한 직선 방향으로 Duration초 동안 Speed로 달린다. 달리는 동안 몸 둘레(HitRadius)에 닿은 대상은 1번씩만 맞는다.
    /// 벽에 부딪히면 바로 멈추고, WallStun이 0보다 크면 그만큼 아무것도 못 한다(코뿔소 적의 빈틈). (예: 코뿔소 돌진·큰길달리기새 돌진 쪼기)</summary>
    [CreateAssetMenu(menuName = "AniWay/적/공격 - 돌진", fileName = "Attack_Charge")]
    public class ChargeAttackData : EnemyAttackData
    {
        [Header("돌진")]
        public float Speed = 11f;
        public float Duration = 0.6f;
        [Tooltip("몸 중심에서 이 거리 안의 대상이 맞는다")]
        public float HitRadius = 0.7f;
        [Tooltip("벽에 부딪히면 이만큼 아무것도 못 한다(빈틈). 0이면 멈추기만 한다")]
        public float WallStun = 1.5f;

        static readonly List<IDamageable> _hits = new List<IDamageable>();

        /// <summary>몸이 움직이는 공격 — 속박 중엔 고르지 않고, 달리는 동안은 넉백을 받지 않는다(D14).</summary>
        public override bool MovesBody => true;

        /// <summary>플레이어까지 몸이 지나가는지 굵은 원으로 본다. 원의 앞이 플레이어에 닿는 곳까지만 본다 → 플레이어 뒤의 벽에는 지금처럼 박힌다.</summary>
        public override bool CanReach(EnemyBrain owner, Vector2 aimPoint)
        {
            float radius = owner.Data.BodyRadius, margin = owner.Data.MoveRules.AttackPathMargin;
            float length = Mathf.Max(0f, Vector2.Distance(owner.Position, aimPoint) - radius - margin);
            Vector2 end = Vector2.MoveTowards(owner.Position, aimPoint, length);
            return WallCheck.IsClear(owner.Position, end, radius, margin, owner.GroundObstacleLayers);
        }

        public override void ShowTelegraph(AttackTelegraph telegraph, EnemyBrain owner, Vector2 aimDir, Vector2 aimPoint)
        {
            // 판정은 몸 둘레 원(HitRadius)이라 시작점 뒤와 끝점 앞으로도 그만큼 닿는다 → 예고를 앞뒤로 같은 만큼 늘려 범위를 맞춘다
            telegraph.ShowLine(owner.Position - aimDir * HitRadius, aimDir, Speed * Duration + HitRadius * 2f, HitRadius * 2f);
        }

        public override IEnumerator Perform(EnemyBrain owner, Vector2 aimDir, Vector2 aimPoint)
        {
            // 이번 돌진에서 이미 맞은 대상. 적 여러 마리가 동시에 돌진할 수 있으므로 돌진마다 따로 만든다(static이면 서로 섞인다)
            var already = new List<IDamageable>();
            float start = Time.time;
            EnemyAttackFx.Charge(owner, aimDir, Duration);
            // 플레이어 코뿔소의 대지 돌진처럼 대상의 몸은 통과한다. 몸으로 밀어 버리면 피해만 주는 규칙이 깨진다
            if (owner.Target != null) owner.PassThrough(owner.Target.GetComponent<Collider2D>());
            owner.AttackVelocity = aimDir * Speed;          // 상태 머신의 FixedUpdate가 이 속도로 몸을 옮긴다
            bool hitWall = false;

            while (Time.time < start + Duration)
            {
                yield return new WaitForFixedUpdate();      // 물리 한 걸음마다 판정
                if (owner.WallHitTime >= start) { hitWall = true; break; }
                HitScan.Circle(owner.Position, HitRadius, owner.TargetLayers, _hits);
                for (int i = 0; i < _hits.Count; i++)
                {
                    if (already.Contains(_hits[i])) continue;
                    already.Add(_hits[i]);
                    Hit(_hits[i], owner);
                }
            }

            owner.AttackVelocity = Vector2.zero;
            owner.RestoreBody();
            if (hitWall) EnemyMoveLog.ChargeWallHit(owner.Data.DisplayName, AttackName, owner.Position);
            if (hitWall && WallStun > 0f) owner.RequestStun(WallStun);   // 공격이 끝난 뒤 상태 머신이 빈틈을 준다
        }
    }
}
