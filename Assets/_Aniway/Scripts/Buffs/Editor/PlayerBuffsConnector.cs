using UnityEditor;
using UnityEngine;

namespace AniWay
{
    /// <summary>PlayerBase 프리팹에 PlayerBuffs를 붙이고 칸(버프 창 프리팹·스테이지 후보군)을 채운다. 에디터 전용.
    /// 이미 붙어 있고 칸도 차 있으면 아무것도 바꾸지 않는다(프리팹 파일을 다시 쓰지 않는다). 같은 스테이지 후보군이 이미 있으면 그대로 둔다.
    /// 프리팹에 붙이므로 PlayerBase를 쓰는 모든 씬(Stage01_Lab 등)에 저절로 들어간다 → 씬은 고치지 않는다.</summary>
    static class PlayerBuffsConnector
    {
        public const string PlayerPath = "Assets/_Aniway/Prefabs/Player/PlayerBase.prefab";

        public static void Connect(GameObject panelPrefab, StageBuffPool pool)
        {
            GameObject root = PrefabUtility.LoadPrefabContents(PlayerPath);
            try
            {
                bool changed = false;
                var buffs = root.GetComponent<PlayerBuffs>();
                if (buffs == null)
                {
                    buffs = root.AddComponent<PlayerBuffs>();
                    changed = true;
                }
                var so = new SerializedObject(buffs);
                SerializedProperty panel = so.FindProperty("_panelPrefab");
                if (panel.objectReferenceValue == null)
                {
                    panel.objectReferenceValue = panelPrefab.GetComponent<BuffSelectPanel>();
                    changed = true;
                }
                SerializedProperty pools = so.FindProperty("_pools");
                if (!HasStage(pools, pool.Stage))
                {
                    pools.arraySize += 1;
                    pools.GetArrayElementAtIndex(pools.arraySize - 1).objectReferenceValue = pool;
                    changed = true;
                }
                so.ApplyModifiedPropertiesWithoutUndo();
                if (!changed) return;
                PrefabUtility.SaveAsPrefabAsset(root, PlayerPath);
                Debug.Log($"[버프] PlayerBase에 PlayerBuffs 연결: 버프 창 프리팹 · {pool.Stage}스테이지 후보군");
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        static bool HasStage(SerializedProperty pools, int stage)
        {
            for (int i = 0; i < pools.arraySize; i++)
            {
                var existing = pools.GetArrayElementAtIndex(i).objectReferenceValue as StageBuffPool;
                if (existing != null && existing.Stage == stage) return true;
            }
            return false;
        }
    }
}
