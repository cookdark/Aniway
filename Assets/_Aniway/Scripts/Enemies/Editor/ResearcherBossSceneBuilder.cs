using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace AniWay
{
    /// <summary>메뉴 AniWay → 연구원 보스 시험 씬 만들기. 보스 데이터·프리팹과 시험 씬 Test_ResearcherBoss를 만든다. 에디터 전용.
    /// 방: 안쪽 28 × 16칸, 왼쪽 벽 가운데에 문 3칸. 벽은 1m 칸에 맞춘다. 플레이어는 문 밖 대기 공간에서 시작한다.
    /// 다시 눌러도 같은 결과: 씬·프리팹은 같은 경로에 덮어쓰고, 데이터는 없을 때만 만든다.</summary>
    static class ResearcherBossSceneBuilder
    {
        const string Title = "연구원 보스 시험 씬 만들기";
        const string ScenePath = "Assets/_Aniway/Scenes/Test/Enemies/Test_ResearcherBoss.unity";
        const string PlayerPath = "Assets/_Aniway/Prefabs/Player/PlayerBase.prefab";
        const string CirclePath = "Assets/_Aniway/Art/Enemies/Circle.png";
        const string SquarePath = "Assets/_Aniway/Art/Enemies/Square.png";
        const float GameCameraSize = 5.625f;

        // 방 x −14~14, y −8~8 + 벽 1m + 왼쪽 대기 공간. 격자는 전체를 덮는다(가장자리가 정수라 칸 경계와 맞는다)
        static readonly Vector2 GridCenter = new Vector2(-3f, 0f);
        static readonly Vector2 GridSize = new Vector2(36f, 18f);
        static readonly Vector2 PlayerStart = new Vector2(-17.5f, 0.5f);
        static readonly Vector2 BossStart = new Vector2(9f, 0f);              // 오른쪽 1/3 (x 4.7 이상)

        // 트리거는 문턱에서 1m 안쪽(x −13~14)부터 — 문을 잠글 때 플레이어가 문턱에 끼지 않게
        static readonly Vector2 RoomCenter = new Vector2(0.5f, 0f);
        static readonly Vector2 TriggerSize = new Vector2(27f, 16f);

        static readonly Vector2[] DeviceSpots = { new Vector2(-3f, 4f), new Vector2(6f, -3f) };
        static readonly Vector2[] PillarSpots = { new Vector2(-1.5f, 4.5f), new Vector2(8f, 5f), new Vector2(-5f, -6f) };   // 첫째는 장치 자리 옆
        static readonly Vector2[] DroneSpots = { new Vector2(-10f, 5f), new Vector2(-10f, -5f), new Vector2(10f, 5.5f), new Vector2(10f, -5.5f) };

        // 벽: 이름, x 범위, y 범위. 문은 왼쪽 벽 y −1~2(가운데 3칸. 안쪽이 짝수 칸이라 반 칸 위로 치우친다)
        static readonly (string name, float xMin, float xMax, float yMin, float yMax)[] Walls =
        {
            ("Wall_Top", -15f, 15f, 8f, 9f), ("Wall_Bottom", -15f, 15f, -9f, -8f), ("Wall_Right", 14f, 15f, -8f, 8f),
            ("Wall_Left_High", -15f, -14f, 2f, 8f), ("Wall_Left_Low", -15f, -14f, -8f, -1f),
            ("Lobby_Top", -21f, -15f, 4f, 5f), ("Lobby_Bottom", -21f, -15f, -4f, -3f), ("Lobby_Left", -21f, -20f, -3f, 4f),
            ("Cover_1", -8f, -6f, -4f, -2f), ("Cover_2", 2f, 4f, 1f, 3f),
        };

        [MenuItem("AniWay/연구원 보스 시험 씬 만들기")]
        static void Build()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                EditorUtility.DisplayDialog(Title, "플레이를 멈춘 뒤에 다시 눌러 주세요.", "확인");
                return;
            }
            // 보스 프리팹을 처음부터 다시 만들므로, 디자인 팀원이 프리팹에 직접 이은 그림·애니메이션이 지워진다 → 먼저 묻는다
            if (!EditorUtility.DisplayDialog(Title, "연구원 보스 프리팹을 새로 만들어서 디자인 연결(11/9)이 사라집니다. 계속할까요?", "계속", "취소")) return;
            // 저장 안 한 씬이 있으면 먼저 저장할지 묻는다. '취소'를 누르면 아무것도 하지 않는다
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            try
            {
                // 필요한 것부터 확인한다. 없으면 아무것도 바꾸기 전에 멈춘다
                foreach (string layer in new[] { "Player", "Enemy", "EnemyProjectile", "Wall" }) EnemyTestPrefabBuilder.Layer(layer);
                EnemyTestPrefabBuilder.LoadSprite(CirclePath);
                EnemyTestPrefabBuilder.LoadSprite(SquarePath);
                ResearcherBossBuilder.CheckRequirements();
                if (AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPath) == null) throw new System.InvalidOperationException("찾지 못했다: " + PlayerPath);

                var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                // 새 씬을 열면 Unity가 쓰지 않는 에셋을 메모리에서 내려 참조가 끊길 수 있다 → 씬에 넣을 것은 여기서 읽는다
                var circle = EnemyTestPrefabBuilder.LoadSprite(CirclePath);
                var square = EnemyTestPrefabBuilder.LoadSprite(SquarePath);
                var boss = ResearcherBossBuilder.BuildAll(circle, square);
                var statusRules = EnemyTestDataBuilder.BuildStatusRules();

                BuildCamera();
                new GameObject("Global Light 2D").AddComponent<Light2D>().lightType = Light2D.LightType.Global;
                BuildWalls(square);
                var grid = BuildNavGrid();
                var player = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPath));
                player.transform.position = PlayerStart;
                var room = BuildRoom(boss);
                BuildDisplays(grid, statusRules, room);

                if (!EditorSceneManager.SaveScene(scene, ScenePath))
                    throw new System.InvalidOperationException("씬을 저장하지 못했다: " + ScenePath);
                Debug.Log($"[{Title}] 완료 — ▶ 플레이 → Game 창 클릭 → D로 문을 지나거나 Z로 소환. X HP −10%(Shift +10%) · C 패턴 고정 · V 기둥 정화 · B 경직 게이지 · fn+F10 방 전체 보기");
            }
            catch (System.Exception e)
            {
                Debug.LogException(e);
                EditorUtility.DisplayDialog(Title, "만들지 못했습니다: " + e.Message + "\nConsole을 확인해 주세요.", "확인");
            }
        }

        static void BuildCamera()
        {
            var go = new GameObject("Main Camera");
            go.tag = "MainCamera";
            go.transform.position = new Vector3(GridCenter.x, GridCenter.y, -10f);
            var cam = go.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = GameCameraSize;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.12f, 0.13f, 0.16f);
            go.AddComponent<AudioListener>();
            var rig = new SerializedObject(go.AddComponent<RoomCamera>());
            rig.FindProperty("_roomCenter").vector2Value = GridCenter;
            rig.FindProperty("_roomSize").vector2Value = GridSize;
            rig.FindProperty("_gameSize").floatValue = GameCameraSize;
            rig.ApplyModifiedPropertiesWithoutUndo();
        }

        static void BuildWalls(Sprite square)
        {
            int layer = EnemyTestPrefabBuilder.Layer("Wall");
            var parent = new GameObject("Walls").transform;
            Vector2 unit = square.bounds.size;
            foreach (var wall in Walls)
            {
                var go = new GameObject(wall.name);
                go.layer = layer;
                go.transform.SetParent(parent, false);
                go.transform.position = new Vector2((wall.xMin + wall.xMax) * 0.5f, (wall.yMin + wall.yMax) * 0.5f);
                go.transform.localScale = new Vector3((wall.xMax - wall.xMin) / unit.x, (wall.yMax - wall.yMin) / unit.y, 1f);
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = square;
                sr.color = new Color(0.42f, 0.44f, 0.5f);
                sr.sortingOrder = -3;
                go.AddComponent<BoxCollider2D>().size = unit;
            }
        }

        static NavGrid BuildNavGrid()
        {
            var go = new GameObject("NavGrid");
            go.transform.position = GridCenter;
            var grid = go.AddComponent<NavGrid>();
            var so = new SerializedObject(grid);
            so.FindProperty("_size").vector2Value = GridSize;
            so.FindProperty("_cellSize").floatValue = 1f;
            so.FindProperty("_wallLayers").intValue = LayerMask.GetMask("Wall");
            so.ApplyModifiedPropertiesWithoutUndo();
            return grid;
        }

        // 방 오브젝트: 트리거 상자 + BossRoom. 자리들은 자식 아래에 빈 오브젝트로 둔다
        static BossRoom BuildRoom(BossBrain bossPrefab)
        {
            var go = new GameObject("BossRoom");
            go.transform.position = RoomCenter;
            var box = go.AddComponent<BoxCollider2D>();
            box.size = TriggerSize;
            box.isTrigger = true;                                       // 몸을 막지 않고, 들어온 것만 안다
            var start = new GameObject("BossStart").transform;
            start.SetParent(go.transform, false);
            start.position = BossStart;

            var room = go.AddComponent<BossRoom>();
            var so = new SerializedObject(room);
            so.FindProperty("_bossPrefab").objectReferenceValue = bossPrefab;
            so.FindProperty("_bossStart").objectReferenceValue = start;
            so.FindProperty("_deviceSpotRoot").objectReferenceValue = Spots(go.transform, "DeviceSpots", DeviceSpots);
            so.FindProperty("_pillarSpotRoot").objectReferenceValue = Spots(go.transform, "PillarSpots", PillarSpots);
            so.FindProperty("_droneSpotRoot").objectReferenceValue = Spots(go.transform, "DroneSpots", DroneSpots);
            so.ApplyModifiedPropertiesWithoutUndo();
            if (so.FindProperty("_bossPrefab").objectReferenceValue == null)
                throw new System.InvalidOperationException("보스 프리팹을 방에 넣지 못했다");
            return room;
        }

        static Transform Spots(Transform parent, string name, Vector2[] positions)
        {
            var root = new GameObject(name).transform;
            root.SetParent(parent, false);
            for (int i = 0; i < positions.Length; i++)
            {
                var spot = new GameObject($"{name}_{i + 1}").transform;
                spot.SetParent(root, false);
                spot.position = positions[i];
            }
            return root;
        }

        static void BuildDisplays(NavGrid grid, StatusRules statusRules, BossRoom room)
        {
            var go = new GameObject("TestDisplay");
            var caption = new SerializedObject(go.AddComponent<TestSceneCaption>());
            caption.FindProperty("_playerLinked").boolValue = true;
            caption.ApplyModifiedPropertiesWithoutUndo();
            go.AddComponent<EnemyStateLabels>();
            var bars = new SerializedObject(go.AddComponent<EnemyHpBars>());
            bars.FindProperty("_rules").objectReferenceValue = statusRules;
            bars.ApplyModifiedPropertiesWithoutUndo();
            var map = new SerializedObject(go.AddComponent<NavGridView>());
            map.FindProperty("_grid").objectReferenceValue = grid;
            map.ApplyModifiedPropertiesWithoutUndo();
            SetRoom(go.AddComponent<BossTestKeys>(), room);
            SetRoom(go.AddComponent<BossTestDisplay>(), room);
        }

        static void SetRoom(Object component, BossRoom room)
        {
            var so = new SerializedObject(component);
            so.FindProperty("_room").objectReferenceValue = room;
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
