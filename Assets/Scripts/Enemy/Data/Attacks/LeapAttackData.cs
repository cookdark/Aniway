using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace AniWay
{
    /// <summary>도약: 예고한 착지점(최대 MaxDistance)으로 Duration초 동안 뛰어가 착지 원 안을 때린다. 공중에서는 몸 충돌을 끈다. (예: 여우 적의 덮치기)</summary>
    [CreateAssetMenu(menuName = "AniWay/적/공격 - 도약", fileName = "Attack_Leap")]
    public class LeapAttackData : EnemyAttackData
    {
        [Header("도약")]
        public float Duration = 0.45f;
        public float MaxDistance = 5.5f;
        public float LandRadius = 1.3f;
        [Tooltip("연출용 최고 높이. 스프라이트가 자식 오브젝트면 위로 떠오르고, 아니면 커졌다 작아진다")]
        public float Height = 1.5f;

        static readonly List<IDamageable> _hits = new List<IDamageable>();

        // 착지점: 조준점이 너무 멀면 MaxDistance까지만. 예고와 실행이 같은 점을 써야 하므로 한 함수로 계산한다
        Vector2 LandingPoint(Vector2 from, Vector2 aimPoint)
        {
            Vector2 to = aimPoint - from;
            if (to.magnitude > MaxDistance) to = to.normalized * MaxDistance;
            return from + to;
        }

        public override void ShowTelegraph(AttackTelegraph telegraph, EnemyBrain owner, Vector2 aimDir, Vector2 aimPoint)
        {
            telegraph.ShowCircle(LandingPoint(owner.Position, aimPoint), LandRadius);
        }

        public override IEnumerator Perform(EnemyBrain owner, Vector2 aimDir, Vector2 aimPoint)
        {
            Vector2 start = owner.Position;
            Vector2 land = LandingPoint(start, aimPoint);
            float t0 = Time.time;

            owner.SetBodySolid(false);                      // 공중: 몸이 다른 몸을 밀지 않는다
            while (Time.time < t0 + Duration)
            {
                float t = (Time.time - t0) / Duration;      // 0 → 1
                owner.MoveTo(Vector2.Lerp(start, land, t)); // 땅 위 위치는 직선 보간
                owner.SetVisualHeight(4f * Height * t * (1f - t)); // 높이는 포물선: t=0.5에서 최고
                yield return new WaitForFixedUpdate();
            }
            owner.MoveTo(land);
            owner.SetVisualHeight(0f);
            owner.SetBodySolid(true);

            HitScan.Circle(land, LandRadius, owner.TargetLayers, _hits);
            for (int i = 0; i < _hits.Count; i++) Hit(_hits[i], owner);
            yield return new WaitForSeconds(0.1f);
        }
    }
}
