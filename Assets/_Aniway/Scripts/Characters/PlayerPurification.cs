using UnityEngine;

namespace AniWay
{
    [DefaultExecutionOrder(125)]
    [DisallowMultipleComponent]
    [RequireComponent(typeof(PlayerPartyController), typeof(PlayerHealth))]
    public sealed class PlayerPurification : MonoBehaviour
    {
        [SerializeField] private PlayerPurificationData _data;
        private PlayerInputReader _input;
        private PlayerMovement _movement;
        private PlayerHealth _health;
        private PlayerPartyController _party;
        private PlayerSkillController _skills;
        private TurtleShellTrait _shell;
        private PlayerShield _shield;
        private int _directHits, _turtleBlocks;
        private EnemyHealth _target;
        private float _startedAt;
        private bool _needsRelease;

        public bool IsChanneling { get; private set; }
        public EnemyHealth Target => _target;
        public float Progress => IsChanneling ? Mathf.Clamp01((Time.time - _startedAt) / _data.Duration) : 0f;

        private void Awake()
        {
            _input = GetComponent<PlayerInputReader>();
            _movement = GetComponent<PlayerMovement>();
            _health = GetComponent<PlayerHealth>();
            _party = GetComponent<PlayerPartyController>();
            _skills = GetComponent<PlayerSkillController>();
            _shell = GetComponent<TurtleShellTrait>();
            _shield = GetComponent<PlayerShield>();
        }

        private void OnEnable()
        {
            _health.HpDamaged += OnHpDamaged;
            _health.HitAccepted += OnHit;
            if (_shield != null) _shield.TurtleShieldBlockedHit += OnTurtleBlock;
            _party.Swapped += OnSwapped;
            if (_skills != null) _skills.SkillUsed += OnSkillUsed;
        }

        private void OnDisable()
        {
            _health.HpDamaged -= OnHpDamaged;
            _health.HitAccepted -= OnHit;
            if (_shield != null) _shield.TurtleShieldBlockedHit -= OnTurtleBlock;
            _party.Swapped -= OnSwapped;
            if (_skills != null) _skills.SkillUsed -= OnSkillUsed;
            StopChannel();
            _needsRelease = false;
        }

        private void LateUpdate()
        {
            if (!_input.PurifyHeld)
            {
                StopChannel();
                _needsRelease = false;
                return;
            }

            if (!CanChannel())
            {
                StopChannel();
                return;
            }

            if (!IsChanneling)
            {
                if (!_needsRelease) FindAndStart();
                return;
            }

            if (_target == null || !_target.CanBePurified || DistanceSquared(_target) > _data.Radius * _data.Radius)
            {
                StopChannel();
                return;
            }

            if (Progress >= 1f) Complete();
        }

        private bool CanChannel()
        {
            return _data != null && _health.IsAlive && _input.isActiveAndEnabled &&
                _movement.isActiveAndEnabled && !_party.SwappedThisFrame && !_input.AttackHeld &&
                _input.MoveInput == Vector2.zero && !_movement.IsPerformingAction &&
                (_skills == null || !_skills.IsBusy);
        }

        private void FindAndStart()
        {
            EnemyHealth nearest = null;
            float best = _data.Radius * _data.Radius;
            // 몸 중심 대신 실제 콜라이더에서 발밑에 가장 가까운 점을 비교합니다.
            foreach (EnemyBrain enemy in EnemyBrain.All)
            {
                if (enemy == null || enemy.IsBoss) continue;
                var health = enemy.GetComponent<EnemyHealth>();
                if (health == null || !health.CanBePurified) continue;
                float distance = DistanceSquared(health);
                if (distance > best || (nearest != null && distance == best)) continue;
                nearest = health;
                best = distance;
            }

            if (nearest == null || !nearest.TryBeginPurification(this, _data.TargetSpeedMultiplier)) return;
            if (_shell != null) _shell.ResetIdle();
            _target = nearest;
            _startedAt = Time.time;
            _needsRelease = true;
            _directHits = _turtleBlocks = 0;
            IsChanneling = true;
        }

        private float DistanceSquared(EnemyHealth enemy)
        {
            Vector2 feet = _movement.Position;
            return (enemy.ClosestBodyPoint(feet) - feet).sqrMagnitude;
        }

        private void Complete()
        {
            EnemyHealth target = _target;
            bool protectedChannel = _directHits > 0 && _directHits == _turtleBlocks;
            StopChannel();
            // 적 코드가 이미 처리된 대상을 거절합니다. 보상은 성공한 경우에만 지급합니다.
            if (!target.Purify()) return;
            if (protectedChannel) AchievementRun.Record(gameObject, AchievementId.TurtleShield);
            var buffs = GetComponent<PlayerBuffs>();
            var reward = buffs != null ? buffs.Find(BuffStat.PurificationReward) : null;
            _party.HealSurvivingAnimals(_data.PartyHealing + (reward != null ? reward.BonusDamage : 0));
            GetComponent<PlayerStageBuffEffects>()?.ChargePurificationCounter();
        }

        private void StopChannel()
        {
            if (_target != null) _target.EndPurification(this);
            _target = null;
            IsChanneling = false;
        }

        // 준비나 이동이 없는 스킬도 실제로 사용하면 정화를 끊습니다.
        private void OnSkillUsed(PlayerSkillBehaviour skill) => StopChannel();
        private void OnHit() { if (IsChanneling) _directHits++; }
        private void OnTurtleBlock() { if (IsChanneling) _turtleBlocks++; }
        private void OnHpDamaged(int lost) => StopChannel();
        private void OnSwapped(int previous, int current, bool automatic) => StopChannel();
    }
}
