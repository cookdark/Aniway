using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace AniWay
{
    /// <summary>메뉴 AniWay → 적 시험 씬 만들기. 적 3종(거북이·코뿔소·오리너구리)과 시험 보스의 데이터·프리팹, 시험 씬 Test_EnemyTypes를 한 번에 만든다.
    /// 시험 방: 바닥 24 × 14m + 둘레 벽 + 가운데 기둥 3개 + ㄱ자 벽. 게임 카메라(F10 방 전체 보기)와 Game 창 시험 화면 표시(안내·상태 글자 F8·HP 바와 피해 숫자·거리 지도 F9)도 놓는다.
    /// 다시 눌러도 같은 결과: 씬·프리팹은 같은 경로에 덮어쓰고(.meta의 GUID 유지), 데이터는 없을 때만 만든다(인스펙터에서 바꾼 값 유지).
    /// 에디터 전용(Editor 폴더 — 게임 빌드에 안 들어간다). 새 씬은 Build Settings에 넣지 않는다(공용 설정 파일을 건드리지 않으려고).</summary>
    static class EnemyTestSceneBuilder
    {
        public const string SceneFolder = "Assets/_Aniway/Scenes/Test/Enemies";
        const string ScenePath = SceneFolder + "/Test_EnemyTypes.unity";
        const string CirclePath = "Assets/_Aniway/Art/Enemies/Circle.png";
        const string SquarePath = "Assets/_Aniway/Art/Enemies/Square.png";
        const string Title = "적 시험 씬 만들기";

        // 방: 걷는 바닥 24 × 14m(이전 프로토타입 전투 방의 안쪽 크기) + 둘레 벽 두께 1m. 가운데는 (0, 0)
        const float FloorWidth = 24f, FloorHeight = 14f, WallThickness = 1f;
        const float GameCameraSize = 5.625f;   // 화면 세로 11.25m · 16:9에서 가로 20m
        static Vector2 RoomOuterSize => new Vector2(FloorWidth + WallThickness * 2f, FloorHeight + WallThickness * 2f);   // 26 × 16m

        /// <summary>플레이어가 시작하는 자리: ㄱ자 벽 안쪽. 적이 벽을 돌아오는 것을 바로 볼 수 있다.</summary>
        public static readonly Vector2 PlayerStart = new Vector2(-6f, 1f);

        [MenuItem("AniWay/적 시험 씬 만들기")]
        static void Build() => BuildScene(Title, ScenePath, BuildTestPlayer, false,
            "WASD 이동 · Space 대시 · R 되살리기 · F1 생성(⇧ 넘기기) · F2 마비 · F3 삭제 · F4 피해 10 · F5 정화 · F6 상태 효과 고르기 · F7 걸기(⇧ 약한) · F8 상태 글자 · F9 거리 지도 · F10 방 전체 보기");

        /// <summary>시험 씬 하나를 처음부터 만들어 저장한다. 두 메뉴(적 시험 씬 · 적+플레이어 연결 씬)가 같이 쓰고, 플레이어 자리에 놓는 것(placePlayer)만 다르다.</summary>
        public static void BuildScene(string title, string scenePath, System.Action<Sprite> placePlayer, bool playerLinked, string keys)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                EditorUtility.DisplayDialog(title, "플레이를 멈춘 뒤에 다시 눌러 주세요.", "확인");
                return;
            }
            // 저장 안 한 씬이 있으면 먼저 저장할지 묻는다. '취소'를 누르면 아무것도 하지 않는다
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            try
            {
                // 필요한 것(그림·층)부터 확인한다. 없으면 아무것도 바꾸기 전에 멈춘다
                var circle = EnemyTestPrefabBuilder.LoadSprite(CirclePath);
                var square = EnemyTestPrefabBuilder.LoadSprite(SquarePath);
                foreach (var layer in new[] { "Player", "Enemy", "EnemyProjectile", "Wall" }) EnemyTestPrefabBuilder.Layer(layer);

                // 빈 새 씬에서 시작한다(프리팹을 만들 때 잠깐 쓰는 오브젝트가 열려 있던 씬에 섞이지 않게)
                var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

                // 순서: 투사체 프리팹 → 데이터(투사체를 가리킴) → 적 프리팹(데이터·상태 효과 규칙을 가리킴) → 씬(적 프리팹을 놓음)
                var pellet = EnemyTestPrefabBuilder.BuildPellet(circle);
                var waterDrop = EnemyTestPrefabBuilder.BuildWaterDrop(circle, square);
                var rules = EnemyTestDataBuilder.BuildStatusRules();
                var data = EnemyTestDataBuilder.BuildAll(pellet, waterDrop);
                var enemies = new[]
                {
                    EnemyTestPrefabBuilder.BuildEnemy("Enemy_Turtle", data[0], new Color(0.3f, 0.6f, 1f), 0.45f, circle, square, rules),
                    EnemyTestPrefabBuilder.BuildEnemy("Enemy_Rhino", data[1], new Color(0.62f, 0.45f, 0.3f), 0.5f, circle, square, rules),
                    EnemyTestPrefabBuilder.BuildEnemy("Enemy_Platypus", data[2], new Color(1f, 0.85f, 0.25f), 0.35f, circle, square, rules),
                };
                // 시험 보스(초기값): 경직 게이지·자기 속성 면역 확인용. 씬에는 놓지 않고 F1 목록 맨 끝에 둔다(시연 녹화 때 방을 깨끗하게)
                var boss = EnemyTestPrefabBuilder.BuildEnemy("Enemy_TestBoss", data[3], new Color(1f, 0.35f, 0.25f), 0.8f, circle, square, rules);

                BuildCamera();
                BuildLight();
                BuildRoom(square);
                var grid = BuildNavGrid();
                placePlayer(circle);
                BuildSpawner(new[] { enemies[0], enemies[1], enemies[2], boss });
                BuildDisplays(grid, rules, playerLinked);
                Place(enemies[0], new Vector2(8f, 3.5f));
                Place(enemies[1], new Vector2(8f, -3.5f));
                Place(enemies[2], new Vector2(5f, 0f));

                EnemyTestPrefabBuilder.EnsureFolder(SceneFolder);
                if (!EditorSceneManager.SaveScene(scene, scenePath))
                    throw new System.InvalidOperationException("씬을 저장하지 못했다: " + scenePath);
                Debug.Log($"[{title}] 완료: {scenePath} — ▶ 플레이 → Game 창 클릭 → {keys} (Mac은 fn과 같이)");
            }
            catch (System.Exception e)
            {
                Debug.LogException(e);
                EditorUtility.DisplayDialog(title, "만들지 못했습니다: " + e.Message + "\nConsole을 확인해 주세요.", "확인");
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
            rig.FindProperty("_roomSize").vector2Value = RoomOuterSize;
            rig.FindProperty("_gameSize").floatValue = GameCameraSize;
            rig.ApplyModifiedPropertiesWithoutUndo();
        }

        // URP 2D의 기본 스프라이트 재질은 빛을 받는다 → 전체를 고르게 밝히는 전역 빛 하나
        static void BuildLight()
        {
            var light = new GameObject("Global Light 2D").AddComponent<Light2D>();
            light.lightType = Light2D.LightType.Global;
        }

        // 바깥벽 4개(안쪽 24 × 14m) + 가운데 기둥 3개(2 × 2m) + ㄱ자 벽 1개(왼쪽). 모든 벽 가장자리를 1m 칸 경계에 맞춰서
        // 거리 지도의 막힌 칸이 벽 그림과 딱 맞는다.
        // ㄱ자 벽 안쪽(왼쪽 아래)에 숨으면 적이 벽 끝(아래 5m 틈·위 2m 틈)을 돌아온다 — 길찾기 장면.
        // 기둥·바깥벽 1~2m 앞에서 코뿔소 돌진을 옆으로 피하면 코뿔소가 벽에 박힌다 — 빈틈 장면
        static void BuildRoom(Sprite square)
        {
            int layer = EnemyTestPrefabBuilder.Layer("Wall");
            var parent = new GameObject("Walls").transform;
            float wallX = (FloorWidth + WallThickness) * 0.5f, wallY = (FloorHeight + WallThickness) * 0.5f;
            Wall(parent, "Wall_Top", new Vector2(0f, wallY), new Vector2(RoomOuterSize.x, WallThickness), square, layer);
            Wall(parent, "Wall_Bottom", new Vector2(0f, -wallY), new Vector2(RoomOuterSize.x, WallThickness), square, layer);
            Wall(parent, "Wall_Left", new Vector2(-wallX, 0f), new Vector2(WallThickness, FloorHeight), square, layer);
            Wall(parent, "Wall_Right", new Vector2(wallX, 0f), new Vector2(WallThickness, FloorHeight), square, layer);
            Wall(parent, "Wall_L_Top", new Vector2(-5.5f, 4.5f), new Vector2(5f, 1f), square, layer);    // ㄱ의 가로: x −8~−3, y 4~5
            Wall(parent, "Wall_L_Side", new Vector2(-3.5f, 1.5f), new Vector2(1f, 7f), square, layer);   // ㄱ의 세로: x −4~−3, y −2~5
            Wall(parent, "Pillar_1", new Vector2(2f, 4f), new Vector2(2f, 2f), square, layer);
            Wall(parent, "Pillar_2", new Vector2(2f, -4f), new Vector2(2f, 2f), square, layer);
            Wall(parent, "Pillar_3", new Vector2(7f, 0f), new Vector2(2f, 2f), square, layer);
        }

        static void Wall(Transform parent, string name, Vector2 center, Vector2 size, Sprite square, int layer)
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
            sr.sortingOrder = -3;                                      // 거리 지도(−2)·예고 그림(−1)이 벽 위에 보이게
            go.AddComponent<BoxCollider2D>().size = unit;              // 그림 크기와 같게(크기는 Scale이 맡는다)
        }

        static NavGrid BuildNavGrid()
        {
            var grid = new GameObject("NavGrid").AddComponent<NavGrid>();
            var so = new SerializedObject(grid);
            so.FindProperty("_size").vector2Value = RoomOuterSize;           // 바깥벽까지 덮는다
            so.FindProperty("_cellSize").floatValue = 1f;
            so.FindProperty("_wallLayers").intValue = LayerMask.GetMask("Wall");
            so.ApplyModifiedPropertiesWithoutUndo();
            return grid;
        }

        // 시험용 플레이어 대역: Player 태그·층, WASD 이동·Space 대시, 맞으면 Console에 적는다. ㄱ자 벽 안쪽에서 시작한다(적이 벽을 돌아온다)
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

        static void BuildSpawner(EnemyBrain[] prefabs)
        {
            var spawner = new GameObject("EnemySpawner").AddComponent<EnemyTestSpawner>();
            var so = new SerializedObject(spawner);
            var list = so.FindProperty("_enemyPrefabs");
            list.arraySize = prefabs.Length;
            for (int i = 0; i < prefabs.Length; i++) list.GetArrayElementAtIndex(i).objectReferenceValue = prefabs[i];
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // Game 창 시험 화면 표시(녹화용) 한 오브젝트: 오른쪽 위 안내 · 머리 위 상태 글자(F8) · HP 바와 피해 숫자 · 거리 지도(F9)
        static void BuildDisplays(NavGrid grid, StatusRules rules, bool playerLinked)
        {
            var go = new GameObject("TestDisplay");
            var caption = new SerializedObject(go.AddComponent<TestSceneCaption>());
            caption.FindProperty("_playerLinked").boolValue = playerLinked;
            caption.ApplyModifiedPropertiesWithoutUndo();
            go.AddComponent<EnemyStateLabels>();
            var bars = new SerializedObject(go.AddComponent<EnemyHpBars>());
            bars.FindProperty("_rules").objectReferenceValue = rules;
            bars.ApplyModifiedPropertiesWithoutUndo();
            var map = new SerializedObject(go.AddComponent<NavGridView>());
            map.FindProperty("_grid").objectReferenceValue = grid;
            map.ApplyModifiedPropertiesWithoutUndo();
        }

        // 프리팹과 연결된 채로 씬에 놓는다(프리팹을 고치면 씬의 적도 같이 바뀐다)
        static void Place(EnemyBrain prefab, Vector2 at)
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab.gameObject);
            go.transform.position = at;
        }
    }
}
