using UnityEngine;

namespace AniWay
{
    // 보호막을 얻은 횟수마다 따로 만들어, 남은 양과 끝나는 시각을 보관합니다.
    public sealed class PlayerShieldLayer
    {
        public int Amount;
        public float ExpiresAt;
        public Object Source;
    }
}
