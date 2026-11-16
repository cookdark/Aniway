using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace AniWay
{
    /// <summary>확인한 조작키를 바인딩 ID로 저장하고, 플레이어의 입력 복사본과 화면 안내에 전달합니다.</summary>
    internal static class PlayerKeyBindings
    {
        internal const string PreferencesKey = "AniWay.Settings.KeyBindings";

        [Serializable]
        private struct Entry
        {
            public string Id;
            public string Path;
        }

        [Serializable]
        private sealed class SavedBindings
        {
            public List<Entry> Entries = new List<Entry>();
        }

        private static Dictionary<Guid, string> _paths;
        internal static event Action Changed;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetRuntime()
        {
            _paths = null;
            Changed = null;
        }

        private static Dictionary<Guid, string> Paths => _paths ??= Load();

        internal static Dictionary<Guid, string> BeginEdit() => new Dictionary<Guid, string>(Paths);

        internal static string PathFor(InputBinding binding) =>
            Paths.TryGetValue(binding.id, out string path) ? path : binding.effectivePath;

        internal static void Commit(Dictionary<Guid, string> edited)
        {
            _paths = new Dictionary<Guid, string>(edited);
            var saved = new SavedBindings();
            foreach (var entry in _paths)
                saved.Entries.Add(new Entry { Id = entry.Key.ToString(), Path = entry.Value });
            PlayerPrefs.SetString(PreferencesKey, JsonUtility.ToJson(saved));
            Changed?.Invoke();
        }

        internal static void ApplyTo(InputActionAsset actions)
        {
            var map = actions.FindActionMap("Player", true);
            foreach (var action in map.actions)
            {
                for (int i = 0; i < action.bindings.Count; i++)
                {
                    InputBinding binding = action.bindings[i];
                    Paths.TryGetValue(binding.id, out string path);
                    if (path == binding.overridePath) continue;
                    if (path == null) action.RemoveBindingOverride(i);
                    else action.ApplyBindingOverride(i, path);
                }
            }
        }

        private static Dictionary<Guid, string> Load()
        {
            var result = new Dictionary<Guid, string>();
            string json = PlayerPrefs.GetString(PreferencesKey, "");
            if (string.IsNullOrEmpty(json)) return result;
            try
            {
                var saved = JsonUtility.FromJson<SavedBindings>(json);
                if (saved?.Entries == null) return result;
                foreach (Entry entry in saved.Entries)
                    if (Guid.TryParse(entry.Id, out Guid id) && entry.Path != null)
                        result[id] = entry.Path;
            }
            catch (ArgumentException)
            {
                // 저장 데이터를 읽을 수 없으면 기본 조작키로 시작합니다.
            }
            return result;
        }
    }
}
