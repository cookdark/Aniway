using System.Collections.Generic;
using UnityEngine;

namespace AniWay
{
    /// <summary>생성 지점 후보 중에서 적이 나올 자리를 고른다.
    /// 후보를 무작위로 섞어 앞에서부터 보면서, 플레이어와 다른 적에게서 충분히 떨어진 자리만 담는다.
    /// 모자라면 거리 조건을 버리고 플레이어에게서 먼 후보부터 채운다.</summary>
    public static class SpawnSpotPicker
    {
        /// <param name="occupied">이미 방에 있는 적의 자리</param>
        public static List<Vector2> Pick(Vector2[] candidates, Vector2 player, int count, List<Vector2> occupied,
            WaveRules rules, System.Random rng)
        {
            var shuffled = new List<Vector2>(candidates);
            WaveComposer.Shuffle(shuffled, rng);

            var picked = new List<Vector2>(count);
            foreach (Vector2 spot in shuffled)
            {
                if (picked.Count == count) break;
                if (Vector2.Distance(spot, player) < rules.MinPlayerDistance) continue;
                if (IsCrowded(spot, picked, rules.MinSpacing) || IsCrowded(spot, occupied, rules.MinSpacing)) continue;
                picked.Add(spot);
            }
            if (picked.Count < count) FillFarthestFirst(shuffled, player, count, picked);
            return picked;
        }

        static bool IsCrowded(Vector2 spot, List<Vector2> others, float spacing)
        {
            foreach (Vector2 other in others)
                if (Vector2.Distance(spot, other) < spacing) return true;
            return false;
        }

        static void FillFarthestFirst(List<Vector2> candidates, Vector2 player, int count, List<Vector2> picked)
        {
            candidates.Sort((a, b) => Vector2.Distance(b, player).CompareTo(Vector2.Distance(a, player)));
            foreach (Vector2 spot in candidates)
            {
                if (picked.Count == count) return;
                if (!picked.Contains(spot)) picked.Add(spot);
            }
        }
    }
}
