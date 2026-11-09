using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using static AniWay.EnemyTestDataBuilder;

namespace AniWay
{
    /// <summary>메뉴 AniWay → 적 3종 더 만들기. 여우·큰길달리기새·코브라의 데이터와 프리팹을 만들고 시험 씬 Test_EnemyTypes의 F1 목록에 넣는다. 에디터 전용.
    /// 공격 종류는 이미 있는 것만 쓴다(근접 부채꼴·도약·돌진·투사체·직선). 값은 팀이 확정한 값이고, 거기에 없는 칸만 '초기값'이다(BALANCE.md 1-1장).
    /// 이미 있는 적의 프리팹·데이터와 플레이어 담당 씬은 건드리지 않는다.
    /// 다시 눌러도 같은 결과: 데이터는 없을 때만 만들고(인스펙터에서 바꾼 값 유지), 프리팹은 같은 경로에 덮어쓴다(.meta의 GUID 유지).</summary>
    static class EnemyRemainingBuilder
    {
        const string Title = "적 3종 더 만들기";

        [MenuItem("AniWay/적 3종 더 만들기(여우·큰길달리기새·코브라)")]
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
                var circle = EnemyTestPrefabBuilder.LoadSprite(EnemyTestSceneBuilder.CirclePath);
                var square = EnemyTestPrefabBuilder.LoadSprite(EnemyTestSceneBuilder.SquarePath);
                var pelletGo = AssetDatabase.LoadAssetAtPath<GameObject>(EnemyTestPrefabBuilder.PelletPath);
                var pellet = pelletGo != null ? pelletGo.GetComponent<EnemyProjectile>() : null;
                if (pellet == null) throw new System.InvalidOperationException("산탄 프리팹이 없다. 먼저 AniWay → 적 시험 씬 만들기를 누른다");
                var turtle = EnemyTestPrefabBuilder.LoadEnemy("Enemy_Turtle");
                var rhino = EnemyTestPrefabBuilder.LoadEnemy("Enemy_Rhino");
                var platypus = EnemyTestPrefabBuilder.LoadEnemy("Enemy_Platypus");
                var boss = EnemyTestPrefabBuilder.LoadEnemy("Enemy_TestBoss");

                // 시험 씬을 먼저 연다: 프리팹을 만들 때 잠깐 쓰는 오브젝트가 다른 씬에 섞이지 않게
                var scene = EditorSceneManager.OpenScene(EnemyTestSceneBuilder.ScenePath, OpenSceneMode.Single);
                var spawner = Object.FindFirstObjectByType<EnemyTestSpawner>();
                if (spawner == null) throw new System.InvalidOperationException("씬에 EnemyTestSpawner가 없다: " + EnemyTestSceneBuilder.ScenePath);

