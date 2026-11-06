using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace AniWay
{
    /// <summary>출발 시험 씬 Test_RunStart: 시작 방(PlayerBase) → 문 → 전투 방(RoomWaves). 정식 1스테이지 시작 방이 생기기 전까지 출발하면 여기로 온다.
    /// 화면 왼쪽 위에 넘어온 선택 결과, 지금 쓰는 파티(파티 연결 전), 전투 방의 적을 보여 준다. 에디터 전용.
    /// 시험 씬이라 'AniWay → 출발 시험 씬 다시 만들기'로 같은 경로에 덮어쓸 수 있다(타이틀 메뉴는 없을 때만 만든다).</summary>
    static class RunStartSceneBuilder
    {
        const string Title = "출발 시험 씬 다시 만들기";
        public const string ScenePath = "Assets/_Aniway/Scenes/Test/UI/Test_RunStart.unity";
        const string PlayerPath = "Assets/_Aniway/Prefabs/Player/PlayerBase.prefab";
        const string SquarePath = "Assets/_Aniway/Art/Enemies/Square.png";
        const string WaveRulesPath = "Assets/_Aniway/ScriptableObjects/Enemies/WaveRules.asset";
        const string RingPath = "Assets/_Aniway/Prefabs/Enemies/SpawnRing.prefab";
        const string RosterPath = "Assets/_Aniway/ScriptableObjects/Enemies/EnemyRoster.asset";
        const float GameCameraSize = 5.625f;

        // 시작 방 안쪽 x −22~−6, 전투 방 안쪽 x −5~19, 둘 다 y −7~7. 가운데 벽의 문은 y −1~2(3칸)
        static readonly Vector2 GridCenter = new Vector2(-1.5f, 0f);
        static readonly Vector2 GridSize = new Vector2(43f, 16f);
        static readonly Vector2 PlayerStart = new Vector2(-17f, 0.5f);
        // 전투 방 트리거는 문턱에서 1m 안쪽(x −4~19)부터
        static readonly Vector2 RoomCenter = new Vector2(7.5f, 0f);
        static readonly Vector2 TriggerSize = new Vector2(23f, 14f);
        static readonly Vector2[] SpawnPoints =
        {
            new Vector2(2f, 4f), new Vector2(2f, -4f), new Vector2(7f, 5f), new Vector2(7f, -5f),
            new Vector2(12f, 4f), new Vector2(12f, -4f), new Vector2(16f, 0f), new Vector2(9f, 0f),
        };
        static readonly (string name, float xMin, float xMax, float yMin, float yMax)[] Walls =
        {
            ("Wall_Top", -23f, 20f, 7f, 8f), ("Wall_Bottom", -23f, 20f, -8f, -7f),
            ("Wall_Left", -23f, -22f, -7f, 7f), ("Wall_Right", 19f, 20f, -7f, 7f),
            ("Divider_High", -6f, -5f, 2f, 7f), ("Divider_Low", -6f, -5f, -7f, -1f),
        };
        // 바로 플레이할 때의 적: PlayerBase의 파티(여우·큰길달리기새·코브라)가 아닌 3종
        static readonly string[] DefaultFoes = { "Enemy_Turtle", "Enemy_Rhino", "Enemy_Platypus" };

        [MenuItem("AniWay/출발 시험 씬 다시 만들기")]
        static void Rebuild()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            try
            {
                CheckRequirements();
                if (AssetDatabase.LoadAssetAtPath<EnemyRoster>(RosterPath) == null)
                    throw new System.InvalidOperationException("적 표가 없다. AniWay → 타이틀 화면 만들기를 먼저 누른다");
                BuildScene();
                Debug.Log($"[{Title}] 완료 — {ScenePath}");
            }
            catch (System.Exception e)
            {
                Debug.LogException(e);
                EditorUtility.DisplayDialog(Title, "만들지 못했습니다: " + e.Message, "확인");
            }
        }

        public static void CheckRequirements()
        {
            foreach (string layer in new[] { "Player", "Enemy", "Wall" }) EnemyTestPrefabBuilder.Layer(layer);
            EnemyTestPrefabBuilder.LoadSprite(SquarePath);
            foreach (string path in new[] { PlayerPath, WaveRulesPath, RingPath })
                if (AssetDatabase.LoadMainAssetAtPath(path) == null) throw new System.InvalidOperationException("찾지 못했다: " + path);
            foreach (string foe in DefaultFoes) EnemyTestPrefabBuilder.LoadEnemy(foe);
        }

        public static void BuildScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            // 새 씬을 연 뒤에 읽는다(쓰지 않는 에셋이 메모리에서 내려가 참조가 끊기지 않게)
            Sprite square = EnemyTestPrefabBuilder.LoadSprite(SquarePath);
            BuildCamera();
            new GameObject("Global Light 2D").AddComponent<Light2D>().lightType = Light2D.LightType.Global;
            BuildWalls(square);
            NavGrid grid = BuildNavGrid();
            var player = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPath));
            player.transform.position = PlayerStart;
            BuildBattleRoom();
            BuildDisplays(grid);
            EnemyTestPrefabBuilder.EnsureFolder(Path.GetDirectoryName(ScenePath).Replace('\\', '/'));
            if (!EditorSceneManager.SaveScene(scene, ScenePath))
                throw new System.InvalidOperationException("씬을 저장하지 못했다: " + ScenePath);
        }

        static void BuildCamera()
        {
            var go = new GameObject("Main Camera");
            go.tag = "MainCamera";
            go.transform.position = new Vector3(PlayerStart.x, 0f, -10f);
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

        // 전투 방: 트리거 상자 + RoomWaves. Foes는 바로 플레이할 때의 값이고, 동물 선택을 거쳐 오면 적 표로 바뀐다
        static void BuildBattleRoom()
        {
            var go = new GameObject("BattleRoom");
            go.transform.position = RoomCenter;
            var box = go.AddComponent<BoxCollider2D>();
            box.size = TriggerSize;
            box.isTrigger = true;
            var points = new GameObject("SpawnPoints").transform;
            points.SetParent(go.transform, false);
            for (int i = 0; i < SpawnPoints.Length; i++)
            {
                var point = new GameObject($"SpawnPoint_{i + 1}").transform;
                point.SetParent(points, false);
                point.position = SpawnPoints[i];
            }
            var so = new SerializedObject(go.AddComponent<RoomWaves>());
            so.FindProperty("_rules").objectReferenceValue = AssetDatabase.LoadAssetAtPath<WaveRules>(WaveRulesPath);
            so.FindProperty("_spawnPointRoot").objectReferenceValue = points;
            so.FindProperty("_ringPrefab").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>(RingPath).GetComponent<SpawnRing>();
            so.FindProperty("_roster").objectReferenceValue = AssetDatabase.LoadAssetAtPath<EnemyRoster>(RosterPath);
            so.FindProperty("_logToConsole").boolValue = true;
            SerializedProperty foes = so.FindProperty("_foes");
            foes.arraySize = DefaultFoes.Length;
            for (int i = 0; i < DefaultFoes.Length; i++)
                foes.GetArrayElementAtIndex(i).objectReferenceValue = EnemyTestPrefabBuilder.LoadEnemy(DefaultFoes[i]);
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        static void BuildDisplays(NavGrid grid)
        {
            var go = new GameObject("TestDisplay");
            var caption = new SerializedObject(go.AddComponent<TestSceneCaption>());
            caption.FindProperty("_playerLinked").boolValue = true;
            caption.ApplyModifiedPropertiesWithoutUndo();
            go.AddComponent<EnemyStateLabels>();
            var bars = new SerializedObject(go.AddComponent<EnemyHpBars>());
            bars.FindProperty("_rules").objectReferenceValue = EnemyTestDataBuilder.BuildStatusRules();
            bars.ApplyModifiedPropertiesWithoutUndo();
            var map = new SerializedObject(go.AddComponent<NavGridView>());
            map.FindProperty("_grid").objectReferenceValue = grid;
            map.ApplyModifiedPropertiesWithoutUndo();
            go.AddComponent<RunSetupTestDisplay>();
        }
    }
}
