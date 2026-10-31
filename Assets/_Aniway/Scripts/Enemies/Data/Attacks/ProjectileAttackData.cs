using System.Collections;
using UnityEngine;

namespace AniWay
{
    /// <summary>투사체: Count발을 SpreadDegrees 안에 고르게 퍼뜨려 쏜다. 1발이면 단발, 3발이면 산탄.
    /// HomingDegreesPerSecond가 0보다 크면 날아가며 대상 쪽으로 조금씩 방향을 튼다(유도).</summary>
    [CreateAssetMenu(menuName = "AniWay/적/공격 - 투사체", fileName = "Attack_Projectile")]
    public class ProjectileAttackData : EnemyAttackData
    {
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

        public override void ShowTelegraph(AttackTelegraph telegraph, EnemyBrain owner, Vector2 aimDir, Vector2 aimPoint)
        {
            if (Count <= 1) telegraph.ShowLine(owner.Position, aimDir, Mathf.Min(MaxDistance, 4f), 0.35f);
            else telegraph.ShowSector(owner.Position, aimDir, 2.5f, SpreadDegrees * 0.5f);
        }

        public override IEnumerator Perform(EnemyBrain owner, Vector2 aimDir, Vector2 aimPoint)
        {
            if (Prefab == null)
            {
                Debug.LogWarning($"[{AttackName}] 투사체 프리팹이 비어 있다", this);
                yield break;
            }
            for (int i = 0; i < Count; i++)
            {
                // i번째 발의 각도: -Spread/2 … +Spread/2 사이를 Count개로 고르게 나눈다
                float angle = Count == 1 ? 0f : Mathf.Lerp(-SpreadDegrees * 0.5f, SpreadDegrees * 0.5f, i / (float)(Count - 1));
                Vector2 dir = MathUtil.Rotate(aimDir, angle);
                var p = ProjectilePool.Get(Prefab);
                p.Launch(this, owner, owner.Position + dir * 0.5f, dir);
                if (Interval > 0f) yield return new WaitForSeconds(Interval);
            }
            yield return null;
        }
    }
}
