using System;
using System.Collections.Generic;
using UnityEngine;

namespace AniWay
{
    /// <summary>동물 6종 → 그 동물의 적 버전 프리팹(SFR-019). 동물 선택에서 안 고른 3종을 전투 방의 적으로 바꿀 때 쓴다.</summary>
    [CreateAssetMenu(menuName = "AniWay/Enemies/Enemy Roster", fileName = "EnemyRoster")]
    public class EnemyRoster : ScriptableObject
    {
        [Serializable]
        public class Entry
        {
            public PlayerAnimalData Animal;
            public EnemyBrain Enemy;
        }

        public Entry[] Entries = new Entry[0];

        /// <summary>동물들의 적 버전(같은 순서). 하나라도 표에 없으면 null.</summary>
        public EnemyBrain[] EnemiesFor(IReadOnlyList<PlayerAnimalData> animals)
        {
            var enemies = new EnemyBrain[animals.Count];
            for (int i = 0; i < animals.Count; i++)
            {
                enemies[i] = Find(animals[i]);
                if (enemies[i] == null) return null;
            }
            return enemies;
        }

        EnemyBrain Find(PlayerAnimalData animal)
        {
            foreach (Entry entry in Entries)
                if (entry.Animal == animal) return entry.Enemy;
            return null;
        }
    }
}
