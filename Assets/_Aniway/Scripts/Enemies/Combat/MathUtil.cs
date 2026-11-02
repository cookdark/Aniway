using UnityEngine;

namespace AniWay
{
    /// <summary>작은 수학 도우미.</summary>
    public static class MathUtil
    {
        /// <summary>2D 벡터를 degrees만큼 반시계로 돌린다 (회전 행렬: x' = x cos − y sin, y' = x sin + y cos).</summary>
        public static Vector2 Rotate(Vector2 v, float degrees)
        {
            float r = degrees * Mathf.Deg2Rad;
            float c = Mathf.Cos(r), s = Mathf.Sin(r);
            return new Vector2(v.x * c - v.y * s, v.x * s + v.y * c);
        }

        /// <summary>벡터의 방향을 각도(도)로. 오른쪽이 0, 위가 90.</summary>
        public static float AngleOf(Vector2 v) => Mathf.Atan2(v.y, v.x) * Mathf.Rad2Deg;
    }
}
