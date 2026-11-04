using System;
using UnityEngine;

namespace AniWay
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Rigidbody2D), typeof(PlayerInputReader), typeof(PlayerStatCalculator))]
    public sealed class PlayerMovement : MonoBehaviour
    {
        [SerializeField] private PlayerMovementData _movementData;

        private Rigidbody2D _body;
        private PlayerInputReader _input;
        private PlayerStatCalculator _stats;
        private MonoBehaviour _motionOwner;
        private Vector2 _motionDirection;
        private float _motionSpeed;
        private float _remainingTime;
        private bool _motionInvulnerable;
        private Vector2 _stepOrigin;
        private Vector2 _stepDirection;
        private float _stepDistance;

        public Vector2 Position => _body != null ? _body.position : (Vector2)transform.position;
        public bool IsPerformingAction => _motionOwner != null;
        public bool IsInvulnerable => IsPerformingAction && _motionInvulnerable;
        public float RemainingMotionDistance => Mathf.Max(0f, _remainingTime) * _motionSpeed;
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
            _input = GetComponent<PlayerInputReader>();
            _stats = GetComponent<PlayerStatCalculator>();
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
        public bool TryStartMotion(MonoBehaviour owner, Vector2 direction, float distance,
            float duration, bool invulnerable)
        {
            if (!isActiveAndEnabled || !_input.isActiveAndEnabled || IsPerformingAction ||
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
            _body.linearVelocity = Vector2.zero;
            MotionStarted?.Invoke(owner);
            return true;
        }

        // 준비 중에도 같은 이동 소유자를 사용해 몸체를 제자리에 고정합니다.
        public bool TryStartStationaryAction(MonoBehaviour owner, float duration)
        {
            if (!isActiveAndEnabled || !_input.isActiveAndEnabled || IsPerformingAction ||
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

            Vector2 direction = _input.isActiveAndEnabled ? _input.MoveInput : Vector2.zero;
            ApplyControlledVelocity(direction * _stats.CalculateMoveSpeed(_movementData.MoveSpeed));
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