                var added = BuildPrefabs(pellet, circle, square, BuildStatusRules());
                EnemyTestSceneBuilder.SetSpawnerList(spawner, new[] { turtle, rhino, platypus, added[0], added[1], added[2], boss });
                if (!EditorSceneManager.SaveScene(scene))
                    throw new System.InvalidOperationException("씬을 저장하지 못했다: " + EnemyTestSceneBuilder.ScenePath);
                Debug.Log($"[{Title}] 완료 — ▶ 플레이 → Game 창 클릭 → fn+F1을 누를 때마다 거북이 → 코뿔소 → 오리너구리 → 여우 → 큰길달리기새 → 코브라 → 시험 보스");
            }
            catch (System.Exception e)
            {
                Debug.LogException(e);
                EditorUtility.DisplayDialog(Title, "만들지 못했습니다: " + e.Message + "\nConsole을 확인해 주세요.", "확인");
            }
        }

        /// <summary>프리팹 3개를 (여우, 큰길달리기새, 코브라) 순서로 만든다. 색은 눈으로 구분하려고 정한 초기값이다.
        /// 이미 애니메이션 프리팹이면 다시 만들지 않는다(동물 그림 담당의 애니메이션·몸 상자를 지우지 않게).</summary>
        public static EnemyBrain[] BuildPrefabs(EnemyProjectile pellet, Sprite circle, Sprite square, StatusRules rules)
        {
            var data = BuildData(pellet);
            return new[]
            {
                EnemyTestPrefabBuilder.BuildEnemyUnlessAnimated("Enemy_Fox", data[0], new Color(1f, 0.48f, 0.18f), circle, square, rules),
                EnemyTestPrefabBuilder.BuildEnemyUnlessAnimated("Enemy_Roadrunner", data[1], new Color(0.7f, 0.93f, 1f), circle, square, rules),
                EnemyTestPrefabBuilder.BuildEnemyUnlessAnimated("Enemy_Cobra", data[2], new Color(0.65f, 0.3f, 0.85f), circle, square, rules),
            };
        }

        /// <summary>적 데이터 3개와 공격 데이터 6개를 (여우, 큰길달리기새, 코브라) 순서로 돌려준다.</summary>
        public static EnemyData[] BuildData(EnemyProjectile pellet)
        {
            EnemyTestPrefabBuilder.EnsureFolder(AttackFolder);
            var difficulty = LoadOrCreate<EnemyDifficulty>(Folder, "EnemyDifficulty", ResetToDefaults);
            return new[] { Fox(difficulty), Roadrunner(difficulty), Cobra(pellet, difficulty) };
        }

        static EnemyData Fox(EnemyDifficulty difficulty)
        {
            var claw = LoadOrCreate<MeleeArcAttackData>(AttackFolder, "Attack_FoxClaw", a =>
            {
                ResetToDefaults(a);
                Common(a, "할퀴기", Element.Fire, damage: 4, telegraph: 0.6f, recovery: 0.5f, cooldown: 1.8f, minRange: 0f, maxRange: 2f);
                a.Radius = 1.8f;
                a.HalfAngle = 50f;
            });
            var leap = LoadOrCreate<LeapAttackData>(AttackFolder, "Attack_FoxFireLeap", a =>
            {
                ResetToDefaults(a);
                Common(a, "여우불 도약", Element.Fire, damage: 6, telegraph: 0.8f, recovery: 0.8f, cooldown: 6f, minRange: 3f, maxRange: 6f);
                a.LandRadius = 1.6f;
                a.MaxDistance = 6f;   // 초기값: 사거리 끝까지 뛰어갈 수 있게 같은 값으로
            });
            return Enemy("Enemy_Fox", "여우", Element.Fire, maxHp: 90, speed: 3.6f, stop: 1.5f, retreat: 0f, bodyRadius: 0.4f,
                attacks: new EnemyAttackData[] { claw, leap }, difficulty);
        }

        static EnemyData Roadrunner(EnemyDifficulty difficulty)
        {
            var peck = LoadOrCreate<MeleeArcAttackData>(AttackFolder, "Attack_RoadrunnerPeck", a =>
            {
                ResetToDefaults(a);
                Common(a, "쪼기", Element.Wind, damage: 3, telegraph: 0.5f, recovery: 0.4f, cooldown: 1.2f, minRange: 0f, maxRange: 1.6f);
                a.Radius = 1.5f;
                a.HalfAngle = 40f;
            });
            var galeDash = LoadOrCreate<ChargeAttackData>(AttackFolder, "Attack_RoadrunnerGaleDash", a =>
            {
                ResetToDefaults(a);
                Common(a, "칼바람 질주", Element.Wind, damage: 5, telegraph: 0.8f, recovery: 0.6f, cooldown: 4f, minRange: 2.5f, maxRange: 8f);
                a.Speed = 14f;
                a.Duration = 0.5f;
                a.WallStun = 1f;
                a.HitRadius = 0.7f;   // 초기값: 코뿔소 돌진과 같게
            });
            return Enemy("Enemy_Roadrunner", "큰길달리기새", Element.Wind, maxHp: 60, speed: 4.2f, stop: 3f, retreat: 0f, bodyRadius: 0.3f,
                attacks: new EnemyAttackData[] { peck, galeDash }, difficulty);
        }

        static EnemyData Cobra(EnemyProjectile pellet, EnemyDifficulty difficulty)
        {
            var fangShot = LoadOrCreate<ProjectileAttackData>(AttackFolder, "Attack_CobraFangShot", a =>
            {
                ResetToDefaults(a);
                Common(a, "독니 저격", Element.Poison, damage: 6, telegraph: 0.8f, recovery: 0.5f, cooldown: 2.8f, minRange: 3f, maxRange: 5.5f);
                a.Count = 1;
                a.Speed = 13f;
                a.MaxDistance = 6.5f;   // 초기값: 오리너구리 산탄처럼 사거리 끝 + 1m
                a.Prefab = pellet;    // 탄 프리팹은 산탄과 같이 쓴다
            });
            if (fangShot.Prefab == null) Fill(fangShot, () => fangShot.Prefab = pellet);
            var venomSpit = LoadOrCreate<LineAttackData>(AttackFolder, "Attack_CobraVenomSpit", a =>
            {
                ResetToDefaults(a);
                Common(a, "독 뿜기", Element.Poison, damage: 5, telegraph: 1f, recovery: 0.8f, cooldown: 6f, minRange: 0f, maxRange: 5f);
                a.Length = 6f;
                a.Width = 1.2f;
            });
            return Enemy("Enemy_Cobra", "코브라", Element.Poison, maxHp: 70, speed: 1.6f, stop: 5.5f, retreat: 0f, bodyRadius: 0.35f,
                attacks: new EnemyAttackData[] { fangShot, venomSpit }, difficulty);
        }
    }
}
