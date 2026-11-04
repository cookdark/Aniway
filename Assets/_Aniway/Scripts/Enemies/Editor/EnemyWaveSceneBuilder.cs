using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace AniWay
{
    /// <summary>메뉴 AniWay → 웨이브 시험 씬 만들기. 웨이브 규칙 데이터·고리 프리팹과 시험 씬 Test_EnemyWaves를 만든다. 에디터 전용.
    /// 방: 바깥 26 × 16m를 칸막이로 나눠 왼쪽은 대기 공간, 오른쪽이 전투 방이다. 칸막이 가운데 2m 틈으로 들어가면 웨이브가 시작한다.
    /// 다시 눌러도 같은 결과: 씬·프리팹은 같은 경로에 덮어쓰고(.meta의 GUID 유지), 규칙 데이터는 없을 때만 만든다(인스펙터에서 바꾼 값 유지).</summary>
    static class EnemyWaveSceneBuilder
    {
        const string Title = "웨이브 시험 씬 만들기";
        const string ScenePath = "Assets/_Aniway/Scenes/Test/Enemies/Test_EnemyWaves.unity";
        const string EnemyFolder = "Assets/_Aniway/Prefabs/Enemies";
        const string RingPath = EnemyFolder + "/SpawnRing.prefab";
        const string RulesPath = "Assets/_Aniway/ScriptableObjects/Enemies/WaveRules.asset";
        const string CirclePath = "Assets/_Aniway/Art/Enemies/Circle.png";
        const string SquarePath = "Assets/_Aniway/Art/Enemies/Square.png";

        static readonly string[] FoeFiles = { "Enemy_Turtle", "Enemy_Rhino", "Enemy_Platypus" };

        const float GameCameraSize = 5.625f;
        const int TestDamage = 30;   // F4 한 번: 거북이·오리너구리는 2번에 약해지고, 코뿔소는 4번에 약해진다
        static readonly Vector2 OuterSize = new Vector2(26f, 16f);
        static readonly Vector2 PlayerStart = new Vector2(-10f, 0f);

        // 트리거는 칸막이에서 1m 안쪽(x −5~12)부터 — 문을 잠글 때 플레이어가 문턱에 끼지 않게
        static readonly Vector2 RoomCenter = new Vector2(3.5f, 0f);
        static readonly Vector2 TriggerSize = new Vector2(17f, 14f);

        // 생성 지점 후보 8개. 첫 번째는 일부러 입구 바로 앞에 둔다 → 들어올 때는 플레이어와 4.5m가 안 되어 뽑히지 않는다
        static readonly Vector2[] SpawnPoints =
        {
            new Vector2(-3f, 0f), new Vector2(-1f, 5f), new Vector2(-1f, -5f), new Vector2(4f, 5f),
            new Vector2(4f, -5f), new Vector2(4f, 0f), new Vector2(9f, 3.5f), new Vector2(9f, -3.5f),
        };

        [MenuItem("AniWay/웨이브 시험 씬 만들기")]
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
                var circle = EnemyTestPrefabBuilder.LoadSprite(CirclePath);
                var square = EnemyTestPrefabBuilder.LoadSprite(SquarePath);
                foreach (string layer in new[] { "Player", "Enemy", "Wall" }) EnemyTestPrefabBuilder.Layer(layer);
                LoadFoes();

                var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                // 새 씬을 열면 Unity가 쓰지 않는 에셋을 메모리에서 내려, 그 전에 읽은 프리팹의 참조가 끊길 수 있다 → 씬에 넣을 프리팹은 여기서 다시 읽는다
                var foes = LoadFoes();
                var rules = LoadOrCreateRules();
                var ring = BuildRingPrefab();

                BuildCamera();
                new GameObject("Global Light 2D").AddComponent<Light2D>().lightType = Light2D.LightType.Global;
                BuildWalls(square);
                var grid = BuildNavGrid();
                BuildTestPlayer(circle);
                var room = BuildRoom(rules, foes, ring);
                BuildSpawner(foes);
                BuildDisplays(grid, room);

                if (!EditorSceneManager.SaveScene(scene, ScenePath))
                    throw new System.InvalidOperationException("씬을 저장하지 못했다: " + ScenePath);
                Debug.Log($"[{Title}] 완료 — ▶ 플레이 → Game 창 클릭 → D로 오른쪽 틈을 지나 방에 들어간다. fn+F1 적 추가(방의 남은 적에는 세지 않음) · fn+F3 모두 삭제 · fn+F4 피해 {TestDamage} · fn+F5 정화 · fn+F10 방 전체 보기");
            }
            catch (System.Exception e)
            {
                Debug.LogException(e);
                EditorUtility.DisplayDialog(Title, "만들지 못했습니다: " + e.Message + "\nConsole을 확인해 주세요.", "확인");
            }
        }

        static string FoePath(int index) => $"{EnemyFolder}/{FoeFiles[index]}.prefab";

        // 적 프리팹 3개를 읽는다. 못 찾으면 찾아본 경로를 알리고 멈춘다
        static EnemyBrain[] LoadFoes()
        {
            var foes = new EnemyBrain[FoeFiles.Length];
            for (int i = 0; i < foes.Length; i++)
            {
                var go = AssetDatabase.LoadAssetAtPath<GameObject>(FoePath(i));
                foes[i] = go != null ? go.GetComponent<EnemyBrain>() : null;
                if (foes[i] == null) throw new System.InvalidOperationException($"EnemyBrain이 붙은 적 프리팹을 찾지 못했다: {FoePath(i)}");
            }
            return foes;
        }

        // 적 프리팹 목록 칸을 채운다. 참조가 끊겨 칸이 비면 어느 프리팹인지 알리고 씬을 저장하기 전에 멈춘다
        static void SetFoeList(SerializedProperty list, EnemyBrain[] foes)
        {
            list.arraySize = foes.Length;
            for (int i = 0; i < foes.Length; i++)
            {
                var slot = list.GetArrayElementAtIndex(i);
                slot.objectReferenceValue = foes[i];
                if (slot.objectReferenceValue == null)
                    throw new System.InvalidOperationException($"{list.name}의 {i + 1}번째 칸을 채우지 못했다: {FoePath(i)}");
            }
        }

        static WaveRules LoadOrCreateRules()
        {
            var rules = AssetDatabase.LoadAssetAtPath<WaveRules>(RulesPath);
            if (rules != null) return rules;
            rules = ScriptableObject.CreateInstance<WaveRules>();
            AssetDatabase.CreateAsset(rules, RulesPath);
            return rules;
        }

        // 고리 프리팹: 선(LineRenderer)의 재질은 스프라이트 기본 재질을 쓴다 — 빛은 Global Light 2D가 고르게 준다
        static SpawnRing BuildRingPrefab()
        {
            var go = new GameObject("SpawnRing");
            var sprite = go.AddComponent<SpriteRenderer>();
            Material material = sprite.sharedMaterial;
            Object.DestroyImmediate(sprite);

            var line = go.AddComponent<LineRenderer>();
            line.sharedMaterial = material;
            line.startWidth = line.endWidth = 0.08f;
            line.startColor = line.endColor = new Color(0.62f, 0.3f, 0.85f);
            line.sortingOrder = -1;                                     // 벽(−3)·거리 지도(−2)보다 위, 적 몸(0)보다 아래
            go.AddComponent<SpawnRing>();

            var prefab = PrefabUtility.SaveAsPrefabAsset(go, RingPath, out bool ok);
            Object.DestroyImmediate(go);
            if (!ok || prefab == null) throw new System.InvalidOperationException("프리팹을 저장하지 못했다: " + RingPath);
            return prefab.GetComponent<SpawnRing>();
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

        // 바깥벽 4개 + 칸막이 2조각(x −7~−6). 가운데 y −1~1이 입구다. 가장자리를 1m 칸 경계에 맞춰 거리 지도의 막힌 칸과 딱 맞는다
        static void BuildWalls(Sprite square)
        {
            int layer = EnemyTestPrefabBuilder.Layer("Wall");
            var parent = new GameObject("Walls").transform;
            Wall(parent, "Wall_Top", new Vector2(0f, 7.5f), new Vector2(26f, 1f), square, layer);
            Wall(parent, "Wall_Bottom", new Vector2(0f, -7.5f), new Vector2(26f, 1f), square, layer);
            Wall(parent, "Wall_Left", new Vector2(-12.5f, 0f), new Vector2(1f, 14f), square, layer);
            Wall(parent, "Wall_Right", new Vector2(12.5f, 0f), new Vector2(1f, 14f), square, layer);
            Wall(parent, "Divider_Top", new Vector2(-6.5f, 4f), new Vector2(1f, 6f), square, layer);
            Wall(parent, "Divider_Bottom", new Vector2(-6.5f, -4f), new Vector2(1f, 6f), square, layer);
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
            sr.sortingOrder = -3;
            go.AddComponent<BoxCollider2D>().size = unit;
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

        // 방 오브젝트: 트리거 상자 + RoomWaves. 생성 지점은 자식 SpawnPoints 아래에 둔다
        static RoomWaves BuildRoom(WaveRules rules, EnemyBrain[] foes, SpawnRing ring)
        {
            var go = new GameObject("BattleRoom");
            go.transform.position = RoomCenter;
            var box = go.AddComponent<BoxCollider2D>();
            box.size = TriggerSize;
            box.isTrigger = true;                                       // 몸을 막지 않고, 들어온 것만 안다
            var points = new GameObject("SpawnPoints").transform;
            points.SetParent(go.transform, false);
            for (int i = 0; i < SpawnPoints.Length; i++)
            {
                var point = new GameObject($"SpawnPoint_{i + 1}").transform;
                point.SetParent(points, false);
                point.position = SpawnPoints[i];
            }

            var room = go.AddComponent<RoomWaves>();
            var so = new SerializedObject(room);
            so.FindProperty("_rules").objectReferenceValue = rules;
            so.FindProperty("_spawnPointRoot").objectReferenceValue = points;
            so.FindProperty("_ringPrefab").objectReferenceValue = ring;
            so.FindProperty("_logToConsole").boolValue = true;
            SetFoeList(so.FindProperty("_foes"), foes);
            so.ApplyModifiedPropertiesWithoutUndo();
            return room;
        }

        // 시험 키. F1로 만든 적은 방이 내보낸 적이 아니라서 '남은 적'과 다음 웨이브 조건에 세지 않는다
        static void BuildSpawner(EnemyBrain[] foes)
        {
            var spawner = new GameObject("EnemySpawner").AddComponent<EnemyTestSpawner>();
            var so = new SerializedObject(spawner);
            so.FindProperty("_testDamage").intValue = TestDamage;
            SetFoeList(so.FindProperty("_enemyPrefabs"), foes);
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        static void BuildDisplays(NavGrid grid, RoomWaves room)
        {
            var go = new GameObject("TestDisplay");
            go.AddComponent<TestSceneCaption>();
            go.AddComponent<EnemyStateLabels>();
            var bars = new SerializedObject(go.AddComponent<EnemyHpBars>());
            bars.FindProperty("_rules").objectReferenceValue = EnemyTestDataBuilder.BuildStatusRules();
            bars.ApplyModifiedPropertiesWithoutUndo();
            var map = new SerializedObject(go.AddComponent<NavGridView>());
            map.FindProperty("_grid").objectReferenceValue = grid;
            map.ApplyModifiedPropertiesWithoutUndo();
            var waves = new SerializedObject(go.AddComponent<RoomWavesTestDisplay>());
            waves.FindProperty("_room").objectReferenceValue = room;
            waves.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
