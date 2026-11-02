using UnityEditor;
using UnityEngine;

namespace AniWay
{
    /// <summary>메뉴 AniWay → 적+플레이어 연결 씬 만들기. 적 시험 씬과 같은 방에 시험 대역 대신 진짜 플레이어(PlayerBase)를 놓는다.
    /// 프리팹을 경로 문자열로 찾고 플레이어 코드의 타입을 쓰지 않는다 → 플레이어 브랜치가 합쳐지기 전에도 컴파일되고, 그때는 안내만 띄운다.
    /// 다시 눌러도 같은 경로에 덮어쓴다. 에디터 전용(Editor 폴더 — 게임 빌드에 안 들어간다). Build Settings에 넣지 않는다.</summary>
    static class EnemyPlayerLinkSceneBuilder
    {
        const string PlayerPrefabPath = "Assets/_Aniway/Prefabs/Player/PlayerBase.prefab";
        const string ScenePath = EnemyTestSceneBuilder.SceneFolder + "/Test_EnemyPlayerLink.unity";
        const string Title = "적+플레이어 연결 씬 만들기";

        [MenuItem("AniWay/적+플레이어 연결 씬 만들기")]
        static void Build()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPrefabPath);
            if (prefab == null)
            {
                EditorUtility.DisplayDialog(Title, "플레이어 프리팹이 없습니다:\n" + PlayerPrefabPath + "\n\n플레이어 브랜치가 합쳐진 뒤에 쓸 수 있습니다.", "확인");
                return;
            }
            WarnIfNotConnectable(prefab);
            EnemyTestSceneBuilder.BuildScene(Title, ScenePath, _ => PlacePlayer(prefab), true,
                "WASD 이동 · 좌클릭 공격 · 우클릭 도약 · Space 대시 · F1 생성(⇧ 넘기기) · F2 마비 · F3 삭제 · F4 피해 10 · F5 정화 · F6 상태 효과 고르기 · F7 걸기(⇧ 약한) · F8 상태 글자 · F9 거리 지도 · F10 방 전체 보기");
        }

        // 프리팹과 연결된 채로 놓는다(프리팹을 플레이어 담당이 고치면 씬도 같이 바뀐다). 프리팹 파일은 건드리지 않는다
        static void PlacePlayer(GameObject prefab)
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            go.transform.position = EnemyTestSceneBuilder.PlayerStart;
        }

        // 적이 플레이어를 찾고 때리는 데 필요한 약속(Player 태그·층, IDamageable)이 프리팹 루트에 있는지 본다
        static void WarnIfNotConnectable(GameObject prefab)
        {
            if (!prefab.CompareTag("Player")) Debug.LogWarning($"[{Title}] {prefab.name} 루트의 태그가 Player가 아니다 — 적과 카메라가 찾지 못한다", prefab);
            if (prefab.layer != LayerMask.NameToLayer("Player")) Debug.LogWarning($"[{Title}] {prefab.name} 루트의 층이 Player가 아니다 — 적 공격이 맞지 않는다", prefab);
            if (prefab.GetComponent<IDamageable>() == null) Debug.LogWarning($"[{Title}] {prefab.name} 루트에 IDamageable이 없다 — 피해를 받지 못한다", prefab);
        }
    }
}
