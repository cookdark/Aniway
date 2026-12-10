using System.Collections;
using UnityEngine;

namespace AniWay
{
    /// <summary>투사체: Count발을 SpreadDegrees 안에 고르게 퍼뜨려 쏜다. 1발이면 단발, 3발이면 산탄.
    /// HomingDegreesPerSecond가 0보다 크면 날아가며 대상 쪽으로 조금씩 방향을 튼다(유도).</summary>
    [CreateAssetMenu(menuName = "AniWay/적/공격 - 투사체", fileName = "Attack_Projectile")]
    public class ProjectileAttackData : EnemyAttackData
    {
        const float MuzzleOffset = 0.5f;   // 탄이 나오는 자리 = 몸 가운데에서 이만큼 앞

        [Header("투사체")]
        public EnemyProjectile Prefab;
        [Min(1)] public int Count = 1;
        [Tooltip("여러 발일 때 전체 퍼짐 각도")]
        public float SpreadDegrees = 30f;
        public float Speed = 7f;
        [Tooltip("이 거리만큼 날아가면 사라진다")]
        public float MaxDistance = 10f;
        [Tooltip("초당 이 각도만큼 대상 쪽으로 방향을 튼다. 0이면 직진")]
        public float HomingDegreesPerSecond = 0f;
        [Tooltip("몇 초 간격으로 한 발씩 쏘나. 0이면 동시에")]
        public float Interval = 0f;

        [Tooltip("켜면 '탄이 벽보다 플레이어 몸에 먼저 닿나'로 쏠지 본다 → 아래 벽에 붙은 플레이어에게도 쏜다. 끄면 예전처럼 플레이어 발끝까지 굵은 원이 안 걸리는지 본다")]
        public bool ReachBodyFirst;

        [Header("투사체 연출")]
        public FxSlot FlightArt;
        public FxSlot ImpactArt;

        /// <summary>쏘는 자리에서 플레이어까지 탄이 지나가는지 굵은 원으로 본다. ReachBodyFirst면 벽보다 플레이어 몸에 먼저 닿을 때 통과(플레이어 자리는 발끝이라 벽에 붙으면 끝점이 벽에 걸린다).
        /// 산탄은 가운데 탄만 본다(옆 탄이 벽에 막히는 것은 약점으로 둔다).</summary>
        public override bool CanReach(EnemyBrain owner, Vector2 aimPoint)
        {
            if (Prefab == null) return !owner.WallBetween(aimPoint);
            Vector2 muzzle = Vector2.MoveTowards(owner.Position, aimPoint, MuzzleOffset);
            if (ReachBodyFirst) return WallCheck.ReachesBody(muzzle, aimPoint, Prefab.Radius, owner.Data.MoveRules.AttackPathMargin, owner.WallLayers, owner.TargetLayers);
            return WallCheck.IsClear(muzzle, aimPoint, Prefab.Radius, owner.Data.MoveRules.AttackPathMargin, owner.WallLayers);
        }

        public override void ShowTelegraph(AttackTelegraph telegraph, EnemyBrain owner, Vector2 aimDir, Vector2 aimPoint)
        {
            if (Count <= 1) telegraph.ShowLine(owner.Position, aimDir, Mathf.Min(MaxDistance, 4f), 0.35f);
            else telegraph.ShowSector(owner.Position, aimDir, 2.5f, EliteEnemy.SpreadDegrees(owner, this) * 0.5f);   // 엘리트 산탄은 넓게
        }

        public override IEnumerator Perform(EnemyBrain owner, Vector2 aimDir, Vector2 aimPoint)
        {
            if (Prefab == null)
            {
                Debug.LogWarning($"[{AttackName}] 투사체 프리팹이 비어 있다", this);
                yield break;
            }
            var shot = new ProjectileShot
            {
                Speed = Speed,
                MaxDistance = MaxDistance,
                HomingDegreesPerSecond = HomingDegreesPerSecond,
                Damage = Mathf.RoundToInt(Damage * owner.DamageMultiplier),
                Element = Element,
                AttackName = AttackName,
                Source = owner.gameObject,
                TargetLayers = owner.TargetLayers,
                WallLayers = owner.WallLayers,
                Target = owner.Target,
                FlightArt = FlightArt,
                ImpactArt = ImpactArt,
            };
            int count = EliteEnemy.ShotCount(owner, this);            // 엘리트 산탄은 발 수·각도가 다르다(이 에셋은 그대로)
            float spread = EliteEnemy.SpreadDegrees(owner, this);
            for (int i = 0; i < count; i++)
            {
                // i번째 발의 각도: -Spread/2 … +Spread/2 사이를 count개로 고르게 나눈다
                float angle = count == 1 ? 0f : Mathf.Lerp(-spread * 0.5f, spread * 0.5f, i / (float)(count - 1));
                Vector2 dir = MathUtil.Rotate(aimDir, angle);
                var p = ProjectilePool.Get(Prefab);
                p.Launch(shot, owner.Position + dir * MuzzleOffset, dir);
                if (Interval > 0f) yield return new WaitForSeconds(Interval);
            }
            yield return null;
        }
    }
}
