using UnityEngine;

namespace AniWay
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(PlayerShield), typeof(PlayerFoodPouch), typeof(PlayerMovement))]
    public sealed class PlayerOverflowShieldFx : MonoBehaviour
    {
        private const int HoldFrame = 3;
        private const int LastFrame = 8;
        private const float AppearDuration = .18f;
        private const float FadeDuration = .24f;

        [SerializeField] private FxSlot _shieldFx = new FxSlot();

        private PlayerShield _shield;
        private PlayerFoodPouch _food;
        private PlayerMovement _movement;
        private PlayerHealth _health;
        private FrameFx _visual;
        private float _startAt, _holdAt, _fadeAt, _endAt;

        private void Awake()
        {
            _shield = GetComponent<PlayerShield>();
            _food = GetComponent<PlayerFoodPouch>();
            _movement = GetComponent<PlayerMovement>();
            _health = GetComponent<PlayerHealth>();
        }

        private void OnEnable()
        {
            _shield.Granted += OnGranted;
            OnGranted(_food);
        }

        private void OnDisable()
        {
            _shield.Granted -= OnGranted;
            StopVisual();
        }

        private void OnGranted(Object source)
        {
            if (source != _food || !_shield.TryGetExpiration(_food, out float expiresAt)) return;

            _startAt = Time.time;
            _endAt = expiresAt;
            float halfDuration = (_endAt - _startAt) * .5f;
            _holdAt = _startAt + Mathf.Min(AppearDuration, halfDuration);
            _fadeAt = _endAt - Mathf.Min(FadeDuration, halfDuration);

            if (_visual == null || !_visual.IsFollowing(transform))
                _visual = FrameFx.Spawn(_shieldFx, _movement.VisualAttackOrigin, follow: transform,
                    followOffset: _movement.AttackOffset, holdLastFrame: true);
            if (_visual != null) _visual.SetFixedFrame(0);
        }

        private void LateUpdate()
        {
            if (_visual == null) return;
            float now = Time.time;
            if (now >= _endAt || (_health != null && !_health.IsAlive))
            {
                StopVisual();
                return;
            }

            // 피해로 먼저 소진되면 사라지는 프레임을 바로 시작합니다.
            if (now < _fadeAt && !_shield.HasShieldFrom(_food))
            {
                _fadeAt = now;
                _endAt = Mathf.Min(_endAt, now + FadeDuration);
            }

            _visual.MoveFollowOffset(_movement.AttackOffset);
            int frame = HoldFrame;
            if (now >= _fadeAt)
            {
                float progress = Mathf.InverseLerp(_fadeAt, _endAt, now);
                frame = Mathf.Min(LastFrame, HoldFrame + 1 + Mathf.FloorToInt(progress * (LastFrame - HoldFrame)));
            }
            else if (now < _holdAt)
            {
                float progress = Mathf.InverseLerp(_startAt, _holdAt, now);
                frame = Mathf.Min(HoldFrame - 1, Mathf.FloorToInt(progress * HoldFrame));
            }
            _visual.SetFixedFrame(frame);
        }

        private void StopVisual()
        {
            if (_visual != null && _visual.IsFollowing(transform)) _visual.Stop();
            _visual = null;
        }
    }
}
