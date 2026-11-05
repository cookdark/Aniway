using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace AniWay
{
    /// <summary>적 데이터 에셋을 만든다: 적 3종(거북이·코뿔소·오리너구리) + 시험 보스 · 상태 효과 규칙 · 난이도. 나머지 3종은 EnemyRemainingBuilder가 이 클래스의 함수로 만든다. 에디터 전용.
    /// 넣는 값 = 명세서 → 프로토타입 밸런스표 → 둘 다 없으면 '초기값'(시험 보스). 공통 칸(스폰·D17·흩어 두기)은 클래스 기본값이 밸런스표 값이다.
    /// 보통은 없을 때만 만든다(인스펙터에서 바꾼 값을 지킨다). 메뉴 '적 데이터를 밸런스표 값으로 맞추기'는 이미 있는 에셋도 덮어쓰고,
    /// 바뀐 칸을 Console에 '이전 → 이후'로 적는다. YAML을 손으로 고치지 않고 Unity API로 값을 넣는다.</summary>
    static class EnemyTestDataBuilder
    {
        public const string Folder = "Assets/_Aniway/ScriptableObjects/Enemies";
        public const string AttackFolder = Folder + "/Attacks";
        const string Title = "적 데이터를 밸런스표 값으로 맞추기";

        static bool _overwrite;   // true면 이미 있는 에셋도 덮어쓴다(밸런스표 맞추기 중)

        [MenuItem("AniWay/적 데이터를 밸런스표 값으로 맞추기")]
        static void SyncToBalanceTable()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                EditorUtility.DisplayDialog(Title, "플레이를 멈춘 뒤에 다시 눌러 주세요.", "확인");
                return;
            }
            var pelletGo = AssetDatabase.LoadAssetAtPath<GameObject>(EnemyTestPrefabBuilder.PelletPath);
            var pellet = pelletGo != null ? pelletGo.GetComponent<EnemyProjectile>() : null;
            var waterDrop = AssetDatabase.LoadAssetAtPath<GameObject>(EnemyTestPrefabBuilder.WaterDropPath);
            if (pellet == null || waterDrop == null)
            {
                EditorUtility.DisplayDialog(Title, "투사체 프리팹이 없습니다. 먼저 AniWay → 적 시험 씬 만들기를 눌러 주세요.", "확인");
                return;
            }
            if (!EditorUtility.DisplayDialog(Title, "적 데이터(.asset)를 밸런스표 값으로 덮어씁니다. 인스펙터에서 바꾼 값도 바뀝니다.\n바뀐 칸은 Console에 '이전 → 이후'로 적습니다.", "덮어쓰기", "취소"))
                return;
            _overwrite = true;
            try
            {
                BuildStatusRules();
                BuildAll(pellet, waterDrop);
                EnemyRemainingBuilder.BuildData(pellet);
                Debug.Log("[밸런스표] 끝 — 바뀐 칸은 위의 '이전 → 이후' 줄(줄이 없으면 이미 같은 값)");
            }
            finally
            {
                _overwrite = false;
            }
        }

        /// <summary>상태 효과 규칙(모든 적이 같이 쓴다). 값은 StatusRules 클래스의 기본값(명세서 SFR-008 + 밸런스표).</summary>
        public static EnemyMoveRules LoadOrCreateMoveRules()
        {
            var rules = LoadOrCreate<EnemyMoveRules>(Folder, "EnemyMoveRules", ResetToDefaults);
            if (rules.BodyMaterial == null) Fill(rules, () => rules.BodyMaterial = LoadOrCreateBodyMaterial());
            return rules;
        }

        // 적 몸의 마찰 0 재질. 맞닿은 벽의 재질과 상관없이 0이 되게 작은 값을 고르는 방식으로 합친다
        static PhysicsMaterial2D LoadOrCreateBodyMaterial()
        {
            string path = $"{Folder}/EnemyBody_NoFriction.physicsMaterial2D";
            var material = AssetDatabase.LoadAssetAtPath<PhysicsMaterial2D>(path);
            if (material != null) return material;
            material = new PhysicsMaterial2D { friction = 0f, bounciness = 0f, frictionCombine = PhysicsMaterialCombine2D.Minimum };
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        public static StatusRules BuildStatusRules() => LoadOrCreate<StatusRules>(Folder, "StatusRules", ResetToDefaults);

        /// <summary>(거북이, 코뿔소, 오리너구리, 시험 보스) 순서로 돌려준다.</summary>
        public static EnemyData[] BuildAll(EnemyProjectile pellet, GameObject waterDrop)
        {
            EnemyTestPrefabBuilder.EnsureFolder(AttackFolder);
            var difficulty = LoadOrCreate<EnemyDifficulty>(Folder, "EnemyDifficulty", ResetToDefaults);   // 배율 1.0
            var platypus = Platypus(pellet, difficulty, out BurstAttackData discharge);
            return new[] { Turtle(waterDrop, difficulty), Rhino(difficulty), platypus, TestBoss(discharge, difficulty) };
        }

        static EnemyData Turtle(GameObject waterDrop, EnemyDifficulty difficulty)
        {
            var lob = LoadOrCreate<LobAttackData>(AttackFolder, "Attack_TurtleWaterLob", a =>
            {
                ResetToDefaults(a);
                Common(a, "물방울 포격", Element.Water, damage: 4, telegraph: 0.8f, recovery: 0.4f, cooldown: 3.2f, minRange: 2.5f, maxRange: 8f);
                a.FlightTime = 0.7f;
                a.MaxDistance = 8f;
                a.LandRadius = 1.2f;
                a.Height = 2.2f;
                a.Prefab = waterDrop;
            });
            if (lob.Prefab == null) Fill(lob, () => lob.Prefab = waterDrop);
            var shell = LoadOrCreate<ShellAttackData>(AttackFolder, "Attack_TurtleShell", a =>
            {
                ResetToDefaults(a);
                Common(a, "껍질 숨기", Element.Water, damage: 5, telegraph: 0.6f, recovery: 1f, cooldown: 8f, minRange: 0f, maxRange: 5f);
                a.Duration = 2f;
                a.DamageMultiplier = 0.2f;
                a.WaveRadius = 2f;
            });
            return Enemy("Enemy_Turtle", "거북이", Element.Water, maxHp: 80, speed: 2.2f, stop: 4.5f, retreat: 0f, bodyRadius: 0.45f,
                attacks: new EnemyAttackData[] { lob, shell }, difficulty);
        }

        static EnemyData Rhino(EnemyDifficulty difficulty)
        {
            var horn = LoadOrCreate<MeleeArcAttackData>(AttackFolder, "Attack_RhinoHornSwipe", a =>
            {
                ResetToDefaults(a);
                Common(a, "뿔 올려치기", Element.Earth, damage: 6, telegraph: 0.7f, recovery: 0.7f, cooldown: 2f, minRange: 0f, maxRange: 2.3f);
                a.Radius = 2f;
                a.HalfAngle = 60f;
            });
            var charge = LoadOrCreate<ChargeAttackData>(AttackFolder, "Attack_RhinoCharge", a =>
            {
                ResetToDefaults(a);
                Common(a, "돌진", Element.Earth, damage: 6, telegraph: 1.2f, recovery: 0.8f, cooldown: 5f, minRange: 3f, maxRange: 9f);
                a.Speed = 11f;
                a.Duration = 0.7f;
                a.HitRadius = 0.7f;
                a.WallStun = 2f;
            });
            return Enemy("Enemy_Rhino", "코뿔소", Element.Earth, maxHp: 160, speed: 1.8f, stop: 1.6f, retreat: 0f, bodyRadius: 0.45f,
                attacks: new EnemyAttackData[] { horn, charge }, difficulty);
        }

        static EnemyData Platypus(EnemyProjectile pellet, EnemyDifficulty difficulty, out BurstAttackData discharge)
        {
            var spread = LoadOrCreate<ProjectileAttackData>(AttackFolder, "Attack_PlatypusSpread", a =>
            {
                ResetToDefaults(a);
                Common(a, "3갈래 산탄", Element.Electric, damage: 3, telegraph: 0.6f, recovery: 0.5f, cooldown: 3f, minRange: 2.5f, maxRange: 7f);
                a.Count = 3;
                a.SpreadDegrees = 40f;
                a.Speed = 7f;
                a.MaxDistance = 8f;
                a.HomingDegreesPerSecond = 0f;
                a.Interval = 0f;
                a.Prefab = pellet;
            });
            if (spread.Prefab == null) Fill(spread, () => spread.Prefab = pellet);
            discharge = LoadOrCreate<BurstAttackData>(AttackFolder, "Attack_PlatypusDischarge", a =>
            {
                ResetToDefaults(a);
                Common(a, "방전 파동", Element.Electric, damage: 5, telegraph: 1f, recovery: 1f, cooldown: 3.5f, minRange: 0f, maxRange: 1.8f);
                a.Radius = 1.8f;
            });
            return Enemy("Enemy_Platypus", "오리너구리", Element.Electric, maxHp: 70, speed: 3.2f, stop: 4f, retreat: 2.5f, bodyRadius: 0.35f,
                attacks: new EnemyAttackData[] { spread, discharge }, difficulty);
        }

        // 시험 보스(초기값 — 밸런스표에 없다): 경직 게이지·자기 속성 면역을 시험하는 표적. 불 속성이라 화상에 면역이다. 공격은 방전 파동을 같이 쓴다
        static EnemyData TestBoss(BurstAttackData discharge, EnemyDifficulty difficulty) =>
            Enemy("Enemy_TestBoss", "시험 보스", Element.Fire, maxHp: 300, speed: 1.5f, stop: 2f, retreat: 0f, bodyRadius: 0.8f,
                attacks: new EnemyAttackData[] { discharge }, difficulty, isBoss: true);

        // 모든 공격이 같이 가진 칸(이름·속성·피해·시간·쓰는 거리)
        public static void Common(EnemyAttackData a, string name, Element element, int damage, float telegraph, float recovery,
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

        // 적 한 종의 몸 수치와 공격 목록. 공통 칸(스폰 무해·움직이기 시작·흩어 두기·약해짐·D17)은 클래스 기본값(밸런스표)
        public static EnemyData Enemy(string fileName, string displayName, Element element, int maxHp, float speed, float stop,
            float retreat, float bodyRadius, EnemyAttackData[] attacks, EnemyDifficulty difficulty, bool isBoss = false)
        {
            var moveRules = LoadOrCreateMoveRules();
            var data = LoadOrCreate<EnemyData>(Folder, fileName, d =>
            {
                ResetToDefaults(d);
                d.DisplayName = displayName;
                d.Element = element;
                d.MaxHp = maxHp;
                d.MoveSpeed = speed;
                d.StopDistance = stop;
                d.RetreatDistance = retreat;
                d.BodyRadius = bodyRadius;
                d.MoveRules = moveRules;
                d.IsBoss = isBoss;
                d.Difficulty = difficulty;
                d.Attacks = attacks;
            });
            if (data.Difficulty == null) Fill(data, () => data.Difficulty = difficulty);
            if (data.BodyRadius <= 0f) Fill(data, () => data.BodyRadius = bodyRadius);
            if (data.MoveRules == null) Fill(data, () => data.MoveRules = moveRules);
            return data;
        }

        // 에셋이 없으면 만들어 setup으로 값을 넣는다. 있으면 그대로 두고(인스펙터 값 유지),
        // 밸런스표 맞추기 중이면 setup으로 덮어쓰고 바뀐 칸만 '이전 → 이후'로 적는다
        public static T LoadOrCreate<T>(string folder, string fileName, System.Action<T> setup) where T : ScriptableObject
        {
            string path = $"{folder}/{fileName}.asset";
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset == null)
            {
                asset = ScriptableObject.CreateInstance<T>();
                setup(asset);
                AssetDatabase.CreateAsset(asset, path);
                Debug.Log($"[적 시험 씬] 새 데이터: {path}");
                return asset;
            }
            if (!_overwrite) return asset;
            var before = Snapshot(asset);
            setup(asset);
            Save(asset);
            foreach (var pair in Snapshot(asset))
                if (!before.TryGetValue(pair.Key, out string old) || old != pair.Value)
                    Debug.Log($"[밸런스표] {asset.name}.{pair.Key}: {old} → {pair.Value}", asset);
            return asset;
        }

        // 클래스에 적어 둔 기본값으로 되돌린다(새 인스턴스의 값을 복사한다). 이름 같은 에셋 정보는 건드리지 않는다
        public static void ResetToDefaults<T>(T asset) where T : ScriptableObject
        {
            var fresh = ScriptableObject.CreateInstance<T>();
            JsonUtility.FromJsonOverwrite(JsonUtility.ToJson(fresh), asset);
            Object.DestroyImmediate(fresh);
        }

        // 이미 있는 에셋의 빈 칸 하나만 채운다(참조가 끊겼을 때)
        public static void Fill(Object asset, System.Action fill)
        {
            fill();
            Save(asset);
        }

        static void Save(Object asset)
        {
            EditorUtility.SetDirty(asset);
            AssetDatabase.SaveAssetIfDirty(asset);
        }

        // 인스펙터에 보이는 칸의 값을 글자로 모은다 — 덮어쓰기 전후를 비교하려고
        static Dictionary<string, string> Snapshot(Object asset)
        {
            var values = new Dictionary<string, string>();
            var it = new SerializedObject(asset).GetIterator();
            for (bool enter = true; it.NextVisible(enter); enter = false)
                if (it.propertyPath != "m_Script") values[it.propertyPath] = ValueText(it);
            return values;
        }

        static string ValueText(SerializedProperty p)
        {
            switch (p.propertyType)
            {
                case SerializedPropertyType.Integer: return p.intValue.ToString();
                case SerializedPropertyType.Boolean: return p.boolValue ? "켬" : "끔";
                case SerializedPropertyType.Float: return p.floatValue.ToString("0.###");
                case SerializedPropertyType.String: return p.stringValue;
                case SerializedPropertyType.Enum:
                    var names = p.enumDisplayNames;
                    return p.enumValueIndex >= 0 && p.enumValueIndex < names.Length ? names[p.enumValueIndex] : p.intValue.ToString();
                case SerializedPropertyType.ObjectReference: return p.objectReferenceValue != null ? p.objectReferenceValue.name : "없음";
                case SerializedPropertyType.Color: return "#" + ColorUtility.ToHtmlStringRGBA(p.colorValue);
                default: return p.isArray ? $"{p.arraySize}개" : p.propertyType.ToString();
            }
        }
    }
}
