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
        private PlayerTraits _traits;
        private EnemyHealth _target;
        private PurificationFx _visual;
        private float _startedAt;
        private bool _needsRelease;

        public bool IsChanneling { get; private set; }
        public EnemyHealth Target => _target;
        public float Progress => IsChanneling ? Mathf.Clamp01((Time.time - _startedAt) * SpeedMultiplier / _data.Duration) : 0f;
        internal float SpeedMultiplier => _traits != null ? _traits.PurificationSpeedMultiplier : 1f;

        private void Awake()
        {
            _input = GetComponent<PlayerInputReader>();
            _movement = GetComponent<PlayerMovement>();
            _health = GetComponent<PlayerHealth>();
            _party = GetComponent<PlayerPartyController>();
            _skills = GetComponent<PlayerSkillController>();
            _traits = GetComponent<PlayerTraits>();
        }

        private void OnEnable()
        {
            _health.HitAccepted += StopChannel;
            _party.Swapped += OnSwapped;
            if (_skills != null) _skills.SkillUsed += OnSkillUsed;
        }

        private void OnDisable()
        {
            _health.HitAccepted -= StopChannel;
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
            else _visual.AlignToFeet();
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
            _target = nearest;
            _startedAt = Time.time;
            _needsRelease = true;
            IsChanneling = true;
            _visual.Begin(nearest, PurificationFx.BodyOf(nearest));
        }

        private float DistanceSquared(EnemyHealth enemy)
        {
            Vector2 feet = _movement.Position;
            return (enemy.ClosestBodyPoint(feet) - feet).sqrMagnitude;
        }

        private void Complete()
        {
            EnemyHealth target = _target;
            StopChannel();
            // 적 코드가 이미 처리된 대상을 거절합니다. 보상은 성공한 경우에만 지급합니다.
            if (!target.Purify()) return;
            PurificationFx.Finish(target, PurificationFx.BodyOf(target));
            var buffs = GetComponent<PlayerBuffs>();
            var reward = buffs != null ? buffs.Find(BuffStat.PurificationReward) : null;
            _party.HealSurvivingAnimals(_data.PartyHealing + (reward != null ? reward.BonusDamage : 0));
            GetComponent<PlayerStageBuffEffects>()?.ChargePurificationCounter();
        }

        private void StopChannel()
        {
            _visual.Stop();
            if (_target != null) _target.EndPurification(this);
            _target = null;
            IsChanneling = false;
        }

        // 준비나 이동이 없는 스킬도 실제로 사용하면 정화를 끊습니다.
        private void OnSkillUsed(PlayerSkillBehaviour skill) => StopChannel();
        private void OnSwapped(int previous, int current, bool automatic) => StopChannel();
    }
}
