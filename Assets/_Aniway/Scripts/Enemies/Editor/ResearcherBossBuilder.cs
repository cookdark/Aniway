using System.Linq;
using UnityEditor;
using UnityEngine;
using static AniWay.EnemyTestDataBuilder;

namespace AniWay
{
    /// <summary>연구원 보스의 데이터와 프리팹을 만든다. 에디터 전용. 명세서에 없는 값은 시험값이다(BALANCE.md 4장).
    /// 다시 눌러도 같은 결과: 데이터는 없을 때만 만들고(인스펙터에서 바꾼 값 유지), 프리팹은 같은 경로에 덮어쓴다(.meta의 GUID 유지).</summary>
    static class ResearcherBossBuilder
    {
        const string BossDataFolder = Folder + "/Boss";
        const string PrefabFolder = "Assets/_Aniway/Prefabs/Enemies";
        const string BossPrefabFolder = PrefabFolder + "/Boss";
        const string MotionFolder = "Assets/_Aniway/Animation/Enemies/Researcher";
        const string PurificationPath = "Assets/_Aniway/ScriptableObjects/Player/PlayerPurification_Test.asset";
        const string WaveRulesPath = Folder + "/WaveRules.asset";
        const string RingPath = PrefabFolder + "/SpawnRing.prefab";
        const string DroneArtPath = "Assets/_Aniway/Art/Fx/Drone/DroneMove.png";
        const int TelegraphCount = 3;   // 주사기 3줄을 한꺼번에 그린다

        /// <summary>필요한 기존 파일을 확인한다. 없으면 아무것도 바꾸기 전에 멈춘다.</summary>
        public static void CheckRequirements()
        {
            foreach (string path in new[] { PurificationPath, WaveRulesPath, RingPath })
                if (AssetDatabase.LoadMainAssetAtPath(path) == null) throw new System.InvalidOperationException("찾지 못했다: " + path);
            BossFxBuilder.CheckRequirements();
        }

        /// <summary>데이터와 프리팹을 모두 만들고 보스 프리팹을 돌려준다.</summary>
        public static BossBrain BuildAll(Sprite circle, Sprite square)
        {
            EnemyTestPrefabBuilder.EnsureFolder(BossDataFolder);
            EnemyTestPrefabBuilder.EnsureFolder(BossPrefabFolder);
            var statusRules = BuildStatusRules();
            var moveRules = LoadOrCreateMoveRules();

            var drone = BuildDrone(circle, square, statusRules, moveRules);
            var patterns = new BossPatternData[]
            {
                BuildSyringePattern(circle), BuildDevicePattern(circle), BuildGasPattern(circle, square), BuildSummonPattern(drone),
            };
            var fx = BossFxBuilder.LoadOrCreateData(BossDataFolder, circle, square);
            var settings = BuildSettings(patterns, BuildPillarPrefab(circle), fx);
            var data = LoadOrCreate<EnemyData>(Folder, "Enemy_Researcher", d =>
            {
                ResetToDefaults(d);
                d.DisplayName = "연구원";
                d.Element = Element.None;
                d.MaxHp = 1050;
                d.MoveSpeed = 2.2f;
                d.BodyRadius = 0.5f;
                d.IsBoss = true;
                d.MoveRules = moveRules;
            });
            return BuildBossPrefab(data, settings, statusRules, circle, square);
        }

