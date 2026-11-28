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

        // 원래 효과인 젖음을 붙이고, 포식으로 다른 동물이 썼으면 맞은 적마다 그 동물의 속성도 한 번 붙입니다(여우불 도약과 같은 규칙).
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
                bool preparing = PlayerSkillHitContext.IsTelegraphing(target);   // 효과로 예고가 끊겨도 맞기 직전 상태를 씁니다
                // 물 속성 동물이 쓰면 젖음은 아래 속성 효과로 한 번만 붙입니다.
                if (cast.CastElement != Element.Water)
                    component.GetComponentInParent<IStatusReceiver>()?.ApplyStatus(new StatusRequest
                    {
                        Effect = StatusEffect.Wet,
                        Source = gameObject,
                    });
                cast.HitContext?.Apply(target, LastCenter, preparing);
            }
            BurstPerformed?.Invoke();
        }

        // 동물 교대는 이 컴포넌트를 끄지 않으므로 이미 예약된 젖음은 유지됩니다.
        private void OnDisable() => _pending.Clear();
    }
}
