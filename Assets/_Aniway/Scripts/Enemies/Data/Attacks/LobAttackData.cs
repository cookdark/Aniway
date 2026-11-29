using System.Collections;
using UnityEngine;
using UnityEngine.Serialization;

namespace AniWay
{
    /// <summary>포물선 투사체(포격): 조준점(최대 MaxDistance)에 착탄 원을 예고하고, 탄(LobProjectile)을 던진다.
    /// 던진 탄은 혼자 날아가 FlightTime초 뒤에 그 원 안을 때린다 — 쏜 적이 마비·쓰러져도 끝까지 간다(일반 투사체와 같은 규칙).
    /// 직선 투사체와 달리 도중에 맞지 않고 떨어진 자리만 맞는다. (예: 거북이 적의 물방울 포격, 코브라 적의 독 포격)</summary>
    [CreateAssetMenu(menuName = "AniWay/적/공격 - 포물선 투사체", fileName = "Attack_Lob")]
    public class LobAttackData : EnemyAttackData
    {
        [Header("포물선")]
        [Tooltip("포물선 탄 프리팹(LobProjectile이 붙은 것). 비면 경고만 내고 안 던진다")]
        [FormerlySerializedAs("VisualPrefab")]   // 예전 칸 이름 — 이미 만든 데이터의 연결을 그대로 잇는다
        public GameObject Prefab;
        public float FlightTime = 0.7f;
        public float MaxDistance = 9f;
        public float LandRadius = 1.2f;
        [Tooltip("연출용 최고 높이")]
        public float Height = 2.2f;

        /// <summary>포물선은 벽을 넘어간다 — 벽이 가려도 쓸 수 있고, 떨어진 원 안이면 벽 뒤에서도 맞는다.</summary>
        public override bool IgnoresWalls => true;

        internal override float HitDelay => FlightTime;   // 떨어질 자리 원이 던지기 예고부터 착탄까지 한 번에 찬다

        Vector2 LandingPoint(Vector2 from, Vector2 aimPoint)
        {
            Vector2 to = aimPoint - from;
            if (to.magnitude > MaxDistance) to = to.normalized * MaxDistance;
            return from + to;
        }

        // 착탄점은 바닥 지점 — 예고 중에 넉백으로 밀려도 예고를 시작한 자리(AttackOrigin) 기준 그대로다
        public override void ShowTelegraph(AttackTelegraph telegraph, EnemyBrain owner, Vector2 aimDir, Vector2 aimPoint)
        {
            telegraph.ShowCircle(LandingPoint(owner.AttackOrigin, aimPoint), LandRadius, followBody: false);
        }

        public override IEnumerator Perform(EnemyBrain owner, Vector2 aimDir, Vector2 aimPoint)
        {
            LobProjectile prefab = Prefab != null ? Prefab.GetComponent<LobProjectile>() : null;
            if (prefab == null)
            {
                Debug.LogWarning($"[{AttackName}] 포물선 탄 프리팹이 비었거나 LobProjectile이 없다(메뉴 AniWay → 적 시험 씬 만들기를 다시 누른다)", this);
                yield break;
            }
            Vector2 start = owner.Position;                          // 밀렸으면 밀린 자리에서 던진다
            Vector2 land = LandingPoint(owner.AttackOrigin, aimPoint); // 떨어지는 곳은 예고한 자리 그대로
            var lob = Object.Instantiate(prefab, land, Quaternion.identity);
            // 이제부터 탄이 혼자 날아가 떨어진다(쏜 적은 가리키지 않는다). 떨어질 자리 원은 예고에서 찬 만큼 이어서 찬다
            lob.Launch(this, owner.DamageMultiplier, owner.TargetLayers, start, land,
                fillElapsed: owner.TelegraphElapsed, warningElement: owner.IsBoss ? Element.None : owner.Data.Element);
            EnemyAttackFx.Lob(lob, owner, LandRadius);
            yield return new WaitForSeconds(FlightTime + 0.1f);    // 적은 떨어질 때까지 공격 자세 그대로(바꾸기 전과 같은 시간)
        }
    }
}