        // 드론은 일반 잡몹 두뇌를 쓴다. WeakenRatio 0 = 약해지지 않아서 정화할 수 없고 비틀거리지도 않는다
        static EnemyBrain BuildDrone(Sprite circle, Sprite square, StatusRules statusRules, EnemyMoveRules moveRules)
        {
            var shot = EnemyTestPrefabBuilder.BuildShot("Projectile_Laser", 0.24f, new Color(1f, 0.35f, 0.3f), circle);
            var laser = LoadOrCreate<ProjectileAttackData>(AttackFolder, "Attack_DroneLaser", a =>
            {
                ResetToDefaults(a);
                Common(a, "레이저", Element.None, damage: 5, telegraph: 0.6f, recovery: 0.4f, cooldown: 2.6f, minRange: 0f, maxRange: 10f);
                a.Count = 1;
                a.Speed = 9f;
                a.MaxDistance = 10f;
                a.Prefab = shot;
            });
            if (laser.Prefab == null) Fill(laser, () => laser.Prefab = shot);
            var data = LoadOrCreate<EnemyData>(Folder, "Enemy_Drone", d =>
            {
                ResetToDefaults(d);
                d.DisplayName = "경비 드론";
                d.Element = Element.None;
                d.MaxHp = 40;
                d.MoveSpeed = 3f;
                d.BodyRadius = 0.28f;
                d.StopDistance = 6f;
                d.RetreatDistance = 3f;
                d.WeakenRatio = 0f;
                d.DropsFood = false;
                d.MoveRules = moveRules;
                d.Attacks = new EnemyAttackData[] { laser };
            });
            // 드론 그림 = 이동 그림 첫 장. 몸 너비(프로펠러 끝~끝)가 판정 지름이 되게 변환해 둔 그림이라 배율 1이고,
            // 칸 가운데가 드론 가운데라 위치도 그대로다. 소환·이동·파괴 프레임은 GuardDroneVisual이 바꿔 낀다
            Sprite droneArt = AssetDatabase.LoadAllAssetsAtPath(DroneArtPath).OfType<Sprite>().FirstOrDefault(s => s.name == "DroneMove_00");
            if (droneArt == null) throw new System.InvalidOperationException("드론 그림이 없다 — 먼저 'AniWay → 동물 이펙트 프리팹 만들기'를 누른다: " + DroneArtPath);
            return EnemyTestPrefabBuilder.BuildEnemy("Enemy_Drone", data, Color.white, circle, square, statusRules, droneArt,
                root => { root.transform.Find("Body").localScale = Vector3.one; root.AddComponent<GuardDroneVisual>(); });
        }

        static BossVolleyPattern BuildSyringePattern(Sprite circle)
        {
            var shot = EnemyTestPrefabBuilder.BuildShot("Projectile_Syringe", 0.36f, new Color(0.7f, 1f, 0.7f), circle);
            var pattern = LoadOrCreate<BossVolleyPattern>(BossDataFolder, "Pattern_Syringe", p =>
            {
                ResetToDefaults(p);
                Times(p, "주사기 투척", 0.7f, 0.15f, 0.6f, weight: 3f);
                p.PreferFar = true;
                p.ShotPrefab = shot;
            });
            if (pattern.ShotPrefab == null) Fill(pattern, () => pattern.ShotPrefab = shot);
            return pattern;
        }

        static BossDevicePattern BuildDevicePattern(Sprite circle)
        {
            var shot = EnemyTestPrefabBuilder.BuildShot("Projectile_Barrage", 0.32f, new Color(1f, 0.6f, 0.9f), circle);
            var device = BuildDevicePrefab(circle);
            var pattern = LoadOrCreate<BossDevicePattern>(BossDataFolder, "Pattern_Barrage", p =>
            {
                ResetToDefaults(p);
                Times(p, "탄막 장치", 0.8f, 0.2f, 0.5f, weight: 2f);
                p.ShotPrefab = shot;
                p.DevicePrefab = device;
            });
            if (pattern.ShotPrefab == null) Fill(pattern, () => pattern.ShotPrefab = shot);
            if (pattern.DevicePrefab == null) Fill(pattern, () => pattern.DevicePrefab = device);
            return pattern;
        }

        static BossGasPattern BuildGasPattern(Sprite circle, Sprite square)
        {
            var canPrefab = EnemyTestPrefabBuilder.BuildLob("Projectile_GasCan", new Color(0.62f, 0.3f, 0.85f), circle, square);
            var can = LoadOrCreate<LobAttackData>(AttackFolder, "Attack_ResearcherGasCan", a =>
            {
                ResetToDefaults(a);
                Common(a, "오염 가스통", Element.Poison, damage: 15, telegraph: 0.8f, recovery: 0.6f, cooldown: 0f, minRange: 0f, maxRange: 30f);
                a.FlightTime = 0.7f;
                a.MaxDistance = 30f;
                a.LandRadius = 1.4f;
                a.Height = 2.2f;
                a.Prefab = canPrefab;
            });
            if (can.Prefab == null) Fill(can, () => can.Prefab = canPrefab);
            var zone = BuildZonePrefab(circle);
            var pattern = LoadOrCreate<BossGasPattern>(BossDataFolder, "Pattern_GasCan", p =>
            {
                ResetToDefaults(p);
                Times(p, "오염 가스통", 0.8f, 0.2f, 0.6f, weight: 2f);
                p.PreferNear = true;
                p.Can = can;
                p.ZonePrefab = zone;
            });
            if (pattern.Can == null) Fill(pattern, () => pattern.Can = can);
            if (pattern.ZonePrefab == null) Fill(pattern, () => pattern.ZonePrefab = zone);
            return pattern;
        }

