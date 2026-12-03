using System;
using System.Collections.Generic;
using UnityEngine;

namespace AniWay
{
    [DisallowMultipleComponent]
    public sealed class PlayerShield : MonoBehaviour
    {
        private readonly List<PlayerShieldLayer> _layers = new List<PlayerShieldLayer>();
        public event Action Changed;
        public event Action<UnityEngine.Object> Granted;
        internal event Action TurtleShieldDamaged;
        public int Total
        {
            get
            {
                float now = Time.time;
                RemoveExpired(now);
                int total = 0;
                foreach (var layer in _layers) total += layer.RemainingAt(now);
                return total;
            }
        }
        internal bool HasShieldFrom(UnityEngine.Object source) => TryGetExpiration(source, out _);

        internal bool TryGetExpiration(UnityEngine.Object source, out float expiresAt)
        {
            float now = Time.time;
            RemoveExpired(now);
            expiresAt = now;
            foreach (var layer in _layers)
                if (ReferenceEquals(layer.Source, source)) expiresAt = Mathf.Max(expiresAt, layer.ExpiresAt);
            return expiresAt > now;
        }

        public void Grant(int amount, float duration, UnityEngine.Object source, bool decays = false)
        {
            if (!isActiveAndEnabled || amount <= 0 || duration <= 0f) return;
            float now = Time.time;
            RemoveExpired(now);
            _layers.Add(new PlayerShieldLayer(amount, now, now + duration, source, decays));
            Changed?.Invoke();
            Granted?.Invoke(source);
        }
        public int Absorb(int damage)
        {
            if (!isActiveAndEnabled || damage <= 0) return Mathf.Max(0, damage);
            float now = Time.time;
            RemoveExpired(now);
            // 끝나는 시간이 빠른 보호막부터 사용합니다. 다른 보호막의 시각은 바꾸지 않습니다.
            _layers.Sort((a, b) => a.ExpiresAt.CompareTo(b.ExpiresAt));
            int remaining = damage;
            int turtleAbsorbed = 0;
            foreach (var layer in _layers)
            {
                int used = layer.Absorb(remaining, now);
                remaining -= used;
                if (layer.Source is TurtleShieldSkill) turtleAbsorbed += used;
                if (remaining == 0) break;
            }
            _layers.RemoveAll(layer => layer.RemainingAt(now) <= 0);
            if (remaining != damage) Changed?.Invoke();
            if (turtleAbsorbed > 0) TurtleShieldDamaged?.Invoke();
            return remaining;
        }
        public void RemoveSource(UnityEngine.Object source)
        {
            if (_layers.RemoveAll(layer => ReferenceEquals(layer.Source, source)) > 0) Changed?.Invoke();
        }
        private void RemoveExpired(float now)
        {
            int count = _layers.RemoveAll(layer => layer.RemainingAt(now) <= 0 ||
                (!ReferenceEquals(layer.Source, null) && layer.Source == null));
            if (count > 0) Changed?.Invoke();
        }
        private void Update() => RemoveExpired(Time.time);
        private void OnDisable() { _layers.Clear(); Changed?.Invoke(); }
    }
}
