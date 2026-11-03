using System;
using UnityEngine;

namespace AniWay
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(PlayerTraits), typeof(FoxFirePool))]
    public sealed class FoxFireTrait : MonoBehaviour
    {
        private PlayerTraits _traits;
        private FoxFirePool _pool;
        private float _elapsed;
        public bool IsReady => _traits != null && _traits.Data != null && _elapsed >= _traits.Data.FoxChargeInterval;
        public float Remaining => _traits != null && _traits.Data != null ? Mathf.Max(0f, _traits.Data.FoxChargeInterval - _elapsed) : 0f;
        public event Action Fired;
        private void Awake() { _traits = GetComponent<PlayerTraits>(); _pool = GetComponent<FoxFirePool>(); }
        private void Update()
        {
            // 교대 등으로 습성이 비활성이면 멈추고, 진행 시간과 준비 상태는 그대로 둡니다.
            if (_traits.HasTrait(PlayerTraitKind.FoxFire)) AdvanceCharge(Time.deltaTime);
        }
        public void AdvanceCharge(float seconds)
        {
            if (_traits.Data != null) _elapsed = Mathf.Min(_traits.Data.FoxChargeInterval, _elapsed + Mathf.Max(0f, seconds));
        }
        public void ResetCharge() => _elapsed = 0f;
        public bool TryProc(IDamageable target)
        {
            if (!IsReady || !_pool.IsReady) return false;
            if (!_pool.Fire(target, _traits.Data)) return false;
            _elapsed = 0f; Fired?.Invoke(); return true;
        }
    }
}
