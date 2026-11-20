using UnityEngine;

namespace AniWay
{
    // 획득한 보호막마다 남은 양과 만료 시각을 따로 보관합니다.
    public sealed class PlayerShieldLayer
    {
        private readonly bool _decays;
        private float _amount;
        private float _measuredAt;

        public float ExpiresAt { get; }
        public Object Source { get; }

        public PlayerShieldLayer(int amount, float startsAt, float expiresAt, Object source, bool decays)
        {
            _amount = amount;
            _measuredAt = startsAt;
            ExpiresAt = expiresAt;
            Source = source;
            _decays = decays;
        }

        public int RemainingAt(float now) => Mathf.CeilToInt(AmountAt(now));

        public int Absorb(int damage, float now)
        {
            float remaining = AmountAt(now);
            int used = Mathf.Min(damage, Mathf.CeilToInt(remaining));
            _amount = Mathf.Max(0f, remaining - used);
            // 피해로 줄어든 양에서 다시 감소하되, 원래 만료 시각까지는 그대로입니다.
            _measuredAt = now;
            return used;
        }

        private float AmountAt(float now)
        {
            if (now >= ExpiresAt) return 0f;
            if (!_decays) return _amount;
            return _amount * Mathf.Clamp01((ExpiresAt - now) / (ExpiresAt - _measuredAt));
        }
    }
}