        static BossSummonPattern BuildSummonPattern(EnemyBrain drone)
        {
            var ring = AssetDatabase.LoadAssetAtPath<GameObject>(RingPath).GetComponent<SpawnRing>();
            var pattern = LoadOrCreate<BossSummonPattern>(BossDataFolder, "Pattern_Drones", p =>
            {
                ResetToDefaults(p);
                Times(p, "경비 드론", 0.9f, 0.2f, 0.6f, weight: 2f);
                p.MinionPrefab = drone;
                p.RingPrefab = ring;
            });
            if (pattern.MinionPrefab == null) Fill(pattern, () => pattern.MinionPrefab = drone);
            if (pattern.RingPrefab == null) Fill(pattern, () => pattern.RingPrefab = ring);
            return pattern;
        }

        static void Times(BossPatternData p, string name, float telegraph, float active, float recover, float weight)
        {
            p.PatternName = name;
            p.Telegraph = telegraph;
            p.Active = active;
            p.Recover = recover;
            p.Weight = weight;
        }

        static BossData BuildSettings(BossPatternData[] patterns, BossPillar pillar, BossFxData fx)
        {
            var purification = AssetDatabase.LoadAssetAtPath<PlayerPurificationData>(PurificationPath);
            var spotRules = AssetDatabase.LoadAssetAtPath<WaveRules>(WaveRulesPath);
            var settings = LoadOrCreate<BossData>(BossDataFolder, "Boss_Researcher", s =>
            {
                ResetToDefaults(s);
                s.Patterns = patterns;
                s.PillarPrefab = pillar;
                s.PillarDecayPerSecond = 0.07f;
                s.Purification = purification;
                s.SpotRules = spotRules;
                s.Fx = fx;
            });
            if (settings.PillarPrefab == null) Fill(settings, () => settings.PillarPrefab = pillar);
            if (settings.Fx == null) Fill(settings, () => settings.Fx = fx);
            return settings;
        }

        static BarrageDevice BuildDevicePrefab(Sprite circle)
        {
            var go = new GameObject("BarrageDevice");
            EnemyTestPrefabBuilder.AddSprite(go, circle, new Color(1f, 0.6f, 0.9f), 1);
            EnemyTestPrefabBuilder.Scale(go, 0.7f, circle);
            go.AddComponent<BarrageDevice>();
            return EnemyTestPrefabBuilder.Save(go, BossPrefabFolder + "/BarrageDevice.prefab").GetComponent<BarrageDevice>();
        }

        // 장판 그림은 지름 1m로 만들고, 실제 크기는 코드가 Scale로 맞춘다
        static GasZone BuildZonePrefab(Sprite circle)
        {
            var holder = new GameObject("GasZone");
            var art = EnemyTestPrefabBuilder.Child(holder, "Art", 0);
            EnemyTestPrefabBuilder.AddSprite(art, circle, new Color(0.62f, 0.3f, 0.85f, 0.35f), -2);
            art.transform.localScale = Vector3.one / circle.bounds.size.x;
            holder.AddComponent<GasZone>();
            return EnemyTestPrefabBuilder.Save(holder, BossPrefabFolder + "/GasZone.prefab").GetComponent<GasZone>();
        }

        // 기둥은 몸을 막지 않으므로 콜라이더가 없다. 그림은 지름 1m로 만들고 크기는 코드가 맞춘다
        static BossPillar BuildPillarPrefab(Sprite circle)
        {
            var holder = new GameObject("BossPillar");
            var art = EnemyTestPrefabBuilder.Child(holder, "Art", 0);
            holder.layer = art.layer = EnemyTestPrefabBuilder.Layer("Wall");
            var pillarArt = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Aniway/Art/Enemies/PurificationPillar.png");
            Color dirty = pillarArt != null ? new Color(0.82f, 0.65f, 0.95f) : new Color(0.62f, 0.3f, 0.85f);
            var sprite = EnemyTestPrefabBuilder.AddSprite(art, pillarArt != null ? pillarArt : circle, dirty, 0);
            if (pillarArt == null) art.transform.localScale = Vector3.one / circle.bounds.size.x;
            var solid = art.AddComponent<PolygonCollider2D>();
            var so = new SerializedObject(holder.AddComponent<BossPillar>());
            so.FindProperty("_sprite").objectReferenceValue = sprite;
            so.FindProperty("_solid").objectReferenceValue = solid;
            if (pillarArt != null)
            {
                so.FindProperty("_dirtyColor").colorValue = dirty;
                so.FindProperty("_cleanColor").colorValue = Color.white;
            }
            so.ApplyModifiedPropertiesWithoutUndo();
            return EnemyTestPrefabBuilder.Save(holder, BossPrefabFolder + "/BossPillar.prefab").GetComponent<BossPillar>();
        }

