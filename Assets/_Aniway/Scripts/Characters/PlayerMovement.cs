using System;
using System.Collections.Generic;
using UnityEngine;

namespace AniWay
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Rigidbody2D), typeof(PlayerInputReader), typeof(PlayerStatCalculator))]
    public sealed class PlayerMovement : MonoBehaviour
    {
        [SerializeField] private PlayerMovementData _movementData;

        private Rigidbody2D _body;
        private Collider2D _bodyCollider;
        private LayerMask _enemyLayers;
        private LayerMask _originalExcludes;
        private bool _ignoringMotionLayers;
        private bool _crossingSwamp;
        private Vector2 _lastDryPosition;
        private ContactFilter2D _swampFilter;
        private ContactFilter2D _wallFilter;
        private readonly List<Collider2D> _swampOverlaps = new();
        private readonly List<RaycastHit2D> _wallHits = new();
        private const float ShoreClearance = 0.02f;
        private const float ShoreContactProbe = 0.1f;
        private const float ShoreProbeStep = 0.05f;
        private const float ShoreSearchPrecision = 0.001f;
        private PlayerInputReader _input;
        private PlayerStatCalculator _stats;
        private WindStepTrait _windStep;   // 대시 2연속 습성의 대시 뒤 잠깐 빨라짐
        private PlayerPartyController _party;
        private PlayerAttackController _attacks;
        private MonoBehaviour _motionOwner;
        private Vector2 _motionDirection;
        private float _motionSpeed;
        private float _remainingTime;
        private bool _motionInvulnerable;
        private Vector2 _stepOrigin;
        private Vector2 _stepDirection;
        private float _stepDistance;

        public PlayerBossEffects BossEffects { get; private set; }
        public Vector2 Position => _body != null ? _body.position : (Vector2)transform.position;
        // 동물마다 교대 시 적용되는 몸 판정의 중심을 공격에 사용합니다.
        public Vector2 AttackOffset => _bodyCollider != null ? transform.TransformVector(_bodyCollider.offset) : Vector2.zero;
        public Vector2 AttackOrigin => Position + AttackOffset;
        public Vector2 VisualAttackOrigin => (Vector2)transform.position + AttackOffset;
        public Vector2 Velocity => _body != null ? _body.linearVelocity : Vector2.zero;
        public bool IsPerformingAction => _motionOwner != null;
        public bool IsInvulnerable => IsPerformingAction && _motionInvulnerable;
        internal float RemainingMotionTime => Mathf.Max(0f, _remainingTime);
        public float RemainingMotionDistance => RemainingMotionTime * _motionSpeed;
        // 벽에 막힌 거리나 입력 없이 밀려난 거리는 이동 습성에 더하지 않습니다.
        public float PendingControlledDistance
        {
            get
            {
                if (_stepDistance <= 0f) return 0f;
                Vector2 traveled = Position - _stepOrigin;
                return Vector2.Dot(traveled, _stepDirection) > 0.00001f
                    ? Mathf.Min(traveled.magnitude, _stepDistance)
                    : 0f;
            }
        }
        public event Action<float> ControlledDistanceTraveled;
        public event Action<MonoBehaviour> MotionStarted;
        public event Action<MonoBehaviour> MotionEnded;
        public event Action<MonoBehaviour> MotionCompleted;

        private void Awake()
        {
            _body = GetComponent<Rigidbody2D>();
            _bodyCollider = GetComponent<Collider2D>();
            _enemyLayers = LayerMask.GetMask("Enemy");
            _swampFilter.SetLayerMask(SwampTerrain.Mask);
            _swampFilter.useTriggers = false;
            _wallFilter.SetLayerMask(LayerMask.GetMask("Wall"));
            _wallFilter.useTriggers = false;
            _input = GetComponent<PlayerInputReader>();
            _stats = GetComponent<PlayerStatCalculator>();
            _windStep = GetComponent<WindStepTrait>();
            _party = GetComponent<PlayerPartyController>();
            _attacks = GetComponent<PlayerAttackController>();
            BossEffects = GetComponent<PlayerBossEffects>();
            if (_movementData == null)
            {
                Debug.LogError("PlayerMovement: 이동 데이터 에셋을 연결해 주세요.", this);
                enabled = false;
            }
        }

        public bool IsMotionOwnedBy(MonoBehaviour owner)
        {
            return owner != null && _motionOwner == owner;
        }

        // 대시와 이후의 이동 스킬이 같은 몸체를 동시에 움직이지 않게 합니다.
        // swampReach: 물을 건널지 정할 때 쓰는 거리(0이면 distance). 습성으로 짧아진 대시도 기본 대시로 건너지는 물은 건너편까지 갑니다.
        public bool TryStartMotion(MonoBehaviour owner, Vector2 direction, float distance,
            float duration, bool invulnerable, bool passThroughEnemies = false, bool passThroughSwamp = false, float swampReach = 0f)
        {
            if (!isActiveAndEnabled || !_input.isActiveAndEnabled || _input.GameplayBlocked || IsPerformingAction ||
                (BossEffects != null && BossEffects.BlocksMovement) ||
                owner == null || !owner.isActiveAndEnabled || direction.sqrMagnitude < 0.000001f ||
                distance <= 0f || duration <= 0f)
            {
                return false;
            }

            _motionOwner = owner;
            _motionDirection = direction.normalized;
            _motionSpeed = distance / duration;
            _remainingTime = duration;
            _motionInvulnerable = invulnerable;
            int excluded = passThroughEnemies ? _enemyLayers.value : 0;
            if (passThroughSwamp && _bodyCollider != null && SwampTerrain.Mask != 0)
            {
                _remainingTime = ResolveSwampDistance(distance, Mathf.Max(distance, swampReach), out _lastDryPosition) / _motionSpeed;
                excluded |= SwampTerrain.Mask;
                _crossingSwamp = true;
            }
            if (_bodyCollider != null && excluded != 0)
            {
                _originalExcludes = _bodyCollider.excludeLayers;
                _bodyCollider.excludeLayers = _originalExcludes.value | excluded;
                _ignoringMotionLayers = true;
            }
            _body.linearVelocity = Vector2.zero;
            MotionStarted?.Invoke(owner);
            return true;
        }

        private bool OverlapsSwamp(Vector2 position) =>
            _bodyCollider.Overlap(position, _body.rotation, _swampFilter, _swampOverlaps) > 0;

        // reach: 건널지 정하는 거리. requested(실제 대시 거리)보다 길면, 목표점이 물 위일 때 reach 대시로 건너지는 물인지 보고 건너편 물가에 내려 줍니다.
        private float ResolveSwampDistance(float requested, float reach, out Vector2 lastDryPosition)
        {
            Vector2 start = Position;
            lastDryPosition = start;
            float nearLimit = 0f;
            // 걸어서 물가에 붙으면 물리 판정상 몸체가 물에 조금 겹칠 수 있습니다.
            // 이때만 출발점 바로 뒤의 땅을 찾아 중간점 계산과 이동 취소에 씁니다.
            if (OverlapsSwamp(start) && TryFindDryDistance(start, 0f, -ShoreContactProbe, out float dryOffset))
            {
                nearLimit = dryOffset;
                lastDryPosition = start + _motionDirection * dryOffset;
            }

            if (!OverlapsSwamp(start + _motionDirection * requested)) return requested;
            if (!TryFindDryDistance(start, requested, nearLimit, out float nearShore)) return 0f;

            // 가까운 물가부터 목표점까지 들어간 거리만큼 더 찾습니다.
            // 그 안에서 반대 물가가 나오면 목표점은 웅덩이 중간 이상입니다.
            // 목표점은 reach 기준: reach 대시가 건너편 땅에 닿거나(reach ≥ 건너편) 웅덩이 절반을 넘으면 건넙니다.
            float farLimit = reach + (reach - nearShore) + ShoreSearchPrecision;
            if (TryFindDryDistance(start, requested, farLimit, out float farShore))
            {
                float landing = farShore + ShoreClearance;
                if (!OverlapsSwamp(start + _motionDirection * landing) &&
                    _bodyCollider.Cast(_motionDirection, _wallFilter, _wallHits, landing) == 0)
                    return landing;
            }

            float stop = Mathf.Max(0f, nearShore - ShoreClearance);
            return OverlapsSwamp(start + _motionDirection * stop) ? Mathf.Max(0f, nearShore) : stop;
        }

        private bool TryFindDryDistance(Vector2 start, float wetDistance, float limit, out float dryDistance)
        {
            int probes = Mathf.Max(1, Mathf.CeilToInt(Mathf.Abs(limit - wetDistance) / ShoreProbeStep));
            float lastWet = wetDistance;
            for (int i = 1; i <= probes; i++)
            {
                float probe = Mathf.Lerp(wetDistance, limit, i / (float)probes);
                if (OverlapsSwamp(start + _motionDirection * probe))
                {
                    lastWet = probe;
                    continue;
                }

                // 마지막으로 물에 겹친 지점과 땅 사이를 좁혀 몸체가 들어갈 물가를 찾습니다.
                dryDistance = probe;
                while (Mathf.Abs(dryDistance - lastWet) > ShoreSearchPrecision)
                {
                    float middle = (dryDistance + lastWet) * 0.5f;
                    if (OverlapsSwamp(start + _motionDirection * middle)) lastWet = middle;
                    else dryDistance = middle;
                }
                return true;
            }
            dryDistance = 0f;
            return false;
        }

        // 준비 중에도 같은 이동 소유자를 사용해 몸체를 제자리에 고정합니다.
        public bool TryStartStationaryAction(MonoBehaviour owner, float duration)
        {
            if (!isActiveAndEnabled || !_input.isActiveAndEnabled || _input.GameplayBlocked || IsPerformingAction ||
                owner == null || !owner.isActiveAndEnabled || duration <= 0f) return false;
            _motionOwner = owner; _motionDirection = Vector2.zero; _motionSpeed = 0f;
            _remainingTime = duration; _motionInvulnerable = false; _body.linearVelocity = Vector2.zero;
            MotionStarted?.Invoke(owner); return true;
        }

        // 벽 앞에서 끝내야 할 때도 속도는 이 컴포넌트 한 곳에서 적용합니다.
        public void LimitRemainingDistance(MonoBehaviour owner, float distance)
        {
            if (IsMotionOwnedBy(owner) && _motionSpeed > 0f)
                _remainingTime = Mathf.Min(_remainingTime, Mathf.Max(0f, distance) / _motionSpeed);
        }

        public void CancelMotion(MonoBehaviour owner)
        {
            if (IsMotionOwnedBy(owner)) EndMotion(false);
        }

        public void CancelCurrentMotion()
        {
            SampleControlledMovement();
            if (IsPerformingAction) EndMotion(false);
            else if (_body != null) _body.linearVelocity = Vector2.zero;
        }

        private void FixedUpdate()
        {
            SampleControlledMovement();
            if (IsPerformingAction)
            {
                if (_crossingSwamp && !OverlapsSwamp(Position)) _lastDryPosition = Position;
                if (!_motionOwner.isActiveAndEnabled || !_input.isActiveAndEnabled)
                {
                    EndMotion(false);
                }
                else if (_remainingTime <= 0.000001f)
                {
                    bool stationary = _motionSpeed <= 0f;
                    EndMotion(true);
                    if (stationary) return;
                }
                else
                {
                    // 마지막 물리 갱신이 짧아도 지정한 거리보다 멀리 가지 않게 합니다.
                    float step = Mathf.Min(Time.fixedDeltaTime, _remainingTime);
                    ApplyControlledVelocity(_motionDirection * _motionSpeed * (step / Time.fixedDeltaTime));
                    _remainingTime -= step;
                    return;
                }
            }

            Vector2 direction = _input.isActiveAndEnabled && !_input.GameplayBlocked ? _input.MoveInput : Vector2.zero;
            // 공통 몸체는 현재 조작 중인 동물의 기본 속도를 읽습니다.
            PlayerAnimalState animal = _party != null ? _party.CurrentState : null;
            float animalSpeed = animal != null ? animal.Data.MoveSpeed : 0f;
            float baseSpeed = animalSpeed > 0f ? animalSpeed : _movementData.MoveSpeed;
            float statusSpeed = BossEffects != null ? BossEffects.MoveMultiplier : 1f;
            // 기본 공격 감속은 걷기에만 곱합니다. 강제 이동은 위에서 처리합니다.
            float attackSpeed = _attacks != null && _attacks.IsHoldingBasicAttack
                ? Mathf.Clamp01(_movementData.BasicAttackMoveMultiplier) : 1f;
            float dashBoost = _windStep != null ? _windStep.MoveSpeedMultiplier : 1f;
            ApplyControlledVelocity(direction * (_stats.CalculateMoveSpeed(baseSpeed) * statusSpeed * attackSpeed * dashBoost));
        }

        private void ApplyControlledVelocity(Vector2 velocity)
        {
            _stepOrigin = Position;
            _stepDirection = velocity.normalized;
            _stepDistance = velocity.magnitude * Time.fixedDeltaTime;
            _body.linearVelocity = velocity;
        }

        internal void SampleControlledMovement()
        {
            float distance = PendingControlledDistance;
            _stepDistance = 0f;
            if (distance > 0f) ControlledDistanceTraveled?.Invoke(distance);
        }

        private void EndMotion(bool completed)
        {
            MonoBehaviour owner = _motionOwner;
            _motionOwner = null;
            _remainingTime = 0f;
            _motionInvulnerable = false;
            if (_ignoringMotionLayers)
            {
                if (_bodyCollider != null) _bodyCollider.excludeLayers = _originalExcludes;
                _ignoringMotionLayers = false;
            }
            if (_crossingSwamp)
            {
                // 교대 등으로 도중에 끊기거나 벽에 막혔다면 마지막으로 밟은 땅으로 돌아갑니다.
                if (_bodyCollider != null && OverlapsSwamp(Position))
                {
                    _body.position = _lastDryPosition;
                    transform.position = _lastDryPosition;
                }
                _crossingSwamp = false;
            }
            if (_body != null) _body.linearVelocity = Vector2.zero;
            if (owner != null)
            {
                // 정상 종료만 착지 효과를 만들고, 취소 시에는 정리 알림만 보냅니다.
                if (completed) MotionCompleted?.Invoke(owner);
                MotionEnded?.Invoke(owner);
            }
        }

        private void OnDisable()
        {
            _stepDistance = 0f;
            EndMotion(false);
        }
    }
}
