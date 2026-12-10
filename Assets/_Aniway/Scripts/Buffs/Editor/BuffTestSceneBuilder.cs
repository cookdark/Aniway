using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering.Universal;

namespace AniWay
{
    /// <summary>메뉴 'AniWay → 버프 연결과 시험 씬 만들기'. 순서대로:
    /// ① 1스테이지 버프 데이터·후보군과 버프 창 프리팹을 (없으면) 만든다 → ② PlayerBase 프리팹에 PlayerBuffs를 붙이고 칸을 채운다(비어 있을 때만)
    /// → ③ 시험 씬 Test_Buffs(방 하나 + PlayerBase + 시험 키 7·8·9·0 + 적 만들기 fn+F1)를 같은 경로에 덮어써서 만든다. 에디터 전용.
    /// 버프 창은 실행 중에 PlayerBuffs가 프리팹에서 만들므로 씬에는 놓지 않는다.</summary>
    static class BuffTestSceneBuilder
    {
        const string Title = "버프 연결과 시험 씬 만들기";
        const string ScenePath = "Assets/_Aniway/Scenes/Test/Buffs/Test_Buffs.unity";
        const string SquarePath = "Assets/_Aniway/Art/Enemies/Square.png";
        const float CameraSize = 8f;

        // 방 안쪽 x −12~12, y −7~7. 카메라 한 화면에 방 전체가 들어온다(16:9에서 가로 ±14)
        static readonly Vector2 RoomSize = new Vector2(24f, 14f);
        static readonly Vector2 PlayerStart = new Vector2(-6f, 0f);
        static readonly string[] Foes = { "Enemy_Turtle", "Enemy_Rhino", "Enemy_Platypus" };

        [MenuItem("AniWay/" + Title)]
        static void Build()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            try
            {
                CheckRequirements();
                StageBuffPool pool = BuffAssetBuilder.LoadOrCreateStage1Pool();
                GameObject panel = BuffPanelBuilder.LoadOrCreatePanel();
                AssetDatabase.SaveAssets();
                PlayerBuffsConnector.Connect(panel, pool);
                BuildScene();
                Debug.Log($"[{Title}] 완료 — {ScenePath}");
            }
            catch (System.Exception e)
            {
                Debug.LogException(e);
                EditorUtility.DisplayDialog(Title, "만들지 못했습니다: " + e.Message, "확인");
            }
        }

        static void CheckRequirements()
        {
            foreach (string layer in new[] { "Player", "Enemy", "Wall" }) EnemyTestPrefabBuilder.Layer(layer);
            EnemyTestPrefabBuilder.LoadSprite(SquarePath);
            if (AssetDatabase.LoadAssetAtPath<GameObject>(PlayerBuffsConnector.PlayerPath) == null) throw new System.InvalidOperationException("찾지 못했다: " + PlayerBuffsConnector.PlayerPath);
            foreach (string foe in Foes) EnemyTestPrefabBuilder.LoadEnemy(foe);
        }

        static void BuildScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            // 새 씬을 연 뒤에 읽는다(쓰지 않는 에셋이 메모리에서 내려가 참조가 끊기지 않게)
            Sprite square = EnemyTestPrefabBuilder.LoadSprite(SquarePath);

            BuildCamera();
            new GameObject("Global Light 2D").AddComponent<Light2D>().lightType = Light2D.LightType.Global;
            BuildWalls(square);
            BuildNavGrid();
            var player = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(PlayerBuffsConnector.PlayerPath));
            player.transform.position = PlayerStart;
            var events = new GameObject("EventSystem", typeof(EventSystem));
            events.AddComponent<InputSystemUIInputModule>().AssignDefaultActions();   // 버프 창의 마우스 클릭을 Input System으로 받는다
            BuildTestTools();

            EnemyTestPrefabBuilder.EnsureFolder(Path.GetDirectoryName(ScenePath).Replace('\\', '/'));
            if (!EditorSceneManager.SaveScene(scene, ScenePath))
                throw new System.InvalidOperationException("씬을 저장하지 못했다: " + ScenePath);
        }

        static void BuildCamera()
        {
            var go = new GameObject("Main Camera");
            go.tag = "MainCamera";   // 조준이 마우스 위치를 이 카메라로 읽는다
            go.transform.position = new Vector3(0f, 0f, -10f);
            var cam = go.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = CameraSize;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.12f, 0.13f, 0.16f);
            go.AddComponent<AudioListener>();
        }

        // 방 둘레 벽 4개(두께 1m)
        static void BuildWalls(Sprite square)
        {
            int layer = EnemyTestPrefabBuilder.Layer("Wall");
            var parent = new GameObject("Walls").transform;
            Vector2 half = RoomSize * 0.5f;
            Wall(parent, square, layer, "Wall_Top", new Vector2(0f, half.y + 0.5f), new Vector2(RoomSize.x + 2f, 1f));
            Wall(parent, square, layer, "Wall_Bottom", new Vector2(0f, -half.y - 0.5f), new Vector2(RoomSize.x + 2f, 1f));
            Wall(parent, square, layer, "Wall_Left", new Vector2(-half.x - 0.5f, 0f), new Vector2(1f, RoomSize.y));
            Wall(parent, square, layer, "Wall_Right", new Vector2(half.x + 0.5f, 0f), new Vector2(1f, RoomSize.y));
        }

        static void Wall(Transform parent, Sprite square, int layer, string name, Vector2 center, Vector2 size)
        {
            var go = new GameObject(name);
            go.layer = layer;
            go.transform.SetParent(parent, false);
            go.transform.position = center;
            Vector2 unit = square.bounds.size;
            go.transform.localScale = new Vector3(size.x / unit.x, size.y / unit.y, 1f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = square;
            sr.color = new Color(0.42f, 0.44f, 0.5f);
            sr.sortingOrder = -3;
            go.AddComponent<BoxCollider2D>().size = unit;
        }

        // 적의 길찾기 격자. 벽까지 덮는다
        static void BuildNavGrid()
        {
            var so = new SerializedObject(new GameObject("NavGrid").AddComponent<NavGrid>());
            so.FindProperty("_size").vector2Value = RoomSize + new Vector2(2f, 2f);
            so.FindProperty("_cellSize").floatValue = 1f;
            so.FindProperty("_wallLayers").intValue = LayerMask.GetMask("Wall");
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // 시험 키(7·8·9·0)와 적 만들기(fn+F1)·적 HP 막대. 적에게 들어간 피해는 Console에 적힌다
        static void BuildTestTools()
        {
            var go = new GameObject("BuffTest");
            go.AddComponent<BuffTestKeys>();

            var spawner = new SerializedObject(go.AddComponent<EnemyTestSpawner>());
            SerializedProperty list = spawner.FindProperty("_enemyPrefabs");
            list.arraySize = Foes.Length;
            for (int i = 0; i < Foes.Length; i++)
                list.GetArrayElementAtIndex(i).objectReferenceValue = EnemyTestPrefabBuilder.LoadEnemy(Foes[i]);
            spawner.ApplyModifiedPropertiesWithoutUndo();

            var bars = new SerializedObject(go.AddComponent<EnemyHpBars>());
            bars.FindProperty("_rules").objectReferenceValue = EnemyTestDataBuilder.BuildStatusRules();
            bars.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
