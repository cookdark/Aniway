using UnityEngine;

namespace AniWay
{
    /// <summary>끼임 감지: 벽을 미는 동안 정한 시간에 거의 못 움직였는지 본다. 판단만 하고 움직이지는 않는다.</summary>
    public class EnemyStuckWatch
    {
        float _since = -1f;
        Vector2 _from;

        /// <param name="pressingWall">걷는 중이고 벽에 닿아 있는가. 아니면 재던 시간을 버린다</param>
        /// <returns>끼임으로 판단한 순간 true. 그 뒤로는 시간을 다시 잰다</returns>
        public bool Update(Vector2 position, bool pressingWall, float now, float seconds, float minMove)
        {
            if (!pressingWall)
            {
                _since = -1f;
                return false;
            }
            if (_since < 0f || Vector2.Distance(position, _from) >= minMove)
            {
                _since = now;
                _from = position;
                return false;
            }
            if (now - _since < seconds) return false;
            _since = now;
            return true;
        }
    }
}
