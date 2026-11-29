using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace AniWay
{
    /// <summary>껍질 숨기: 예고(몸 둘레 원) 뒤 Duration초 동안 껍질에 숨어 직접 받는 피해를 줄이고, 끝나면 물결 파동으로 둘레를 때린다. (예: 거북이 적)
    /// 껍질에 숨은 동안에도 파동이 닿을 원을 계속 보여 준다 → 예고 시간 + 껍질 시간 동안 플레이어가 보고 피할 수 있다.
    /// 끝 파동 뒤의 빈틈은 공통 칸 Recovery(회복 시간)가 맡는다.
    /// 중독처럼 받는 쪽이 HP에서 직접 빼는 피해는 TakeDamage를 거치지 않아서 껍질로 줄지 않는다(팀 기준 5.4).</summary>
    [CreateAssetMenu(menuName = "AniWay/적/공격 - 껍질 숨기", fileName = "Attack_Shell")]
    public class ShellAttackData : EnemyAttackData
    {
        [Header("껍질")]
        [Tooltip("껍질에 숨어 있는 시간(초)")]
        public float Duration = 2f;
        [Tooltip("껍질 중 직접 받는 피해에 곱하는 값. 0.2 = 80% 감소")]
        [Range(0f, 1f)] public float DamageMultiplier = 0.2f;
        [Tooltip("끝 파동의 반지름(m)")]
        public float WaveRadius = 2f;

        static readonly List<IDamageable> _hits = new List<IDamageable>();

        internal override float HitDelay => Duration;   // 파동은 껍질 시간이 끝날 때 나간다 → 예고 원이 그때 한 번 꽉 찬다

        public override bool CanReach(EnemyBrain owner, Vector2 aimPoint) =>
            owner.CanGuard && base.CanReach(owner, aimPoint);

        public override void ShowTelegraph(AttackTelegraph telegraph, EnemyBrain owner, Vector2 aimDir, Vector2 aimPoint)
        {
            telegraph.ShowCircle(owner.Position, EliteEnemy.ShellWaveRadius(owner, WaveRadius));   // 엘리트는 더 큰 파동
        }

        // 껍질 파동은 몸에 붙은 공격: 원은 몸을 따라가고(넉백으로 밀려도), 파동도 끝날 때의 몸 자리에서 나간다 → 보여 준 원 = 맞는 원
        public override IEnumerator Perform(EnemyBrain owner, Vector2 aimDir, Vector2 aimPoint)
        {
            if (!owner.TryGetComponent(out EnemyHealth health) || !health.TryGuard(DamageMultiplier, Duration)) yield break;
            float radius = EliteEnemy.ShellWaveRadius(owner, WaveRadius);
            owner.Telegraph.ShowCircle(owner.Position, radius);   // 껍질 동안 끝 파동이 닿을 자리를 계속 보여 준다(파동의 예고)
            owner.Telegraph.FillOver(owner.TelegraphElapsed + Duration, owner.TelegraphElapsed);   // 손짓 예고에서 찬 만큼 이어서, 파동이 나가는 순간 꽉 차게
            yield return new WaitForSeconds(Duration);
            owner.Telegraph.CompleteAnimalWarning();

            owner.PlayAttackMotion(this);
            EnemyAttackFx.Area(owner, owner.Position, radius);
            HitScan.Circle(owner.Position, radius, owner.TargetLayers, _hits);
            for (int i = 0; i < _hits.Count; i++) Hit(_hits[i], owner);
            yield return new WaitForSeconds(0.1f);              // 터지는 순간 잠깐 멈춘다(타격 연출 자리)
        }
    }
}
