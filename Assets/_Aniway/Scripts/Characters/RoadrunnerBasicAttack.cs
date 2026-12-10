using System;
using System.Collections.Generic;
using UnityEngine;

namespace AniWay
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(PlayerMovement))]
    public sealed class RoadrunnerBasicAttack : PlayerAttackBehaviour
    {
        [SerializeField] private RoadrunnerAttackData _attackData;
        [SerializeField] private LayerMask _targetLayers;

        private PlayerMovement _movement;
        private PlayerHealth _health;
        private PlayerTraits _traits;
        private PlayerStageBuffEffects _buffEffects;
        private PlayerPartyController _party;
        private PlayerStatCalculator _stats;
        private readonly List<IDamageable> _targets = new List<IDamageable>();
        private int _normalSwings;
        private int _comboVersion;

        public RoadrunnerAttackData Data => _attackData;
        public override float AttackInterval => _attackData != null ? _attackData.AttackInterval : 0f;
        public int NormalHitCount => _normalSwings;
        // 기존 연결을 보존합니다. 이제 이 값은 적중한 일반 공격 횟수입니다.
        public int NormalSwings => NormalHitCount;
        public bool LastAttackHit { get; private set; }
        public bool NextAttackIsFinisher => _attackData != null &&
            _normalSwings >= Mathf.Max(1, _attackData.NormalSwingsBeforeFinisher);
        public int LastAttackNumber { get; private set; }
        public bool LastAttackIsFinisher { get; private set; }
        public int LastAttackDamage { get; private set; }
        public Vector2 LastAttackPosition { get; private set; }
        public Vector2 LastAttackDirection { get; private set; } = Vector2.right;
        public float LastAttackRange { get; private set; }
        public event Action AttackPerformed;
        internal event Action<Vector2> HitConfirmed;

        private void Awake()
        {
            _buffEffects = GetComponent<PlayerStageBuffEffects>();
            _movement = GetComponent<PlayerMovement>();
            _health = GetComponent<PlayerHealth>();
            _traits = GetComponent<PlayerTraits>();
            _party = GetComponent<PlayerPartyController>();
            _stats = GetComponent<PlayerStatCalculator>();
            // 컴포넌트 정지와 실제 교대를 구분하므로, 생성할 때 한 번만 구독합니다.
            if (_party != null) _party.Swapped += OnSwapped;
            if (_attackData == null || _targetLayers.value == 0)
            {
                Debug.LogError("RoadrunnerBasicAttack: 공격 데이터와 Enemy 대상 층을 연결해 주세요.", this);
                enabled = false;
            }
        }

        public override bool TryAttack(Vector2 direction)
        {
            if (!isActiveAndEnabled || _attackData == null || !_movement.isActiveAndEnabled ||
                _movement.IsPerformingAction || direction.sqrMagnitude < 0.000001f ||
                (_health != null && !_health.IsAlive)) return false;
            if (_party != null && (!_party.IsReady || _party.IsGameOver ||
                _party.CurrentSlot == null || _party.CurrentSlot.Attack != this)) return false;

            LastAttackIsFinisher = NextAttackIsFinisher;
            LastAttackNumber = LastAttackIsFinisher
                ? Mathf.Max(1, _attackData.NormalSwingsBeforeFinisher) + 1 : _normalSwings + 1;
            // 최종타의 증가분을 분리합니다. 버프 같은 다른 피해 증가분과는 곱하지 않고 더합니다.
            float increase = LastAttackIsFinisher ? Mathf.Max(0f, _attackData.FinisherMultiplier - 1f) : 0f;
            LastAttackDamage = _stats.CalculateBasicDamage(_attackData.Damage, 1f + increase);
            LastAttackPosition = _movement.AttackOrigin;
            LastAttackDirection = direction.normalized;
            LastAttackRange = Mathf.Max(0.01f, _attackData.Range);
            // 피해 처리 중 교대가 일어나면 이전 공격의 결과로 새 타수를 쌓지 않습니다.
            int comboVersion = _comboVersion;
            bool hit = false;
            LastAttackHit = false;

            HitScan.Box(LastAttackPosition, LastAttackDirection, LastAttackRange,
                Mathf.Max(0.01f, _attackData.Width), _targetLayers, _targets);
            var info = new DamageInfo
            {
                Amount = LastAttackDamage,
                Element = _attackData.Element,
                AttackName = LastAttackIsFinisher ? _attackData.AttackName + " 최종타" : _attackData.AttackName,
                Source = gameObject,
                IsBasicAttack = true,
            };
            PlayerBasicAttackContext context = PlayerBasicAttackContext.Begin(_traits, _buffEffects, _attackData.Damage, 1f + increase);
            foreach (IDamageable target in _targets)
            {
                if (target is UnityEngine.Object targetObject && targetObject == null) continue;
                if (!target.IsAlive || target == (IDamageable)_health) continue;
                if (!PlayerBasicAttackContext.ApplyDamage(context, target, info)) continue;
                hit = true;
                HitConfirmed?.Invoke(target.Position);
            }
            LastAttackHit = hit;
            // 한 공격이 여러 적을 맞혀도 한 번만 누적합니다. 강화 공격은 적중해야 소모합니다.
            if (hit && comboVersion == _comboVersion)
                _normalSwings = LastAttackIsFinisher ? 0 : _normalSwings + 1;
            // 빗나가도 공격 표시와 공격 간격은 적용합니다. 상태 효과는 요청하지 않습니다.
            context?.FinishMelee(LastAttackPosition, LastAttackDirection, info.Amount);
            AttackPerformed?.Invoke();
            return true;
        }

        private void OnSwapped(int previous, int current, bool automatic)
        {
            // 실제 교대만 초기화합니다. 버튼 해제·대시·단순 재활성화는 타수를 지우지 않습니다.
            _comboVersion++;
            _normalSwings = 0;
        }

        private void OnDestroy()
        {
            if (_party != null) _party.Swapped -= OnSwapped;
        }
    }
}