        static BossBrain BuildBossPrefab(EnemyData data, BossData settings, StatusRules statusRules, Sprite circle, Sprite square)
        {
            int layer = EnemyTestPrefabBuilder.Layer("Enemy");     // 플레이어의 대시·도약 통과는 Enemy 층을 빼는 방식이라 같이 걸린다
            var root = new GameObject("Enemy_Researcher");
            root.layer = layer;
            var rb = root.AddComponent<Rigidbody2D>();
            rb.gravityScale = 0f;
            rb.constraints = RigidbodyConstraints2D.FreezeRotation;
            rb.interpolation = RigidbodyInterpolation2D.Interpolate;
            root.AddComponent<CircleCollider2D>().radius = data.BodyRadius;

            var body = EnemyTestPrefabBuilder.Child(root, "Body", layer);
            var controller = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(MotionFolder + "/Researcher.controller");
            var firstFrame = AssetDatabase.LoadAllAssetsAtPath(MotionFolder + "/Researcher_IdleFront.png")
                .OfType<Sprite>().FirstOrDefault(sprite => sprite.name == "Researcher_IdleFront_00");
            var bodySprite = EnemyTestPrefabBuilder.AddSprite(body, firstFrame != null ? firstFrame : circle,
                firstFrame != null ? Color.white : new Color(0.9f, 0.92f, 0.95f), 0);
            EnemyTestPrefabBuilder.Scale(body, data.BodyRadius * 2f, circle);
            Animator motionAnimator = null;
            if (controller != null && firstFrame != null)
            {
                motionAnimator = body.AddComponent<Animator>();
                motionAnimator.runtimeAnimatorController = controller;
            }

            var brain = new SerializedObject(root.AddComponent<BossBrain>());
            brain.FindProperty("_data").objectReferenceValue = data;
            brain.FindProperty("_settings").objectReferenceValue = settings;
            brain.FindProperty("_sprite").objectReferenceValue = bodySprite;
            brain.FindProperty("_motionAnimator").objectReferenceValue = motionAnimator;
            brain.FindProperty("_targetLayers").intValue = LayerMask.GetMask("Player");
            brain.FindProperty("_wallLayers").intValue = LayerMask.GetMask("Wall");
            var telegraphs = brain.FindProperty("_telegraphs");
            telegraphs.arraySize = TelegraphCount;
            for (int i = 0; i < TelegraphCount; i++)
            {
                var host = EnemyTestPrefabBuilder.Child(root, $"Telegraph_{i + 1}", layer);
                var shape = EnemyTestPrefabBuilder.AddSprite(EnemyTestPrefabBuilder.Child(host, "Shape", layer), null, Color.white, -1);
                telegraphs.GetArrayElementAtIndex(i).objectReferenceValue = EnemyTestPrefabBuilder.AddTelegraph(host, shape, circle, square);
            }
            brain.ApplyModifiedPropertiesWithoutUndo();

            var status = new SerializedObject(root.GetComponent<EnemyStatus>());
            status.FindProperty("_rules").objectReferenceValue = statusRules;
            status.FindProperty("_body").objectReferenceValue = bodySprite;
            status.ApplyModifiedPropertiesWithoutUndo();
            root.AddComponent<BossPurifyChannel>();
            BossFxBuilder.AddTo(root, body, bodySprite, data.BodyRadius, settings.Fx, layer);   // 연출 부품(몸 색도 여기서 오염 색으로)

            return EnemyTestPrefabBuilder.Save(root, PrefabFolder + "/Enemy_Researcher.prefab").GetComponent<BossBrain>();
        }
    }
}
