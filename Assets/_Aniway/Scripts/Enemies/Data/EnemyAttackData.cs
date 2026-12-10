using System.Collections;
using UnityEngine;

namespace AniWay
{
    /// <summary>적 공격 한 종류의 공통 틀(추상 클래스).
    /// 종류마다 다른 것(모양·동작)은 이 클래스를 상속한 자식이 ShowTelegraph·Perform을 채운다 = 전략 패턴.
    /// 적의 상태 머신(EnemyBrain)은 공격이 무슨 종류인지 모르고 '예고 → Perform → 회복'만 반복한다.</summary>
    public abstract class EnemyAttackData : ScriptableObject
    {
        /// <summary>모든 적 공격은 예고가 0.4초 이상이어야 한다(명세서 v1.2 SFR-019 공통 규칙). OnValidate가 강제한다.</summary>
        public const float MinTelegraph = 0.4f;

        [Header("공통")]
        public string AttackName = "공격";
        public int Damage = 5;
        public Element Element = Element.None;

        [Header("시간")]
        [Tooltip("예고 시간. 0.4초보다 작게는 저장되지 않는다")]
        public float Telegraph = 0.6f;
        [Tooltip("공격이 끝난 뒤 멈춰 있는 시간 = 플레이어가 때릴 빈틈")]
        public float Recovery = 0.5f;
        [Tooltip("다시 쓸 수 있을 때까지의 시간")]
        public float Cooldown = 2.5f;

        [Header("쓰는 조건")]
        [Tooltip("대상이 이 거리 안에 있어야 쓴다")]
        public float MaxRange = 2f;
        [Tooltip("대상이 이 거리보다 가까우면 쓰지 않는다(원거리 공격용). 0이면 제한 없음")]
        public float MinRange = 0f;

        void OnValidate()
        {
            if (Telegraph < MinTelegraph) Telegraph = MinTelegraph;
        }

        public bool InRange(float distance) => distance >= MinRange && distance <= MaxRange;

        /// <summary>벽 너머의 대상에게도 쓰는 공격인가. 기본은 아니다: 벽이 가리면 시작하지 않고, 벽 뒤의 대상은 맞지 않는다.
        /// 포물선 포격처럼 벽을 넘어가는 공격만 자식 클래스에서 true로 바꾼다.</summary>
        public virtual bool IgnoresWalls => false;

        /// <summary>이 자리에서 대상을 실제로 맞힐 수 있나 — 공격을 시작하기 전에 본다. 기본은 가는 선 하나(근접·직선·파동).
        /// 굵기가 있는 투사체·돌진은 굵은 확인으로, 도약은 착지 자리까지 자식 클래스에서 더 본다.</summary>
        public virtual bool CanReach(EnemyBrain owner, Vector2 aimPoint) => IgnoresWalls || !owner.WallBetween(aimPoint);

        /// <summary>몸이 움직이는 공격(돌진·도약)인가. 속박 중에는 고르지 않고, 하는 동안에는 넉백을 받지 않는다(D14 — 슈퍼아머).
        /// 이미 하는 중에 속박이 걸리면 끝까지 하고, 남은 속박 시간만큼 그 뒤에 못 움직인다.</summary>
        public virtual bool MovesBody => false;

        /// <summary>공격이 나간 뒤 실제로 맞기까지의 시간(초). 예고 안쪽이 예고 시간 + 이 시간 동안 차올라 맞는 순간에 한 번 꽉 찬다.
        /// 대부분 0(나가는 순간 맞음). 포물선 탄은 날아가는 시간, 거북이 껍질은 껍질에 숨어 있는 시간, 도약은 뛰는 시간</summary>
        internal virtual float HitDelay => 0f;

        /// <summary>예고를 지우지 않고 실제로 맞는 순간까지 남기나(도약: 예고한 착지 원에서 맞는다 — 그 원이 착지할 때까지 차오른다).
        /// 아니면 예고 시간이 끝날 때 지운다. 남기는 공격은 Perform에서 맞을 때 지운다</summary>
        internal virtual bool KeepsTelegraphUntilHit => false;

        /// <summary>예고를 그린다. aimDir·aimPoint는 예고가 시작될 때 고정한 조준(플레이어가 피할 수 있게 그 뒤로는 바뀌지 않는다).</summary>
        public abstract void ShowTelegraph(AttackTelegraph telegraph, EnemyBrain owner, Vector2 aimDir, Vector2 aimPoint);

        /// <summary>실제 공격. 돌진·도약처럼 여러 프레임에 걸칠 수 있어서 코루틴(IEnumerator)이다.</summary>
        public abstract IEnumerator Perform(EnemyBrain owner, Vector2 aimDir, Vector2 aimPoint);

        /// <summary>대상 하나에게 이 공격의 피해를 준다(공통). 적 공격은 피해만 준다 — 넉백 같은 상태 효과는 걸지 않는다.</summary>
        protected void Hit(IDamageable target, EnemyBrain owner)
        {
            if (!IgnoresWalls && owner.WallBetween(target.Position)) return;   // 벽 뒤에 숨은 대상은 맞지 않는다
            target.TakeDamage(new DamageInfo
            {
                Amount = Mathf.RoundToInt(Damage * owner.DamageMultiplier),   // 난이도 피해 배율(1스테이지 1.0)
                Element = Element,
                AttackName = AttackName,
                Source = owner.gameObject,
            });
        }
    }
}
