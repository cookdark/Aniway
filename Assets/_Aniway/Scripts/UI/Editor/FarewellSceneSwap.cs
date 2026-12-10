using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace AniWay
{
    /// <summary>메뉴 'AniWay → 작별 창 새 디자인으로 바꿔 끼우기 (Stage01_Lab)'(에디터 전용).
    /// Stage01_Lab 씬의 예전 작별 창(StageFarewellCanvas)을 새 디자인 프리팹(Prefabs/UI/FarewellPanel)으로 바꾼다.
    /// ① 예전 창에서 플레이어 연결(_party·_farewell)을 읽는다(없으면 씬에서 찾는다)
    /// → ② 프리팹을 예전 창과 같은 순서 자리에 놓고 연결을 넣는다 → ③ 예전 창을 지우고 씬을 저장한다.
    /// 다시 눌러도 같은 결과다: 이미 바꿨으면 새 창을 또 놓지 않고 연결만 다시 맞춘다.</summary>
    static class FarewellSceneSwap
    {
        const string Title = "작별 창 새 디자인으로 바꿔 끼우기 (Stage01_Lab)";
        const string ScenePath = "Assets/_Aniway/Scenes/Stage01_Lab.unity";
        const string OldName = "StageFarewellCanvas";

        [MenuItem("AniWay/" + Title)]
        static void Apply()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                EditorUtility.DisplayDialog(Title, "플레이를 멈춘 뒤에 다시 눌러 주세요.", "확인");
                return;
            }
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(FarewellPanelBuilder.PanelPath);
            if (prefab == null)
            {
                EditorUtility.DisplayDialog(Title, "작별 창 프리팹이 없습니다. AniWay → 게임 안 창 디자인 입히기를 먼저 눌러 주세요.", "확인");
                return;
            }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            try
            {
                Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
                string result = Swap(scene, prefab);
                EditorSceneManager.MarkSceneDirty(scene);
                if (!EditorSceneManager.SaveScene(scene)) throw new System.InvalidOperationException("Stage01_Lab 씬을 저장하지 못했다");
                Debug.Log($"[{Title}] {result}");
            }
            catch (System.Exception e)
            {
                Debug.LogException(e);
                EditorUtility.DisplayDialog(Title, "바꾸지 못했습니다: " + e.Message, "확인");
            }
        }

        static string Swap(Scene scene, GameObject prefab)
        {
            GameObject[] roots = scene.GetRootGameObjects();
            GameObject old = roots.FirstOrDefault(g => g.name == OldName);
            GameObject placed = roots.FirstOrDefault(g => PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(g) == FarewellPanelBuilder.PanelPath);
            var (party, farewell) = FindPlayer(old);

            bool created = placed == null;
            if (created)
            {
                placed = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
                if (old != null) placed.transform.SetSiblingIndex(old.transform.GetSiblingIndex());   // 예전 창이 있던 순서 자리에
            }
            // 플레이어 연결은 씬 안의 물건이라 프리팹에 넣을 수 없다 → 씬에 놓은 창에만 넣는다
            var panel = new SerializedObject(placed.GetComponent<StageFarewellPanel>());
            panel.FindProperty("_party").objectReferenceValue = party;
            panel.FindProperty("_farewell").objectReferenceValue = farewell;
            panel.ApplyModifiedPropertiesWithoutUndo();

            if (old != null) Object.DestroyImmediate(old);
            return (created ? "새 작별 창을 놓고" : "이미 놓인 새 작별 창에")
                + $" 플레이어 연결({party.name})을 넣음" + (old != null ? ", 예전 작별 창(StageFarewellCanvas)을 지움" : "") + ", 씬 저장";
        }

        // 예전 창의 연결을 먼저 쓰고, 예전 창이 없거나 비어 있으면 씬에서 하나 찾는다
        static (PlayerPartyController, PlayerFarewellController) FindPlayer(GameObject old)
        {
            PlayerPartyController party = null;
            PlayerFarewellController farewell = null;
            if (old != null && old.TryGetComponent(out StageFarewellPanel oldPanel))
            {
                var data = new SerializedObject(oldPanel);
                party = data.FindProperty("_party").objectReferenceValue as PlayerPartyController;
                farewell = data.FindProperty("_farewell").objectReferenceValue as PlayerFarewellController;
            }
            if (party == null) party = Object.FindFirstObjectByType<PlayerPartyController>();
            if (farewell == null) farewell = Object.FindFirstObjectByType<PlayerFarewellController>();
            if (party == null || farewell == null)
                throw new System.InvalidOperationException("씬에서 PlayerPartyController·PlayerFarewellController를 찾지 못했다(PlayerBase가 씬에 있는지 확인)");
            return (party, farewell);
        }
    }
}
