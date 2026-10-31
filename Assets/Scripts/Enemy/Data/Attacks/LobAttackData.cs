using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace AniWay
{
    /// <summary>포물선 투사체(포격): 조준점(최대 MaxDistance)에 착탄 원을 예고하고, 던진 뒤 FlightTime초 뒤에 그 원 안을 때린다.
    /// 날아가는 동안도 착탄 원을 계속 보여 준다. 직선 투사체와 달리 도중에 맞지 않고 떨어진 자리만 맞는다. (예: 코브라 적의 독 포격)</summary>
    [CreateAssetMenu(menuName = "AniWay/적/공격 - 포물선 투사체", fileName = "Attack_Lob")]
    public class LobAttackData : EnemyAttackData
    {
        [Header("포물선")]
        [Tooltip("날아가는 모습용 프리팹(스프라이트만 있으면 된다). 비워도 동작은 한다")]
        public GameObject VisualPrefab;
        public float FlightTime = 0.7f;
        public float MaxDistance = 9f;
        public float LandRadius = 1.2f;
        [Tooltip("연출용 최고 높이")]
        public float Height = 2.2f;

        static readonly List<IDamageable> _hits = new List<IDamageable>();

        /// <summary>포물선은 벽을 넘어간다 — 벽이 가려도 쓸 수 있고, 떨어진 원 안이면 벽 뒤에서도 맞는다.</summary>
        public override bool IgnoresWalls => true;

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
            owner.Telegraph.ShowCircle(land, LandRadius);          // 날아가는 동안도 떨어질 자리를 보여 준다

            Transform visual = VisualPrefab != null ? Object.Instantiate(VisualPrefab, start, Quaternion.identity).transform : null;
            float t0 = Time.time;
            while (Time.time < t0 + FlightTime)
            {
                if (visual != null)
                {
                    float t = (Time.time - t0) / FlightTime;
                    Vector2 ground = Vector2.Lerp(start, land, t);           // 땅 위 위치는 직선
                    float h = 4f * Height * t * (1f - t);                     // 높이는 포물선
                    visual.position = new Vector3(ground.x, ground.y + h, 0f);
                }
                yield return null;
            }
            if (visual != null) Object.Destroy(visual.gameObject);
            owner.Telegraph.Hide();

            HitScan.Circle(land, LandRadius, owner.TargetLayers, _hits);
            for (int i = 0; i < _hits.Count; i++) Hit(_hits[i], owner);
            yield return new WaitForSeconds(0.1f);
        }
    }
}
