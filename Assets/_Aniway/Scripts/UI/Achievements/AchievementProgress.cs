using System;
using UnityEngine;

namespace AniWay
{
    internal static class AchievementProgress
    {
        const string Prefix = "AniWay.Achievements.";
        static AchievementCatalog _catalog;

        internal static AchievementCatalog Catalog
        {
            get
            {
                if (_catalog == null) _catalog = Resources.Load<AchievementCatalog>(AchievementCatalog.ResourceName);
                return _catalog;
            }
        }

        internal static event Action<AchievementCatalog.Entry> Unlocked;
        internal static event Action Cleared;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetEvents()
        {
            _catalog = null;
            Unlocked = null;
            Cleared = null;
        }

        internal static int Get(AchievementId id) => PlayerPrefs.GetInt(Key(id), 0);
        internal static bool IsUnlocked(AchievementCatalog.Entry entry) => entry.Goal > 0 && Get(entry.Id) >= entry.Goal;

        internal static void Record(AchievementId id, int value, int distinctBit = 0)
        {
            AchievementCatalog.Entry entry = Catalog == null ? null : Array.Find(Catalog.Entries, item => item.Id == id);
            if (entry == null || entry.Goal <= 0 || IsUnlocked(entry)) return;
            if (distinctBit != 0)
            {
                string key = Key(id) + ".Seen";
                int old = PlayerPrefs.GetInt(key, 0);
                int updated = old | distinctBit;
                if (old == updated) return;
                PlayerPrefs.SetInt(key, updated);
                value = 0;
                for (int bits = updated; bits != 0; bits &= bits - 1) value++;
            }
            if (value <= Get(id)) return;
            value = Mathf.Min(value, entry.Goal);
            PlayerPrefs.SetInt(Key(id), value);
            PlayerPrefs.Save();
            if (value < entry.Goal) return;
            Unlocked?.Invoke(entry);
        }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        internal static void ClearForDeveloper()
        {
            if (Catalog == null) return;
            foreach (var entry in Catalog.Entries)
            {
                PlayerPrefs.DeleteKey(Key(entry.Id));
                PlayerPrefs.DeleteKey(Key(entry.Id) + ".Seen");
            }
            PlayerPrefs.Save();
            Cleared?.Invoke();
        }
#endif
        static string Key(AchievementId id) => Prefix + (int)id;
    }
}
