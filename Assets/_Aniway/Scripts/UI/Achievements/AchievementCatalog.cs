using System;
using UnityEngine;

namespace AniWay
{
    public sealed class AchievementCatalog : ScriptableObject
    {
        public const string ResourceName = "AchievementCatalog";
        public const int FastReturnMinutes = 15;

        [Serializable]
        public sealed class Entry
        {
            public AchievementId Id;
            public string Title;
            public string Condition;
            [Min(0)] public int Goal = 1;
            public Sprite ColorIcon, LockedIcon;
        }

        public EnemyData TurtleEnemy;
        public Entry[] Entries = Array.Empty<Entry>();
    }
}
