using System.Collections.Generic;
using UnityEngine;

namespace AniWay
{
    /// <summary>패턴 고르기: 비중을 더해 무작위로 뽑는 가중치 추첨.
    /// 같은 패턴을 두 번 연속 고르지 않는다. 고를 패턴이 없으면 연속 금지만 푼다(가스통처럼 늘 쓸 수 있는 패턴이 하나뿐일 때).</summary>
    public class BossPatternChooser
    {
        readonly System.Random _rng;
        BossPatternData _last;
        readonly Dictionary<BossPatternData, float> _lastUsedAt = new Dictionary<BossPatternData, float>();
        float _distance;   // 이번에 고를 때 플레이어까지 거리
        bool _hidden;      // 이번에 고를 때 보스 몸 폭의 직선이 막혀 있었나

        public void MarkUsed(BossPatternData pattern)
        {
            if (pattern.ReuseSeconds > 0f) _lastUsedAt[pattern] = Time.time;
        }

        /// <summary>시험 키로 고정한 패턴. 비어 있으면 평소처럼 뽑는다.</summary>
        public BossPatternData Forced;

        public BossPatternChooser(System.Random rng) => _rng = rng;

        /// <summary>고른 패턴. 없으면 null(조금 더 움직인 뒤 다시 고른다).</summary>
        public BossPatternData Pick(BossBrain boss, float distance)
        {
            BossData data = boss.Settings;
            if (Forced != null) return Forced.CanUse(boss) ? Forced : null;
            _distance = distance;
            _hidden = !WallCheck.IsClear(boss.Position, boss.TargetPosition, boss.Data.BodyRadius,
                boss.Data.MoveRules.BodyClearance, boss.GroundObstacleLayers);
            BossPatternData picked = IsUsable(data.PriorityPattern, boss, _last)
                ? data.PriorityPattern : Draw(boss, distance, data, _last);
            if (picked == null && data.AllowRepeatWhenAlone) picked = Draw(boss, distance, data, null);
            if (picked != null) _last = picked;
            return picked;
        }

        BossPatternData Draw(BossBrain boss, float distance, BossData data, BossPatternData banned)
        {
            float total = 0f;
            foreach (BossPatternData pattern in data.Patterns)
                if (IsUsable(pattern, boss, banned)) total += WeightOf(pattern, distance, data);
            if (total <= 0f) return null;

            float roll = (float)_rng.NextDouble() * total;
            BossPatternData lastUsable = null;
            foreach (BossPatternData pattern in data.Patterns)
            {
                if (!IsUsable(pattern, boss, banned)) continue;
                lastUsable = pattern;
                roll -= WeightOf(pattern, distance, data);
                if (roll <= 0f) return pattern;
            }
            return lastUsable;
        }

        bool IsUsable(BossPatternData pattern, BossBrain boss, BossPatternData banned) =>
            pattern != null && pattern != banned &&
            (!_lastUsedAt.TryGetValue(pattern, out float usedAt) || Time.time >= usedAt + boss.ReuseDuration(pattern)) &&
            FitsDistance(pattern) && pattern.CanUse(boss);

        // 패턴마다 정한 거리 안에서만 고른다(MaxRange). 가려져 있으면(몸 폭의 직선이 막혀 있으면) HiddenRange도 본다. 음수면 제한 없음
        bool FitsDistance(BossPatternData pattern) =>
            (pattern.MaxRange < 0f || _distance <= pattern.MaxRange) &&
            (pattern.HiddenRange < 0f || !_hidden || _distance <= pattern.HiddenRange);

        static float WeightOf(BossPatternData pattern, float distance, BossData data)
        {
            if (pattern.PreferNear && distance < data.NearDistance) return pattern.Weight * data.PreferMultiplier;
            if (pattern.PreferFar && distance > data.FarDistance) return pattern.Weight * data.PreferMultiplier;
            return pattern.Weight;
        }
    }
}
