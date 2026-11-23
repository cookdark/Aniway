using System;
using UnityEngine;
namespace AniWay
{
    [DefaultExecutionOrder(-10), DisallowMultipleComponent]
    [RequireComponent(typeof(PlayerMovement), typeof(RhinoChargeHits), typeof(PlayerActionProtection))]
    public sealed class RhinoChargeSkill : PlayerSkillBehaviour
    {
        [SerializeField] private RhinoChargeData _data;
        [SerializeField] private LayerMask _wallLayers;
        private PlayerMovement _movement;
        private PlayerInputReader _input;
        private PlayerAim _aim;
        private PlayerHealth _health;
        private PlayerSkillController _controller;
        private Collider2D _collider;
        private PlayerActionProtection _protection;
        private RhinoChargeHits _hits;
        private readonly RaycastHit2D[] _walls = new RaycastHit2D[8];
        private bool _preparing, _charging, _ready, _wallPending, _changedCollision;
        private Vector2 _direction, _previous;
        private LayerMask _originalExcludes;
        private float _distance, _speed, _damageMultiplier;
        public RhinoChargeData Data => _data;
        public override string SkillId => "RhinoEarthCharge";
        public override float SatietyCost => _data != null ? _data.SatietyCost : 0f;
        public override float Cooldown => _data != null ? _data.Cooldown : 0f;
        public override bool IsBusy => _preparing || _charging;
        public override bool AllowsDashCancel => true;
        public bool IsPreparing => _preparing;
        public bool IsCharging => _charging;
        public Vector2 ChargeDirection => _direction;
        public Vector2 LastSlamPosition { get; private set; }
        public float LastSlamRadius { get; private set; }
        public bool LastSlamHitWall { get; private set; }
        public event Action Slammed;
        private Vector2 BodyCenter => _movement.Position + (Vector2)_collider.transform.TransformVector(_collider.offset);
        private void Awake()
        {
            _movement = GetComponent<PlayerMovement>(); _input = GetComponent<PlayerInputReader>(); _aim = GetComponent<PlayerAim>();
            _health = GetComponent<PlayerHealth>(); _controller = GetComponent<PlayerSkillController>(); _collider = GetComponent<Collider2D>();
            _protection = GetComponent<PlayerActionProtection>(); _hits = GetComponent<RhinoChargeHits>();
        }
        private void OnEnable() { _movement.MotionCompleted += OnCompleted; _movement.MotionEnded += OnEnded; }
        private void OnDisable()
        {
            Stop();
            if (_movement != null) { _movement.MotionCompleted -= OnCompleted; _movement.MotionEnded -= OnEnded; }
        }
        public override bool CanUse(Vector2 targetPosition) => isActiveAndEnabled && _data != null && !IsBusy &&
            _health.IsAlive && _movement.isActiveAndEnabled && !_movement.IsPerformingAction &&
            _data.Distance > 0f && _data.Speed > 0f && _data.PreparationDuration > 0f && _wallLayers.value != 0 && _collider != null;
        public override bool TryUse(Vector2 targetPosition)
        {
            if (!CanUse(targetPosition)) return false;
            Vector2 offset = targetPosition - _movement.Position;
            _direction = offset.sqrMagnitude > 0.000001f ? offset.normalized : _aim.AimDirection;
            _distance = _data.Distance; _speed = _data.Speed; _damageMultiplier = _data.DamageTakenMultiplier;
            _hits.Begin(_data, HitContext); _preparing = true; _ready = false; _wallPending = false;
            if (_movement.TryStartStationaryAction(this, _data.PreparationDuration)) return true;
            _preparing = false; return false;
        }
        private void LateUpdate()
        {
            if (!IsBusy) return;
            if (!_input.isActiveAndEnabled || !_health.IsAlive || !_movement.isActiveAndEnabled ||
                (_controller != null && !_controller.isActiveAndEnabled)) { Stop(); return; }
            if (_ready) BeginCharge();
        }
        private void BeginCharge()
        {
            _ready = false; _preparing = false; _charging = true;
            _originalExcludes = _collider.excludeLayers;
            _collider.excludeLayers = _originalExcludes.value | _hits.TargetLayers.value;
            _changedCollision = true; _previous = BodyCenter;
            _protection.Begin(this, _damageMultiplier, true);
            if (!_movement.TryStartMotion(this, _direction, _distance, _distance / _speed, false)) Stop();
        }
        private void FixedUpdate()
        {
            if (!_charging) return;
            Vector2 current = BodyCenter;
            _hits.Sweep(_previous, current, _collider.bounds.size); _previous = current;
            if (_wallPending) { FinishWithSlam(true); return; }
            // 이동 전에 벽까지 거리를 구해 마지막 물리 이동만 짧게 합니다.
            var filter = new ContactFilter2D(); filter.SetLayerMask(_wallLayers); filter.useTriggers = false;
            float step = Mathf.Min(_speed * Time.fixedDeltaTime, _movement.RemainingMotionDistance);
            int count = _collider.Cast(_direction, filter, _walls, step + 0.01f);
            RaycastHit2D nearest = default;
            for (int i = 0; i < count; i++)
                if (!nearest || _walls[i].distance < nearest.distance) nearest = _walls[i];

            // 외곽 물가에 막혀도 웅덩이처럼 돌진 종료 시 기본 내려찍기를 합니다.
            if (!nearest || SwampDeepWaterBorder.IsShoreline(nearest.collider)) return;
            float distance = Mathf.Max(0f, nearest.distance - 0.01f);
            if (distance <= 0.00001f) { FinishWithSlam(true); return; }
            _movement.LimitRemainingDistance(this, distance); _wallPending = true;
        }
        private void OnCompleted(MonoBehaviour owner)
        {
            if (owner != this) return;
            if (_preparing) _ready = true;
            else if (_charging) FinishWithSlam(_wallPending);
        }
        private void OnEnded(MonoBehaviour owner)
        {
            if (owner == this && IsBusy && !_ready && !_movement.IsMotionOwnedBy(this)) Stop();
        }
        public override bool TryHandleReinput()
        {
            if (!IsBusy) return false;
            FinishWithSlam(false); return true;
        }
        public override void CancelForDash() => Stop();
        private void FinishWithSlam(bool wall)
        {
            if (!IsBusy) return;
            if (_charging) _hits.Sweep(_previous, BodyCenter, _collider.bounds.size);
            LastSlamPosition = _movement.Position; LastSlamHitWall = wall;
            Stop(); LastSlamRadius = _hits.Slam(LastSlamPosition, wall); Slammed?.Invoke();
        }
        private void Stop()
        {
            _preparing = false; _charging = false; _ready = false; _wallPending = false;
            if (_changedCollision && _collider != null) _collider.excludeLayers = _originalExcludes;
            _changedCollision = false;
            if (_protection != null) _protection.End(this);
            if (_movement != null) _movement.CancelMotion(this);
        }
    }
}
