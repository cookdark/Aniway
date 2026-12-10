using System;
using System.Collections.Generic;
using UnityEngine;

namespace AniWay
{
    [DisallowMultipleComponent, RequireComponent(typeof(PlayerHealth))]
    public sealed class TurtleShieldBurst : MonoBehaviour
    {
        private readonly List<TurtleShieldBurstCast> _pending = new List<TurtleShieldBurstCast>();
        private readonly List<IDamageable> _targets = new List<IDamageable>();
        private PlayerHealth _health;
        private PlayerMovement _movement;
        public int PendingCount => _pending.Count;
        public float Remaining => _pending.Count > 0 ? Mathf.Max(0f, _pending[0].BurstAt - Time.time) : 0f;
        public Vector2 LastCenter { get; private set; }
        public float LastRadius { get; private set; }
        public float LastPreviewDuration { get; private set; }
        internal Element LastCastElement { get; private set; }
        public event Action BurstPerformed;

        private void Awake()
        {
            _health = GetComponent<PlayerHealth>();
            _movement = GetComponent<PlayerMovement>();
        }

        public bool Schedule(TurtleShieldData data, LayerMask targets, PlayerSkillHitContext hitContext = null)
        {
            if (!isActiveAndEnabled || data == null || targets.value == 0 || !_health.IsAlive) return false;
            _pending.Add(new TurtleShieldBurstCast
            {
                BurstAt = Time.time + data.Duration,
                Radius = Mathf.Max(0f, data.BurstRadius),
                PreviewDuration = Mathf.Max(0f, data.PreviewDuration),
                TargetLayers = targets,
                CastElement = hitContext != null ? hitContext.CastElement : Element.None,
                HitContext = hitContext,
            });
            return true;
        }

        private void Update()
        {
            if (!_health.IsAlive) { _pending.Clear(); return; }
            for (int i = _pending.Count - 1; i >= 0; i--)
            {
                TurtleShieldBurstCast cast = _pending[i];
                if (Time.time < cast.BurstAt) continue;
                _pending.RemoveAt(i);
                Burst(cast);
            }
        }

        // 자기보호 폭발은 젖음을 기본으로 주고, 포식으로 사용하면 시전 동물의 속성도 더합니다.
        private void Burst(TurtleShieldBurstCast cast)
        {
            LastCenter = _movement != null ? _movement.AttackOrigin : (Vector2)transform.position;
            LastRadius = cast.Radius;
            LastCastElement = cast.CastElement;
            LastPreviewDuration = cast.PreviewDuration;
            HitScan.Circle(LastCenter, cast.Radius, cast.TargetLayers, _targets);
            foreach (IDamageable target in _targets)
            {
                if (target is not Component component || component == null || !target.IsAlive) continue;
                // 포식 속성이 물이면 같은 젖음을 두 번 요청하지 않습니다.
                if (cast.CastElement != Element.Water)
                    cast.HitContext?.Apply(target, LastCenter, PlayerSkillHitContext.IsTelegraphing(target));
                component.GetComponentInParent<IStatusReceiver>()?.ApplyStatus(new StatusRequest
                {
                    Effect = StatusEffect.Wet,
                    Source = gameObject,
                });
            }
            BurstPerformed?.Invoke();
        }

        // 동물 교대는 이 컴포넌트를 끄지 않으므로 이미 예약된 폭발은 유지됩니다.
        private void OnDisable() => _pending.Clear();
    }
}
