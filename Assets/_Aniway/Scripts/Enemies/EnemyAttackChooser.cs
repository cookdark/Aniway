using System.Collections.Generic;
using UnityEngine;

namespace AniWay
{
    /// <summary>공격 고르기. 쓸 수 있는 공격(재사용 대기 끝 + 사거리 안 + 실제로 맞힐 수 있음)을 모아 그중 하나를 무작위로 고른다.
    /// 재사용 대기는 '다시 쓸 수 있는 시각'을 공격마다 적어 둔다.</summary>
    public class EnemyAttackChooser
    {
        readonly EnemyBrain _owner;
        readonly EnemyAttackData[] _attacks;
        readonly float[] _cooldownUntil;
        readonly List<int> _usable = new List<int>();

        public EnemyAttackChooser(EnemyBrain owner, EnemyData data)
        {
            _owner = owner;
            _attacks = data.Attacks;
            _cooldownUntil = new float[_attacks.Length];
            // 첫 공격 흩어 두기: 공격마다 첫 재사용 대기를 무작위로 → 여러 마리가 동시에 쏘지 않는다(밸런스표)
            for (int i = 0; i < _cooldownUntil.Length; i++) _cooldownUntil[i] = Time.time + Random.Range(0f, data.FirstCooldownMax);
        }

        /// <summary>고른 공격의 번호. 쓸 수 있는 공격이 없으면 −1.</summary>
        public int Pick(Vector2 target, bool rooted)
        {
            float distance = Vector2.Distance(_owner.Position, target);
            _usable.Clear();
            for (int i = 0; i < _attacks.Length; i++)
            {
                var attack = _attacks[i];
                if (attack == null || Time.time < _cooldownUntil[i] || !attack.InRange(distance)) continue;
                if (attack.MovesBody && rooted) continue;      // 속박 중엔 몸이 움직이는 공격(돌진·도약)을 고르지 않는다
                if (!attack.CanReach(_owner, target)) continue;
                _usable.Add(i);
            }
            return _usable.Count == 0 ? -1 : _usable[Random.Range(0, _usable.Count)];
        }

        /// <summary>사거리 안에 공격이 있는데 모두 벽에 막혔나(재사용 대기는 보지 않는다). 그러면 서 있어도 공격을 못 하니 움직여야 한다.</summary>
        public bool IsBlocked(Vector2 target)
        {
            float distance = Vector2.Distance(_owner.Position, target);
            bool inRange = false;
            foreach (EnemyAttackData attack in _attacks)
            {
                if (attack == null || !attack.InRange(distance)) continue;
                if (attack.CanReach(_owner, target)) return false;
                inRange = true;
            }
            return inRange;
        }

        public void StartCooldown(int index, float seconds) => _cooldownUntil[index] = Time.time + seconds;
    }
}
