using UnityEditor;
using UnityEngine;

namespace AniWay
{
    /// <summary>적 3종(거북이·코뿔소·오리너구리)의 데이터 에셋을 만든다. 에디터 전용.
    /// 처음 넣는 값 = docs/enemy/ENEMY_PATTERNS.md 5장의 초기값. 회복(빈틈) 시간은 HOW_IT_WORKS 10장의 같은 종류 값이고, 껍질 숨기만 1초다.
    /// 이미 있는 에셋은 값을 덮어쓰지 않는다 — 인스펙터에서 바꾼 밸런스를 지키려고. 비어 있는 프리팹 칸만 채운다.</summary>
    static class EnemyTestDataBuilder
    {
        const string Folder = "Assets/_Aniway/ScriptableObjects/Enemies";
        const string AttackFolder = Folder + "/Attacks";

        /// <summary>(거북이, 코뿔소, 오리너구리) 순서로 돌려준다.</summary>
        public static EnemyData[] BuildAll(EnemyProjectile pellet, GameObject waterDrop)
        {
            EnemyTestPrefabBuilder.EnsureFolder(AttackFolder);
            return new[] { Turtle(waterDrop), Rhino(), Platypus(pellet) };
        }

        static EnemyData Turtle(GameObject waterDrop)
        {
            var lob = LoadOrCreate<LobAttackData>(AttackFolder, "Attack_TurtleWaterLob", a =>
            {
                Common(a, "물방울 포격", Element.Water, damage: 5, telegraph: 0.8f, recovery: 0.4f, cooldown: 3.5f, minRange: 2.5f, maxRange: 8f);
                a.FlightTime = 0.8f;
                a.MaxDistance = 8f;
                a.LandRadius = 1.2f;
            });
            if (lob.VisualPrefab == null)
            {
                lob.VisualPrefab = waterDrop;
                Save(lob);
            }
            var shell = LoadOrCreate<ShellAttackData>(AttackFolder, "Attack_TurtleShell", a =>
            {
                Common(a, "껍질 숨기", Element.Water, damage: 4, telegraph: 0.6f, recovery: 1f, cooldown: 8f, minRange: 0f, maxRange: 5f);
                a.Duration = 2f;
                a.DamageMultiplier = 0.2f;
                a.WaveRadius = 2f;
            });
            return Enemy("Enemy_Turtle", "거북이", Element.Water, maxHp: 80, speed: 2.2f, stop: 4.5f, retreat: 0f,
                attacks: new EnemyAttackData[] { lob, shell });
        }

        static EnemyData Rhino()
        {
            var horn = LoadOrCreate<MeleeArcAttackData>(AttackFolder, "Attack_RhinoHornSwipe", a =>
            {
                Common(a, "뿔 올려치기", Element.Earth, damage: 6, telegraph: 0.7f, recovery: 0.5f, cooldown: 2.5f, minRange: 0f, maxRange: 2.3f);
                a.Radius = 2.2f;
                a.HalfAngle = 60f;
            });
            var charge = LoadOrCreate<ChargeAttackData>(AttackFolder, "Attack_RhinoCharge", a =>
            {
                Common(a, "돌진", Element.Earth, damage: 7, telegraph: 1f, recovery: 0.8f, cooldown: 6f, minRange: 3f, maxRange: 9f);
                a.Speed = 11f;
                a.Duration = 0.7f;
                a.HitRadius = 0.7f;
                a.WallStun = 1.5f;
            });
            return Enemy("Enemy_Rhino", "코뿔소", Element.Earth, maxHp: 110, speed: 2f, stop: 1.6f, retreat: 0f,
                attacks: new EnemyAttackData[] { horn, charge });
        }

        static EnemyData Platypus(EnemyProjectile pellet)
        {
            var spread = LoadOrCreate<ProjectileAttackData>(AttackFolder, "Attack_PlatypusSpread", a =>
            {
                Common(a, "3갈래 산탄", Element.Electric, damage: 3, telegraph: 0.6f, recovery: 0.5f, cooldown: 3f, minRange: 2.5f, maxRange: 7f);
                a.Count = 3;
                a.SpreadDegrees = 40f;
                a.Speed = 7f;
                a.MaxDistance = 8f;
                a.HomingDegreesPerSecond = 0f;
            });
            if (spread.Prefab == null)
            {
                spread.Prefab = pellet;
                Save(spread);
            }
            var discharge = LoadOrCreate<BurstAttackData>(AttackFolder, "Attack_PlatypusDischarge", a =>
            {
                Common(a, "방전 파동", Element.Electric, damage: 5, telegraph: 0.8f, recovery: 0.6f, cooldown: 5f, minRange: 0f, maxRange: 2.2f);
                a.Radius = 2f;
            });
            return Enemy("Enemy_Platypus", "오리너구리", Element.Electric, maxHp: 55, speed: 3.2f, stop: 4f, retreat: 2.5f,
                attacks: new EnemyAttackData[] { spread, discharge });
        }

        // 모든 공격이 같이 가진 칸(이름·속성·피해·시간·쓰는 거리)
        static void Common(EnemyAttackData a, string name, Element element, int damage, float telegraph, float recovery,
            float cooldown, float minRange, float maxRange)
        {
            a.AttackName = name;
            a.Element = element;
            a.Damage = damage;
            a.Telegraph = telegraph;
            a.Recovery = recovery;
            a.Cooldown = cooldown;
            a.MinRange = minRange;
            a.MaxRange = maxRange;
        }

        // 적 한 종의 몸 수치와 공격 목록. 스폰 무해(0.5초)·약해짐(35%)은 EnemyData의 기본값을 쓴다
        static EnemyData Enemy(string fileName, string displayName, Element element, int maxHp, float speed, float stop,
            float retreat, EnemyAttackData[] attacks)
        {
            return LoadOrCreate<EnemyData>(Folder, fileName, d =>
            {
                d.DisplayName = displayName;
                d.Element = element;
                d.MaxHp = maxHp;
                d.MoveSpeed = speed;
                d.StopDistance = stop;
                d.RetreatDistance = retreat;
                d.Attacks = attacks;
            });
        }

        // 에셋이 있으면 그대로 불러오고(값을 지킨다), 없으면 새로 만들어 setup으로 초기값을 넣는다
        static T LoadOrCreate<T>(string folder, string fileName, System.Action<T> setup) where T : ScriptableObject
        {
            string path = $"{folder}/{fileName}.asset";
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset != null) return asset;
            asset = ScriptableObject.CreateInstance<T>();
            setup(asset);
            AssetDatabase.CreateAsset(asset, path);
            Debug.Log($"[적 시험 씬] 새 데이터: {path}");
            return asset;
        }

        static void Save(Object asset)
        {
            EditorUtility.SetDirty(asset);
            AssetDatabase.SaveAssetIfDirty(asset);
        }
    }
}
