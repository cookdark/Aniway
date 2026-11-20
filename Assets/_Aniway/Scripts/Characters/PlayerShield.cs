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
        internal event Action TurtleShieldDamaged, TurtleShieldBlockedHit;
        public int Total
        {
            get { RemoveExpired(); int total = 0; foreach (var layer in _layers) total += layer.Amount; return total; }
        }
        internal bool HasShieldFrom(UnityEngine.Object source)
        {
            RemoveExpired();
            foreach (var layer in _layers)
                if (ReferenceEquals(layer.Source, source)) return true;
            return false;
        }

        public void Grant(int amount, float duration, UnityEngine.Object source)
        {
            if (!isActiveAndEnabled || amount <= 0 || duration <= 0f) return;
            RemoveExpired();
            _layers.Add(new PlayerShieldLayer { Amount = amount, ExpiresAt = Time.time + duration, Source = source });
            Changed?.Invoke();
            Granted?.Invoke(source);
        }
        public int Absorb(int damage, bool directHit = false)
        {
            if (!isActiveAndEnabled || damage <= 0) return Mathf.Max(0, damage);
            RemoveExpired();
            // 끝나는 시간이 빠른 보호막부터 사용합니다. 다른 보호막의 시각은 바꾸지 않습니다.
            _layers.Sort((a, b) => a.ExpiresAt.CompareTo(b.ExpiresAt));
            int remaining = damage;
            int turtleAbsorbed = 0;
            foreach (var layer in _layers)
            {
                int used = Mathf.Min(layer.Amount, remaining); layer.Amount -= used; remaining -= used;
                if (layer.Source is TurtleShieldSkill) turtleAbsorbed += used;
                if (remaining == 0) break;
            }
            _layers.RemoveAll(layer => layer.Amount <= 0);
            if (remaining != damage) Changed?.Invoke();
            if (turtleAbsorbed > 0) TurtleShieldDamaged?.Invoke();
            if (directHit && turtleAbsorbed == damage) TurtleShieldBlockedHit?.Invoke();
            return remaining;
        }
        public void RemoveSource(UnityEngine.Object source)
        {
            if (_layers.RemoveAll(layer => ReferenceEquals(layer.Source, source)) > 0) Changed?.Invoke();
        }
        private void RemoveExpired()
        {
            int count = _layers.RemoveAll(layer => layer.Amount <= 0 || Time.time >= layer.ExpiresAt ||
                (!ReferenceEquals(layer.Source, null) && layer.Source == null));
            if (count > 0) Changed?.Invoke();
        }
        private void Update() => RemoveExpired();
        private void OnDisable() { _layers.Clear(); Changed?.Invoke(); }
    }
}
