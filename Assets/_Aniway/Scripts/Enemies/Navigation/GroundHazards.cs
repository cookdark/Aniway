using System.Collections.Generic;
using UnityEngine;

namespace AniWay
{
    /// <summary>바닥 위험(장판) 목록: 끼임 구조가 적을 옮길 때 이 원들 위는 피한다. 장판이 깔릴 때 넣고, 사라질 때 뺀다.</summary>
    public static class GroundHazards
    {
        static readonly List<(Transform at, float radius)> All = new List<(Transform, float)>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => All.Clear();

        public static void Add(Transform at, float radius) => All.Add((at, radius));
        public static void Remove(Transform at) => All.RemoveAll(h => h.at == at);

        /// <summary>point가 어느 장판의 원(+ margin) 안인가. 지워진 장판은 건너뛴다.</summary>
        public static bool Covers(Vector2 point, float margin)
        {
            foreach ((Transform at, float radius) in All)
                if (at != null && Vector2.Distance(point, at.position) <= radius + margin) return true;
            return false;
        }
    }
}
