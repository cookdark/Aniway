using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace AniWay
{
    /// <summary>메뉴 AniWay → 이동 시험 코스 만들기. 이동 규칙 데이터를 만들고, 적 데이터에 몸 반지름을 넣고, 시험 씬 Test_EnemyMoveCourse를 만든다. 에디터 전용.
    /// 코스: 방 4개를 폭 1m → 1.5m → 2m 통로가 잇는다. 둘째 방에 ㄱ자 벽, 셋째 방에 기둥, 마지막 방에 플레이어가 숨을 벽이 있다. 아래쪽의 3m 길은 시험 보스용이다.
    /// 다시 눌러도 같은 결과: 씬은 같은 경로에 덮어쓰고, 데이터는 비어 있는 칸만 채운다(인스펙터에서 바꾼 값 유지).</summary>
    static class EnemyMoveCourseBuilder
    {
        const string Title = "이동 시험 코스 만들기";
        const string ScenePath = "Assets/_Aniway/Scenes/Test/Enemies/Test_EnemyMoveCourse.unity";
        const string DataFolder = "Assets/_Aniway/ScriptableObjects/Enemies";
        const string PrefabFolder = "Assets/_Aniway/Prefabs/Enemies";
        const string CirclePath = "Assets/_Aniway/Art/Enemies/Circle.png";
        const string SquarePath = "Assets/_Aniway/Art/Enemies/Square.png";
        const float GameCameraSize = 5.625f;

        static readonly Vector2 OuterSize = new Vector2(44f, 24f);
        static readonly Vector2 PlayerStart = new Vector2(18f, 5.5f);

        // 데이터 파일 이름과 처음 몸 반지름(비어 있을 때만 넣는다)
        static readonly (string file, float radius)[] Bodies =
        {
            ("Enemy_Turtle", 0.45f), ("Enemy_Rhino", 0.45f), ("Enemy_Platypus", 0.35f), ("Enemy_Fox", 0.4f),
            ("Enemy_Roadrunner", 0.3f), ("Enemy_Cobra", 0.35f), ("Enemy_TestBoss", 0.8f), ("Enemy_Temp", 0.35f),
        };

        // 코스에 놓는 적과 자리. 모두 첫째 방에서 출발한다
        static readonly (string file, Vector2 at)[] Starts =
        {
            ("Enemy_Turtle", new Vector2(-19f, 9f)), ("Enemy_Rhino", new Vector2(-16f, 9f)), ("Enemy_Platypus", new Vector2(-19f, 6f)),
            ("Enemy_Fox", new Vector2(-16f, 6f)), ("Enemy_Roadrunner", new Vector2(-19f, 3f)), ("Enemy_Cobra", new Vector2(-16f, 3f)),
            ("Enemy_TestBoss", new Vector2(-15.5f, 0.5f)),
        };

        // 벽: 이름, x 범위, y 범위. 가장자리는 1m 칸 경계에 맞춘다(폭 1.5m 통로의 아래 벽만 일부러 칸 가운데에 걸친다)
        static readonly (string name, float xMin, float xMax, float yMin, float yMax)[] Walls =
        {
            ("Wall_Top", -22f, 22f, 11f, 12f), ("Wall_Bottom", -22f, 22f, -12f, -11f),
            ("Wall_Left", -22f, -21f, -11f, 11f), ("Wall_Right", 21f, 22f, -11f, 11f),
            ("Block_Middle", -18f, 18f, -8f, -1f),                                           // 위쪽 방들과 아래쪽 3m 길을 나눈다
            ("Corridor1m_Low", -13f, -10f, -1f, 5f), ("Corridor1m_High", -13f, -10f, 6f, 11f),      // 폭 1m: y 5~6
            ("Corridor1_5m_Low", -2f, 1f, -1f, 4.5f), ("Corridor1_5m_High", -2f, 1f, 6f, 11f),      // 폭 1.5m: y 4.5~6
            ("Corridor2m_Low", 9f, 12f, -1f, 5f), ("Corridor2m_High", 9f, 12f, 7f, 11f),            // 폭 2m: y 5~7
            ("L_Side", -7f, -6f, 2f, 8f), ("L_Top", -7f, -3f, 7f, 8f),                              // ㄱ자 모서리
            ("Pillar", 4f, 6f, 4f, 7f),                                                             // 기둥
            ("HideWall", 15f, 16f, 2f, 9f),                                                         // 플레이어가 숨는 벽
        };

        [MenuItem("AniWay/이동 시험 코스 만들기")]
        static void Build()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                EditorUtility.DisplayDialog(Title, "플레이를 멈춘 뒤에 다시 눌러 주세요.", "확인");
                return;
            }
            // 저장 안 한 씬이 있으면 먼저 저장할지 묻는다. '취소'를 누르면 아무것도 하지 않는다
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            try
            {
                // 필요한 것부터 확인한다. 없으면 아무것도 바꾸기 전에 멈춘다
                foreach (string layer in new[] { "Player", "Enemy", "Wall" }) EnemyTestPrefabBuilder.Layer(layer);
                EnemyTestPrefabBuilder.LoadSprite(CirclePath);
                EnemyTestPrefabBuilder.LoadSprite(SquarePath);
                foreach (var body in Bodies) LoadData(body.file);
                foreach (var start in Starts) LoadPrefab(start.file);

                var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                // 새 씬을 열면 Unity가 쓰지 않는 에셋을 메모리에서 내려 참조가 끊길 수 있다 → 씬에 넣을 것은 여기서 읽는다
                var circle = EnemyTestPrefabBuilder.LoadSprite(CirclePath);
                var square = EnemyTestPrefabBuilder.LoadSprite(SquarePath);
                var statusRules = EnemyTestDataBuilder.BuildStatusRules();
                FillBodyData(EnemyTestDataBuilder.LoadOrCreateMoveRules());
                SyncPrefabBodies(circle, square, statusRules);

                BuildCamera();
                new GameObject("Global Light 2D").AddComponent<Light2D>().lightType = Light2D.LightType.Global;
                BuildWalls(square);
                var grid = BuildNavGrid();
                BuildTestPlayer(circle);
                BuildSpawner();
                BuildDisplays(grid, statusRules);
                foreach (var start in Starts)
                {
                    var go = (GameObject)PrefabUtility.InstantiatePrefab(LoadPrefab(start.file).gameObject);
                    go.transform.position = start.at;
                }

                if (!EditorSceneManager.SaveScene(scene, ScenePath))
                    throw new System.InvalidOperationException("씬을 저장하지 못했다: " + ScenePath);
                Debug.Log($"[{Title}] 완료 — ▶ 플레이 → Game 창 클릭 → fn+F10 방 전체 보기. 적이 첫째 방에서 통로를 지나 마지막 방으로 온다. 위쪽에 끼임·막힌 탄·벽 박힘의 수와 도착한 적이 보인다");
            }
            catch (System.Exception e)
            {
                Debug.LogException(e);
                EditorUtility.DisplayDialog(Title, "만들지 못했습니다: " + e.Message + "\nConsole을 확인해 주세요.", "확인");
            }
        }

        static EnemyData LoadData(string file)
        {
            string path = $"{DataFolder}/{file}.asset";
            var data = AssetDatabase.LoadAssetAtPath<EnemyData>(path);
            if (data == null) throw new System.InvalidOperationException("적 데이터를 찾지 못했다: " + path);
            return data;
        }

        static EnemyBrain LoadPrefab(string file)
        {
            string path = $"{PrefabFolder}/{file}.prefab";
            var go = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            var brain = go != null ? go.GetComponent<EnemyBrain>() : null;
            if (brain == null) throw new System.InvalidOperationException("EnemyBrain이 붙은 적 프리팹을 찾지 못했다: " + path);
            return brain;
        }

        // 적 데이터의 비어 있는 칸(몸 반지름·이동 규칙)만 채운다
        static void FillBodyData(EnemyMoveRules rules)
        {
            foreach (var body in Bodies)
            {
                var data = LoadData(body.file);
                if (data.BodyRadius <= 0f) EnemyTestDataBuilder.Fill(data, () => data.BodyRadius = body.radius);
                if (data.MoveRules == null) EnemyTestDataBuilder.Fill(data, () => data.MoveRules = rules);
            }
        }

        // 프리팹의 몸이 데이터와 다르면 같은 경로에 다시 만든다(지금은 코뿔소만). 실행 중에는 EnemyBrain이 어차피 데이터 값을 쓰지만, Inspector에서도 같게 보이려고
        static void SyncPrefabBodies(Sprite circle, Sprite square, StatusRules statusRules)
        {
            foreach (var body in Bodies)
            {
                if (body.file == "Enemy_Temp") continue;   // 옛 시험 적은 구조가 달라 다시 만들지 않는다
                var data = LoadData(body.file);
                var prefab = LoadPrefab(body.file);
                if (prefab.TryGetComponent(out BoxCollider2D _)) continue;
                var collider = prefab.GetComponent<CircleCollider2D>();
                if (collider != null && Mathf.Abs(collider.radius - data.BodyRadius) < 0.001f) continue;
                var sprite = prefab.transform.Find("Body").GetComponent<SpriteRenderer>();
                EnemyTestPrefabBuilder.BuildEnemy(body.file, data, sprite.color, circle, square, statusRules);
            }
        }

        static void BuildCamera()
        {
            var go = new GameObject("Main Camera");
            go.tag = "MainCamera";
            go.transform.position = new Vector3(0f, 0f, -10f);
            var cam = go.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = GameCameraSize;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.12f, 0.13f, 0.16f);
            go.AddComponent<AudioListener>();
            var rig = new SerializedObject(go.AddComponent<RoomCamera>());
            rig.FindProperty("_roomSize").vector2Value = OuterSize;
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
            var grid = new GameObject("NavGrid").AddComponent<NavGrid>();
            var so = new SerializedObject(grid);
            so.FindProperty("_size").vector2Value = OuterSize;
            so.FindProperty("_cellSize").floatValue = 1f;
            so.FindProperty("_wallLayers").intValue = LayerMask.GetMask("Wall");
            so.ApplyModifiedPropertiesWithoutUndo();
            return grid;
        }

        static void BuildTestPlayer(Sprite circle)
        {
            var go = new GameObject("TestPlayer");
            go.tag = "Player";
            go.layer = EnemyTestPrefabBuilder.Layer("Player");
            go.transform.position = PlayerStart;
            go.transform.localScale = Vector3.one * (0.8f / circle.bounds.size.x);   // 지름 0.8m
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = circle;
            sr.color = new Color(0.4f, 0.95f, 0.5f);
            var rb = go.AddComponent<Rigidbody2D>();
            rb.gravityScale = 0f;
            rb.constraints = RigidbodyConstraints2D.FreezeRotation;
            rb.interpolation = RigidbodyInterpolation2D.Interpolate;
            go.AddComponent<CircleCollider2D>().radius = circle.bounds.extents.x;
            go.AddComponent<TestPlayerDummy>();
        }

        // 시험 키. F1로는 코스에 놓은 적을 차례로 더 만들 수 있다
        static void BuildSpawner()
        {
            var spawner = new GameObject("EnemySpawner").AddComponent<EnemyTestSpawner>();
            var so = new SerializedObject(spawner);
            var list = so.FindProperty("_enemyPrefabs");
            list.arraySize = Starts.Length;
            for (int i = 0; i < Starts.Length; i++)
                list.GetArrayElementAtIndex(i).objectReferenceValue = LoadPrefab(Starts[i].file);
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        static void BuildDisplays(NavGrid grid, StatusRules statusRules)
        {
            var go = new GameObject("TestDisplay");
            go.AddComponent<TestSceneCaption>();
            go.AddComponent<EnemyStateLabels>();
            var bars = new SerializedObject(go.AddComponent<EnemyHpBars>());
            bars.FindProperty("_rules").objectReferenceValue = statusRules;
            bars.ApplyModifiedPropertiesWithoutUndo();
            var map = new SerializedObject(go.AddComponent<NavGridView>());
            map.FindProperty("_grid").objectReferenceValue = grid;
            map.ApplyModifiedPropertiesWithoutUndo();
            go.AddComponent<EnemyMoveCourseDisplay>();
        }
    }
}
