using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace AniWay
{
    /// <summary>메뉴 'AniWay → HUD 새 디자인으로 바꿔 끼우기 (Stage01_Lab)'(에디터 전용).
    /// Stage01_Lab 씬의 예전 HUD(StageHudCanvas)를 새 HUD 프리팹(Prefabs/UI/StageHud)으로 바꾼다.
    /// ① 예전 HUD에서 씬 연결(플레이어·방 흐름·보스 방·카메라)을 읽는다(없으면 씬에서 찾는다)
    /// → ② 프리팹을 예전 HUD와 같은 순서 자리에 놓고 연결을 넣는다 → ③ 예전 HUD를 지우고 씬을 저장한다.
    /// 다시 눌러도 같은 결과다: 이미 바꿨으면 새 HUD를 또 놓지 않고 연결만 다시 맞춘다.</summary>
    static class HudSceneSwap
    {
        const string Title = "HUD 새 디자인으로 바꿔 끼우기 (Stage01_Lab)";
        const string ScenePath = "Assets/_Aniway/Scenes/Stage01_Lab.unity";
        const string OldName = "StageHudCanvas";

        [MenuItem("AniWay/" + Title)]
        static void Apply()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                EditorUtility.DisplayDialog(Title, "플레이를 멈춘 뒤에 다시 눌러 주세요.", "확인");
                return;
            }
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(HudBuilder.HudPath);
            if (prefab == null)
            {
                EditorUtility.DisplayDialog(Title, "HUD 프리팹이 없습니다. AniWay → HUD 디자인 입히기를 먼저 눌러 주세요.", "확인");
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
            GameObject placed = roots.FirstOrDefault(g => PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(g) == HudBuilder.HudPath);
            // 연결을 읽을 곳: 예전 HUD가 있으면 그것, 없으면 이미 놓인 새 HUD(다시 누른 경우)
            GameObject source = old != null ? old : placed;
            Object player = Read<StageHudParty>(source, "_player");
            Object flow = Read<StageHudProgress>(source, "_flow");
            Object bossRoom = Read<StageHudProgress>(source, "_bossRoom");
            Object camera = Read<StageHudCombat>(source, "_camera");
            if (player == null) player = FindPlayer();
            if (flow == null) flow = Object.FindFirstObjectByType<StageLabFlow>();
            if (bossRoom == null) bossRoom = Object.FindFirstObjectByType<BossRoom>();
            if (camera == null) camera = Camera.main;
            if (player == null || flow == null || bossRoom == null || camera == null)
                throw new System.InvalidOperationException("씬에서 플레이어·StageLabFlow·BossRoom·카메라 중 하나를 찾지 못했다");

            bool created = placed == null;
            if (created)
            {
                placed = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
                if (old != null) placed.transform.SetSiblingIndex(old.transform.GetSiblingIndex());   // 예전 HUD가 있던 순서 자리에
            }
            // 씬 안의 물건이라 프리팹에 넣을 수 없는 연결 → 씬에 놓은 HUD에만 넣는다
            Write<StageHudParty>(placed, ("_player", player));
            Write<StageHudProgress>(placed, ("_flow", flow), ("_bossRoom", bossRoom), ("_player", player));
            Write<StageHudCombat>(placed, ("_flow", flow), ("_player", player), ("_camera", camera));

            if (old != null) Object.DestroyImmediate(old);
            return (created ? "새 HUD를 놓고" : "이미 놓인 새 HUD에") + $" 연결(플레이어 {player.name})을 넣음"
                + (old != null ? ", 예전 HUD(StageHudCanvas)를 지움" : "") + ", 씬 저장";
        }

        static Object Read<T>(GameObject host, string field) where T : Component
        {
            if (host == null || !host.TryGetComponent(out T component)) return null;
            return new SerializedObject(component).FindProperty(field).objectReferenceValue;
        }

        static void Write<T>(GameObject host, params (string field, Object value)[] links) where T : Component
        {
            var data = new SerializedObject(host.GetComponent<T>());
            foreach (var (field, value) in links) data.FindProperty(field).objectReferenceValue = value;
            data.ApplyModifiedPropertiesWithoutUndo();
        }

        // HUD의 '플레이어'는 플레이어 부품들이 붙은 게임 오브젝트(PlayerBase)다
        static Object FindPlayer()
        {
            var party = Object.FindFirstObjectByType<PlayerPartyController>();
            return party != null ? party.gameObject : null;
        }
    }
}
